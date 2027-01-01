using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// One shape a rig part can blend toward, such as "jawOpen" or "smile": how far each vertex moves at weight 1.
/// Parts that name the same shape share its weight, so a jaw can move a face, its teeth and a beard together.
/// Without normals, the shape's normals follow from its triangles. See docs/faces.md.
/// </summary>
public sealed record MorphTarget(string Name, Vector3[] Positions, Vector3[]? Normals = null)
{
    /// <summary>The weight of the shape in the bind pose.</summary>
    public float Default { get; init; }
}

/// <summary>
/// The shapes of one part, stored by vertex and without the vertices a shape leaves alone. The CPU deformation
/// and the compute shader read the same table.
/// </summary>
internal sealed class MorphSet
{
    /// <summary>Words of a table entry: the shape's index, the position offset and the normal offset.</summary>
    internal const int Stride = 7;
    private const int MaxEntries = 4_000_000;
    internal static readonly uint[] EmptyTable = [0];
    internal static readonly GeometryStore<uint> EmptyStore = Keep(EmptyTable);
    internal static readonly float[] EmptyWeights = [0];

    // The offsets of one shape over the vertices of one joint. Boxes include zero, the vertices it leaves alone.
    private readonly record struct Reach(int Joint, int Shape, Vector3 Min, Vector3 Max);

    internal readonly string[] Names;
    internal readonly float[] Defaults;
    /// <summary>One start per vertex and a final end, then the entries. Floats are stored as their bits.</summary>
    internal readonly GeometryStore<uint> Store;
    internal uint[] Table => Store.Dropped is { } gone ? gone.Read("Something needs").Indices : Store.Load();
    private readonly Reach[] _reach;
    private readonly int _entries;

    internal MorphSet(Mesh mesh, SkinWeights[] skin, MorphTarget[] targets)
    {
        var vertices = mesh.Vertices;
        Names = new string[targets.Length];
        Defaults = new float[targets.Length];
        var names = new HashSet<string>(StringComparer.Ordinal);
        var counts = new int[vertices.Length + 1];
        var normals = new Vector3[targets.Length][];
        var (low, high) = (new Vector3(float.PositiveInfinity), new Vector3(float.NegativeInfinity));
        foreach (ref readonly var v in vertices.AsSpan())
        {
            low = Vector3.Min(low, v.Position);
            high = Vector3.Max(high, v.Position);
        }
        // Exporters leave rounding noise on vertices that a shape does not move.
        float still = 1e-6f * (high - low).Length();
        // Which shapes move which vertex. A face has dozens of shapes, and most of them leave most of it alone.
        var moves = new bool[checked(vertices.Length * targets.Length)];
        for (int t = 0; t < targets.Length; t++)
        {
            var target = targets[t];
            if (target == null || string.IsNullOrWhiteSpace(target.Name) || !names.Add(target.Name))
                throw new ArgumentException("Expected uniquely named shapes.", nameof(targets));
            if (target.Positions?.Length != vertices.Length || target.Normals != null && target.Normals.Length != vertices.Length)
                throw new ArgumentException($"Shape '{target.Name}' needs one offset per vertex.", nameof(targets));
            if (!float.IsFinite(target.Default)) throw new ArgumentException($"Shape '{target.Name}' needs a finite default weight.", nameof(targets));
            Names[t] = target.Name;
            Defaults[t] = target.Default;
            normals[t] = target.Normals ?? Turn(mesh, target.Positions);
            ReadOnlySpan<Vector3> positions = target.Positions, ways = normals[t];
            for (int i = 0, at = t; i < positions.Length; i++, at += targets.Length)
            {
                var (p, n) = (positions[i], ways[i]);
                if (!SkinnedModel.Finite(p) || !SkinnedModel.Finite(n))
                    throw new ArgumentException($"Shape '{target.Name}' has a nonfinite offset.", nameof(targets));
                if (p.Length() <= still && n.LengthSquared() <= 1e-8f) continue;
                moves[at] = true;
                counts[i + 1]++;
            }
        }
        for (int i = 0; i < vertices.Length; i++) counts[i + 1] = checked(counts[i] + counts[i + 1]);
        int total = counts[^1];
        if (total > MaxEntries) throw new ArgumentException($"The shapes move more than {MaxEntries:N0} vertices in total.", nameof(targets));
        _entries = counts.Length;
        var table = new uint[_entries + total * Stride];
        Store = Keep(table);
        MemoryMarshal.Cast<int, uint>(counts).CopyTo(table);

        // The place of the box of a joint and a shape, plus one. A dictionary of pairs is slow in a browser.
        int joints = 0;
        foreach (ref readonly var w in skin.AsSpan()) joints = Math.Max(joints, 1 + Math.Max(Math.Max(w.A, w.B), Math.Max(w.C, w.D)));
        var places = new int[joints * targets.Length];
        var reach = new List<Reach>();
        int next = _entries;
        for (int i = 0, at = 0; i < vertices.Length; i++)
        {
            if (counts[i] == counts[i + 1])
            {
                at += targets.Length;
                continue;
            }
            ref readonly var w = ref skin[i];
            for (int t = 0; t < targets.Length; t++, at++)
            {
                if (!moves[at]) continue;
                var (p, n) = (targets[t].Positions[i], normals[t][i]);
                table[next] = (uint)t;
                MemoryMarshal.Cast<uint, Vector3>(table.AsSpan(next + 1, 3))[0] = p;
                MemoryMarshal.Cast<uint, Vector3>(table.AsSpan(next + 4, 3))[0] = n;
                next += Stride;
                Include(w.A, t, p);
                if (w.Weights.Y != 0) Include(w.B, t, p);
                if (w.Weights.Z != 0) Include(w.C, t, p);
                if (w.Weights.W != 0) Include(w.D, t, p);
            }
        }
        _reach = [.. reach];

        void Include(int joint, int shape, Vector3 p)
        {
            ref int place = ref places[joint * targets.Length + shape];
            if (place == 0)
            {
                reach.Add(new(joint, shape, Vector3.Zero, Vector3.Zero));
                place = reach.Count;
            }
            ref var box = ref CollectionsMarshal.AsSpan(reach)[place - 1];
            box = box with { Min = Vector3.Min(box.Min, p), Max = Vector3.Max(box.Max, p) };
        }
    }

