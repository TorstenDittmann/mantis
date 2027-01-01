using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using Surface = Mantis.Rendering.Surface;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>Where a windowed host presents: a desktop window or a browser canvas.</summary>
public interface IGpuWindow : IDisposable
{
    /// <summary>The native handles for the WebGPU surface.</summary>
    SurfaceSource Surface();
    /// <summary>The drawable size in pixels, or zero while minimized.</summary>
    (uint Width, uint Height) Pixels();
    /// <summary>The refresh rate of the display the window is on, in Hz, or null when unknown.</summary>
    double? RefreshRate => null;
    /// <summary>The screen the window is on, or null when only the surface can tell whether it shows HDR.</summary>
    HdrScreen? HdrScreen => null;
    /// <summary>Called when the surface changes between eight bits and RGBA16F in linear light, before its next image.</summary>
    void ShowHdr(bool hdr) { }
}

/// <summary>Draws scenes with WebGPU on the calling thread. Use one host at a time.</summary>
public partial class GpuHost : IDisposable
{
    private const GPUTextureFormat Rgba = GPUTextureFormat.R8G8B8A8Unorm;
    private const GPUTextureFormat Depth = GPUTextureFormat.D32Float;
    private readonly nint _device, _sampler, _pipeline;
    private bool _sceneLit;
    private readonly IGpuWindow? _window;
    private nint _surface;
    private nint _color, _depth;
    private bool _claimed, _disposed;
    private nint _download;

    /// <summary>The output size in pixels: the window, the canvas or the capture.</summary>
    public int Width { get; private set; }
    public int Height { get; private set; }
    /// <summary>The size of the world's targets, smaller than the output while dynamic resolution scales it down.</summary>
    public int RenderWidth { get; private set; }
    public int RenderHeight { get; private set; }
    public string Driver { get; }
    /// <summary>The graphics driver's name and version as its backend reports them. Some backends report nothing.</summary>
    public string DriverVersion { get; } = "";
    public int DrawCalls { get; private set; }
    /// <summary>Submitted triangles over all passes. Indirect work requires CaptureResidentCounts.</summary>
    public long Triangles { get; private set; }
    /// <summary>
    /// Test each block of <see cref="InstanceBlocks.Size"/> instances against every pass's own projection:
    /// the camera, the depth prepass, each sun cascade and each local shadow face. On by default.
    /// MANTIS_CULL_INSTANCES=0 turns it off for comparisons.
    /// </summary>
    public bool CullInstances { get; set; } = Environment.GetEnvironmentVariable("MANTIS_CULL_INSTANCES") != "0";
    /// <summary>Instances culled across passes. Indirect work requires CaptureResidentCounts.</summary>
    public long CulledInstances { get; private set; }
    private (int First, int Count)[] _runs = new (int, int)[64];

    public readonly record struct StageStats(int DrawCalls, long Triangles);
    private readonly StageStats[] _stats = new StageStats[(int)RenderGraph.LastStage + 1];

    /// <summary>Actual submissions in the last draw. Inactive stages report zero.</summary>
    public StageStats PassStats(FrameStage stage) => stage is >= FrameStage.Shadow and <= RenderGraph.LastStage
        ? _stats[(int)stage] : stage == FrameStage.Compute ? default : throw new ArgumentOutOfRangeException(nameof(stage));
    /// <summary>Geometry, instance and atlas payload for the last draw, excluding camera uniforms.</summary>
    public int UploadedBytes { get; private set; }

    /// <summary>An offscreen host that draws into its own targets.</summary>
    public GpuHost(int width, int height, string quality = "auto") : this(width, height, quality, null) { }

    public static string ValidateQuality(string quality) =>
        quality is "auto" or "review" or "standard" or "cinematic" ? quality :
            throw new ArgumentException("--quality expects auto, review, standard or cinematic.");

    /// <summary>A host that presents to <paramref name="window"/> and follows its size. It owns the window.</summary>
    public GpuHost(int width, int height, string quality, IGpuWindow? window)
    {
        _window = window;
        OrdersLater = window != null;
        _trace = new(Stopwatch.GetTimestamp());
        _pool = new();
        _family = [this];
        try
        {
            Quality = ValidateQuality(quality);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
            Width = width;
            Height = height;
            _device = Require(CreateGPUDevice(GPUShaderFormat.WGSL, false, null));
            Driver = $"WebGPU wgpu-native {GetGPUVersion()} / {GetGPUDeviceDriver(_device)} / {GetGPUDeviceName(_device)}";
            DriverVersion = GetGPUDeviceDescription(_device);
            _deviceMs = SinceCreated;
            OpenPipelineCache(window != null);
            _cacheMs = SinceCreated - _deviceMs;
            _antialias = quality == "auto" ? DefaultMultisampling(Driver) : quality == "cinematic";
            _antialiasFixed = quality != "auto" || Environment.GetEnvironmentVariable("MANTIS_MSAA") is "0" or "1";
            AdaptSamples = window != null && quality == "auto" && Environment.GetEnvironmentVariable("MANTIS_MSAA") is null;
            _resolution = new(DefaultResolution(window != null, quality, SoftwareDriver(Driver)));

            if (window != null)
            {
                _surface = Require(ClaimWindowForGPUDevice(_device, window.Surface(), window.Pixels));
                _claimed = true;
                var (w, h) = WindowPixels();
                if (w > 0 && h > 0) (Width, Height) = ((int)w, (int)h);
            }

            (RenderWidth, RenderHeight) = ResolutionSettings.Size(Width, Height, _resolution.Scale);
            RenderScale = _resolution.Scale;
            _color = Target(RenderWidth, RenderHeight, Rgba, GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler);
            _depth = Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
            ResizeOutput();
            _sampler = NearestSampler();
            _pipeline = CreatePipeline("scene", 1);
            _hostMs = SinceCreated;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private nint NearestSampler() => Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
    {
        MinFilter = GPUFilter.Nearest,
        MagFilter = GPUFilter.Nearest,
        AddressModeU = GPUSamplerAddressMode.ClampToEdge,
        AddressModeV = GPUSamplerAddressMode.ClampToEdge,
        AddressModeW = GPUSamplerAddressMode.ClampToEdge
    }));

    private (uint Width, uint Height) WindowPixels() => _window?.Pixels() ?? (0, 0);

    protected bool Disposed => _disposed;

    /// <summary>
    /// The texture the last frame was drawn into, as a Mantis.Gpu texture handle: RGBA8, or RGBA16F while
    /// <see cref="HdrOutputStatus"/> is active.
    /// </summary>
    public nint OutputTexture => Output;

    /// <summary>True when the host presents to a window or canvas.</summary>
    public bool Windowed => _window != null;

