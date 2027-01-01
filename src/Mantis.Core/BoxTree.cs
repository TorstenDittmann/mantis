using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Core;

// A box translated without turning. Min and Max enclose the whole trip. For a ray
// the moving box is just a point. Tests are conservative, including at the ends.
internal readonly record struct BoxSweep(Vector3 Min, Vector3 Max, Vector3 Center, Vector3 Half, Vector3 Delta)
{
    public static BoxSweep Ray(Vector3 from, Vector3 delta) =>
        new(Vector3.Min(from, from + delta), Vector3.Max(from, from + delta), from, default, delta);

    public static BoxSweep Move(Vector3 min, Vector3 max, Vector3 delta, float margin)
    {
        var room = new Vector3(margin);
        return new(Vector3.Min(min, min + delta) - room, Vector3.Max(max, max + delta) + room,
            (min + max) * .5f, (max - min) * .5f + room, delta);
    }

    public bool Misses(Vector3 min, Vector3 max)
    {
        if (min.X > Max.X || min.Y > Max.Y || min.Z > Max.Z || max.X < Min.X || max.Y < Min.Y || max.Z < Min.Z) return true;
        // Enlarge the target by the moving box's half extents, then test the three
        // separating axes perpendicular to the path, with room for rounding.
        Vector3 half = (max - min) * .5f + Half, middle = Center - (min + max) * .5f, a = Vector3.Abs(Delta);
        half += new Vector3(1e-3f + 1e-4f * (MathF.Abs(middle.X) + MathF.Abs(middle.Y) + MathF.Abs(middle.Z) + a.X + a.Y + a.Z));
        return MathF.Abs(middle.Y * Delta.Z - middle.Z * Delta.Y) > half.Y * a.Z + half.Z * a.Y ||
            MathF.Abs(middle.Z * Delta.X - middle.X * Delta.Z) > half.Z * a.X + half.X * a.Z ||
            MathF.Abs(middle.X * Delta.Y - middle.Y * Delta.X) > half.X * a.Y + half.Y * a.X;
    }
}

/// <summary>
/// A bounding-volume tree over numbered boxes. It only narrows a search: results come back in ascending order,
/// so what a caller computes from them never depends on how the tree was built.
/// </summary>
internal sealed class BoxTree
{
    private const int LeafSize = 4;

    private struct Node
    {
        public Vector3 Min, Max;
        // A leaf holds Count items from First. Otherwise the children are the next node and First.
        public int First, Count;
    }

    private Node[] _nodes = [];
    private int[] _items = [];
    private int[] _parents = [];
    private float[] _keys = [];
    private int _count;
    private const int Deepest = 64;

    public void Build(ReadOnlySpan<int> items, ReadOnlySpan<Vector3> min, ReadOnlySpan<Vector3> max)
    {
        if (_items.Length < items.Length)
        {
            _items = new int[Math.Max(items.Length, _items.Length * 2)];
            _keys = new float[_items.Length];
        }
        items.CopyTo(_items);
        _count = 0;
        if (items.Length > 0) Split(0, items.Length, min, max);
    }

    /// <summary>Take over moved boxes and keep the shape of the tree.</summary>
    public void Refit(ReadOnlySpan<Vector3> min, ReadOnlySpan<Vector3> max)
    {
        // Children come after their parents.
        for (int i = _count - 1; i >= 0; i--) Fit(i, min, max);
    }

    // Only trees that refit individual leaves need the reverse links. The caller can share
    // the item-to-leaf map between trees with disjoint sets of items.
    public void IndexLeaves(Span<int> leaves)
    {
        if (_parents.Length < _count) _parents = new int[_nodes.Length];
        for (int i = 0; i < _count; i++)
        {
            ref readonly var node = ref _nodes[i];
            if (node.Count == 0) _parents[i + 1] = _parents[node.First] = i;
            else for (int j = node.First; j < node.First + node.Count; j++) leaves[_items[j]] = i;
        }
    }

    public void RefitLeaf(int leaf, ReadOnlySpan<Vector3> min, ReadOnlySpan<Vector3> max)
    {
        for (int i = leaf; ; i = _parents[i])
        {
            var before = _nodes[i];
            Fit(i, min, max);
            if (i == 0 || before.Min == _nodes[i].Min && before.Max == _nodes[i].Max) break;
        }
    }

