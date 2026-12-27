using System.Numerics;

namespace Mantis.Rendering;

// A tree over consecutive ranges. Walking it in storage order preserves submission order,
// including transparent draws. Next skips this group's children, End skips all its items.
internal readonly record struct BoundsGroup(int First, int End, int Next, BatchBounds Bounds)
{
    private const int LeafSize = 8;

    // Let individual items decide at clip planes, including the rounding allowance in Geometry.Visible.
    // Keep the exact box for parents so the allowance never accumulates as a branch changes.
    private readonly Vector3 _pad = Vector3.Max(Vector3.Abs(Bounds.Min), Vector3.Abs(Bounds.Max)) * 1e-5f;
    public Vector3 Min => Bounds.Min - _pad;
    public Vector3 Max => Bounds.Max + _pad;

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
        BatchBounds bounds;
        if (items.Length > LeafSize)
        {
            int middle = items.Length / 2;
            var left = Add(groups, items[..middle], first);
            var right = Add(groups, items[middle..], first + middle);
            bounds = Union(left, right);
        }
        else bounds = Union(items);
        groups[index] = new(first, first + items.Length, groups.Count, bounds);
        return bounds;
    }

    // The tree splits by position in the array, so changing an item only affects its ancestors.
    public static void Refit(Span<BoundsGroup> groups, ReadOnlySpan<BatchBounds> items, int first, int end, int index = 0)
    {
        ref var group = ref groups[index];
        BatchBounds bounds;
        if (group.End - group.First > LeafSize)
        {
            int left = index + 1, right = groups[left].Next;
            if (first < groups[right].First) Refit(groups, items, first, end, left);
            if (end > groups[right].First) Refit(groups, items, first, end, right);
            bounds = Union(groups[left].Bounds, groups[right].Bounds);
        }
        else bounds = Union(items[group.First..group.End]);
        group = new(group.First, group.End, group.Next, bounds);
    }

    private static BatchBounds Union(BatchBounds left, BatchBounds right) =>
        new(Vector3.Min(left.Min, right.Min), Vector3.Max(left.Max, right.Max));

    public static BatchBounds Union(ReadOnlySpan<BatchBounds> items)
    {
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        foreach (ref readonly var box in items)
        {
            min = Vector3.Min(min, box.Min);
            max = Vector3.Max(max, box.Max);
        }
        return new(min, max);
    }
}