    /// <summary>Measure command recording and submission on the CPU, separate from the idle wait.</summary>
    public bool ProfileFrames { get; init; }
    /// <summary>Transfers in the last submission, including all panes. Zero when a draw skipped submission.</summary>
    public GPUTransfers Transfers { get; private set; }
    /// <summary>CPU time selecting resident pages and runs for secondary cameras when profiling, in milliseconds.</summary>
    public double ViewCullingMs { get; private set; }
    public FrameTimings LastTimings { get; private set; }
    public readonly record struct FrameTimings(double SubmissionMs, double WaitMs, double UploadMs,
        double? ShadowMs, double ColorMs, double? OverlayMs)
    {
        public double? TransparentMs { get; init; }
        public double? PostProcessMs { get; init; }
        /// <summary>The camera depth prepass, null when absent. It includes the copy into the sampled camera depth.</summary>
        public double? DepthMs { get; init; }
        public double? ViewsMs { get; init; }
        /// <summary>The volumetric atmosphere pass, null when absent.</summary>
        public double? AtmosphereMs { get; init; }
        /// <summary>The motion vector pass of temporal anti-aliasing, null when absent. The resolve counts as post-processing.</summary>
        public double? MotionMs { get; init; }
        /// <summary>The ambient occlusion pass and its blur, null when absent. Reflections are traced in the color passes.</summary>
        public double? OcclusionMs { get; init; }
        /// <summary>The accumulation layer and the resolve function, null when absent.</summary>
        public double? AccumulationMs { get; init; }
        /// <summary>The resolve function alone, already included in AccumulationMs.</summary>
        public double? ResolveMs { get; init; }
        /// <summary>Sorting and drawing captured scenes, null when absent.</summary>
        public double? SplatsMs { get; init; }

        // The time a pane spent in each part of the frame, on top of these.
        internal FrameTimings With(in FrameTimings pane)
        {
            return new(SubmissionMs, WaitMs, UploadMs + pane.UploadMs, Sum(ShadowMs, pane.ShadowMs), ColorMs + pane.ColorMs,
                Sum(OverlayMs, pane.OverlayMs))
            {
                TransparentMs = Sum(TransparentMs, pane.TransparentMs), PostProcessMs = Sum(PostProcessMs, pane.PostProcessMs),
                DepthMs = Sum(DepthMs, pane.DepthMs), ViewsMs = Sum(ViewsMs, pane.ViewsMs),
                AtmosphereMs = Sum(AtmosphereMs, pane.AtmosphereMs), MotionMs = Sum(MotionMs, pane.MotionMs),
                OcclusionMs = Sum(OcclusionMs, pane.OcclusionMs), AccumulationMs = Sum(AccumulationMs, pane.AccumulationMs),
                ResolveMs = Sum(ResolveMs, pane.ResolveMs), SplatsMs = Sum(SplatsMs, pane.SplatsMs)
            };

            static double? Sum(double? a, double? b) => a is null ? b : a + (b ?? 0);
        }
    }
    public RenderPlan LastPlan { get; private set; } = RenderGraph.ForScene(new Scene());
    public bool LastFrameLit { get; private set; }
    /// <summary>
    /// True when the last frame was not shown because a browser page is still compiling pipelines it draws with. The
    /// canvas keeps the frame before it. Draw again once the page's renderer reports them compiled. Always false on the
    /// desktop and on pages that capture.
    /// </summary>
    public bool HeldFrame { get; private set; }

    /// <summary>
    /// Draw the scene, present it in a windowed host and write <paramref name="pngPath"/> when given. While a window
    /// has no image to present, frames draw nothing unless they capture: they wait briefly and ask the surface again,
    /// so a minimized or covered window costs neither world encoding nor submissions. See <see cref="Presentation"/>.
    /// </summary>
    public void Draw(Scene scene, string? pngPath = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _drawStart = Stopwatch.GetTimestamp();
        ClearCounts();
        _trace.Enter(FramePhase.Prepare, _drawStart);
        ApplyHdrOutput();
        if (_window != null && _presents.Lost && !ExplicitCapture(pngPath) && !ProbeDrawable())
        {
            LastTimings = default;
            EndTrace(FrameTrace.Result.Skipped);
            return;
        }
        BeginStartupFrame();
        try
        {
            PreparePanes(scene);
            TracePose(scene);
            DrawWorld(scene, pngPath);
        }
        finally
        {
            CancelProbe();
            ReleaseLeavingPanes();
        }
    }

    private void ClearCounts()
    {
        Transfers = default;
        PaletteUploadBytes = InstanceUploadBytes = 0;
        InstanceUploadCopies = 0;
        MainLightBytes = LocalLightBytes = 0;
        _viewLightBytes.Clear();
        _reflectionLightBytes.Clear();
        _paneLightBytes.Clear();
        ViewCullingMs = 0;
        UploadedBytes = DrawCalls = 0;
        Triangles = CulledInstances = 0;
        Array.Clear(_stats);
        Array.Clear(_cascadeStats);
        Array.Clear(_cachedStats);
        _staticRedraws = 0;
        StaticCascadeBypassed = false;
        ReusedSunDepth = false;
        StaticCascadeCopyBytes = 0;
    }

    // Everything a frame of one scene needs, for the whole output or one pane of it.
    private void DrawWorld(Scene scene, string? pngPath)
    {
        ApplySampleCap();
        ApplyRenderScale(scene);
        RenderDebug.Saved? debug = _debug != DebugView.None ? RenderDebug.Apply(scene, _debug) : null;
        try
        {
            BeginClusters(scene);
            BeginDetails(scene);
            DrawScene(scene, pngPath, ProfileFrames ? _drawStart : 0);
        }
        finally
        {
            EndDetails(scene);
            EndClusters(scene);
            debug?.Restore(scene);
            InstanceBlocks.EndPicture();
        }
        // What later frames would reuse from an incomplete one starts again. Its uploads are complete and stay.
        if (_heldDraws)
        {
            // Redraw every cached shadow tile, but keep which casters are known to stand still.
            _staticValid = 0;
            _sampledStatic = false;
            _cloudNoiseDrawn = _cloudMapDrawn = false;
            RestartHistory();
        }
    }

    // Whether this view, not one of its panes, drew with a pipeline that is still compiling.
    private bool _heldDraws;

    private readonly WindBuffer _wind = new();

    private void DrawScene(Scene scene, string? pngPath, long start)
    {
        var plan = RenderGraph.ForScene(scene);
        ChooseSamples(scene);
        // Every pass of a temporal frame, the light clusters included, sees the jittered camera. The cascades
        // are fitted to the unjittered camera the game culled with, so their maps can stay cached.
        var fitCamera = scene.ViewProjection;
        // A picture that several frames build at the output's size shows the detail of that size.
        bool larger = Upscales(scene);
        _sharp = scene.Lighting.HasValue && scene.Temporal is { Upscale: true };
        _lod = LodProjection.Create(fitCamera, larger ? Width : RenderWidth, larger ? Height : RenderHeight, scene.LodPixelError);
        var unjittered = BeginTemporal(plan, scene);
        bool submittedFrame = false;
        try
        {
            DrawPlan(scene, plan, pngPath, start, fitCamera);
            submittedFrame = _preparing || !_heldDraws;
        }
        finally
        {
            EndReflections(submittedFrame);
            _keepHistory = _outputResized = false;
            if (submittedFrame) _wind.Submitted();
            if (unjittered is { } camera)
            {
                scene.ViewProjection = camera;
                _temporal.End(submittedFrame);
            }
        }
    }