    private void Fit(int index, ReadOnlySpan<Vector3> min, ReadOnlySpan<Vector3> max)
    {
        ref var node = ref _nodes[index];
        if (node.Count == 0)
        {
            ref readonly var a = ref _nodes[index + 1];
            ref readonly var b = ref _nodes[node.First];
            (node.Min, node.Max) = (Vector3.Min(a.Min, b.Min), Vector3.Max(a.Max, b.Max));
            return;
        }
        (node.Min, node.Max) = (new(float.PositiveInfinity), new(float.NegativeInfinity));
        for (int i = node.First; i < node.First + node.Count; i++)
            (node.Min, node.Max) = (Vector3.Min(node.Min, min[_items[i]]), Vector3.Max(node.Max, max[_items[i]]));
    }

    private void Split(int first, int count, ReadOnlySpan<Vector3> min, ReadOnlySpan<Vector3> max)
    {
        if (_count == _nodes.Length) Array.Resize(ref _nodes, Math.Max(16, _nodes.Length * 2));
        int index = _count++;
        if (count <= LeafSize)
        {
            _nodes[index] = new() { First = first, Count = count };
            Fit(index, min, max);
            return;
        }
        Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
        for (int i = first; i < first + count; i++)
        {
            var middle = min[_items[i]] + max[_items[i]];
            (low, high) = (Vector3.Min(low, middle), Vector3.Max(high, middle));
        }
        var size = high - low;
        int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
        for (int i = first; i < first + count; i++) _keys[i] = min[_items[i]][axis] + max[_items[i]][axis];
        Array.Sort(_keys, _items, first, count);
        int half = count / 2;
        Split(first, half, min, max);
        int right = _count;
        Split(first + half, count - half, min, max);
        _nodes[index] = new() { First = right };
        Fit(index, min, max);
    }

    /// <summary>The items in nodes that meet a box, in ascending order. The caller still compares each item's own box.</summary>
    public ReadOnlySpan<int> Find(Vector3 min, Vector3 max, ref int[] found)
    {
        int total = Find(min, max, ref found, 0);
        return Sorted(found, total);
    }

    /// <summary>Add the items to a list that holds <paramref name="total"/> already, in no order, and return the new total.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public int Find(Vector3 min, Vector3 max, ref int[] found, int total)
    {
        int depth = 0;
        Span<int> stack = stackalloc int[Deepest];
        if (_count > 0) stack[depth++] = 0;
        while (depth > 0)
        {
            int index = stack[--depth];
            ref readonly var node = ref _nodes[index];
            if (Apart(node, min, max)) continue;
            Take(index, stack, ref total, ref depth, ref found);
        }
        return total;
    }

    /// <summary>The items in nodes that a line from a point along a vector may cross, in ascending order.</summary>
    public ReadOnlySpan<int> FindAlong(Vector3 from, Vector3 along, ref int[] found)
    {
        int total = FindAlong(BoxSweep.Ray(from, along), ref found, 0);
        return Sorted(found, total);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public int FindAlong(in BoxSweep path, ref int[] found, int total)
    {
        if (_count == 0) return total;
        // For a single-axis translation the enclosing box is exactly the swept volume.
        var d = path.Delta;
        if (d.X == 0 ? d.Y == 0 || d.Z == 0 : d.Y == 0 && d.Z == 0)
            return Find(path.Min, path.Max, ref found, total);
        int depth = 0;
        Span<int> stack = stackalloc int[Deepest];
        stack[depth++] = 0;
        while (depth > 0)
        {
            int index = stack[--depth];
            ref readonly var node = ref _nodes[index];
            if (path.Misses(node.Min, node.Max)) continue;
            Take(index, stack, ref total, ref depth, ref found);
        }
        return total;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Take(int index, Span<int> stack, ref int total, ref int depth, ref int[] found)
    {
        ref readonly var node = ref _nodes[index];
        if (node.Count == 0)
        {
            stack[depth++] = node.First;
            stack[depth++] = index + 1;
            return;
        }
        if (total + node.Count > found.Length) Array.Resize(ref found, Math.Max(32, found.Length * 2));
        for (int i = 0; i < node.Count; i++) found[total++] = _items[node.First + i];
    }

    public static ReadOnlySpan<int> Sorted(int[] found, int total)
    {
        var span = found.AsSpan(0, total);
        span.Sort();
        return span;
    }

    private static bool Apart(in Node n, Vector3 min, Vector3 max) =>
        Vector3.GreaterThanAny(n.Min, max) || Vector3.LessThanAny(n.Max, min);
}
