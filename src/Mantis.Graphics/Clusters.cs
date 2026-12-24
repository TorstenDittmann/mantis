using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>
/// The renderer's side of <see cref="ClusterScene"/>. One buffer holds the loaded groups. The processor chooses the
/// clusters of each view, a compute pass gathers their indices, and the usual programs draw them.
/// </summary>
public partial class GpuHost
{
    /// <summary>
    /// Draw the surfaces of a <see cref="ClusterScene"/> as clusters. False draws its ordinary levels instead.
    /// MANTIS_CLUSTERS=0 turns it off for comparisons. Scenes without such surfaces are not affected.
    /// </summary>
    public bool Clusters { get; set; } = Environment.GetEnvironmentVariable("MANTIS_CLUSTERS") != "0";

    private const GPUVertexLayout ClusterLayout = GPUVertexLayout.Compact | GPUVertexLayout.WideUv;
    private const int ClusterStride = 28, ElsewhereView = 100;
    // Pieces of different sizes leave holes, so the groups may not fill the whole buffer.
    private const float ClusterFill = .95f;

    // The groups of one surface. Places count in vertices.
    private sealed class ClusterSurface(ClusterGeometry geometry)
    {
        public readonly ClusterGeometry Geometry = geometry;
        public readonly bool[] Ready = new bool[geometry.Groups.Length], Allowed = new bool[geometry.Groups.Length];
        public readonly int[] At = new int[geometry.Groups.Length], Dependents = new int[geometry.Groups.Length];
        public readonly long[] Wanted = new long[geometry.Groups.Length];
        public readonly ClusterWants Wants = new();
        public readonly Dictionary<int, Task<byte[]>> Loads = [];
        public long Frame;

        public int Size(int group) => Geometry.Groups[group].Vertices + (Geometry.Groups[group].Indices * 2 + ClusterStride - 1) / ClusterStride;
    }

    private readonly record struct ClusterItem(uint Source, uint Vertex, uint Target, uint Indices);

    // What one view draws of one batch: a run of indices for each instance.
    private sealed class ClusterTarget
    {
        public ClusterItem[] Items = [], Next = [];
        public int Count, Indices, First, Room;
        public (int First, int Count)[] Runs = [];
        public Matrix4x4 View;
        public float Error;
        public long Groups, Frame;
        public bool Stale;
    }

    private readonly Dictionary<ClusterGeometry, ClusterSurface> _clusterSurfaces = [];
    private readonly Dictionary<(ClusterBatch, int), ClusterTarget> _clusterTargets = [];
    private readonly List<(float Score, int Surface, int Group)> _clusterOrder = [];
    private readonly List<ClusterSurface> _clusterActive = [];
    private readonly List<(int Group, int Cluster)> _clusterChosen = [];
    private readonly List<(int Index, Batch Own)> _clusterSwaps = [];
    private readonly ClusterCut _clusterCut = new();
    private readonly ClusterStream _clusterDefaults = new();
    private Ranges _clusterRanges = new(), _clusterListRanges = new();
    private nint _clusterPool, _clusterList, _clusterItems, _clusterKernel;
    // Sizes of the three buffers in vertices, indices and items.
    private int _clusterRoom, _clusterListRoom, _clusterItemRoom;
    // Cascades whose clusters changed with this frame.
    private int _clusterCascades;
    // Changes with every group that arrives or leaves.
    private long _clusterGroups = 1, _clusterFrame;
    private (Matrix4x4 View, float Error, float Ahead, long Budget, int Batches) _clusterFound;
    private bool _clusterSettled;
    private ClusterStats _clusterStats;

    private GPUBufferBinding ClusterVertices => new() { Buffer = _clusterPool };

    // Without cluster drawing the scene shows the ordinary levels of the same surfaces.
    private void BeginClusters(Scene scene)
    {
        _clusterSwaps.Clear();
        if (Clusters) return;
        List<ClusterScene>? owners = null;
        for (int i = 0; i < scene.Batches.Count; i++)
        {
            if (scene.Batches[i].Clusters is not { } clusters) continue;
            owners ??= [];
            if (!owners.Contains(clusters.Owner)) owners.Add(clusters.Owner);
            _clusterSwaps.Add((i, scene.Batches[i]));
        }
        if (owners == null) return;
        for (int i = _clusterSwaps.Count - 1; i >= 0; i--) scene.Batches.RemoveAt(_clusterSwaps[i].Index);
        _clusterAppended = scene.Batches.Count;
        foreach (var owner in owners) owner.Fallback.AppendTo(scene);
        if (scene.Clusters != null) scene.Clusters.Stats = default;
    }
    private int _clusterAppended;