    private void DrawPlan(Scene scene, RenderPlan plan, string? pngPath, long start, Matrix4x4 fitCamera)
    {
        _sceneLit = scene.Lighting.HasValue;
        double upload = 0, color = 0;
        double? shadow = null, overlay = null, transparent = null, post = null, depthPass = null, views = null,
            atmosphere = null, motion = null, occlusion = null, accumulation = null, resolve = null, splats = null;
        _cascades.Update(scene, fitCamera);
        for (int i = 0; i < _cascades.Count; i++)
            _sunLods[i] = LodProjection.Create(_cascades.Matrix(i), _cascades.Resolution, _cascades.Resolution,
                scene.SunShadows!.LodTexelError);
        ReachCascades(scene);
        _wantLayers = _cascades.Count != 0 && scene.SunShadows is { CacheStatic: true, ReuseTiles: true, LayeredDepth: true };
        MovingSunDepth = false;
        PrepareFrame(plan, scene, scene.HdrExposure.HasValue);
        MotionInDepthPass = CanShareMotion(scene, plan.Has(FrameStage.Depth));
        PrepareTemporal();
        if (_motion == 0) MotionInDepthPass = false;
        PrepareAtmosphere(scene);
        PrepareAccumulation(plan, scene);
        PrepareSplats(plan);
        if (plan.Has(FrameStage.Shadow)) PrepareSunMap(plan, scene);
        if (_cascades.Count == 0 && (_staticMap != 0 || _seenCasters.Count != 0)) ReleaseStaticCascades();
        PrepareReflections(plan, scene);
        _localLights.Update(scene, _refractionColor != 0);
        _anyLocalLights = scene.LocalLights.Length > 0;
        _wind.Update(scene);
        PrepareLocalShadows(scene);
        PrepareViews(scene);
        PrepareLiveReflections(scene, fitCamera);
        PrepareEffects(plan, scene);
        _activeEffects.Clear();
        PreparePicture(plan, scene);
        _worldDepthReady = false;
        _firstPerson = HasFirstPerson(scene);
        // Without a prepass the opaque pass keeps its depth for the passes that sample it later.
        bool opaqueDepth = !plan.Has(FrameStage.Depth) && plan.Produces(FrameResource.SceneDepth);
        bool shapes = PrepareDebugShapes(scene);
        bool download = pngPath is not null || KeepPixels;
        if (_preparing) download = false;
        else if (!download) Pixels = null;
        if (download && _download == 0)
            _download = Transfer(checked(Width * Height * OutputPixelBytes), GPUTransferBufferUsage.Download);
        bool upscaled = false, canvas = false;

        if (_parent != null) (_gpuTimingTried, _gpuTiming) = (_parent._gpuTimingTried, _parent._gpuTiming);
        else if ((ProfileFrames || _trace.Detailed) && !_gpuTimingTried && !_preparing)
        {
            _gpuTimingTried = true;
            _gpuTiming = EnableGPUTimings(_device, true);
        }
        _trace.Enter(FramePhase.QueueWait);
        nint commands = _parent?._commands ?? FrameCommands();
        _commands = commands;
        _trace.Enter(FramePhase.Upload);
        bool timing = _gpuTiming && !_preparing;
        if (timing)
        {
            int planned = 0;
            foreach (var stage in plan.Stages) planned |= 1 << (int)stage;
            SetGPUTimingFrame(commands, _trace.Frame, _trace.CurrentTick, planned);
        }
        bool motionCapture = false, shown = false, joined = scene.Panes.Count == 0;
        try
        {
            // The panes come first, so that what this scene no longer draws is still there for them to share.
            DrawPanes(scene);
            long before = ProfileFrames ? Stopwatch.GetTimestamp() : 0;
            StretchTemporal(commands);
            Upload(commands, scene, plan);
            UpdateLiveLight(commands, scene);
            CullResidents(commands);
            UpdateClusters(commands, scene, plan, fitCamera);
            DeformSkins(commands, scene, plan);
            ClearNewViewImages(commands);
            // Every vertex function that reads the wind shares this slot for the whole frame.
            PushGPUVertexUniformData(commands, 2, _wind.Bytes, (uint)_wind.Bytes.Length);
            // Cards read the wind too, but not the parameters of a vertex function before it.
            if (_impostors) PushGPUVertexUniformData(commands, 1, new byte[16], 16);
            RainMapBytes = 0;
            DrawCloudMap(commands);
            if (plan.Has(FrameStage.Shadow)) UploadLocalLights(commands);
            else LocalLightBytes = 0;
            MainLightBytes = LocalLightBytes;
            UploadViewLights(commands, scene);
            UploadLiveReflectionLights(commands, scene);
            if (ProfileFrames) upload = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            _trace.Enter(FramePhase.Record);
            foreach (var stage in plan.Stages)
            {
                int calls = DrawCalls;
                long triangles = Triangles;
                long begin = ProfileFrames ? Stopwatch.GetTimestamp() : 0;
                if (timing) SetGPUTimingSlot(commands, (int)stage);
                switch (stage)
                {
                    case FrameStage.Shadow:
                        if (_cascades.Count > 0) DrawCascades(commands, scene);
                        else Render(commands, scene, RenderPass.Shadow);
                        if (_localAtlas != 0) DrawLocalShadows(commands, scene);
                        shadow = Elapsed(begin);
                        break;
                    case FrameStage.Views:
                        DrawLiveReflections(commands, scene);
                        DrawViews(commands, scene, plan.Has(FrameStage.Transparent));
                        views = Elapsed(begin);
                        break;
                    case FrameStage.Depth:
                        SwapSceneDepth();
                        DrawSceneDepth(commands, scene);
                        depthPass = Elapsed(begin);
                        break;
                    case FrameStage.Opaque:
                        bool more = plan.Has(FrameStage.Splats);
                        Render(commands, scene, RenderPass.Color, more || plan.Has(FrameStage.Transparent), !more && _refractionColor != 0,
                            keepDepth: opaqueDepth || shapes);
                        if (opaqueDepth && !more) KeepSceneDepth(commands);
                        if (shapes && !more) KeepDepth(commands, _shapeDepth);
                        color = Elapsed(begin);
                        break;
                    case FrameStage.Splats:
                        DrawSplats(commands, scene, plan);
                        if (plan.Produces(FrameResource.SceneDepth)) KeepSceneDepth(commands);
                        if (shapes) KeepDepth(commands, _shapeDepth);
                        splats = Elapsed(begin);
                        break;
                    case FrameStage.Transparent:
                        Render(commands, scene, RenderPass.Transparent);
                        transparent = Elapsed(begin);
                        break;
                    case FrameStage.Accumulate:
                        DrawAccumulation(commands, scene);
                        accumulation = Elapsed(begin);
                        break;
                    case FrameStage.Resolve:
                        DrawResolve(commands, scene);
                        resolve = Elapsed(begin);
                        accumulation += resolve;
                        break;
                    case FrameStage.Atmosphere:
                        DrawAtmosphere(commands);
                        atmosphere = Elapsed(begin);
                        break;
                    case FrameStage.Motion:
                        if (!MotionInDepthPass) DrawMotion(commands, scene);
                        if (plan.Has(FrameStage.Splats)) DrawSplatMotion(commands, scene);
                        motion = Elapsed(begin);
                        break;
                    case FrameStage.Occlusion:
                        DrawOcclusion(commands);
                        occlusion = Elapsed(begin);
                        break;
                    case FrameStage.PostProcess:
                    {
                        float exposure = Exposure(scene);
                        nint world = _motionActive ? ResolveTemporal(commands, scene, exposure) : _postColor;
                        if (world != _postColor) _activeEffects.Add("temporal");
                        upscaled = TemporalUpscalingActive = _reconstruct && world != _postColor;
                        if (upscaled) _activeEffects.Add("temporal-upscale");
                        world = DrawEffects(commands, scene, world);
                        nint glow = scene.Bloom is { } bloom ? DrawBloom(commands, world, bloom, exposure, ExposureMap) : 0;
                        if (glow != 0) _activeEffects.Add("bloom");
                        (glow, float glowing) = DrawFlares(commands, scene, fitCamera, glow, exposure);
                        bool graded = scene.Grading.HasValue && exposure > 0;
                        if (graded) _activeEffects.Add("grading");
                        Span<float> grade = stackalloc float[PostEffectData.GradeFloats];
                        PostEffectData.FillGrade(grade, graded ? scene.Grading : null);
                        var uniforms = new PostUniforms(
                            new(scene.PostTint ?? Vector3.One, exposure), (scene.Lens ?? new()).Uniforms,
                            new(glowing, ExposureMap != 0 ? 1 : 0, _headroom, 0))
                            {
                                Balance = new(grade[0], grade[1], grade[2], grade[3]),
                                Lift = new(grade[4], grade[5], grade[6], grade[7]),
                                Gamma = new(grade[8], grade[9], grade[10], grade[11]),
                                Gain = new(grade[12], grade[13], grade[14], grade[15])
                            };
                        if (_gradedColor != 0 && upscaled == _reconstruct)
                        {
                            // Grade every pixel once. The screen function then reads finished colors, however many neighbors it wants.
                            DrawPost(commands, world, _gradedColor, _gradePipeline, uniforms with { Lens = new Lens().Uniforms }, glow, exposure: ExposureMap);
                            uniforms = new(new(1, 1, 1, 0), uniforms.Lens, new(0, 0, _headroom, 0));
                            (world, glow) = (DrawFlowXdog(commands, scene, _gradedColor), 0);
                        }
                        DrawPost(commands, world, upscaled ? _picture = Output : _picture, _postPipeline, uniforms, glow, scene.Lens, exposure: ExposureMap);
                        if (!upscaled) SmoothPicture(commands);
                        SwapReflectionColor();
                        post = Elapsed(begin);
                        break;
                    }
                    case FrameStage.Hud:
                        // Menus and the HUD draw at the output size over the scaled world.
                        if (!upscaled) upscaled = Upscale(commands);
                        if (!joined) joined = JoinPanes(commands);
                        DrawCanvas(commands, scene);
                        canvas = true;
                        // Debug captures inspect the world only.
                        if (_debug == DebugView.None) Render(commands, scene, RenderPass.Overlay);
                        overlay = Elapsed(begin);
                        break;
                    default: throw new InvalidOperationException($"Unsupported frame stage {stage}.");
                }
                _stats[(int)stage] = new(DrawCalls - calls, Triangles - triangles);
            }
            if (timing) SetGPUTimingSlot(commands, -1);
            if (!upscaled) Upscale(commands);
            if (!joined) JoinPanes(commands);
            if (!canvas) DrawCanvas(commands, scene);
            if (shapes) DrawDebugShapes(commands, scene.DebugDraw!, fitCamera);
            if (download && !DebugMotion)
            {
                var pass = Require(BeginGPUCopyPass(commands));
                DownloadFromGPUTexture(pass, Region(Output, Width, Height),
                    new GPUTextureTransferInfo { TransferBuffer = _download });
                EndGPUCopyPass(pass);
            }
            if (!_preparing)
            {
                motionCapture = DownloadMotion(commands);
                DownloadResidentCounts(commands);
                _heldDraws = TakeGPUHeldDraws();
                HeldFrame = _heldDraws || _panes.Exists(static pane => pane._heldDraws);
            }
            if (_parent != null)
            {
                // The rest happens once, for the whole frame.
                LastPlan = plan;
                LastFrameLit = plan.Has(FrameStage.Shadow);
                if (ProfileFrames) LastTimings = Timings(0, 0);
                return;
            }
            _trace.Enter(FramePhase.Acquire);
            if (_window != null && !HeldFrame && !_preparing) shown = Present(commands);
        }
        catch
        {
            // The frame that the pane belongs to stops as well, and cancels the commands of both.
            if (_parent != null) throw;
            CancelGPUCommandBuffer(commands);
            // Nothing queued by this frame reached the device.
            ReleaseFrame();
            throw;
        }

        _trace.Enter(FramePhase.Submit);
        long presentTicks = 0;
        try
        {
            Check(SubmitGPUCommandBuffer(commands, out presentTicks, out var transfers));
            Transfers = transfers;
            EndUploads();
            foreach (var pane in _panes) pane.EndUploads();
        }
        catch
        {
            // The next draw must recreate any uploads and visibility lists from the failed frame.
            ReleaseFrame();
            throw;
        }
        // A planned frame only submits its uploads. Nothing was shown, so it is no sample of anything.
        if (_preparing) return;
        _presentedAt = Stopwatch.GetTimestamp();
        _trace.Enter(FramePhase.Finish, _presentedAt);
        _trace.Move(FramePhase.Submit, FramePhase.Present, presentTicks);
        EndStartupFrame(shown);
        if (_window != null)
        {
            CountSubmission(shown);
            // Only frames that reached the window are pacing samples.
            if (shown) TrackPresentedFrame();
            else if (!HeldFrame) _presents.Miss(Stopwatch.GetTimestamp(), skipped: false);
        }
        WarmPipelines();
        _trace.Enter(FramePhase.Pace);
        PaceFrame();
        _trace.Enter(FramePhase.Finish);
        // Record pipelines this frame compiled for the next run. Writes nothing when none were new.
        FlushGPUPipelineCache(_device);
        // A split screen's passes are those of its panes.
        LastPlan = scene.Panes.Count > 0 ? _panes[0].LastPlan : plan;
        LastFrameLit = plan.Has(FrameStage.Shadow) || _panes.Exists(static pane => pane.LastFrameLit);
        long submitted = ProfileFrames ? Stopwatch.GetTimestamp() : 0;
        // A fence wait includes queueing and synchronization. It is not a GPU timer.
        bool wait = _window == null || download || motionCapture;
        if (wait)
        {
            _trace.Enter(FramePhase.QueueWait);
            Check(WaitForGPUIdle(_device));
            _trace.Enter(FramePhase.Finish);
        }
        // Offscreen frames wait for the device, so their duration is the frame's cost.
        // A browser page cannot block, so its offscreen frames report their cost through RecordFrameTime.
        if (_window == null && wait && !OperatingSystem.IsBrowser())
            TrackResolution(Stopwatch.GetElapsedTime(_drawStart).TotalMilliseconds);
        if (ProfileFrames)
        {
            double waitMs = wait ? Stopwatch.GetElapsedTime(submitted).TotalMilliseconds : 0;
            LastTimings = Timings(Stopwatch.GetElapsedTime(start, submitted).TotalMilliseconds, waitMs);
            foreach (var pane in _panes) LastTimings = LastTimings.With(pane.LastTimings);
            _gpuStagesReady = _gpuTiming && TryGetGPUTimings(_device, _gpuStageMs, _gpuOverlapMs, out _gpuTickNs);
            if (_gpuStagesReady) (_gpuSource, _gpuSourceTick, _gpuPlanned, _gpuSubmitted) = TimingSource(_device);
            _gpuBetweenMs = _gpuStagesReady ? GetGPUTimeBetweenPasses(_device) : double.NaN;
        }
        ReadResidentCounts();
        CountPanes();
        if (download && !DebugMotion)
            SaveImage(pngPath);
        if (motionCapture) ReadMotion();
        if (download && DebugMotion) SaveMotion(pngPath);
        EndTrace(HeldFrame ? FrameTrace.Result.Held : _window == null ? FrameTrace.Result.Offscreen
            : shown ? FrameTrace.Result.Presented : FrameTrace.Result.Missed);

        FrameTimings Timings(double submissionMs, double waitMs) => new(submissionMs, waitMs, upload, shadow, color, overlay)
        {
            TransparentMs = transparent, PostProcessMs = post, DepthMs = depthPass, ViewsMs = views,
            AtmosphereMs = atmosphere, MotionMs = motion, OcclusionMs = occlusion, AccumulationMs = accumulation,
            ResolveMs = resolve, SplatsMs = splats
        };
    }

