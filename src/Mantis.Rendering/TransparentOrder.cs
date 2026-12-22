using System.Buffers;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Back-to-front order for blended and transmissive draws. Opaque, shadow-only and HUD batches keep
/// their positions, and so do projected decals. The other transparent batches trade places among the
/// positions they already occupy.
/// </summary>
public static class TransparentOrder
{
    private sealed class Center { public ulong Revision; public Vector3 Value; }
    private static readonly ConditionalWeakTable<Vertex[], Center> Centers = new();

    /// <summary>
    /// Stably sort the transparent batches of <paramref name="batches"/> from the farthest to the nearest
    /// <paramref name="eye"/>. A batch sorts by the mean world position of its instances' bounding-box
    /// centers, or by the center of <see cref="Batch.Bounds"/> when it has them. Equal distances keep the submitted order. A shader material's <see cref="MaterialState.Order"/>
    /// comes first: lower values draw first, and the distance sort applies within one value. Returns true when
    /// the order changed.
    /// </summary>
    public static bool Sort(List<Batch> batches, Vector3 eye)
    {
        ArgumentNullException.ThrowIfNull(batches);
        if (!float.IsFinite(eye.X) || !float.IsFinite(eye.Y) || !float.IsFinite(eye.Z))
            throw new ArgumentException("Expected a finite eye position.", nameof(eye));
        int total = batches.Count, count = 0;
        var rented = total <= 256 ? null : ArrayPool<Entry>.Shared.Rent(total);
        try
        {
            Span<Entry> entries = rented ?? stackalloc Entry[256];
            var all = CollectionsMarshal.AsSpan(batches);
            for (int i = 0; i < total; i++)
            {
                ref readonly var batch = ref all[i];
                if ((batch.Passes & RenderPass.Transparent) == 0 || batch.Instances.Length == 0
                    || DecalProjector.IsDecal(batch.Mesh)) continue;
                entries[count] = new(batch.Mesh.Shading?.State.Order ?? 0, Vector3.DistanceSquared(Position(batch), eye), count, i);
                count++;
            }
            return count > 1 && Reorder(all, entries[..count]);
        }
        finally { if (rented != null) ArrayPool<Entry>.Shared.Return(rented); }
    }

    // A transparent batch: what it sorts by, its place among the transparent batches and its place in the list.
    private readonly record struct Entry(int Layer, float Distance, int Order, int Slot) : IComparable<Entry>
    {
        // The submitted order breaks ties, which keeps an unstable sort stable.
        public int CompareTo(Entry other) =>
            Layer != other.Layer ? Layer.CompareTo(other.Layer)
            : Distance != other.Distance ? other.Distance.CompareTo(Distance) : Order.CompareTo(other.Order);
    }

    private static bool Reorder(Span<Batch> batches, Span<Entry> entries)
    {
        int count = entries.Length, sorted = 1;
        while (sorted < count && entries[sorted - 1].CompareTo(entries[sorted]) < 0) sorted++;
        // Most frames keep the previous order.
        if (sorted == count) return false;
        Span<int> slots = count <= 256 ? stackalloc int[count] : new int[count];
        Span<int> order = count <= 256 ? stackalloc int[count] : new int[count];
        for (int i = 0; i < count; i++) slots[i] = entries[i].Slot;
        entries.Sort();
        for (int i = 0; i < count; i++) order[i] = entries[i].Order;
        // Apply the permutation in place, one cycle at a time, without allocating.
        for (int start = 0; start < count; start++)
        {
            if (order[start] < 0 || order[start] == start) continue;
            var first = batches[slots[start]];
            int current = start;
            while (true)
            {
                int source = order[current];
                order[current] = -1;
                if (source == start)
                {
                    batches[slots[current]] = first;
                    break;
                }
                batches[slots[current]] = batches[slots[source]];
                current = source;
            }
        }
        return true;
    }

    /// <summary>The world position that <see cref="Sort"/> compares for a batch.</summary>
    public static Vector3 Position(Batch batch)
    {
        // Particle instances hold launch data rather than placements. Their batch says where they are.
        if (batch.Bounds is { } bounds) return (bounds.Min + bounds.Max) * .5f;
        var center = LocalCenter(batch.Mesh);
        var instances = batch.Instances;
        if (instances.Length < CachedInstances) return Mean(instances, center);
        var mean = Means.GetValue(instances, static _ => new MeanCenter());
        if (!mean.Valid || mean.Revision != batch.InstanceRevision || mean.Center != center)
            (mean.Valid, mean.Revision, mean.Center, mean.Value) = (true, batch.InstanceRevision, center, Mean(instances, center));
        return mean.Value;
    }

    private const int CachedInstances = 64;
    private sealed class MeanCenter { public bool Valid; public ulong Revision; public Vector3 Center, Value; }
    private static readonly ConditionalWeakTable<Instance[], MeanCenter> Means = new();

    private static Vector3 Mean(Instance[] instances, Vector3 center)
    {
        if (instances.Length == 0) return center;
        var sum = Vector3.Zero;
        foreach (ref readonly var instance in instances.AsSpan()) sum += Vector3.Transform(center, instance.Model);
        return sum / instances.Length;
    }

    // Cached per vertex array and revision, so a sort costs one pass over each changed mesh.
    private static Vector3 LocalCenter(Mesh mesh)
    {
        if (mesh.Skin is { } skin) return (skin.Min + skin.Max) * .5f;
        var vertices = mesh.Vertices;
        var cached = Centers.GetValue(vertices, static _ => new Center { Revision = ulong.MaxValue });
        if (cached.Revision == mesh.VertexRevision) return cached.Value;
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (ref readonly var vertex in vertices.AsSpan())
        {
            min = Vector3.Min(min, vertex.Position);
            max = Vector3.Max(max, vertex.Position);
        }
        cached.Value = vertices.Length == 0 ? Vector3.Zero : (min + max) * .5f;
        cached.Revision = mesh.VertexRevision;
        return cached.Value;
    }
}