    private void EndClusters(Scene scene)
    {
        if (_clusterSwaps.Count == 0) return;
        scene.Batches.RemoveRange(_clusterAppended, scene.Batches.Count - _clusterAppended);
        foreach (var (index, own) in _clusterSwaps) scene.Batches.Insert(index, own);
        _clusterSwaps.Clear();
    }

    private ClusterTarget? ClustersFor(ClusterBatch batch, int view) =>
        _clusterTargets.TryGetValue((batch, view), out var target) && target.Frame == _clusterFrame ? target : null;

    private void DrawClusters(nint pass, ClusterTarget? target)
    {
        SetGPUVertexLayout(pass, ClusterLayout);
        BindGPUIndexBuffer(pass, new GPUBufferBinding { Buffer = _clusterList }, GPUIndexElementSize.IndexElementSize32Bit);
        if (target == null)
        {
            // Only planning gets here: the program is what counts.
            DrawGPUIndexedPrimitives(pass, 3, 1, 0, 0, 0);
            return;
        }
        for (int i = 0; i < target.Runs.Length; i++)
        {
            var (first, count) = target.Runs[i];
            if (count == 0) continue;
            DrawGPUIndexedPrimitives(pass, (uint)count, 1, (uint)(target.First + first), 0, (uint)i);
            DrawCalls++;
            Triangles += count / 3;
        }
    }

