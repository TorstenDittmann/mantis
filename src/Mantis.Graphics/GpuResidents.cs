using System.Diagnostics;
using System.Numerics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>Compact resident pages on the GPU for the main camera. False selects direct block
    /// draws everywhere, including shadows.</summary>
    public bool GpuDriven { get; set; } = true;
    /// <summary>Compact resident color pages for secondary cameras. Requires GpuDriven and CullInstances.</summary>
    public bool GpuDrivenViews { get; set; }
    /// <summary>Combined limit for secondary compact outputs. Excess camera/page pairs draw directly.</summary>
    public long ViewScratchLimit { get; set; } = 64L * 1024 * 1024;
    /// <summary>Secondary compact outputs in use, included in ResidentScratchBytes.</summary>
    public long ViewScratchBytes { get; private set; }
    /// <summary>Resident indirect commands issued to secondary cameras.</summary>
    public int ViewIndirectDrawCalls { get; private set; }
    /// <summary>Surviving secondary instances across cameras, or null without native count capture.</summary>
    public long? ViewVisible { get; private set; }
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

    /// <summary>Bytes of the shared buffers that the last frame made for resident pages. Making a large one can take
    /// milliseconds, so expect zero during play and look here when a frame takes long.</summary>
    public long ResidentAllocatedBytes { get; private set; }

    // Secondary slots run down from -2. Sun maps use 0..3 and local tiles start at 4.
    private const int MainView = -1;
    private static int SecondaryView(int slot) => MainView - 1 - slot;
    private sealed class ResidentTarget(Batch batch, int view, Instance[] instances)
    {
        public readonly Batch Batch = batch;
        // With the data that a vertex function reads. See DataInstances.
        public readonly Instance[] Instances = instances;
        public readonly int View = view;
        // The one attribute that culling compacts with the instances: project data or lightmap charts.
        public Vector4[]? Data => View <= MainView ? Batch.Data ?? Batch.Lightmap?.Charts : null;
        public bool HasData => Data != null;
        // What the culling reads for each instance: that attribute, or the distances at which they disappear.
        public Vector4[]? CullData => Data ?? Batch.Resident!.Reaches;
        public readonly Vector4[] Camera = new Vector4[11];
        public Matrix4x4 Projection;
        public Vector3 Eye;
        public ulong Revision;
        // Offsets into the shared buffers of its list, in elements.
        public ResidentList? List;
        public int FirstInstance, FirstBlock, FirstData, Arguments, Visible, Attributes;
        public ulong Compacted;
        // What its arguments say, besides the number of instances.
        public ResidentStarts Starts;
        public long Bytes;
        public int Stages;
        public bool Active, Late, StaticDraw;
        /// <summary>The camera cannot see any instance, so the page needs no draw.</summary>
        public bool Empty;
        // Instances that dissolve draw on their own, with programs that leave out pixels. They follow the others in
        // Instances and Attributes, and their arguments the first ones.
        public bool Blends;
        public int Survivors => Batch.Instances.Length * (Blends ? 2 : 1);
        public uint FadeOffset => Blends ? (uint)Batch.Instances.Length : 0;
        // A word for each solid instance, then four for each that dissolves. Ranges are a multiple of four words, so the
        // second draw can start at any.
        public int FadeWords => Batch.Instances.Length + 3 & ~3;
        public int VisibleWords => FadeWords + (Blends ? 4 * Batch.Instances.Length : 0);
        /// <summary>It lives as long as its page is in the scene, and its instances never change. A copy that carries data
        /// in its transforms can.</summary>
        public bool Keeps => View == MainView && Instances == Batch.Instances;
    }

    private LodProjection _lod;
    private readonly LodProjection[] _sunLods = new LodProjection[SunShadows.MaxCascades];

    private LodProjection ProjectionFor(int view) =>
        view == MainView ? _lod : (uint)view < _cascades.Count ? _sunLods[view] : default;

    private readonly Dictionary<(ResidentPage Page, int View), ResidentTarget> _residentTargets = [];
    private readonly List<ResidentTarget> _residentFrame = [];
    // Pages in this frame's scene whose lists stay while no view shows them, for the shadows and for the camera.
    private readonly HashSet<ResidentPage> _shadowPages = [], _colorPages = [];
    private const int SingleItemKernel = 3;
    private readonly nint[] _residentKernels = new nint[SingleItemKernel + 1];
    private nint _residentDownload;

    private void BeginResidentFrame()
    {
        foreach (var target in _residentFrame) target.Active = false;
        _residentFrame.Clear();
        _shadowPages.Clear();
        _colorPages.Clear();
        IndirectDrawCalls = ShadowIndirectDrawCalls = ViewIndirectDrawCalls = 0;
        ViewScratchBytes = 0;
        HierarchicalDepthActive = false;
        ResidentCandidates = ResidentScratchBytes = ResidentAllocatedBytes = 0;
        ShadowScratchBytes = ShadowCandidates = 0;
        ResidentVisible = ShadowVisible = ViewVisible = null;
    }

    private void PrepareResidents(Scene scene, in Batch batch, ResidentPage page, int cascades)
    {
        if ((batch.Passes & RenderPass.Color) != 0)
        {
            ResidentCandidates += batch.Instances.Length;
            // A page out of view needs no culling on the GPU. Its draws take the blocks that their own view shows, which are
            // none for the camera and may be some for a reflection.
            if (_preparing || page.Intersects(scene.ViewProjection)) PrepareResident(scene, batch, page, MainView, scene.ViewProjection);
            else
            {
                _colorPages.Add(page);
                // The depth pyramid stays too, or looking away from everything behind a wall would release and make it again.
                HierarchicalDepthActive |= WaitsForDepth(scene, page);
            }
            if (GpuDrivenViews && scene.Views.Count != 0 && (batch.Data == null || batch.Lightmap == null))
            {
                long start = ProfileFrames ? Stopwatch.GetTimestamp() : 0;
                for (int slot = 0; slot < scene.Views.Count; slot++)
                {
                    var camera = scene.Views[slot];
                    if (batch.Mesh.Maps is { } maps && Samples(maps, camera.Target)) continue;
                    PrepareResident(scene, batch, page, SecondaryView(slot), camera.ViewProjection, camera);
                }
                if (ProfileFrames) ViewCullingMs += Elapsed(start);
            }
        }
        if (!GpuDrivenShadows || (batch.Passes & RenderPass.Shadow) == 0 || scene.Lighting is not { } light) return;
        if (UploadCacheLimit > 0) _shadowPages.Add(page);
        if (_cascades.Count == 0)
            PrepareResident(scene, batch, page, 0, light.LightViewProjection);
        for (int i = 0; i < _cascades.Count; i++)
            if ((cascades & (1 << i)) != 0)
                PrepareResident(scene, batch, page, i, _cascades.Matrix(i));
        foreach (int tile in _localRedraws)
            PrepareResident(scene, batch, page, SunShadows.MaxCascades + tile, _localLights.Matrix(tile));
    }

    private static bool WaitsForDepth(Scene scene, ResidentPage page) =>
        scene.HierarchicalDepth && scene.Lighting.HasValue && !page.Occluder;

    private void PrepareResident(Scene scene, in Batch batch, ResidentPage page, int view, Matrix4x4 vp, CameraView? secondary = null)
    {
        if (secondary != null)
        {
            if (!page.Intersects(vp)) return;
            long bytes = CompactBytes(page, batch.Instances.Length, batch.Data != null || batch.Lightmap != null ? batch.Instances.Length : 0);
            if (ViewScratchBytes + bytes > ViewScratchLimit) return;
            ViewScratchBytes += bytes;
        }
        else if (view != MainView)
        {
            if (!page.Intersects(vp)) return;
            long bytes = CompactBytes(page, batch.Instances.Length, 0);
            if (ShadowScratchBytes + bytes > ShadowScratchLimit) return;
            ShadowScratchBytes += bytes;
        }
        var key = (page, view);
        var instances = scene.Lighting.HasValue ? DataInstances.Of(batch) : batch.Instances;
        if (!_residentTargets.TryGetValue(key, out var target) || target.Instances != instances)
        {
            if (target is { Active: true }) throw new ArgumentException("Append each resident scene once per frame.");
            if (target != null) ReleaseResident(target);
            // Data in the transforms leaves no room for the part of the pattern, so such a page switches at once.
            bool blends = view == MainView && page.Blends && CanDissolve(batch.Mesh) && !DataInstances.Reads(batch);
            _residentTargets[key] = target = new ResidentTarget(batch, view, instances) { Blends = blends };
        }
        if (target.Active) throw new ArgumentException("Append each resident scene once per frame.");
        var (cameraEye, lod) = Detail(vp, scene, secondary, view);
        var eye = page.UsesDistance ? cameraEye : Vector3.Zero;
        // A caster behind a wall or outside the camera can still shade the visible world.
        bool late = view == MainView && WaitsForDepth(scene, page);
        if (target.List == null || target.Late != late)
        {
            ReleaseResident(target);
            Place(target, late);
            target.Late = late;
            target.Revision = 0;
        }
        target.Active = true;
        target.Stages = 0;
        target.StaticDraw = false;
        _residentFrame.Add(target);
        HierarchicalDepthActive |= late;
        float pixelScale = page.UsesError ? lod.ErrorPerW : 0;
        // Temporal anti-aliasing averages a pattern that moves each frame. Without it the pattern stands still.
        float pattern = !target.Blends ? 0 : 1 + (_temporalActive ? _temporal.Frame % 64 * .618034f % 1 : 0);
        if (target.Revision != 0 && vp == target.Projection && eye == target.Eye &&
            target.Camera[9].Z == pixelScale && target.Camera[9].W == pattern) return;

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
        p[8] = new(radius, page.Refine ? 1 + page.Slack : 0);
        p[9] = new(late ? 1 : 0, page.BlockCount, pixelScale, pattern);
        p[10] = w;
        // Coarse and fine levels of the same plants are often pages of their own, and most of them have nothing to show.
        target.Empty = view == MainView && !page.MayShow(vp, cameraEye, lod);
        target.Projection = vp;
        target.Eye = eye;
        target.Revision++;
    }

    // Four draws, then what mark keeps for each block.
    private static int ArgumentBytes(ResidentPage page) => (DrawWords + page.BlockCount * MarkWords) * sizeof(uint);

    private static long CompactBytes(ResidentPage page, int words, int attributes) =>
        ArgumentBytes(page) + (words + 3L & ~3L) * sizeof(uint) + attributes * 16L;

    private ResidentTarget? ResidentTargetFor(in Batch batch, int view = MainView) =>
        batch.Resident is { } page && GpuDriven && CullInstances &&
        // Pages with both attributes draw their visible blocks directly.
        !(view <= MainView && batch.Data != null && batch.Lightmap != null) &&
        _residentTargets.TryGetValue((page, view), out var target) && target.Active ? target : null;

    private void CullResidents(nint commands)
    {
        PrepareHierarchy();
        ListResidents();
        foreach (var list in _residentLists)
            ResidentScratchBytes += list.Sources.Buffer.UsedBytes + list.Blocks.Buffer.UsedBytes + list.Data.Buffer.UsedBytes;
        if (_residentFrame.Count == 0) return;

        ReadOnlySpan<string> names = ["mark", "prefix", "scatter", "compact"];
        for (int i = 0; i < _residentKernels.Length; i++)
            if (_residentKernels[i] == 0)
                _residentKernels[i] = Kernel(ShaderText("resident.comp"), names[i], 5, 3);
        foreach (var target in _residentFrame) ResidentScratchBytes += target.Bytes;
        ShareResidents(commands);
        CompactResidents(commands, late: false);
    }

    private void CompactResidents(nint commands, bool late)
    {
        foreach (var list in _residentLists)
            if (list.Late == late && list.Work.Count > 0) Compact(commands, list);
    }

    private void Compact(nint commands, ResidentList list)
    {
        nint bindings = ResidentBindings(list);
        var pass = Require(BeginGPUComputePass(commands, ComputeTimingSlot));
        try
        {
            // Every page has at least one block. With exactly one work item per page the
            // whole page fits in a workgroup and its masks never need a trip to storage.
            bool single = list.Items == list.Work.Count;
            int end = single ? _residentKernels.Length : SingleItemKernel;
            for (int i = single ? SingleItemKernel : 0; i < end; i++)
            {
                BindGPUComputePipeline(pass, _residentKernels[i]);
                BindGPUComputeBindings(pass, bindings);
                // A row of items is as wide as one dimension of a dispatch may be.
                int groups = i == 1 ? list.Work.Count : list.Items;
                DispatchGPUCompute(pass, (uint)Math.Min(groups, 65535), (uint)((groups + 65534) / 65535), 1);
            }
        }
        finally { EndGPUComputePass(pass); }
        foreach (var target in list.Work) target.Compacted = target.Revision;
    }

    // Draw the solid instances, or the dissolving ones after binding their program and buffers.
    private void DrawResident(nint pass, ResidentTarget target, FrameStage stage, bool dissolving = false)
    {
        // Two draws for the color passes, then two for the others.
        bool color = stage is FrameStage.Opaque or FrameStage.Views;
        var start = color ? target.Starts.Color : target.Starts.Depth;
        if (dissolving && start.Instance != 0) start = start with { Instance = (start.Instance + (uint)target.FadeWords) / 4 };
        PlanDirectInstances(pass, target, stage);
        DrawGPUIndexedPrimitivesIndirect(pass, target.List!.Draws.Handle, ((uint)target.Arguments + (color ? 0u : 10u) + (dissolving ? 5u : 0u)) * 4, start);
        target.Stages |= 1 << (int)stage;
        if (stage == FrameStage.Views) ViewIndirectDrawCalls++;
        if (stage == FrameStage.Shadow)
        {
            ShadowIndirectDrawCalls++;
            ShadowCandidates += target.Batch.Instances.Length;
        }
        IndirectDrawCalls++;
        DrawCalls++;
    }

    // Pages of lights and secondary cameras draw directly when their lists are full, with programs that read whole instances.
    private void PlanDirectInstances(nint pass, ResidentTarget target, FrameStage stage)
    {
        if (!_preparing || stage is not (FrameStage.Shadow or FrameStage.Views)) return;
        SetGPUInstanceLayout(pass, GPUInstanceLayout.Full);
        DrawGPUIndexedPrimitives(pass, (uint)target.Batch.Mesh.IndexCount, 1, 0, 0, 0);
        SetGPUInstanceLayout(pass, GPUInstanceLayout.Index, target.List!.Sources.Buffer.Handle);
    }

    private void DownloadResidentCounts(nint commands)
    {
        if (!CaptureResidentCounts || OperatingSystem.IsBrowser() || _residentFrame.Count == 0) return;
        var draws = new GPUBufferBinding[_residentFrame.Count * 2];
        for (int i = 0; i < draws.Length; i++)
            draws[i] = new() { Buffer = _residentFrame[i / 2].List!.Draws.Handle, Offset = (uint)_residentFrame[i / 2].Arguments * 4 + (i % 2 == 0 ? 0 : 20u) };
        _residentDownload = Transfer(draws.Length * 4, GPUTransferBufferUsage.Download);
        DownloadGPUInstanceCounts(commands, draws, _residentDownload);
    }

    private unsafe void ReadResidentCounts()
    {
        if (_residentDownload == 0) return;
        try
        {
            var counts = (uint*)Require(MapGPUTransferBuffer(_device, _residentDownload, false));
            ResidentVisible = ShadowVisible = ViewVisible = 0;
            for (int i = 0; i < _residentFrame.Count; i++)
            {
                var target = _residentFrame[i];
                if (target.Stages == 0) continue;
                var batch = target.Batch;
                // Dissolving instances are a separate draw, and appear in two levels.
                uint count = counts[2 * i] + counts[2 * i + 1];
                if (count > batch.Instances.Length) throw new InvalidOperationException("Invalid indirect instance count.");
                long triangles = (long)count * (batch.Mesh.IndexCount / 3);
                if (target.View < MainView) ViewVisible += count;
                else if (target.View == MainView) ResidentVisible += count;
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

    private void ReleaseResidents()
    {
        foreach (var target in _residentTargets.Values) ReleaseResident(target);
        _shadowPages.Clear();
        _colorPages.Clear();
        _residentTargets.Clear();
        _residentFrame.Clear();
        ReleaseShared();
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
