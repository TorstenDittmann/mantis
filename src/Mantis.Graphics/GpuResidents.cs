using System.Numerics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>Compact resident pages on the GPU for the main camera. False selects direct block
    /// draws everywhere, including shadows.</summary>
    public bool GpuDriven { get; set; } = true;
    /// <summary>Prepare independent indirect lists for resident sun casters and local light faces.
    /// Requires GpuDriven and CullInstances. Off by default.</summary>
    public bool GpuDrivenShadows { get; set; }
    /// <summary>Cap extra compact buffers for shadows. Excess page/face pairs use direct block draws.</summary>
    public long ShadowScratchLimit { get; set; } = 64L * 1024 * 1024;
    /// <summary>Extra compact storage for lights, included in ResidentScratchBytes.</summary>
    public long ShadowScratchBytes { get; private set; }
    /// <summary>Indirect draws issued to light maps, included in IndirectDrawCalls.</summary>
    public int ShadowIndirectDrawCalls { get; private set; }
    /// <summary>Resident instances tested for issued shadow draws, counting each light view separately.</summary>
    public long ShadowCandidates { get; private set; }
    /// <summary>Instances submitted to indirect shadow draws, or null without count readback.</summary>
    public long? ShadowVisible { get; private set; }
    /// <summary>Native diagnostics only. Wait for the indirect counts to include them in triangle and culling totals.</summary>
    public bool CaptureResidentCounts { get; set; }
    /// <summary>Draws submitted through indexed indirect commands, including commands with no survivors.</summary>
    public int IndirectDrawCalls { get; private set; }
    /// <summary>Camera instance candidates, counted once per resident page.</summary>
    public long ResidentCandidates { get; private set; }
    /// <summary>Surviving camera instances, or null if counts were not read back.</summary>
    public long? ResidentVisible { get; private set; }
    /// <summary>Extra bytes for compact lists, temporary masks, indirect arguments and hierarchical depth.</summary>
    public long ResidentScratchBytes { get; private set; }

    // -1 is the main camera. Sun maps use 0..3 and local tiles start at 4.
    private const int MainView = -1;
    private sealed class ResidentTarget(Batch batch, int view)
    {
        public readonly Batch Batch = batch;
        public readonly int View = view;
        // The one attribute that culling compacts with the instances: project data or lightmap charts.
        public Vector4[]? Data => View == MainView ? Batch.Data ?? Batch.Lightmap?.Charts : null;
        public bool HasData => Data != null;
        public readonly Vector4[] Camera = new Vector4[12];
        public Matrix4x4 Projection;
        public Vector3 Eye;
        public ulong Revision;
        public nint Arguments, Instances, Attributes, Bindings;
        public ulong Compacted;
        public long Bytes;
        public int Stages;
        public bool Active, Late, StaticDraw;
        // Instances that dissolve draw on their own, with programs that leave out pixels. They follow the others in
        // Instances and Attributes, and their arguments the first ones.
        public bool Blends;
        public uint FadeOffset => Blends ? (uint)Batch.Instances.Length : 0;
    }

    private LodProjection _lod;
    private readonly LodProjection[] _sunLods = new LodProjection[SunShadows.MaxCascades];

    private LodProjection ProjectionFor(int view) =>
        view == MainView ? _lod : view < _cascades.Count ? _sunLods[view] : default;

    private readonly Dictionary<(ResidentPage Page, int View), ResidentTarget> _residentTargets = [];
    private readonly List<ResidentTarget> _residentFrame = [];
    private readonly HashSet<ResidentPage> _shadowPages = [];
    private readonly nint[] _residentKernels = new nint[3];
    private nint _residentDownload;

    private void BeginResidentFrame()
    {
        foreach (var target in _residentFrame) target.Active = false;
        _residentFrame.Clear();
        _shadowPages.Clear();
        IndirectDrawCalls = ShadowIndirectDrawCalls = 0;
        HierarchicalDepthActive = false;
        ResidentCandidates = ResidentScratchBytes = 0;
        ShadowScratchBytes = ShadowCandidates = 0;
        ResidentVisible = ShadowVisible = null;
    }

    private void PrepareResidents(Scene scene, in Batch batch, ResidentPage page)
    {
        if ((batch.Passes & RenderPass.Color) != 0)
        {
            ResidentCandidates += batch.Instances.Length;
            PrepareResident(scene, batch, page, MainView, scene.ViewProjection);
        }
        if (!GpuDrivenShadows || (batch.Passes & RenderPass.Shadow) == 0 || scene.Lighting is not { } light) return;
        if (UploadCacheLimit > 0) _shadowPages.Add(page);
        if (_cascades.Count == 0)
            PrepareResident(scene, batch, page, 0, light.LightViewProjection);
        for (int i = 0; i < _cascades.Count; i++)
            if ((batch.ShadowCascades & (1 << i)) != 0)
                PrepareResident(scene, batch, page, i, _cascades.Matrix(i));
        foreach (int tile in _localRedraws)
            PrepareResident(scene, batch, page, SunShadows.MaxCascades + tile, _localLights.Matrix(tile));
    }

    private void PrepareResident(Scene scene, in Batch batch, ResidentPage page, int view, Matrix4x4 vp)
    {
        if (view != MainView)
        {
            if (!page.Intersects(vp)) return;
            long bytes = ArgumentBytes(page) + batch.Instances.Length * 80 + 16;
            if (ShadowScratchBytes + bytes > ShadowScratchLimit) return;
            ShadowScratchBytes += bytes;
        }
        var key = (page, view);
        if (!_residentTargets.TryGetValue(key, out var target))
        {
            target = new ResidentTarget(batch, view) { Blends = view == MainView && page.Blends && CanDissolve(batch.Mesh) };
            _residentTargets.Add(key, target);
        }
        if (target.Active) throw new ArgumentException("Append each resident scene once per frame.");
        target.Active = true;
        target.Stages = 0;
        target.StaticDraw = false;
        _residentFrame.Add(target);
        var camera = scene.Lighting.GetValueOrDefault().EyeTime;
        var eye = page.UsesDistance ? new Vector3(camera.X, camera.Y, camera.Z) : Vector3.Zero;
        // A caster behind a wall or outside the camera can still shade the visible world.
        bool late = view == MainView && scene.HierarchicalDepth && scene.Lighting.HasValue && !page.Occluder;
        HierarchicalDepthActive |= late;
        float pixelScale = page.UsesError ? ProjectionFor(view).ErrorPerW : 0;
        // Temporal anti-aliasing averages a pattern that moves each frame. Without it the pattern stands still.
        float pattern = !target.Blends ? 0 : 1 + (_temporalActive ? _temporal.Frame % 64 * .618034f % 1 : 0);
        if (target.Revision != 0 && vp == target.Projection && eye == target.Eye && target.Late == late &&
            target.Camera[9].Z == pixelScale && target.Camera[9].W == pattern) return;
        if (target.Late != late)
        {
            ReleaseGPUComputeBindings(target.Bindings);
            target.Bindings = 0;
            target.Late = late;
        }

        // System.Numerics row vectors, clip depth [0,w]. Each plane faces inwards.
        Vector4 x = new(vp.M11, vp.M21, vp.M31, vp.M41);
        Vector4 y = new(vp.M12, vp.M22, vp.M32, vp.M42);
        Vector4 z = new(vp.M13, vp.M23, vp.M33, vp.M43);
        Vector4 w = new(vp.M14, vp.M24, vp.M34, vp.M44);
        var p = target.Camera;
        p[0] = w + x;
        p[1] = w - x;
        p[2] = w + y;
        p[3] = w - y;
        p[4] = z;
        p[5] = w - z;
        p[6] = new(eye, BitConverter.Int32BitsToSingle(batch.Mesh.IndexCount));
        var (center, radius) = InstanceBlocks.LocalBounds(batch.Mesh);
        p[7] = new(center, target.HasData ? 1 : page.Reaches != null ? 2 : 0);
        p[8] = new(radius, page.Refine ? 1 : 0);
        p[9] = new(late ? 1 : 0, page.BlockCount, pixelScale, pattern);
        p[10] = w;
        p[11] = new(target.FadeOffset, 0, 0, 0);
        target.Projection = vp;
        target.Eye = eye;
        target.Revision++;
    }

    // Two draws, then what mark keeps for each block.
    private static int ArgumentBytes(ResidentPage page) => 40 + page.BlockCount * 24;

    private ResidentTarget? ResidentTargetFor(in Batch batch, int view = MainView) =>
        batch.Resident is { } page && GpuDriven && CullInstances &&
        // Pages with both attributes draw their visible blocks directly.
        !(view == MainView && batch.Data != null && batch.Lightmap != null) &&
        _residentTargets.TryGetValue((page, view), out var target) && target.Active ? target : null;

    private void CullResidents(nint commands)
    {
        PrepareHierarchy();
        if (_residentFrame.Count == 0) return;

        ReadOnlySpan<string> names = ["mark", "prefix", "scatter"];
        for (int i = 0; i < _residentKernels.Length; i++)
            if (_residentKernels[i] == 0)
                _residentKernels[i] = Require(CreateGPUComputePipeline(_device, ShaderText("resident.comp"), names[i], 5, 3));
        foreach (var target in _residentFrame)
        {
            var batch = target.Batch;
            if (target.Arguments == 0)
            {
                int args = ArgumentBytes(batch.Resident!), count = batch.Instances.Length * (target.Blends ? 2 : 1);
                int instances = count * 80;
                int attributes = target.HasData ? count * 16 : 16;
                target.Arguments = Allocate(args, GPUBufferUsageFlags.Indirect);
                target.Instances = Allocate(instances, GPUBufferUsageFlags.Vertex);
                target.Attributes = Allocate(attributes, GPUBufferUsageFlags.Vertex);
                target.Bytes = args + instances + attributes;
            }
            if (target.Bindings == 0)
            {
                var source = _buffers[batch.Instances].Handle;
                // All three kernels declare the same explicit group layout. Bind the source twice
                // for pages with no attributes. The unused binding is read-only.
                target.Bindings = Require(CreateGPUComputeBindings(_device, _residentKernels[0],
                    [_buffers[target.Camera].Handle, _buffers[batch.Resident!.Blocks].Handle, source,
                     target.HasData ? _buffers[target.Data!].Handle : batch.Resident.Reaches is { } reaches ? _buffers[reaches].Handle : source,
                     target.Late ? _hierarchy : _buffers[target.Camera].Handle,
                     target.Arguments, target.Instances, target.Attributes]));
            }
            ResidentScratchBytes += target.Bytes;
        }
        CompactResidents(commands, late: false);

        nint Allocate(int bytes, GPUBufferUsageFlags usage) => Require(CreateGPUBuffer(_device,
            new GPUBufferCreateInfo { Size = (uint)bytes, Usage = usage | GPUBufferUsageFlags.Storage }));
    }

    private void CompactResidents(nint commands, bool late)
    {
        // A stationary camera can still see an opening when a wall moves or is destroyed.
        if (!late && !_residentFrame.Exists(static t => !t.Late && t.Compacted != t.Revision)) return;

        var pass = Require(BeginGPUComputePass(commands));
        try
        {
            for (int i = 0; i < _residentKernels.Length; i++)
            {
                BindGPUComputePipeline(pass, _residentKernels[i]);
                foreach (var target in _residentFrame)
                {
                    if (target.Late != late || !late && target.Compacted == target.Revision) continue;
                    BindGPUComputeBindings(pass, target.Bindings);
                    DispatchGPUCompute(pass, i == 1 ? 1u : (uint)target.Batch.Resident!.BlockCount, 1, 1);
                    if (i == 2) target.Compacted = target.Revision;
                }
            }
        }
        finally { EndGPUComputePass(pass); }
    }

    // Draw the solid instances, or the dissolving ones after binding their program and buffers.
    private void DrawResident(nint pass, ResidentTarget target, FrameStage stage, bool dissolving = false)
    {
        DrawGPUIndexedPrimitivesIndirect(pass, target.Arguments, dissolving ? 20u : 0);
        target.Stages |= 1 << (int)stage;
        if (stage == FrameStage.Shadow)
        {
            ShadowIndirectDrawCalls++;
            ShadowCandidates += target.Batch.Instances.Length;
        }
        IndirectDrawCalls++;
        DrawCalls++;
    }

    private void DownloadResidentCounts(nint commands)
    {
        if (!CaptureResidentCounts || OperatingSystem.IsBrowser() || _residentFrame.Count == 0) return;
        var draws = new GPUBufferBinding[_residentFrame.Count * 2];
        for (int i = 0; i < draws.Length; i++) draws[i] = new() { Buffer = _residentFrame[i / 2].Arguments, Offset = i % 2 == 0 ? 0 : 20u };
        _residentDownload = Transfer(draws.Length * 4, GPUTransferBufferUsage.Download);
        DownloadGPUInstanceCounts(commands, draws, _residentDownload);
    }

    private unsafe void ReadResidentCounts()
    {
        if (_residentDownload == 0) return;
        try
        {
            var counts = (uint*)Require(MapGPUTransferBuffer(_device, _residentDownload, false));
            ResidentVisible = ShadowVisible = 0;
            for (int i = 0; i < _residentFrame.Count; i++)
            {
                var target = _residentFrame[i];
                if (target.Stages == 0) continue;
                var batch = target.Batch;
                // Dissolving instances are a separate draw, and appear in two levels.
                uint count = counts[2 * i] + counts[2 * i + 1];
                if (count > batch.Instances.Length) throw new InvalidOperationException("Invalid indirect instance count.");
                long triangles = (long)count * (batch.Mesh.IndexCount / 3);
                if (target.View == MainView) ResidentVisible += count;
                else
                {
                    ShadowVisible += count;
                    if (target.View < _cascades.Count)
                    {
                        ref var total = ref _cascadeStats[target.View];
                        total = new(total.DrawCalls, total.Triangles + triangles);
                        if (target.StaticDraw)
                        {
                            ref var cached = ref _staticStats[target.View];
                            cached = new(cached.DrawCalls, cached.Triangles + triangles);
                        }
                    }
                }
                for (int stage = 1; stage < _stats.Length; stage++)
                    if ((target.Stages & (1 << stage)) != 0)
                    {
                        _stats[stage] = new(_stats[stage].DrawCalls, _stats[stage].Triangles + triangles);
                        Triangles += triangles;
                        CulledInstances += batch.Instances.Length - count;
                    }
            }
            UnmapGPUTransferBuffer(_device, _residentDownload);
        }
        finally
        {
            ReleaseGPUTransferBuffer(_device, _residentDownload);
            _residentDownload = 0;
        }
    }

    private void ReleaseResident(ResidentTarget target)
    {
        ReleaseGPUComputeBindings(target.Bindings);
        ReleaseGPUBuffer(_device, target.Arguments);
        ReleaseGPUBuffer(_device, target.Instances);
        ReleaseGPUBuffer(_device, target.Attributes);
    }

    private void ReleaseResidents()
    {
        foreach (var target in _residentTargets.Values) ReleaseResident(target);
        _shadowPages.Clear();
        _residentTargets.Clear();
        _residentFrame.Clear();
        ReleaseHierarchy();
        for (int i = 0; i < _residentKernels.Length; i++)
        {
            ReleaseGPUComputePipeline(_device, _residentKernels[i]);
            _residentKernels[i] = 0;
        }
        ReleaseGPUTransferBuffer(_device, _residentDownload);
        _residentDownload = 0;
    }
}
