using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Groups immutable geometry into spatial batches once. Each frame the camera and light
/// select the batches independently, retaining the same arrays for the GPU buffer cache.
/// </summary>
public sealed class StaticGeometry
{
    // Partition indices and boxes. Move the larger instance and its attributes only once, at a leaf.
    private readonly record struct Item(Vector3 Center, Vector3 Radius, int Index);

    // Instance transforms do not change, but a material may animate its data in place.
    private sealed class Remap(Vector4[] source, int[] indices)
    {
        private ulong _revision = InstanceData.RevisionOf(source);

        public void Refresh(Vector4[] target)
        {
            ulong revision = InstanceData.RevisionOf(source);
            if (revision == _revision) return;
            for (int i = 0; i < indices.Length; i++) target[i] = source[indices[i]];
            InstanceData.MarkChanged(target);
            _revision = revision;
        }
    }

    private Dictionary<int, Remap>? _remaps;
    private readonly List<Batch> _clusters = [];
    private readonly List<BatchBounds> _bounds = [];
    private readonly List<BoundsGroup>? _groups;
    private readonly bool _hasSky, _casts, _overlay, _hasShadowPass;

    public StaticGeometry(IEnumerable<Batch> batches, int clusterSize = 256)
    {
        ArgumentNullException.ThrowIfNull(batches);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clusterSize);
        foreach (var source in batches)
        {
            // Motion history matches opaque draws by slot. A change in visibility can put a
            // different cluster of the same mesh and size there without any object moving.
            var batch = (source.Passes & RenderPass.Color) != 0 ? source with { StaticTransforms = true } : source;
            RenderGraph.ValidateMask(batch.Passes);
            if (batch.InstanceRevision != 0)
                throw new ArgumentException("Static geometry requires immutable instances.", nameof(batches));
            if (batch.Passes == RenderPass.None || batch.Instances.Length == 0 || batch.Mesh.VertexCount == 0)
                continue;
            if (batch.Data is { } data && data.Length != batch.Instances.Length)
                throw new ArgumentException("Expected one data entry per instance.", nameof(batches));
            batch.Lightmap?.Validate(batch);
            _overlay |= (batch.Passes & RenderPass.Overlay) != 0;
            _hasShadowPass |= (batch.Passes & RenderPass.Shadow) != 0;
            _hasSky |= batch.Mesh.Surface == Surface.Sky;
            _casts |= (batch.Passes & RenderPass.Shadow) != 0 && batch.Mesh.Surface is not (Surface.Water or Surface.Smoke or Surface.Sky);
            var (center, radius) = InstanceBlocks.LocalBounds(batch.Mesh);
            // Maximum world-space sway applied in lit.vert to leaves and grass.
            var wind = batch.Mesh.Surface == Surface.Foliage ? new Vector3(.085f, 0, .046f) : Vector3.Zero;
            int count = batch.Instances.Length;
            if (count <= clusterSize && batch.Bounds is { } box)
            {
                _clusters.Add(batch);
                _bounds.Add(box);
                continue;
            }
            var items = count > clusterSize ? new Item[count] : null;
            var min = new Vector3(float.PositiveInfinity);
            var max = new Vector3(float.NegativeInfinity);
            for (int i = 0; i < count; i++)
            {
                var m = batch.Instances[i].Model;
                var extents = Vector3.Abs(new Vector3(m.M11, m.M12, m.M13)) * radius.X
                    + Vector3.Abs(new Vector3(m.M21, m.M22, m.M23)) * radius.Y
                    + Vector3.Abs(new Vector3(m.M31, m.M32, m.M33)) * radius.Z + wind;
                var at = Vector3.Transform(center, m);
                if (items != null) items[i] = new(at, extents, i);
                else
                {
                    min = Vector3.Min(min, at - extents);
                    max = Vector3.Max(max, at + extents);
                }
            }
            if (items != null)
            {
                // Preserve the author's order for blended and overlay draws.
                bool spatial = batch.Mesh.Surface != Surface.Smoke && (batch.Passes & (RenderPass.Transparent | RenderPass.Overlay)) == 0;
                Partition(batch, items, clusterSize, spatial);
            }
            else
            {
                _clusters.Add(batch);
                _bounds.Add(new(min, max));
            }
        }
        _groups = BoundsGroup.Build(CollectionsMarshal.AsSpan(_bounds));
    }

    public int ClusterCount => _clusters.Count;

    private void Partition(in Batch batch, Span<Item> items, int limit, bool spatial)
    {
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        if (spatial || items.Length <= limit)
        {
            foreach (ref readonly var item in items)
            {
                min = Vector3.Min(min, item.Center - item.Radius);
                max = Vector3.Max(max, item.Center + item.Radius);
            }
        }

        if (items.Length > limit)
        {
            int middle = items.Length / 2;
            if (spatial)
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
            Partition(batch, items[..middle], limit, spatial);
            Partition(batch, items[middle..], limit, spatial);
            return;
        }

        var instances = new Instance[items.Length];
        for (int i = 0; i < items.Length; i++) instances[i] = batch.Instances[items[i].Index];
        var leaf = batch with { Instances = instances };
        if (batch.Lightmap is { } lightmap)
        {
            var charts = new Vector4[items.Length];
            for (int i = 0; i < items.Length; i++) charts[i] = lightmap.Charts[items[i].Index];
            leaf = leaf with { Lightmap = lightmap.With(charts) };
        }
        if (batch.Data is { } source)
        {
            var indices = new int[items.Length];
            var data = new Vector4[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                indices[i] = items[i].Index;
                data[i] = source[indices[i]];
            }
            (_remaps ??= []).Add(_clusters.Count, new(source, indices));
            leaf = leaf with { Data = data };
        }
        _clusters.Add(leaf);
        // A vertex function may move any of these instances anywhere inside the supplied box.
        _bounds.Add(batch.Bounds ?? new(min, max));
    }

    // Without pass changes or per-cluster updates a fully enclosed group needs only one copy.
    private void AppendCamera(List<Batch> draws, in Geometry.ClipVolume camera)
    {
        var groups = CollectionsMarshal.AsSpan(_groups);
        var clusters = CollectionsMarshal.AsSpan(_clusters);
        var boxes = CollectionsMarshal.AsSpan(_bounds);
        for (int i = 0, next = 0; i < boxes.Length;)
        {
            if (next < groups.Length && groups[next].First == i)
            {
                ref readonly var group = ref groups[next++];
                if (camera.Visible(group.Min, group.Max))
                {
                    if (group.End - i < 64 || !camera.Contains(group.Min, group.Max)) continue;
                    draws.AddRange(clusters[i..group.End]);
                }
                i = group.End;
                next = group.Next;
                continue;
            }
            if (camera.Visible(boxes[i].Min, boxes[i].Max)) draws.Add(clusters[i]);
            i++;
        }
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
        bool reflections = scene.LiveReflections.Count != 0;
        if (!_hasShadowPass && !_hasSky && !_overlay && !reflections && _remaps == null && occluders == null)
        {
            AppendCamera(scene.Batches, camera);
            return 0;
        }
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
        var clusters = CollectionsMarshal.AsSpan(_clusters);
        for (int i = 0, next = 0; i < clusters.Length;)
        {
            if (next < groups.Length && groups[next].First == i)
            {
                ref readonly var group = ref groups[next++];
                if (!_overlay && !sky.Visible(group.Min, group.Max) &&
                    !(reflections && scene.Reflects(group.Min, group.Max)) && !(_casts && scene.VisibleToLight(group.Min, group.Max)))
                {
                    i = group.End;
                    next = group.Next;
                }
                continue;
            }
            var cluster = _bounds[i];
            ref readonly var batch = ref clusters[i++];
            var surface = batch.Mesh.Surface;
            var cameraPass = batch.Passes & (RenderPass.Color | RenderPass.Transparent | RenderPass.Accumulate);
            RenderPass passes = batch.Passes & RenderPass.Overlay;
            if (cameraPass != RenderPass.None && reflections && surface != Surface.Sky && scene.Reflects(cluster.Min, cluster.Max))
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
            {
                if (batch.Data != null && _remaps != null && _remaps.TryGetValue(i - 1, out var map))
                    map.Refresh(batch.Data);
                scene.Batches.Add(batch with { Passes = passes });
            }
        }
        return occluded;
    }
}