    // Let go of everything a failed frame may have left incomplete, in its panes too.
    private void ReleaseFrame()
    {
        ReleaseStaticCascades();
        ReleaseUploads();
        ReleaseResidents();
        ReleaseClusters();
        foreach (var pane in _panes) pane.ReleaseFrame();
        if (_parent != null) RestartHistory();
    }

    // Matches the shared std140 vertex block. Both passes use the same
    // camera, sun, time and surface so animated geometry casts matching shadows.
    [StructLayout(LayoutKind.Sequential)]
    private struct LitUniforms
    {
        public Matrix4x4 Camera;
        public Lighting Lighting;
        public Vector4 Material;
        public PbrUniforms Pbr;
        public Vector4 PixelToNdc;
        public Vector4 Thin, Scatter, Fiber, Layers;
        public ImpostorUniforms Impostor;
    }

    private static void Push<T>(nint commands, in T value) where T : unmanaged
    {
        var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in value, 1));
        PushGPUVertexUniformData(commands, 0, bytes, (uint)bytes.Length);
    }

    // Frames without local lights never read it. Bind a texture of the same format regardless: another one would
    // need another copy of every lit program, compiled when the first lamp or rain map arrives.
    private GPUTextureSamplerBinding LightData
    {
        get
        {
            var texture = (_activeView?.LightData ?? _lightData).Texture;
            if (texture == 0)
            {
                if (_noLightData == 0)
                    _noLightData = Texture(1, 1, GPUTextureFormat.R32G32B32A32Float, GPUTextureUsageFlags.Sampler);
                texture = _noLightData;
            }
            return new() { Texture = texture, Sampler = _sampler };
        }
    }

    // What every lit program reads, whether it uses it or not.
    private GPUTextureSamplerBinding[] LitTextures =>
    [
        new() { Texture = _atlas, Sampler = _sampler },
        new() { Texture = _shadowMap, Sampler = _sampler },
        new() { Texture = _localAtlas == 0 ? _shadowMap : _localAtlas, Sampler = _sampler },
        new() { Texture = _environment == 0 ? _atlas : _environment,
            Sampler = _environment == 0 ? _sampler : _environmentSampler },
        LightData,
        SceneDepthBinding,
        OcclusionBinding,
        HistoryBinding,
        PreviousDepthBinding
    ];

    private double Elapsed(long start) => ProfileFrames ? Stopwatch.GetElapsedTime(start).TotalMilliseconds : 0;

    private bool _sampleRefraction;

    // Copying keeps a single-sample image of the opaque world for transmissive materials.
    private void Render(nint commands, Scene scene, RenderPass required, bool retainForAlpha = false, bool copy = false,
        bool keepDepth = false)
    {
        bool shadow = required == RenderPass.Shadow, overlay = required == RenderPass.Overlay;
        bool transparent = required == RenderPass.Transparent;
        bool lit = !overlay && scene.Lighting.HasValue;
        var view = shadow ? null : _activeView;
        var sampled = view != null ? view.MultisampleColor : _multisampleColor;
        bool multisample = lit && !shadow && sampled != 0;
        // Keep all samples for depth testing and blending. Resolve only the final world pass.
        bool resolve = multisample && !retainForAlpha;
        var destination = view != null ? view.Color : overlay ? Output : _postColor != 0 ? _postColor : _color;
        // Multisampled worlds resolve into the copy and keep their samples for the transparent pass.
        bool resolveCopy = copy && view == null && multisample;
        var background = view != null ? _activeCamera!.ClearColor ?? scene.ClearColor : scene.ClearColor;
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = multisample ? sampled : destination,
            ResolveTexture = resolve ? destination : resolveCopy ? _refractionColor : 0,
            LoadOp = overlay || transparent || view is { Load: true } ? GPULoadOp.Load : GPULoadOp.Clear,
            StoreOp = resolve ? GPUStoreOp.Resolve : resolveCopy ? GPUStoreOp.ResolveAndStore : GPUStoreOp.Store,
            ClearColor = new FColor { R = background.X, G = background.Y, B = background.Z, A = background.W }
        }];
        var depth = new GPUDepthStencilTargetInfo
        {
            Texture = shadow ? _shadowMap : view != null ? multisample ? view.MultisampleDepth : view.Depth
                : multisample ? _multisampleDepth : overlay ? OutputDepth : _depth,
            ClearDepth = shadow ? 1 : 0,
            // The main opaque pass continues on this frame's prepass depth.
            LoadOp = transparent || view is { Load: true } || _worldDepthReady && required == RenderPass.Color && view == null
                ? GPULoadOp.Load : GPULoadOp.Clear,
            StoreOp = shadow || retainForAlpha || keepDepth ? GPUStoreOp.Store : GPUStoreOp.DontCare,
            StencilLoadOp = GPULoadOp.DontCare,
            StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = shadow
            ? Require(BeginGPURenderPass(commands, nint.Zero, 0, depth))
            : Require(BeginGPURenderPass(commands, colors, 1, depth));
        try
        {
            // Lit programs leave out the features this pass's fragment block turns off.
            // Live reflections draw with the programs that the main camera needs anyway. Ask first, since both fill one block.
            var shared = _liveBit != 0 ? MainUnused(required) : ~UnusedFeatures.None;
            var uniforms = lit && !shadow ? FragmentUniforms(view, required) : default;
            var unused = lit && !shadow ? Unused(MemoryMarshal.Cast<byte, float>(uniforms)) & shared : default;
            _variant = lit && !shadow ? new(unused, MovingSunDepth, Sharp: _sharp) : default;
            var pipeline = Specialized(required switch
            {
                RenderPass.Shadow => _shadowPipeline,
                RenderPass.Transparent => lit ? _litAlphaPipeline : _alphaPipeline,
                _ => lit ? _litPipeline : overlay ? OverlayPipeline : _pipeline
            });
            BindGPUGraphicsPipeline(pass, pipeline);
            if (!shadow)
            {
                var textures = LitTextures;
                BindGPUFragmentSamplers(pass, 0, textures, lit ? LitSamplers : 1u);
                if (lit) PushGPUFragmentUniformData(commands, 0, uniforms, (uint)uniforms.Length);
            }
            // Only the main transparent pass reads the copy. The opaque pass may be writing it.
            _sampleRefraction = transparent && view == null && _refractionColor != 0;
            DrawBatches(commands, pass, scene, required, pipeline);
        }
        finally
        {
            EndGPURenderPass(pass);
            _sampleRefraction = false;
        }
        if (copy && view == null && !multisample)
        {
            var copier = Require(BeginGPUCopyPass(commands));
            var source = new GPUTextureLocation { Texture = destination };
            var target = new GPUTextureLocation { Texture = _refractionColor };
            CopyGPUTextureToTexture(copier, source, target, (uint)RenderWidth, (uint)RenderHeight, 1, false);
            EndGPUCopyPass(copier);
        }
    }

    // Static draws only the casters kept in the static cascade atlas, Moving all others.
    private enum Casters { All, Static, Moving }

    // A light matrix replaces the sun projection for local faces and cascades. The camera
    // depth prepass draws the casters visible in the color pass with the camera matrix, at the
    // lit sample count, into the attachment the opaque pass then continues on.
    private void DrawBatches(nint commands, nint pass, Scene scene, RenderPass required, nint pipeline,
        Matrix4x4? light = null, bool camera = false, Casters casters = Casters.All, int cascade = -1,
        bool late = false, int localTile = -1, int castLayers = LocalLight.AllLayers,
        CutDraw cut = CutDraw.None)
    {
        var active = required == RenderPass.Shadow ? null : _activeCamera;
        var uniforms = new LitUniforms
        {
            Camera = ReversedDepth.Of(active?.ViewProjection ?? scene.ViewProjection),
            Lighting = active?.LightingFor(scene.Lighting.GetValueOrDefault()) ?? scene.Lighting.GetValueOrDefault(),
            PixelToNdc = new(2f / (active?.Target.Width ?? RenderWidth), -2f / (active?.Target.Height ?? RenderHeight), -1, 1)
        };
        bool shadow = required == RenderPass.Shadow;
        bool overlay = required == RenderPass.Overlay;
        bool lit = !overlay && scene.Lighting.HasValue;
        if (light is { } projection)
            uniforms.Lighting = uniforms.Lighting with { LightViewProjection = camera ? ReversedDepth.Of(projection) : projection };
        // Each pass keeps only the instance blocks inside the volume it rasterizes. Clipping drops
        // everything outside it anyway, so the image does not change.
        // Planning looks at the whole scene, since the camera may turn to any of it.
        bool cull = CullInstances && !overlay && !_preparing;
        var volume = shadow && !camera ? uniforms.Lighting.LightViewProjection
            : active?.ViewProjection ?? scene.ViewProjection;
        int residentView = !shadow || camera ? MainView :
            localTile >= 0 ? SunShadows.MaxCascades + localTile : Math.Max(0, cascade);
        uniforms.Material.Y = _worldFormat == FloatColor ? 1 : 0;
        if (!lit) Push(commands, overlay ? ReversedDepth.Of(Matrix4x4.Identity) : uniforms.Camera);
        Surface? previous = null;
        PbrMaterial? previousMaterial = null;
        ShaderMaterial? previousShading = null;
        SurfaceMaps? previousMaps = null;
        nint bound = pipeline;
        Span<GPUBufferBinding> bindings = stackalloc GPUBufferBinding[6];
        ShaderMaterial? boundTextures = null, boundVertexTextures = null;
        bool firstPerson = false, previousData = false;
        Impostor? previousImpostor = null;
        // Debug captures name each draw of the main camera's color passes.
        bool debug = _debug != DebugView.None && lit && !shadow && !camera && active == null && cut == CutDraw.None;
        if (debug) uniforms.Material.W = (float)_debug;
        if (debug && scene.Batches.Count > RenderDebug.MaxDraws + 1)
            throw new InvalidOperationException($"Debug captures support at most {RenderDebug.MaxDraws + 1} draws.");
        // With an atmosphere, depth of field or soft transparent draws the camera depth holds every
        // opaque surface, so fog stops at the ground, the focus blur sees every surface and mist fades
        // where it meets a prop.
        bool fogDepth = (camera || cut == CutDraw.Depth) && RenderGraph.DepthCoversOpaque(scene);
        // The opaque pass of the main camera draws on the depth of its prepass.
        bool continues = lit && required == RenderPass.Color && active == null && _liveBit == 0 && _worldDepthReady;
        bool coversWorld = continues && RenderGraph.SettingsCoverOpaque(scene);
        // Soft edges read the main camera's depth, so camera views draw them hard.
        bool softPass = required == RenderPass.Transparent && _activeView == null;
        float previousSoft = 0;
        int previousLayers = 0;
        UiTexture? boundUi = null;
        // Surface and unlit functions read the camera depth and the opaque copy only in the main
        // transparent pass, where both hold the finished opaque world.
        _surfaceInputs = new Vector4(softPass && _sceneDepth != 0 ? 1 : 0, softPass && _sampleRefraction ? 1 : 0, 0, 0);
        var batches = CollectionsMarshal.AsSpan(scene.Batches);
        // A cascade looks only at the batches that can reach it, and the other passes leave out pure shadow casters.
        var chosen = cascade >= 0 ? _cascadeCasters[cascade] : required != RenderPass.Shadow || camera ? _shownBatches : null;
        int listed = chosen?.Count ?? batches.Length;
        for (int at = 0; at < listed; at++)
        {
            int index = chosen == null ? at : chosen[at];
            ref readonly var batch = ref batches[index];
            if ((camera || cut == CutDraw.Depth || cut == CutDraw.BesideMotion && MotionInDepthPass) && HierarchicalDepthActive
                && (batch.Resident is { Occluder: false }) != late) continue;
            // The camera depth draws a surface that cuts itself on its own. See DrawCutDepth.
            if ((camera || cut != CutDraw.None) && Cuts(batch, lit) != (cut != CutDraw.None)) continue;
            if (cut != CutDraw.None && (batch.Mesh.Surface is Surface.Smoke or Surface.Sky
                || !batch.Mesh.Shading!.State.WritesDepth(RenderPass.Color)
                || cut == CutDraw.Depth && !fogDepth && ((batch.Passes & RenderPass.Shadow) == 0 || batch.Mesh.Surface == Surface.Water))) continue;
            if (fogDepth ? (batch.Passes & RenderPass.Color) == 0
                : (batch.Passes & required) == 0 || camera && (batch.Passes & RenderPass.Color) == 0) continue;
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.IndexCount == 0)
                continue;
            if (_liveBit != 0 && !shadow && LiveSkips(index, batch, required)) continue;
            // Interface meshes draw only in the overlay, with their own program and texture.
            if (mesh.Ui is { } ui)
            {
                if (!overlay) continue;
                if (bound != UiPipeline)
                {
                    BindGPUGraphicsPipeline(pass, UiPipeline);
                    bound = UiPipeline;
                    Push(commands, UiCamera);
                }
                if (!ReferenceEquals(boundUi, ui))
                {
                    BindUi(pass, ui);
                    boundUi = ui;
                }
            }
            else if (boundUi != null)
            {
                // Return to the scene atlas for the basic overlay program.
                ReadOnlySpan<GPUTextureSamplerBinding> atlas = [new() { Texture = _atlas, Sampler = _sampler }];
                BindGPUFragmentSamplers(pass, 0, atlas, 1);
                Push(commands, ReversedDepth.Of(Matrix4x4.Identity));
                boundUi = null;
            }
            if (casters != Casters.All && _batchCached[index] != (casters == Casters.Static))
                continue;
            // So does a local light with a caster mask.
            if (localTile >= 0 && (batch.Layers & castLayers) == 0) continue;
            if (shadow && !camera && cascade < 0 && cull && batch.Resident is { } castersPage && !castersPage.Intersects(volume))
            {
                CulledInstances += instances.Length;
                continue;
            }
            if (shadow && (fogDepth ? mesh.Surface is Surface.Smoke or Surface.Sky
                    : mesh.Surface is Surface.Water or Surface.Smoke or Surface.Sky))
                continue;
            var maps = mesh.Maps;
            // A view never samples the texture it is drawing.
            if (active != null && maps != null && Samples(maps, active.Target)) continue;
            // Surface shaders replace the lit color program. Their shadows use the shared depth program
            // unless a vertex function moves the vertices, which then move in depth too.
            var shading = lit ? mesh.Shading : null;
            var state = shading?.State ?? default;
            // A material that writes no depth stays out of the camera depth, as a transparent draw does.
            if (camera && shading != null && !state.WritesDepth(RenderPass.Color)) continue;
            var indirect = active == null ? ResidentTargetFor(batch, residentView)
                : GpuDrivenViews && _liveBit == 0 ? ResidentTargetFor(batch, _activeResidentView) : null;
            var clusters = batch.Clusters == null ? null : ClustersFor(batch.Clusters,
                active != null || residentView >= SunShadows.MaxCascades || shadow && !camera && cascade < 0 ? ElsewhereView : residentView);
            int runs = batch.Clusters != null ? clusters is { Indices: > 0 } ? 1 : 0
                : indirect == null ? VisibleRuns(batch, volume, scene, cull, active, residentView) : indirect.Empty ? 0 : 1;
            if (runs == 0 && _preparing)
            {
                // Detail for another distance, or a page this view does not see. The program is what counts.
                _runs[0] = (0, instances.Length);
                runs = 1;
            }
            if (runs == 0)
            {
                CulledInstances += instances.Length;
                continue;
            }
            bool moved = shading?.Shader.Vertex != null;
            // The draw takes its data from the transforms.
            if (moved) instances = DataInstances.Of(batch);
            bool data = instances != batch.Instances;
            // Every pass on the main camera's depth agrees on the range. Lights and other cameras have none.
            bool near = _firstPerson && batch.FirstPerson && active == null && !overlay && (!shadow || camera);
            if (active == null && (!shadow || camera)) SetDepthRange(pass, near, ref firstPerson);
            var faces = shading != null && !(shadow && !camera) ? MaterialFaces(batch, state) : GPUCullMode.None;
            bool own = shading != null && (!shadow || moved || camera && OwnPrepass(shading.Shader, state, faces));
            nint wanted = own
                ? SurfacePipeline(shading!.Shader, shadow ? camera ? SurfaceProgram.Prepass : SurfaceProgram.Shadow
                    : required == RenderPass.Transparent ? SurfaceProgram.Transparent : SurfaceProgram.Color, maps != null,
                    state, faces)
                : maps != null ? MappedProgram(required, camera, batch, out maps)
                : mesh.Impostor != null ? camera ? _prepassImpostorPipeline : _impostorPipeline : pipeline;
            if (mesh.Ui != null) wanted = UiPipeline;
            // A lightmap belongs to one bake. Its batch reads the probes of any other.
            bool lightmapped = lit && !shadow && batch.Lightmap is { } applied && applied.Source == scene.BakedLight;
            var ownLight = lit && !shadow ? MaterialFeatures(mesh.Material) : UnusedFeatures.None;
            // The caller's program for plain meshes is already a copy made for this frame.
            nint general = (lightmapped || ownLight != 0) && wanted == pipeline
                ? required == RenderPass.Transparent ? _litAlphaPipeline : _litPipeline : wanted;
            // Cutouts have the same holes in every pass of the camera.
            bool sharp = _sharp && (camera || cut != CutDraw.None) && maps != null;
            bool known = continues && InCameraDepth(batch, state, coversWorld);
            wanted = Specialized(general, lightmapped, depth: shadow, keep: ownLight, sharp: sharp, drawn: known, cut: cut);
            if (wanted != bound)
            {
                BindGPUGraphicsPipeline(pass, wanted);
                bound = wanted;
            }
            if (!ReferenceEquals(maps, previousMaps))
            {
                if (!shadow || maps != null) BindMaterial(pass, maps, shadow);
                boundTextures = null;
                previous = null;
                previousMaps = maps;
            }
            // Programs that draw other meshes reuse the slots after their own, so rebind them for each material.
            if (own && !shadow && !ReferenceEquals(boundTextures, shading))
            {
                BindSurfaceTextures(pass, shading!, maps != null);
                boundTextures = shading;
            }
            else if (!own) boundTextures = null;
            if (moved && !ReferenceEquals(boundVertexTextures, shading))
            {
                BindVertexTextures(pass, shading!);
                boundVertexTextures = shading;
            }
            if (mesh.Impostor != previousImpostor)
            {
                if (mesh.Impostor is { } impostor)
                {
                    BindImpostor(pass, impostor, camera ? 0 : LitSamplers);
                    uniforms.Impostor = impostor.Uniforms;
                    // A surface material binds its own images to the same slots.
                    boundTextures = null;
                }
                previousImpostor = mesh.Impostor;
                previous = null;
            }
            float soft = softPass ? batch.SoftDistance : 0;
            if (lit && (debug || previous != mesh.Surface || previousMaterial != mesh.Material || previousShading != shading ||
                previousSoft != soft || previousLayers != batch.Layers || previousData != data || uniforms.Layers.Y != (near ? 1 : 0) || uniforms.Layers.Z != (batch.ReceiveSunShadow ? 0 : 1)))
            {
                _surfaceInputs.Z = data ? 1 : 0;
                uniforms.Material.Z = debug ? index : 0;
                uniforms.Material.X = maps != null ? shading != null ? SurfaceShader.MappedShaderId : SurfaceMaps.ShaderId
                    : shading != null ? mesh.Surface == Surface.Sky ? SurfaceShader.SkyShaderId : SurfaceShader.ShaderId : mesh.Material.HasValue ? PbrMaterial.ShaderId : (float)mesh.Surface;
                // Shadow cutouts of a shaded mesh also leave out the instance color.
                uniforms.Pbr = maps != null ? maps.Uniforms(mesh.Material!.Value, lit && mesh.Shading != null)
                    : mesh.Material?.Uniforms ?? default;
                uniforms.Thin = mesh.Material is { } thin ? new(thin.Translucency, thin.TranslucencyDepth) : default;
                uniforms.Scatter = mesh.Material?.ScatterUniform ?? default;
                uniforms.Layers = new(batch.Layers, near ? 1 : 0, batch.ReceiveSunShadow ? 0 : 1, _firstPerson ? 1 : 0);
                uniforms.Fiber = mesh.Material?.LayerUniform ?? default;
                // The free fourth transmission component carries the soft distance to every lit program.
                uniforms.Pbr = uniforms.Pbr with { Transmission = uniforms.Pbr.Transmission with { W = soft } };
                // Unlit functions ignore the metallic, roughness and occlusion factors. The first two carry
                // the fog switch and the blend, so fog and soft edges fade added and premultiplied light.
                if (shading is { Shader.Unlit: true } && !shadow)
                    uniforms.Pbr = uniforms.Pbr with
                    {
                        Factors = uniforms.Pbr.Factors with
                        {
                            X = state.Fog ? 1 : 0,
                            Y = state.BlendIn(required) switch { MaterialBlend.Add => 1, MaterialBlend.Premultiplied => 2, _ => 0 }
                        }
                    };
                Push(commands, uniforms);
                if (shading != null && !shadow) PushSurface(commands, shading);
                if (moved) PushVertexSurface(commands, shading!);
                previous = mesh.Surface;
                previousMaterial = mesh.Material;
                previousShading = shading;
                previousSoft = soft;
                previousLayers = batch.Layers;
                previousData = data;
            }
            bindings[0] = batch.Clusters != null ? ClusterVertices : new() { Buffer = VertexBuffer(mesh) };
            bindings[1] = indirect != null ? VisibleInstances(pass, indirect) : PlainInstances(pass, instances);
            if (maps != null) bindings[2] = batch.Clusters != null ? ClusterVertices : new() { Buffer = _buffers[mesh.Uv1!].Handle };
            uint buffers = maps != null ? 3u : 2u;
            // Shaded color programs read Batch.Data, or zeros, as a second vec4 per instance.
            if (own && !shadow)
                bindings[(int)buffers++] = indirect != null && batch.Data != null
                    ? VisibleAttributes(indirect) : new() { Buffer = _buffers[batch.Data ?? _zeroData].Handle };
            if (lightmapped)
            {
                bindings[(int)buffers++] = new() { Buffer = _buffers[batch.Lightmap!.Coordinates].Handle };
                bindings[(int)buffers++] = indirect != null ? VisibleAttributes(indirect) : new() { Buffer = _buffers[batch.Lightmap.Charts].Handle };
            }
            BindGPUVertexBuffers(pass, 0, bindings, buffers);
            if (batch.Clusters != null)
            {
                DrawClusters(pass, clusters);
                continue;
            }
            BindGeometry(pass, mesh, shadow && lit ? DepthIndices(mesh) : mesh.IndexStore);
            if (indirect != null)
            {
                indirect.StaticDraw = casters == Casters.Static;
                var stage = active != null ? FrameStage.Views
                    : cut == CutDraw.BesideMotion && !MotionInDepthPass ? FrameStage.Motion
                    : camera || cut != CutDraw.None ? FrameStage.Depth
                    : shadow ? FrameStage.Shadow : FrameStage.Opaque;
                DrawResident(pass, indirect, stage);
                if (indirect.Blends)
                {
                    // The caller's program for plain meshes is already a copy made for this frame.
                    if (lit && !shadow && general == pipeline) general = _litPipeline;
                    BindGPUGraphicsPipeline(pass, bound = Specialized(general, lightmapped, dissolve: true, depth: shadow, keep: ownLight, sharp: sharp, drawn: known, cut: cut));
                    bindings[1] = VisibleInstances(pass, indirect, dissolving: true);
                    // The compacted attribute is always in the last buffer.
                    if (indirect.HasData && buffers > (maps != null ? 3 : 2)) bindings[(int)buffers - 1].Offset += indirect.FadeOffset * 16;
                    BindGPUVertexBuffers(pass, 0, bindings, buffers);
                    DrawResident(pass, indirect, stage, dissolving: true);
                }
                continue;
            }
            PlanOtherLayout(pass, mesh);
            int drawn = 0;
            for (int run = 0; run < runs; run++)
            {
                var (first, count) = _runs[run];
                DrawGPUIndexedPrimitives(pass, (uint)mesh.IndexCount, (uint)count, 0, 0, (uint)first);
                DrawCalls++;
                drawn += count;
            }
            Triangles += (long)(mesh.IndexCount / 3) * drawn;
            CulledInstances += instances.Length - drawn;
        }
        SetGPUInstanceLayout(pass, GPUInstanceLayout.Full);
        // What draws into this pass next starts with the whole range.
        SetDepthRange(pass, false, ref firstPerson);
    }

    private int VisibleRuns(in Batch batch, in Matrix4x4 volume, Scene scene, bool cull, CameraView? view = null,
        int residentView = MainView)
    {
        int count = batch.Instances.Length;
        _runs[0] = (0, count);
        if (_liveBit != 0 && view != null && LiveTooSmall(batch)) return 0;
        if (batch.Resident is { } page)
        {
            if (!ProfileFrames || view == null || _liveBit != 0) return ResidentRuns(page, volume, scene, view, residentView);
            long start = Stopwatch.GetTimestamp();
            int runs = ResidentRuns(page, volume, scene, view, residentView);
            ViewCullingMs += Elapsed(start);
            return runs;
        }
        if (batch.Shown is { } shown)
        {
            var (eye, lod) = Detail(volume, scene, view, residentView);
            if (!shown.InRange(eye, lod)) return 0;
        }
        if (!cull) return 1;
        // Only the explicit box holds instances displaced by a vertex function.
        if (batch.Bounds is { } bounds) return Geometry.Visible(bounds.Min, bounds.Max, volume) ? 1 : 0;
        if (batch.Mesh.Surface == Surface.Sky) return 1;
        var blocks = InstanceBlocks.Of(batch);
        if (_runs.Length < (blocks.Count + 1) / 2) _runs = new (int, int)[blocks.Count];
        return blocks.Visible(volume, count, _runs);
    }

    private int ResidentRuns(ResidentPage page, in Matrix4x4 volume, Scene scene, CameraView? view, int residentView)
    {
        if (CullInstances && !page.Intersects(volume)) return 0;
        if (_runs.Length < page.MaxRuns) _runs = new (int, int)[page.MaxRuns];
        var (eye, lod) = Detail(volume, scene, view, residentView);
        return page.Visible(volume, eye, CullInstances, _runs, lod, bridge: _liveBit != 0);
    }

    // Shadows and reflection probes use the same world bounds. InstanceBlocks maintains
    // their union when transforms change, even when only a few blocks need updating.
    private static BatchBounds BatchBox(in Batch batch) =>
        batch.Resident?.Bounds ?? batch.Bounds ?? InstanceBlocks.Of(batch).Box;

    // The eye and error budget that select resident detail for one view.
    private (Vector3 Eye, LodProjection Lod) Detail(in Matrix4x4 volume, Scene scene, CameraView? view, int residentView)
    {
        var eye = scene.Lighting.GetValueOrDefault().EyeTime;
        return (view?.Eye ?? new(eye.X, eye.Y, eye.Z), view == null ? ProjectionFor(residentView) : _liveBit != 0 ? _liveLod :
            LodProjection.Create(volume, view.Target.Width, view.Target.Height, scene.LodPixelError));
    }

    // Blit the output to the window's image. Returns false when the window had none: minimized, covered or busy.
    private bool Present(nint commands)
    {
        nint screen;
        uint width, height;
        if (_probeScreen != 0)
        {
            (screen, width, height) = (_probeScreen, _probeWidth, _probeHeight);
            _probeScreen = 0;
        }
        else Check(WaitAndAcquireGPUSwapchainTexture(commands, _surface, out screen, out width, out height));
        if (screen == 0) return false;
        if (_outputFormat != Rgba)
        {
            PresentHdr(commands, screen, width, height);
            return true;
        }
        BlitGPUTexture(commands, new GPUBlitInfo
        {
            Source = new() { Texture = Output, W = (uint)Width, H = (uint)Height },
            Destination = new() { Texture = screen, W = width, H = height },
            LoadOp = GPULoadOp.DontCare,
            Filter = _fixedOutput && (Width > width || Height > height) ? GPUFilter.Linear : GPUFilter.Nearest
        });
        return true;
    }

    private unsafe void SaveImage(string? path)
    {
        nint pixels = Require(MapGPUTransferBuffer(_device, _download, false));
        try
        {
            HdrPixels = null;
            if (_outputFormat == FloatColor)
            {
                var halves = new ReadOnlySpan<Half>((void*)pixels, checked(Width * Height * 4));
                if (KeepPixels) HdrPixels = halves.ToArray();
                byte[] standard = Clip(halves);
                if (KeepPixels) Pixels = standard;
                if (path != null) Png.Save(path, Width, Height, standard);
                return;
            }
            if (KeepPixels) Pixels = CopyDownload(pixels);
            if (path is null) return;
            Png.Save(path, Width, Height, new ReadOnlySpan<byte>((void*)pixels, checked(Width * Height * 4)));
        }
        finally { UnmapGPUTransferBuffer(_device, _download); }
    }

    private static void Check(bool ok, [CallerArgumentExpression(nameof(ok))] string call = "")
    {
        if (!ok)
            throw new InvalidOperationException($"WebGPU {call.Split('(')[0]} failed: {GetError()}");
    }

    private static nint Require(nint handle, [CallerArgumentExpression(nameof(handle))] string call = "")
    {
        Check(handle != 0, call);
        return handle;
    }

    /// <summary>Release platform state, such as input capture, before the device goes.</summary>
    protected virtual void ReleasePlatform() { }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ReleasePlatform();
        foreach (var pane in _panes) pane.Dispose();
        _panes.Clear();
        if (_device != 0)
        {
            // A pane goes while the window plays on.
            if (_parent == null) WaitForGPUIdle(_device);
            if (_claimed) ReleaseWindowFromGPUDevice(_device, _surface);
            if (_download != 0) ReleaseGPUTransferBuffer(_device, _download);
            ReleaseUploads(closing: true);
            ReleaseUi(pipeline: true);
            ReleaseSkins(pipeline: true);
            ReleaseLiveLight(pipelines: true);
            ReleaseClusters();
            ReleaseResidents();
            ReleaseLighting();
            ReleaseTarget(_postColor);
            ReleaseTarget(_refractionColor);
            _motionActive = false;
            ReleaseTemporal(pipelines: true);
            ReleaseBloom(pipeline: true);
            ReleaseFlares(pipeline: true);
            ReleaseReflections();
            ReleaseEffects(pipeline: true);
            ReleaseViews();
            ReleaseLiveReflections(pipelines: true);
            ReleaseScreens();
            ReleaseAccumulation();
            ReleaseSplats(pipelines: true);
            ReleaseDebugShapes(pipeline: true);
            ReleaseCanvas(pipelines: true);
            ReleasePicture(pipelines: true);
            if (_postPipeline != 0) ReleasePipeline(_postPipeline);
            if (_alphaPipeline != 0) ReleasePipeline(_alphaPipeline);
            if (_pipeline != 0) ReleasePipeline(_pipeline);
            ReleaseDepthResolve();
            if (_parent == null) ReleasePrograms();
            if (_sampler != 0) ReleaseGPUSampler(_device, _sampler);
            ReleaseOutput();
            if (_depth != 0) ReleaseTarget(_depth);
            if (_color != 0) ReleaseTarget(_color);
            ReleaseSpareTargets(0);
            if (_parent == null) DestroyGPUDevice(_device);
        }
        _window?.Dispose();
        GC.SuppressFinalize(this);
    }
}
