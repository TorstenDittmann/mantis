using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// An immutable triangle mesh for scenery, such as a cave or a flight of stairs. Each triangle is solid from the side on
/// which its corners run counter-clockwise, and open from behind. Corners at the same place are joined, so shapes slide over the
/// seams between triangles. Share one mesh between many static bodies.
/// </summary>
public sealed class TriangleMesh
{
    internal readonly Vector3[] Vertices;
    // Three corners for each triangle.
    internal readonly int[] Corners;
    internal readonly Vector3[] Normals;
    // The triangle across each edge, from corner i to the next, or -1.
    private readonly int[] _across;
    // A bit for each edge that sticks out. Nothing can lie across a flat or a hollow one.
    private readonly byte[] _crests;
    // The vertices that share an edge with vertex v are _around[_aroundStart[v].._aroundStart[v + 1]].
    private readonly int[] _aroundStart, _around;
    internal readonly BoxTree Tree = new();
    internal readonly Vector3[] TriangleMin, TriangleMax;
    internal readonly Vector3 Min, Max;
    internal readonly ulong Hash;

    public TriangleMesh(ReadOnlySpan<Vector3> vertices, ReadOnlySpan<int> indices)
    {
        if (indices.Length == 0 || indices.Length % 3 != 0) throw new ArgumentException("Expected three indices for each triangle.", nameof(indices));
        var places = new Dictionary<Vector3, int>();
        var joined = new int[vertices.Length];
        var kept = new List<Vector3>();
        for (int i = 0; i < vertices.Length; i++)
        {
            if (!Physics3D.Finite(vertices[i])) throw new ArgumentException("Expected finite vertices.", nameof(vertices));
            if (!places.TryGetValue(vertices[i], out joined[i]))
            {
                places[vertices[i]] = joined[i] = kept.Count;
                kept.Add(vertices[i]);
            }
        }
        Vertices = [.. kept];
        var corners = new List<int>(indices.Length);
        var normals = new List<Vector3>(indices.Length / 3);
        for (int i = 0; i < indices.Length; i += 3)
        {
            for (int k = 0; k < 3; k++)
                if ((uint)indices[i + k] >= (uint)vertices.Length) throw new ArgumentOutOfRangeException(nameof(indices));
            int a = joined[indices[i]], b = joined[indices[i + 1]], c = joined[indices[i + 2]];
            Vector3 ab = Vertices[b] - Vertices[a], ac = Vertices[c] - Vertices[a], bc = Vertices[c] - Vertices[b], normal = Cross(ab, ac);
            // Slivers without a direction stop nothing.
            float longest = MathF.Max(Dot(ab, ab), MathF.Max(Dot(ac, ac), Dot(bc, bc)));
            if (!(Length(normal) > 1e-6f * longest)) continue;
            corners.AddRange([a, b, c]);
            normals.Add(RigidMath.Normalize(normal));
        }
        if (normals.Count == 0) throw new ArgumentException("The mesh has no triangle with an area.", nameof(indices));
        Corners = [.. corners];
        Normals = [.. normals];

        _across = new int[Corners.Length];
        Array.Fill(_across, -1);
        var edges = new Dictionary<(int, int), int>();
        for (int e = 0; e < Corners.Length; e++) edges.TryAdd((Corners[e], Corners[Next(e)]), e);
        for (int e = 0; e < Corners.Length; e++)
            if (edges.TryGetValue((Corners[Next(e)], Corners[e]), out int twin)) _across[e] = twin / 3;
        _crests = new byte[Normals.Length];
        for (int e = 0; e < Corners.Length; e++)
        {
            int t = e / 3;
            if (_across[e] < 0 || Dot(Normals[t], Vertices[Opposite(_across[e], Corners[e], Corners[Next(e)])] - Vertices[Corners[e]]) <
                -1e-3f * Length(Vertices[Corners[Next(e)]] - Vertices[Corners[e]])) _crests[t] |= (byte)(1 << e % 3);
        }

        var around = new SortedSet<int>[Vertices.Length];
        for (int e = 0; e < Corners.Length; e++)
        {
            int a = Corners[e], b = Corners[Next(e)];
            (around[a] ??= []).Add(b);
            (around[b] ??= []).Add(a);
        }
        _aroundStart = new int[Vertices.Length + 1];
        for (int v = 0; v < Vertices.Length; v++) _aroundStart[v + 1] = _aroundStart[v] + (around[v]?.Count ?? 0);
        _around = [.. around.Where(a => a is not null).SelectMany(a => a)];

        TriangleMin = new Vector3[Normals.Length];
        TriangleMax = new Vector3[Normals.Length];
        (Min, Max) = (new(float.PositiveInfinity), new(float.NegativeInfinity));
        ulong hash = 14695981039346656037;
        for (int t = 0; t < Normals.Length; t++)
        {
            Vector3 a = Vertices[Corners[3 * t]], b = Vertices[Corners[3 * t + 1]], c = Vertices[Corners[3 * t + 2]];
            TriangleMin[t] = Vector3.Min(a, Vector3.Min(b, c));
            TriangleMax[t] = Vector3.Max(a, Vector3.Max(b, c));
            (Min, Max) = (Vector3.Min(Min, TriangleMin[t]), Vector3.Max(Max, TriangleMax[t]));
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
                for (int axis = 0; axis < 3; axis++) hash = (hash ^ BitConverter.SingleToUInt32Bits(p[axis])) * 1099511628211;
        }
        Hash = hash;
        var all = new int[Normals.Length];
        for (int t = 0; t < all.Length; t++) all[t] = t;
        Tree.Build(all, TriangleMin, TriangleMax);
    }

    /// <summary>Triangles that the mesh kept. Those without an area are dropped.</summary>
    public int TriangleCount => Normals.Length;

    /// <summary>The corners of one triangle in the mesh's own frame.</summary>
    public (Vector3 A, Vector3 B, Vector3 C) Triangle(int index) =>
        (Vertices[Corners[3 * index]], Vertices[Corners[3 * index + 1]], Vertices[Corners[3 * index + 2]]);

    internal int Crests(int triangle) => _crests[triangle];

    internal int Across(int triangle, int edge) => _across[3 * triangle + edge];

    /// <summary>Whether no triangle around a corner rises farther along a direction, so a shape can touch it from there.</summary>
    internal bool CornerProtrudes(int triangle, int corner, Vector3 normal)
    {
        int v = Corners[3 * triangle + corner];
        for (int i = _aroundStart[v]; i < _aroundStart[v + 1]; i++)
            if (Rises(v, _around[i], normal)) return false;
        return true;
    }

    /// <summary>Whether neither triangle beside an edge rises farther along a direction.</summary>
    internal bool EdgeProtrudes(int triangle, int edge, Vector3 normal)
    {
        int from = Corners[3 * triangle + edge], to = Corners[3 * triangle + (edge + 1) % 3], other = _across[3 * triangle + edge];
        return !Rises(from, Corners[3 * triangle + (edge + 2) % 3], normal) && (other < 0 || !Rises(from, Opposite(other, from, to), normal));
    }

    private bool Rises(int from, int to, Vector3 normal)
    {
        var rise = Vertices[to] - Vertices[from];
        return Dot(normal, rise) > 1e-3f * Length(rise);
    }

    private static int Next(int edge) => edge % 3 == 2 ? edge - 2 : edge + 1;

    private int Opposite(int triangle, int a, int b)
    {
        for (int i = 0; i < 2; i++)
            if (Corners[3 * triangle + i] is var v && v != a && v != b) return v;
        return Corners[3 * triangle + 2];
    }
}
