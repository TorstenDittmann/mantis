using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>
/// Finds the triangles of an immutable mesh near a box without reading the others. Triangles sort along a Morton curve
/// into runs of <see cref="LeafSize"/>, with a binary tree of boxes above them. It takes about ten bytes per triangle.
/// </summary>
internal sealed class TriangleIndex
{
    private const int LeafSize = 8;
    // A smaller mesh is read faster than it is indexed.
    private const int MinTriangles = 1024;

    private sealed class Entry
    {
        public TriangleIndex? Index;
        public int Asked;
    }

    // Levels of detail can share vertices, and generated meshes can share indices. Weak keys never keep geometry alive.
    private static readonly ConditionalWeakTable<GeometryStore, ConditionalWeakTable<GeometryStore, Entry>> Cache = new();

    private readonly int[] _triangles;
    // Boxes in heap order: the children of node i are 2i + 1 and 2i + 2, and the last _leaves nodes are the runs.
    private readonly BatchBounds[] _nodes;
    private readonly int _leaves;

    private static Entry? Find(Mesh mesh) => mesh.IndexCount < 3 * MinTriangles || mesh.VertexRevision != 0 ? null
        : Cache.GetValue(mesh.VertexStore, static _ => new()).GetValue(mesh.IndexStore, static _ => new());

    public static void Prepare(Mesh mesh)
    {
        if (Find(mesh) is not { } entry || Volatile.Read(ref entry.Index) != null) return;
        Volatile.Write(ref entry.Index, new TriangleIndex(mesh.Vertices, mesh.Indices));
    }

    internal static bool Ready(Mesh mesh) => Find(mesh) is { Index: not null };

    /// <summary>
    /// The first index of every triangle that can touch the unit cube mapped by <paramref name="fromBox"/>, in mesh order.
    /// The result does not depend on whether the index is ready.
    /// </summary>
    public static List<int> Near(Mesh mesh, in Matrix4x4 fromBox)
    {
        var vertices = mesh.Vertices;
        var indices = mesh.Indices;
        if (indices.Length % 3 != 0) throw new ArgumentException("Expected three indices per triangle.", nameof(mesh));
        var center = fromBox.Translation;
        var reach = .5f * (Vector3.Abs(new(fromBox.M11, fromBox.M12, fromBox.M13)) + Vector3.Abs(new(fromBox.M21, fromBox.M22, fromBox.M23))
            + Vector3.Abs(new(fromBox.M31, fromBox.M32, fromBox.M33)));
        // Rounding must never lose a triangle that touches the box.
        reach += (Vector3.Abs(center) + reach) * 1e-5f;
        var box = new BatchBounds(center - reach, center + reach);
        var found = new List<int>();
        if (Ask(mesh) is { } index)
        {
            index.Collect(0, box, vertices, indices, found);
            found.Sort();
            return found;
        }
        for (int t = 0; t < indices.Length; t += 3)
            if (Touches(Box(vertices, indices, t), box)) found.Add(t);
        return found;
    }

    private static TriangleIndex? Ask(Mesh mesh)
    {
        if (Find(mesh) is not { } entry) return null;
        if (Volatile.Read(ref entry.Index) is { } ready) return ready;
        int asked = Interlocked.Increment(ref entry.Asked);
        if (OperatingSystem.IsBrowser())
        {
            // One thread. A mesh that is hit a second time is worth an index.
            if (asked < 2) return null;
            Prepare(mesh);
            return entry.Index;
        }
        if (asked == 1)
            // A mesh with a broken index fails here unseen. The scan reports it.
            Task.Run(() => Prepare(mesh)).ContinueWith(static task => _ = task.Exception, TaskContinuationOptions.OnlyOnFaulted);
        return null;
    }

    private TriangleIndex(Vertex[] vertices, uint[] indices)
    {
        if (indices.Length % 3 != 0) throw new ArgumentException("Expected three indices per triangle.");
        int count = indices.Length / 3;
        var boxes = new BatchBounds[count];
        Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
        for (int i = 0; i < count; i++)
        {
            var box = boxes[i] = Box(vertices, indices, 3 * i);
            var center = (box.Min + box.Max) * .5f;
            (low, high) = (Vector3.Min(low, center), Vector3.Max(high, center));
        }
        var scale = new Vector3(1023) / Vector3.Max(high - low, new(float.Epsilon));
        var keys = new uint[count];
        _triangles = new int[count];
        for (int i = 0; i < count; i++)
        {
            var cell = ((boxes[i].Min + boxes[i].Max) * .5f - low) * scale;
            keys[i] = Spread(cell.X) | Spread(cell.Y) << 1 | Spread(cell.Z) << 2;
            _triangles[i] = i;
        }
        Array.Sort(keys, _triangles);
        _leaves = (int)BitOperations.RoundUpToPowerOf2((uint)((count + LeafSize - 1) / LeafSize));
        _nodes = new BatchBounds[2 * _leaves - 1];
        for (int leaf = 0; leaf < _leaves; leaf++)
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            for (int i = leaf * LeafSize; i < Math.Min(count, (leaf + 1) * LeafSize); i++)
            {
                ref readonly var box = ref boxes[_triangles[i]];
                (min, max) = (Vector3.Min(min, box.Min), Vector3.Max(max, box.Max));
            }
            _nodes[_leaves - 1 + leaf] = new(min, max);
        }
        for (int node = _leaves - 2; node >= 0; node--)
        {
            ref readonly var a = ref _nodes[2 * node + 1];
            ref readonly var b = ref _nodes[2 * node + 2];
            _nodes[node] = new(Vector3.Min(a.Min, b.Min), Vector3.Max(a.Max, b.Max));
        }
    }

    private void Collect(int node, in BatchBounds box, Vertex[] vertices, uint[] indices, List<int> found)
    {
        if (!Touches(_nodes[node], box)) return;
        if (node < _leaves - 1)
        {
            Collect(2 * node + 1, box, vertices, indices, found);
            Collect(2 * node + 2, box, vertices, indices, found);
            return;
        }
        int first = (node - (_leaves - 1)) * LeafSize;
        for (int i = first; i < Math.Min(_triangles.Length, first + LeafSize); i++)
            if (Touches(Box(vertices, indices, 3 * _triangles[i]), box)) found.Add(3 * _triangles[i]);
    }

    private static BatchBounds Box(Vertex[] vertices, uint[] indices, int t)
    {
        uint a = indices[t], b = indices[t + 1], c = indices[t + 2];
        if (a >= vertices.Length || b >= vertices.Length || c >= vertices.Length)
            throw new ArgumentException($"Invalid index in triangle {t / 3}.");
        Vector3 pa = vertices[a].Position, pb = vertices[b].Position, pc = vertices[c].Position;
        return new(Vector3.Min(pa, Vector3.Min(pb, pc)), Vector3.Max(pa, Vector3.Max(pb, pc)));
    }

    // A box that is not finite counts as touching, so the clipper decides.
    private static bool Touches(in BatchBounds a, in BatchBounds b) => !(a.Max.X < b.Min.X || a.Min.X > b.Max.X
        || a.Max.Y < b.Min.Y || a.Min.Y > b.Max.Y || a.Max.Z < b.Min.Z || a.Min.Z > b.Max.Z);

    // Ten bits with two zeros between each.
    private static uint Spread(float cell)
    {
        uint x = Math.Min((uint)Math.Max(cell, 0), 1023);
        x = (x | x << 16) & 0x030000FF;
        x = (x | x << 8) & 0x0300F00F;
        x = (x | x << 4) & 0x030C30C3;
        return (x | x << 2) & 0x09249249;
    }
}
