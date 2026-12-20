using System.Numerics;
using System.Runtime.CompilerServices;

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
    /// centers. Equal distances keep the submitted order. A shader material's <see cref="MaterialState.Order"/>
    /// comes first: lower values draw first, and the distance sort applies within one value. Returns true when
    /// the order changed.
    /// </summary>
    public static bool Sort(List<Batch> batches, Vector3 eye)
    {
        ArgumentNullException.ThrowIfNull(batches);
        if (!float.IsFinite(eye.X) || !float.IsFinite(eye.Y) || !float.IsFinite(eye.Z))
            throw new ArgumentException("Expected a finite eye position.", nameof(eye));
        int total = batches.Count;
        Span<int> slots = total <= 512 ? stackalloc int[total] : new int[total];
        int count = 0;
        for (int i = 0; i < total; i++)
            if ((batches[i].Passes & RenderPass.Transparent) != 0 && batches[i].Instances.Length != 0
                && !DecalProjector.IsDecal(batches[i].Mesh))
                slots[count++] = i;
        if (count < 2) return false;
        slots = slots[..count];
        Span<float> distances = count <= 512 ? stackalloc float[count] : new float[count];
        Span<int> order = count <= 512 ? stackalloc int[count] : new int[count];
        Span<int> layers = count <= 512 ? stackalloc int[count] : new int[count];
        for (int i = 0; i < count; i++)
        {
            distances[i] = Vector3.DistanceSquared(Position(batches[slots[i]]), eye);
            layers[i] = batches[slots[i]].Mesh.Shading?.State.Order ?? 0;
            order[i] = i;
        }
        // Insertion sort keeps ties in order and suits the few, mostly sorted layers of a frame.
        bool changed = false;
        for (int i = 1; i < count; i++)
        {
            int item = order[i], j = i - 1;
            for (; j >= 0 && (layers[order[j]] > layers[item]
                || layers[order[j]] == layers[item] && distances[order[j]] < distances[item]); j--)
                order[j + 1] = order[j];
            if (j + 1 != i) changed = true;
            order[j + 1] = item;
        }
        if (!changed) return false;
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
        var center = LocalCenter(batch.Mesh);
        var sum = Vector3.Zero;
        foreach (ref readonly var instance in batch.Instances.AsSpan())
            sum += Vector3.Transform(center, instance.Model);
        return batch.Instances.Length == 0 ? center : sum / batch.Instances.Length;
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