    // Not indices: the compute pass reads it.
    private static GeometryStore<uint> Keep(uint[] table)
    {
        var store = GeometryStore<uint>.Of(table);
        store.Computed = true;
        return store;
    }

    /// <summary>Move one bind vertex. The normal is not normalized, because skinning does that.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal (Vector3 Position, Vector3 Normal) Apply(uint[] table, int vertex, ReadOnlySpan<float> weights, Vector3 position, Vector3 normal)
    {
        var (p, n) = (position, normal);
        for (uint e = table[vertex]; e < table[vertex + 1]; e++)
        {
            var entry = table.AsSpan(_entries + (int)e * Stride, Stride);
            float weight = weights[(int)entry[0]];
            if (weight == 0) continue;
            var offset = MemoryMarshal.Cast<uint, Vector3>(entry[1..]);
            p += offset[0] * weight;
            n += offset[1] * weight;
        }
        // A zero normal marks an unlit vertex. Opposing shapes that cancel a normal keep the authored one.
        return (p, normal != Vector3.Zero && n.LengthSquared() > 1e-12f ? n : normal);
    }

    /// <summary>Grow each joint's bind box by what the weighted shapes can add to it.</summary>
    internal void Expand(ReadOnlySpan<float> weights, Span<Vector3> min, Span<Vector3> max)
    {
        foreach (ref readonly var r in _reach.AsSpan())
        {
            float weight = weights[r.Shape];
            if (weight == 0) continue;
            var a = r.Min * weight;
            var b = r.Max * weight;
            min[r.Joint] += Vector3.Min(a, b);
            max[r.Joint] += Vector3.Max(a, b);
        }
    }

    // How a shape without normals turns the authored ones: each follows the rotation of the smooth surface around
    // it. Vertices split along a texture seam share that surface. Lips that touch at rest and part do not.
    private static Vector3[] Turn(Mesh mesh, Vector3[] offsets)
    {
        var vertices = mesh.Vertices;
        var groups = new Dictionary<(Vector3, Vector3), int>();
        var group = new int[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var key = (vertices[i].Position, offsets[i]);
            if (!groups.TryGetValue(key, out group[i])) groups.Add(key, group[i] = groups.Count);
        }
        var before = new Vector3[groups.Count];
        var after = new Vector3[groups.Count];
        var indices = mesh.Indices;
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            int a = (int)indices[i], b = (int)indices[i + 1], c = (int)indices[i + 2];
            Vector3 pa = vertices[a].Position, pb = vertices[b].Position, pc = vertices[c].Position;
            var rest = Vector3.Cross(pb - pa, pc - pa);
            var moved = Vector3.Cross(pb + offsets[b] - pa - offsets[a], pc + offsets[c] - pa - offsets[a]);
            foreach (int v in (ReadOnlySpan<int>)[a, b, c])
            {
                before[group[v]] += rest;
                after[group[v]] += moved;
            }
        }
        var result = new Vector3[vertices.Length];
        for (int i = 0; i < result.Length; i++)
        {
            var (from, to, normal) = (before[group[i]], after[group[i]], vertices[i].Normal);
            if (from == to || normal == Vector3.Zero) continue;
            float scale = from.Length() * to.Length();
            if (!(scale > 0 && float.IsFinite(scale))) continue;
            // The shortest rotation between two directions. Opposite ones have none.
            var turn = new Quaternion(Vector3.Cross(from, to), scale + Vector3.Dot(from, to));
            if (!(turn.LengthSquared() > 1e-12f * scale * scale)) continue;
            result[i] = Vector3.Transform(normal, Quaternion.Normalize(turn)) - normal;
        }
        return result;
    }
}
