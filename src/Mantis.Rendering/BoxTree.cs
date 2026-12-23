using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// A binned surface-area tree over boxes, for tracing rays. Leaves hold up to four entries of <see cref="Order"/>.
/// Building again reuses the arrays, so a tree over moving objects can follow them every tick.
/// </summary>
internal sealed class BoxTree
{
    /// <summary>A leaf has Count entries from First on. With no count, First and First + 1 are the children.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Node { public Vector3 Min; public int First; public Vector3 Max; public int Count; }

    private readonly Stack<int> _stack = [];

    /// <summary>The root comes first. Only the first <see cref="NodeCount"/> are in use.</summary>
    public Node[] Nodes { get; private set; } = [];
    public int NodeCount { get; private set; }
    /// <summary>The box that each place of a leaf stands for.</summary>
    public int[] Order { get; private set; } = [];

    /// <summary>The box of a triangle, wide enough that rounding in the box test never hides a face the triangle test would hit.</summary>
    public static void Enclose(Vector3 a, Vector3 b, Vector3 c, out Vector3 low, out Vector3 high)
    {
        var margin = Vector3.Max(Vector3.Abs(a), Vector3.Max(Vector3.Abs(b), Vector3.Abs(c))) * 1e-5f + new Vector3(1e-5f);
        low = Vector3.Min(a, Vector3.Min(b, c)) - margin;
        high = Vector3.Max(a, Vector3.Max(b, c)) + margin;
    }

    public void Build(ReadOnlySpan<Vector3> low, ReadOnlySpan<Vector3> high, CancellationToken token = default)
    {
        int count = low.Length;
        if (Nodes.Length < Math.Max(1, 2 * count)) Nodes = new Node[Math.Max(1, 2 * count)];
        if (Order.Length < count) Order = new int[count];
        var (nodes, order) = (Nodes, Order);
        NodeCount = 1;
        nodes[0] = default;
        if (count == 0) return;
        for (int i = 0; i < count; i++) order[i] = i;
        _stack.Clear();
        nodes[0] = Bound(low, high, order, 0, count);
        _stack.Push(0);
        const int bins = 12;
        Span<int> counts = stackalloc int[bins];
        Span<Vector3> mins = stackalloc Vector3[bins], maxs = stackalloc Vector3[bins];
        Span<float> right = stackalloc float[bins];
        while (_stack.TryPop(out int index))
        {
            token.ThrowIfCancellationRequested();
            var node = nodes[index];
            if (node.Count <= 4) continue;
            Vector3 cmin = new(float.PositiveInfinity), cmax = new(float.NegativeInfinity);
            for (int i = node.First; i < node.First + node.Count; i++)
            {
                var c = low[order[i]] + high[order[i]];
                cmin = Vector3.Min(cmin, c);
                cmax = Vector3.Max(cmax, c);
            }
            var extent = cmax - cmin;
            int axis = extent.X >= extent.Y && extent.X >= extent.Z ? 0 : extent.Y >= extent.Z ? 1 : 2;
            int middle = node.First + node.Count / 2;
            if (extent[axis] > 0)
            {
                float scale = bins * .9999f / extent[axis];
                counts.Clear();
                mins.Fill(new(float.PositiveInfinity));
                maxs.Fill(new(float.NegativeInfinity));
                for (int i = node.First; i < node.First + node.Count; i++)
                {
                    int id = order[i], bin = (int)((low[id][axis] + high[id][axis] - cmin[axis]) * scale);
                    counts[bin]++;
                    mins[bin] = Vector3.Min(mins[bin], low[id]);
                    maxs[bin] = Vector3.Max(maxs[bin], high[id]);
                }
                Vector3 a = new(float.PositiveInfinity), b = new(float.NegativeInfinity);
                int n = 0;
                for (int i = bins - 1; i > 0; i--)
                {
                    a = Vector3.Min(a, mins[i]);
                    b = Vector3.Max(b, maxs[i]);
                    right[i] = (n += counts[i]) * Area(a, b);
                }
                (a, b, n) = (new(float.PositiveInfinity), new(float.NegativeInfinity), 0);
                float best = float.PositiveInfinity;
                int split = -1;
                for (int i = 0; i < bins - 1; i++)
                {
                    a = Vector3.Min(a, mins[i]);
                    b = Vector3.Max(b, maxs[i]);
                    n += counts[i];
                    float cost = n * Area(a, b) + right[i + 1];
                    if (n > 0 && n < node.Count && cost < best) (best, split) = (cost, i);
                }
                if (split >= 0)
                {
                    int l = node.First, r = node.First + node.Count - 1;
                    while (l <= r)
                    {
                        int id = order[l];
                        if ((int)((low[id][axis] + high[id][axis] - cmin[axis]) * scale) <= split) l++;
                        else (order[l], order[r]) = (order[r--], order[l]);
                    }
                    middle = l;
                }
            }
            int left = NodeCount;
            NodeCount += 2;
            nodes[left] = Bound(low, high, order, node.First, middle - node.First);
            nodes[left + 1] = Bound(low, high, order, middle, node.First + node.Count - middle);
            nodes[index].First = left;
            nodes[index].Count = 0;
            _stack.Push(left);
            _stack.Push(left + 1);
        }
    }

    private static Node Bound(ReadOnlySpan<Vector3> low, ReadOnlySpan<Vector3> high, int[] order, int first, int n)
    {
        Vector3 a = new(float.PositiveInfinity), b = new(float.NegativeInfinity);
        for (int i = first; i < first + n; i++)
        {
            a = Vector3.Min(a, low[order[i]]);
            b = Vector3.Max(b, high[order[i]]);
        }
        return new() { Min = a, Max = b, First = first, Count = n };
    }

    private static float Area(Vector3 a, Vector3 b)
    {
        var d = b - a;
        return d.X < 0 ? 0 : d.X * d.Y + d.Y * d.Z + d.Z * d.X;
    }
}
