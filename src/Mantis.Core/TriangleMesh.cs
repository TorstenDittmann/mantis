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
    // Triangles that can be touched. Any after them only tell what lies beside.
    private readonly int _count;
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
            if (!Area(Vertices[a], Vertices[b], Vertices[c], out var normal)) continue;
            corners.AddRange([a, b, c]);
            normals.Add(normal);
        }
        if (normals.Count == 0) throw new ArgumentException("The mesh has no triangle with an area.", nameof(indices));
        Corners = [.. corners];
        Normals = [.. normals];
        _count = Normals.Length;
        (_across, _crests, _aroundStart, _around) = Connect();
        (TriangleMin, TriangleMax) = (new Vector3[_count], new Vector3[_count]);
        (Min, Max, Hash) = Measure();
    }

    // Joined vertices and triangles, of which only the first can be touched. The others tell what lies across the border.
    private TriangleMesh(Vector3[] vertices, int[] corners, Vector3[] normals, int count)
    {
        (Vertices, Corners, Normals, _count) = (vertices, corners, normals, count);
        (_across, _crests, _aroundStart, _around) = Connect();
        (TriangleMin, TriangleMax) = (new Vector3[_count], new Vector3[_count]);
        (Min, Max, Hash) = Measure();
    }

    /// <summary>
    /// Part of a larger surface, from vertices that are joined already. The first triangles belong to it. The rest lie next to
    /// them in another part, and shapes slide over the seam as if both were one mesh. Null when no triangle has an area.
    /// </summary>
    internal static TriangleMesh? Join(Vector3[] vertices, ReadOnlySpan<int> indices, int own)
    {
        var corners = new List<int>(indices.Length);
        var normals = new List<Vector3>(indices.Length / 3);
        int count = 0;
        for (int i = 0; i < indices.Length; i += 3)
        {
            if (!Area(vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]], out var normal)) continue;
            corners.AddRange(indices.Slice(i, 3));
            normals.Add(normal);
            if (i < 3 * own) count++;
        }
        return count == 0 ? null : new(vertices, [.. corners], [.. normals], count);
    }

    // Slivers without a direction stop nothing.
    private static bool Area(Vector3 a, Vector3 b, Vector3 c, out Vector3 normal)
    {
        Vector3 ab = b - a, ac = c - a, bc = c - b;
        normal = Cross(ab, ac);
        float longest = MathF.Max(Dot(ab, ab), MathF.Max(Dot(ac, ac), Dot(bc, bc)));
        if (!(Length(normal) > 1e-6f * longest)) return false;
        normal = RigidMath.Normalize(normal);
        return true;
    }

    private (int[] Across, byte[] Crests, int[] AroundStart, int[] Around) Connect()
    {
        // The edges that leave each vertex, in ascending order.
        var start = new int[Vertices.Length + 1];
        foreach (int v in Corners) start[v + 1]++;
        for (int v = 0; v < Vertices.Length; v++) start[v + 1] += start[v];
        var leaving = new int[Corners.Length];
        var next = start.AsSpan(0, Vertices.Length).ToArray();
        for (int e = 0; e < Corners.Length; e++) leaving[next[Corners[e]]++] = e;

        var across = new int[Corners.Length];
        for (int e = 0; e < Corners.Length; e++)
        {
            across[e] = -1;
            int from = Corners[Next(e)];
            for (int i = start[from]; i < start[from + 1]; i++)
                if (Corners[Next(leaving[i])] == Corners[e])
                {
                    across[e] = leaving[i] / 3;
                    break;
                }
        }
        var crests = new byte[Normals.Length];
        for (int e = 0; e < Corners.Length; e++)
        {
            int t = e / 3;
            if (across[e] < 0 || Dot(Normals[t], Vertices[Opposite(across[e], Corners[e], Corners[Next(e)])] - Vertices[Corners[e]]) <
                -1e-3f * Length(Vertices[Corners[Next(e)]] - Vertices[Corners[e]])) crests[t] |= (byte)(1 << e % 3);
        }

        // Each edge once from both of its ends. An edge between two triangles leaves both ends already.
        var aroundStart = new int[Vertices.Length + 1];
        for (int e = 0; e < Corners.Length; e++)
        {
            aroundStart[Corners[e] + 1]++;
            if (across[e] < 0) aroundStart[Corners[Next(e)] + 1]++;
        }
        for (int v = 0; v < Vertices.Length; v++) aroundStart[v + 1] += aroundStart[v];
        var around = new int[aroundStart[^1]];
        aroundStart.AsSpan(0, Vertices.Length).CopyTo(next);
        for (int e = 0; e < Corners.Length; e++)
        {
            int a = Corners[e], b = Corners[Next(e)];
            around[next[a]++] = b;
            if (across[e] < 0) around[next[b]++] = a;
        }
        return (across, crests, aroundStart, around);
    }

    private (Vector3 Min, Vector3 Max, ulong Hash) Measure()
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        ulong hash = 14695981039346656037;
        for (int t = 0; t < _count; t++)
        {
            Vector3 a = Vertices[Corners[3 * t]], b = Vertices[Corners[3 * t + 1]], c = Vertices[Corners[3 * t + 2]];
            TriangleMin[t] = Vector3.Min(a, Vector3.Min(b, c));
            TriangleMax[t] = Vector3.Max(a, Vector3.Max(b, c));
            (min, max) = (Vector3.Min(min, TriangleMin[t]), Vector3.Max(max, TriangleMax[t]));
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
                for (int axis = 0; axis < 3; axis++) hash = (hash ^ BitConverter.SingleToUInt32Bits(p[axis])) * 1099511628211;
        }
        var all = new int[_count];
        for (int t = 0; t < all.Length; t++) all[t] = t;
        Tree.Build(all, TriangleMin, TriangleMax);
        return (min, max, hash);
    }

    /// <summary>Triangles that the mesh kept. Those without an area are dropped.</summary>
    public int TriangleCount => _count;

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
