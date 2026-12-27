using System.Numerics;

namespace Mantis.Rendering;

// A tree over consecutive ranges. Walking it in storage order preserves submission order,
// including transparent draws. Next skips this group's children, End skips all its items.
internal readonly record struct BoundsGroup(int First, int End, int Next, Vector3 Min, Vector3 Max)
{
    private const int LeafSize = 8;

    public static List<BoundsGroup>? Build(ReadOnlySpan<BatchBounds> items, List<BoundsGroup>? reuse = null)
    {
        if (items.Length <= LeafSize) return null;
        var groups = reuse ?? new List<BoundsGroup>();
        groups.Clear();
        Add(groups, items, 0);
        return groups;
    }

    private static BatchBounds Add(List<BoundsGroup> groups, ReadOnlySpan<BatchBounds> items, int first)
    {
        int index = groups.Count;
        groups.Add(default);
        Vector3 min, max;
        if (items.Length > LeafSize)
        {
            int middle = items.Length / 2;
            var left = Add(groups, items[..middle], first);
            var right = Add(groups, items[middle..], first + middle);
            min = Vector3.Min(left.Min, right.Min);
            max = Vector3.Max(left.Max, right.Max);
        }
        else
        {
            min = new(float.PositiveInfinity);
            max = new(float.NegativeInfinity);
            foreach (ref readonly var box in items)
            {
                min = Vector3.Min(min, box.Min);
                max = Vector3.Max(max, box.Max);
            }
        }
        // Let individual items decide at clip planes, including the rounding allowance in
        // Geometry.Visible. Expand only once, regardless of the depth of this group.
        var pad = Vector3.Max(Vector3.Abs(min), Vector3.Abs(max)) * 1e-5f;
        groups[index] = new(first, first + items.Length, groups.Count, min - pad, max + pad);
        return new(min, max);
    }
}