    // After the frame's uploads and before its passes. The camera is the one without jitter, so a view that stands
    // still keeps its lists.
    private void UpdateClusters(nint commands, Scene scene, RenderPlan plan, in Matrix4x4 camera)
    {
        _clusterCascades = 0;
        bool any = false;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches)) any |= batch.Clusters != null;
        if (!any)
        {
            if (_clusterPool != 0 && !_preparing) ReleaseClusters();
            return;
        }
        long start = Stopwatch.GetTimestamp();
        var stream = scene.Clusters ?? _clusterDefaults;
        if (_clusterPool == 0)
        {
            _clusterPool = ClusterBuffer(_clusterRoom = 1 << 16, ClusterStride, GPUBufferUsageFlags.Vertex);
            _clusterList = ClusterBuffer(_clusterListRoom = 1 << 16, sizeof(uint), GPUBufferUsageFlags.Index);
        }
        if (_preparing) return;
        _clusterFrame++;
        nint copy = 0;
        try
        {
            LoadClusters(scene, stream, camera, Copy);
            ChooseClusters(scene, plan, stream, camera);
            GatherClusters(commands, Copy);
        }
        finally { if (copy != 0) EndGPUCopyPass(copy); }
        if (_clusterDispatch > 0) DispatchClusters(commands);
        stream.Stats = _clusterStats = _clusterStats with
        {
            Active = true, UsedBytes = (long)_clusterRanges.Used * ClusterStride, PoolBytes = (long)_clusterRoom * ClusterStride,
            ListBytes = (long)_clusterListRoom * sizeof(uint) + (long)_clusterItemRoom * 16, Select = Stopwatch.GetElapsedTime(start)
        };

        nint Copy() => copy != 0 ? copy : copy = Require(BeginGPUCopyPass(commands));
    }

    private nint ClusterBuffer(int count, int stride, GPUBufferUsageFlags usage) => Require(CreateGPUBuffer(_device,
        new GPUBufferCreateInfo { Size = checked((uint)((long)count * stride)), Usage = usage | GPUBufferUsageFlags.Storage }));

    // Decide what the camera needs, start and finish loads, and move what arrived to the graphics memory.
    private void LoadClusters(Scene scene, ClusterStream stream, in Matrix4x4 camera, Func<nint> copy)
    {
        _clusterActive.Clear();
        int batches = 0;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Clusters is not { } clusters) continue;
            if (!_clusterSurfaces.TryGetValue(clusters.Geometry, out var surface))
                _clusterSurfaces.Add(clusters.Geometry, surface = new(clusters.Geometry));
            if (surface.Frame != _clusterFrame) _clusterActive.Add(surface);
            surface.Frame = _clusterFrame;
            batches = HashCode.Combine(batches, clusters, batch.Instances);
        }
        foreach (var surface in _clusterSurfaces.Values.Where(s => s.Frame != _clusterFrame).ToArray()) Forget(surface);

        float error = _lod.ErrorPerW;
        long limit = Math.Min(stream.GpuBytes, GPUStorageBinding(_device)) / ClusterStride;
        var found = (camera, error, stream.Ahead, limit, batches);
        bool moved = found != _clusterFound;
        if (!moved && _clusterSettled && !stream.Wait) return;
        _clusterFound = found;

        if (moved || stream.Wait)
        {
            foreach (var surface in _clusterActive) surface.Wants.Clear();
            foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
                if (batch.Clusters is { } clusters)
                    _clusterSurfaces[clusters.Geometry].Wants.Find(clusters.Geometry, batch.Instances, camera, error, stream.Ahead);
            _clusterOrder.Clear();
            for (int s = 0; s < _clusterActive.Count; s++)
                foreach (int g in _clusterActive[s].Wants.Found) _clusterOrder.Add((_clusterActive[s].Wants.Score(g), s, g));
            // The largest error on the screen first. Of equal ones the coarser group, which the other depends on.
            _clusterOrder.Sort(static (a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Surface != b.Surface ? a.Surface.CompareTo(b.Surface) : a.Group.CompareTo(b.Group));
        }
        // Everything up to the first one that does not fit. What depends on it comes later.
        long room = (long)(limit * ClusterFill);
        int needed = 0, fits = 0;
        foreach (var (score, s, g) in _clusterOrder)
        {
            if (ClusterWants.InView(score)) needed++;
            var surface = _clusterActive[s];
            if (room < 0 || (room -= surface.Size(g)) < 0 && g >= surface.Geometry.Coarsest) continue;
            surface.Wanted[g] = _clusterFrame;
            fits++;
        }

        // A waiting frame needs all of these at once, so they load side by side.
        if (stream.Wait)
            foreach (var (score, s, g) in _clusterOrder)
                if (_clusterActive[s] is var surface && surface.Wanted[g] == _clusterFrame && !surface.Ready[g] && ClusterWants.Now(score)) Load(surface, g);

        int loading = 0, sent = 0, missing = needed;
        bool blocked = false;
        for (int pass = 0; pass < 2; pass++)
        {
            (loading, missing) = (0, needed);
            foreach (var (score, s, g) in _clusterOrder)
            {
                var surface = _clusterActive[s];
                if (surface.Wanted[g] != _clusterFrame) continue;
                // The coarsest version is never missing.
                bool now = g < surface.Geometry.Coarsest || stream.Wait && ClusterWants.Now(score);
                if (!surface.Ready[g] && Bytes(surface, g, now) is { } bytes && (now || sent == 0 || sent + bytes.Length <= stream.BytesPerFrame))
                {
                    if (Array.TrueForAll(surface.Geometry.Parents[g], p => surface.Ready[p]) && Send(surface, g, bytes, limit, copy)) sent += bytes.Length;
                    else blocked = true;
                }
                if (surface.Ready[g] && ClusterWants.InView(score)) missing--;
            }
            // Holes between the pieces kept a group out. A waiting frame starts over with an empty buffer, where all fit.
            if (!stream.Wait || !blocked) break;
            foreach (var surface in _clusterActive) Empty(surface);
            _clusterRanges = new();
            blocked = false;
        }
        // Results that nothing wants any more.
        foreach (var surface in _clusterActive)
            foreach (int g in surface.Loads.Keys.Where(g => surface.Wanted[g] != _clusterFrame && surface.Loads[g].IsCompleted).ToArray()) surface.Loads.Remove(g);
        _clusterSettled = loading == 0 && sent == 0;

        if (stream.Wait)
        {
            // Only what this view needs, whatever earlier frames left there.
            foreach (var surface in _clusterActive) Array.Clear(surface.Allowed);
            foreach (var (score, s, g) in _clusterOrder)
                if (_clusterActive[s].Ready[g] && _clusterActive[s].Wanted[g] == _clusterFrame && ClusterWants.Now(score)) _clusterActive[s].Allowed[g] = true;
        }
        _clusterStats = _clusterStats with
        {
            Needed = needed, Missing = missing, Loading = loading, UploadedBytes = _clusterStats.UploadedBytes + sent
        };

        Task<byte[]> Load(ClusterSurface surface, int g)
        {
            if (surface.Loads.TryGetValue(g, out var load)) return load;
            _clusterStats = _clusterStats with { Reads = _clusterStats.Reads + 1 };
            var geometry = surface.Geometry;
            int size = surface.Size(g) * ClusterStride;
            load = OperatingSystem.IsBrowser() ? Task.FromResult(Pack(geometry, g, size)) : Task.Run(() => Pack(geometry, g, size));
            surface.Loads.Add(g, load);
            return load;
        }

        // The packed data of a group, once it is there.
        byte[]? Bytes(ClusterSurface surface, int g, bool now)
        {
            if (!surface.Loads.TryGetValue(g, out var load))
            {
                if (!now && loading >= stream.Loads)
                {
                    loading++;
                    return null;
                }
                load = Load(surface, g);
            }
            if (!now && !load.IsCompleted)
            {
                loading++;
                return null;
            }
            if (load.IsCompleted) loading++;
            return load.GetAwaiter().GetResult();
        }
    }

    private static byte[] Pack(ClusterGeometry geometry, int group, int size)
    {
        var (vertices, indices) = geometry.Load(group, default);
        var bytes = new byte[size];
        CompactVertices.Pack(vertices, ClusterLayout, bytes);
        var narrow = MemoryMarshal.Cast<byte, ushort>(bytes.AsSpan(vertices.Length * ClusterStride));
        for (int i = 0; i < indices.Length; i++) narrow[i] = (ushort)indices[i];
        return bytes;
    }

    private bool Send(ClusterSurface surface, int group, byte[] bytes, long limit, Func<nint> copy)
    {
        int size = surface.Size(group), at;
        while (true)
        {
            at = _clusterRanges.Take(size);
            if (_clusterRanges.End <= limit) break;
            _clusterRanges.Give(at, size);
            if (!EvictClusters()) return false;
        }
        if (_clusterRanges.End > _clusterRoom)
        {
            int room = (int)Math.Clamp(_clusterRoom * 2L, _clusterRanges.End, Math.Max(limit, _clusterRanges.End));
            nint larger = ClusterBuffer(room, ClusterStride, GPUBufferUsageFlags.Vertex);
            CopyGPUBufferToBuffer(copy(), new() { Buffer = _clusterPool }, new() { Buffer = larger }, checked((uint)(_clusterRoom * ClusterStride)), false);
            ReleaseGPUBuffer(_device, _clusterPool);
            (_clusterPool, _clusterRoom) = (larger, room);
        }
        bytes.CopyTo(StageGPUBuffer(copy(), new GPUBufferRegion { Buffer = _clusterPool, Offset = checked((uint)(at * (long)ClusterStride)), Size = (uint)bytes.Length }));
        surface.Loads.Remove(group);
        surface.At[group] = at;
        surface.Ready[group] = true;
        foreach (int parent in surface.Geometry.Parents[group]) surface.Dependents[parent]++;
        _clusterGroups++;
        return true;
    }

    // Let go of the group that was last wanted the longest ago and that no other one depends on.
    private bool EvictClusters()
    {
        ClusterSurface? from = null;
        int leaves = -1;
        foreach (var surface in _clusterActive)
            for (int g = 0; g < surface.Ready.Length; g++)
                if (surface.Ready[g] && surface.Wanted[g] != _clusterFrame && surface.Dependents[g] == 0 && (from == null || surface.Wanted[g] < from.Wanted[leaves]))
                    (from, leaves) = (surface, g);
        if (from == null) return false;
        Evict(from, leaves);
        _clusterStats = _clusterStats with { Evicted = _clusterStats.Evicted + 1 };
        return true;
    }

    private void Evict(ClusterSurface surface, int group)
    {
        surface.Ready[group] = false;
        foreach (int parent in surface.Geometry.Parents[group]) surface.Dependents[parent]--;
        _clusterRanges.Give(surface.At[group], surface.Size(group));
        _clusterGroups++;
    }

    private void Empty(ClusterSurface surface)
    {
        for (int g = surface.Ready.Length - 1; g >= 0; g--) if (surface.Ready[g]) Evict(surface, g);
    }

    private void Forget(ClusterSurface surface)
    {
        Empty(surface);
        _clusterSurfaces.Remove(surface.Geometry);
    }

    // The main camera draws what it sees. A cascade picks by its own texels. Everything else that draws the scene, such as
    // local lights and camera views, shares one list with the detail of the camera on all sides.
    private void ChooseClusters(Scene scene, RenderPlan plan, ClusterStream stream, in Matrix4x4 camera)
    {
        int clusters = 0, triangles = 0, shadow = 0;
        bool shadows = plan.Has(FrameStage.Shadow);
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Clusters is not { } own) continue;
            var surface = _clusterSurfaces[own.Geometry];
            bool color = (batch.Passes & RenderPass.Color) != 0, casts = shadows && (batch.Passes & RenderPass.Shadow) != 0;
            if (color)
            {
                var target = Choose(batch, own, MainView, camera, _lod.ErrorPerW, cull: true, 2f / Math.Min(RenderWidth, RenderHeight));
                clusters += target.Count;
                triangles += target.Indices / 3;
            }
            if (casts)
                for (int i = 0; i < _cascades.Count; i++)
                {
                    if ((batch.ShadowCascades & 1 << i) == 0) continue;
                    // A scene without a limit for its shadow levels still gets one texel. Every triangle would be too much.
                    float error = _sunLods[i].ErrorPerW > 0 ? _sunLods[i].ErrorPerW
                        : LodProjection.Create(_cascades.Matrix(i), _cascades.Resolution, _cascades.Resolution, 1).ErrorPerW;
                    var target = Choose(batch, own, i, _cascades.Matrix(i), error, cull: true, 0);
                    if (target.Stale) _clusterCascades |= 1 << i;
                    shadow += target.Indices / 3;
                }
            if (plan.Has(FrameStage.Views) || casts && (_cascades.Count == 0 || _localRedraws.Count > 0))
                Choose(batch, own, ElsewhereView, camera, _lod.ErrorPerW, cull: false, 0);
        }
        foreach (var (key, target) in _clusterTargets)
        {
            if (target.Frame == _clusterFrame) continue;
            _clusterListRanges.Give(target.First, target.Room);
            _clusterTargets.Remove(key);
        }
        _clusterStats = _clusterStats with { Clusters = clusters, Triangles = triangles, ShadowTriangles = shadow };

        ClusterTarget Choose(in Batch batch, ClusterBatch own, int view, in Matrix4x4 matrix, float error, bool cull, float pad)
        {
            if (!_clusterTargets.TryGetValue((own, view), out var target)) _clusterTargets.Add((own, view), target = new());
            target.Frame = _clusterFrame;
            if (!stream.Wait && target.Groups == _clusterGroups && target.View == matrix && target.Error == error) return target;
            // A waiting frame draws with a set of its own, so the next one has to choose again.
            (target.Groups, target.View, target.Error) = (stream.Wait ? 0 : _clusterGroups, matrix, error);
            var surface = _clusterSurfaces[own.Geometry];
            var geometry = own.Geometry;
            if (target.Runs.Length != batch.Instances.Length) target.Runs = new (int, int)[batch.Instances.Length];
            int count = 0, indices = 0;
            for (int i = 0; i < batch.Instances.Length; i++)
            {
                var local = new ClusterView(batch.Instances[i].Model, matrix, error, cull, pad: pad);
                _clusterCut.Open(geometry, local, stream.Wait ? surface.Allowed : surface.Ready);
                _clusterChosen.Clear();
                _clusterCut.Clusters(geometry, local, _clusterChosen);
                if (target.Next.Length < count + _clusterChosen.Count) Array.Resize(ref target.Next, Math.Max(target.Next.Length * 2, count + _clusterChosen.Count));
                int first = indices;
                foreach (var (g, c) in _clusterChosen)
                {
                    int at = surface.At[g], size = geometry.Clusters[c].Triangles * 3;
                    target.Next[count++] = new((uint)((at + geometry.Groups[g].Vertices) * (ClusterStride / 2) + geometry.Clusters[c].FirstIndex),
                        (uint)at, (uint)indices, (uint)size);
                    indices += size;
                }
                target.Runs[i] = (first, indices - first);
            }
            bool same = count == target.Count && target.Next.AsSpan(0, count).SequenceEqual(target.Items.AsSpan(0, count));
            (target.Items, target.Next, target.Count, target.Indices) = (target.Next, target.Items, count, indices);
            target.Stale |= !same;
            if (indices > target.Room || indices < target.Room / 4)
            {
                _clusterListRanges.Give(target.First, target.Room);
                target.Room = indices + indices / 8;
                target.First = _clusterListRanges.Take(target.Room);
                target.Stale = true;
            }
            return target;
        }
    }

    private int _clusterDispatch;

    // Lists that did not change stay where they are.
    private void GatherClusters(nint commands, Func<nint> copy)
    {
        if (_clusterListRanges.End > _clusterListRoom)
        {
            // Close the gaps first. Every list is written again either way.
            _clusterListRanges = new();
            foreach (var target in _clusterTargets.Values) (target.First, target.Stale) = (_clusterListRanges.Take(target.Room), true);
        }
        if (_clusterListRanges.End > _clusterListRoom)
        {
            long limit = GPUStorageBinding(_device) / sizeof(uint);
            if (_clusterListRanges.End > limit)
                throw new NotSupportedException($"The clusters of this view need {_clusterListRanges.End / 3} triangles in their lists, more than one binding of this device holds. Raise Scene.LodPixelError.");
            ReleaseGPUBuffer(_device, _clusterList);
            _clusterListRoom = (int)Math.Min(limit, _clusterListRanges.End + _clusterListRanges.End / 4L);
            _clusterList = ClusterBuffer(_clusterListRoom, sizeof(uint), GPUBufferUsageFlags.Index);
        }
        _clusterDispatch = 0;
        foreach (var target in _clusterTargets.Values) if (target.Stale) _clusterDispatch += target.Count;
        if (_clusterDispatch > 0)
        {
            if (_clusterDispatch + 1 > _clusterItemRoom)
            {
                ReleaseGPUBuffer(_device, _clusterItems);
                _clusterItemRoom = _clusterDispatch + 1 + _clusterDispatch / 2;
                _clusterItems = ClusterBuffer(_clusterItemRoom, 16, 0);
            }
            var items = MemoryMarshal.Cast<byte, ClusterItem>(StageGPUBuffer(copy(), new GPUBufferRegion { Buffer = _clusterItems, Size = (uint)(_clusterDispatch + 1) * 16 }));
            items[0] = new((uint)_clusterDispatch, 0, 0, 0);
            int next = 1;
            foreach (var target in _clusterTargets.Values)
                if (target.Stale)
                    foreach (ref readonly var item in target.Items.AsSpan(0, target.Count)) items[next++] = item with { Target = item.Target + (uint)target.First };
        }
        foreach (var target in _clusterTargets.Values) target.Stale = false;
    }

    private void DispatchClusters(nint commands)
    {
        if (_clusterKernel == 0) _clusterKernel = Require(CreateGPUComputePipeline(_device, ShaderText("clusters.comp"), "gather", 2, 1));
        var pass = Require(BeginGPUComputePass(commands, ComputeTimingSlot));
        try
        {
            BindGPUComputePipeline(pass, _clusterKernel);
            BindGPUComputeStorageBuffers(pass, [_clusterItems, _clusterPool, _clusterList]);
            DispatchGPUCompute(pass, (uint)Math.Min(_clusterDispatch, 65535), (uint)((_clusterDispatch + 65534) / 65535), 1);
        }
        finally { EndGPUComputePass(pass); }
    }

    // Everything loads again when a scene next needs it.
    private void ReleaseClusters()
    {
        foreach (nint buffer in (ReadOnlySpan<nint>)[_clusterPool, _clusterList, _clusterItems]) ReleaseGPUBuffer(_device, buffer);
        ReleaseGPUComputePipeline(_device, _clusterKernel);
        _clusterPool = _clusterList = _clusterItems = _clusterKernel = 0;
        _clusterRoom = _clusterListRoom = _clusterItemRoom = 0;
        (_clusterRanges, _clusterListRanges) = (new(), new());
        _clusterSurfaces.Clear();
        _clusterTargets.Clear();
        _clusterFound = default;
        _clusterStats = default;
        _clusterGroups++;
    }
}
