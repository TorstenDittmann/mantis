using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Groups immutable geometry into spatial batches once. Each frame the camera and light
/// select the batches independently, retaining the same arrays for the GPU buffer cache.
/// </summary>
public sealed class StaticGeometry
{
    private readonly record struct Item(Instance Instance, Vector3 Center, Vector3 Radius, Vector4 Chart);
    private readonly List<Batch> _clusters = [];
    private readonly List<BatchBounds> _bounds = [];
    private readonly List<BoundsGroup>? _groups;
    private readonly bool _hasSky, _casts;

    public StaticGeometry(IEnumerable<Batch> batches, int clusterSize = 256)
    {
        ArgumentNullException.ThrowIfNull(batches);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clusterSize);
        foreach (var batch in batches)
        {
            RenderGraph.ValidateMask(batch.Passes);
            if (batch.InstanceRevision != 0)
                throw new ArgumentException("Static geometry requires immutable instances.", nameof(batches));
            if (batch.Passes == RenderPass.None || batch.Instances.Length == 0 || batch.Mesh.VertexCount == 0)
                continue;
            _hasSky |= batch.Mesh.Surface == Surface.Sky;
            _casts |= (batch.Passes & RenderPass.Shadow) != 0 && batch.Mesh.Surface is not (Surface.Water or Surface.Smoke or Surface.Sky);
            var (min, max) = InstanceBlocks.LocalBox(batch.Mesh);
            var center = (min + max) * .5f;
            var radius = (max - min) * .5f;
            // Maximum world-space sway applied in lit.vert to leaves and grass.
            var wind = batch.Mesh.Surface == Surface.Foliage ? new Vector3(.085f, 0, .046f) : Vector3.Zero;
            var items = new Item[batch.Instances.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var instance = batch.Instances[i];
                var m = instance.Model;
                var extents = Vector3.Abs(new Vector3(m.M11, m.M12, m.M13)) * radius.X
                    + Vector3.Abs(new Vector3(m.M21, m.M22, m.M23)) * radius.Y
                    + Vector3.Abs(new Vector3(m.M31, m.M32, m.M33)) * radius.Z;
                items[i] = new Item(instance, Vector3.Transform(center, m), extents + wind,
                    batch.Lightmap?.Charts[i] ?? default);
            }
            Partition(batch, items, clusterSize);
        }
        _groups = BoundsGroup.Build(CollectionsMarshal.AsSpan(_bounds));
    }

    public int ClusterCount => _clusters.Count;

    private void Partition(Batch batch, Span<Item> items, int limit)
    {
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        foreach (ref readonly var item in items)
        {
            min = Vector3.Min(min, item.Center - item.Radius);
            max = Vector3.Max(max, item.Center + item.Radius);
        }

        if (items.Length > limit)
        {
            int middle = items.Length / 2;
            // Blended draws need the author's instance order, even when split across clusters.
            if (batch.Mesh.Surface != Surface.Smoke && (batch.Passes & RenderPass.Transparent) == 0)
            {
                var extent = max - min;
                int axis = extent.X >= extent.Y && extent.X >= extent.Z ? 0 : extent.Y >= extent.Z ? 1 : 2;
                // Split around the spatial midpoint in linear time. Re-sorting every
                // subtree is particularly expensive on interpreted WebAssembly.
                float split = (min[axis] + max[axis]) * .5f;
                int left = 0;
                for (int i = 0; i < items.Length; i++)
                {
                    if (items[i].Center[axis] >= split) continue;
                    if (left != i) (items[left], items[i]) = (items[i], items[left]);
                    left++;
                }
                // Avoid pathological recursion for coincident or unevenly spaced objects.
                if (left > items.Length / 8 && left < items.Length - items.Length / 8) middle = left;
            }
            Partition(batch, items[..middle], limit);
            Partition(batch, items[middle..], limit);
            return;
        }
        if (items.Length != batch.Instances.Length)
        {
            var instances = new Instance[items.Length];
            for (int i = 0; i < items.Length; i++)
                instances[i] = items[i].Instance;
            batch = batch with { Instances = instances };
            if (batch.Lightmap is { } lightmap)
            {
                var charts = new Vector4[items.Length];
                for (int i = 0; i < items.Length; i++) charts[i] = items[i].Chart;
                batch = batch with { Lightmap = lightmap.With(charts) };
            }
        }
        _clusters.Add(batch);
        _bounds.Add(new(min, max));
    }

    /// <summary>Append to the existing draw list. Set the scene's camera, lighting and live reflections before calling.</summary>
    public void AppendVisible(Scene scene) => AppendVisible(scene, default, null);

    /// <summary>
    /// Append to the existing draw list and reject camera draws of clusters that the occluders
    /// hide. Shadow passes ignore the occluders. Returns the number of rejected camera draws.
    /// </summary>
    public int AppendVisible(Scene scene, Vector3 eye, IOccluder? occluders)
    {
        ArgumentNullException.ThrowIfNull(scene);
        int occluded = 0;
        var camera = new Geometry.ClipVolume(scene.ViewProjection);
        var sky = camera;
        // The sky shader pins depth to w, even beyond the camera's far plane.
        if (_hasSky && scene.Lighting.HasValue)
        {
            var pinned = scene.ViewProjection;
            pinned.M13 = pinned.M23 = pinned.M33 = pinned.M43 = 0;
            sky = new(pinned);
        }
        // A group may contain different passes. Only skip it when no view needs it.
        var groups = CollectionsMarshal.AsSpan(_groups);
        for (int i = 0, next = 0; i < _clusters.Count;)
        {
            if (next < groups.Length && groups[next].First == i)
            {
                ref readonly var group = ref groups[next++];
                if (!sky.Visible(group.Min, group.Max) &&
                    !scene.Reflects(group.Min, group.Max) && !(_casts && scene.VisibleToLight(group.Min, group.Max)))
                {
                    i = group.End;
                    next = group.Next;
                }
                continue;
            }
            var cluster = _bounds[i];
            var batch = _clusters[i++];
            var surface = batch.Mesh.Surface;
            var cameraPass = batch.Passes & (RenderPass.Color | RenderPass.Transparent | RenderPass.Accumulate);
            RenderPass passes = RenderPass.None;
            if (cameraPass != RenderPass.None && surface != Surface.Sky && scene.Reflects(cluster.Min, cluster.Max))
                passes |= cameraPass;
            else if (cameraPass != RenderPass.None &&
                (surface == Surface.Sky ? sky : camera).Visible(cluster.Min, cluster.Max))
            {
                if (surface != Surface.Sky && occluders != null && occluders.Occludes(scene, eye, cluster.Min, cluster.Max))
                    occluded++;
                else passes |= cameraPass;
            }
            if ((batch.Passes & RenderPass.Shadow) != 0 &&
                surface is not (Surface.Water or Surface.Smoke or Surface.Sky) &&
                scene.VisibleToLight(cluster.Min, cluster.Max))
                passes |= RenderPass.Shadow;
            if (passes != RenderPass.None)
                scene.Batches.Add(batch with { Passes = passes });
        }
        return occluded;
    }
}
