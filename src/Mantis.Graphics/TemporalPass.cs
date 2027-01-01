using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;
using Surface = Mantis.Rendering.Surface;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly TemporalHistory _temporal = new();
    // Motion vectors with their own depth, and two history images in the world format that swap each frame.
    private nint _motion, _previousMotion, _motionDepth, _motionPipeline, _mappedMotionPipeline, _farMotionPipeline, _temporalPipeline;
    private nint _impostorMotionPipeline;
    private readonly nint[] _motionCulled = new nint[3];
    private GPUTextureFormat _temporalFormat;
    private readonly nint[] _history = new nint[2];
    // The fastest motion in each tile of the render size, which lets still areas skip a search. taa.frag has the same size.
    private const int MotionTile = 32;
    private nint _motionTiles;
    private (int Width, int Height, int OutputWidth, int OutputHeight, GPUTextureFormat Format) _historyShape;
    /// <summary>Resolve jittered samples into output-resolution history when the world is scaled.
    /// Requires temporal AA. Effects that need matching depth or exposure targets use the spatial fallback.
    /// A scene asks for the same with <see cref="TemporalAntialiasing.Upscale"/>.</summary>
    public bool TemporalUpscaling { get; set; }
    /// <summary>Whether the last frame reconstructed directly at output resolution.</summary>
    public bool TemporalUpscalingActive { get; private set; }
    private bool _reconstruct;
    private bool Upscales(Scene scene) => Scaled && Reconstructs(scene);
    private bool Reconstructs(Scene scene) => scene.Lighting.HasValue && scene.Temporal is { } temporal && (TemporalUpscaling || temporal.Upscale) &&
        scene.AutoExposure == null && scene.DepthOfField == null;
    // Last frame's motion and history at the old render size, until StretchTemporal copies them to the new one.
    private nint _oldMotion, _oldHistory;
    private int _historyIndex;
    // Motion vectors run for temporal anti-aliasing or motion blur. Only anti-aliasing keeps a history.
    private bool _freshHistory, _motionActive, _temporalActive;
    // Contents of vertex and instance buffers before this frame's upload replaced them in place.
    private readonly Dictionary<object, (nint Handle, ulong Revision)> _previousBuffers = [];
    private readonly HashSet<object> _changedThisFrame = [];

    /// <summary>Temporal anti-aliasing state: off, active, or fallback when the targets could not be allocated.</summary>
    public string TemporalStatus { get; private set; } = "off";
    /// <summary>Frames blended since the last history reset. Zero on a reset frame and when TAA is off.</summary>
    public int TemporalFrame => _temporalActive ? _temporal.Frame : 0;
    /// <summary>History resets since the host started, and the reason for the most recent one.</summary>
    public int TemporalResets => _temporal.Resets;
    public string? TemporalResetReason => _temporal.LastReason;
    /// <summary>The last frame's sample offset from the pixel center, in pixels.</summary>
    public Vector2 TemporalJitter => _temporalActive ? _temporal.Jitter : Vector2.Zero;

    /// <summary>
    /// Start a new temporal history and jump automatic exposure to its metered value and live light to its settled one on the next
    /// frame, for example after a replay seek. Camera cuts use <see cref="Scene.CameraShot"/>
    /// instead. Resizes reset the history automatically.
    /// </summary>
    public void ResetHistory()
    {
        RestartHistory();
        foreach (var pane in _panes) pane.RestartHistory();
    }

    private void RestartHistory()
    {
        _temporal.Invalidate();
        _reflections.Invalidate();
        _exposureHistory.Invalidate();
        _livePlan.Reset();
        RestartLiveReflections();
    }

    /// <summary>
    /// Download each frame's motion vectors into <see cref="MotionVectors"/>. For tests. Waits for the GPU,
    /// so the browser ignores it: read <see cref="MotionTarget"/> there.
    /// </summary>
    public bool CaptureMotion { get; set; }
    /// <summary>
    /// The last captured motion vectors, four floats per pixel, top row first: motion in normalized
    /// device coordinates since the previous frame, window depth, then 1 for a covered pixel with a
    /// history and 0.5 for one without. The background moves with the camera's rotation at depth 1. It is
    /// all zero but for the depth under an orthographic camera. Null without a capture.
    /// </summary>
    public float[]? MotionVectors { get; private set; }
    /// <summary>
    /// The last frame's motion vector target, RGBA16F in the layout of <see cref="MotionVectors"/>, or 0
    /// without motion. For browser tests, which cannot wait for <see cref="CaptureMotion"/> and read it themselves.
    /// </summary>
    public nint MotionTarget => _motionActive ? _motion : 0;
    private nint _motionDownload;
    private int _motionDownloadBytes;

    private bool DownloadMotion(nint commands)
    {
        // The browser cannot wait for a download. Pages read MotionTarget themselves.
        if (!CaptureMotion && !DebugMotion || _motion == 0 || OperatingSystem.IsBrowser())
        {
            MotionVectors = null;
            return false;
        }
        int bytes = checked(RenderWidth * RenderHeight * 8);
        if (_motionDownloadBytes != bytes)
        {
            if (_motionDownload != 0) ReleaseGPUTransferBuffer(_device, _motionDownload);
            _motionDownload = Transfer(bytes, GPUTransferBufferUsage.Download);
            _motionDownloadBytes = bytes;
        }
        var pass = Require(BeginGPUCopyPass(commands));
        DownloadFromGPUTexture(pass, Region(_motion, RenderWidth, RenderHeight),
            new GPUTextureTransferInfo { TransferBuffer = _motionDownload });
        EndGPUCopyPass(pass);
        return true;
    }

    private unsafe void ReadMotion()
    {
        nint mapped = Require(MapGPUTransferBuffer(_device, _motionDownload, false));
        try
        {
            var halves = new ReadOnlySpan<Half>((void*)mapped, RenderWidth * RenderHeight * 4);
            var values = new float[halves.Length];
            for (int i = 0; i < values.Length; i++) values[i] = (float)halves[i];
            MotionVectors = values;
        }
        finally { UnmapGPUTransferBuffer(_device, _motionDownload); }
    }

    private long TemporalBytes => (_motion != 0 ? 16L * RenderWidth * RenderHeight : 0)
        + (_motionDepth != 0 ? 4L * RenderWidth * RenderHeight : 0)
        + (_history[0] != 0 ? 2L * _historyShape.OutputWidth * _historyShape.OutputHeight * (_historyShape.Format == FloatColor ? 8 : 4) : 0)
        + (_motionTiles != 0 ? (long)Blocks(RenderWidth, MotionTile) * Blocks(RenderHeight, MotionTile) * (_historyShape.Format == FloatColor ? 8 : 4) : 0);

    // Jitter the camera for every pass of this frame. Returns the unjittered matrix to restore.
    private Matrix4x4? BeginTemporal(RenderPlan plan, Scene scene)
    {
        _motionActive = plan.Has(FrameStage.Motion);
        _temporalActive = _motionActive && scene.Temporal.HasValue;
        TemporalUpscalingActive = false;
        _reconstruct = _temporalActive && Upscales(scene);
        if (!_motionActive)
        {
            _temporal.Stop();
            ReleaseTemporal();
            return null;
        }
        var unjittered = scene.ViewProjection;
        // Multisampling already covers the pixel. Narrower jitter keeps edges from spreading over two pixels.
        // Motion blur alone does not jitter.
        scene.ViewProjection = _temporal.Begin(scene, RenderWidth, RenderHeight, scene.HdrExposure.HasValue ? 1 : 0,
            !_temporalActive ? 0 : _multisample && LitSamples > 1 ? .5f : 1, _keepHistory);
        return unjittered;
    }

    private void PrepareTemporal()
    {
        if (!_motionActive) return;
        int w = _reconstruct ? Width : RenderWidth, h = _reconstruct ? Height : RenderHeight;
        var shape = (RenderWidth, RenderHeight, w, h, _worldFormat);
        _freshHistory = false;
        try
        {
            if (_motion != 0 && _historyShape == shape && (_history[0] != 0) == _temporalActive)
            {
                // A later frame can require separate motion without invalidating camera history.
                if (!MotionInDepthPass && _motionDepth == 0)
                    _motionDepth = Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget);
                return;
            }
            bool stretch = _keepHistory && _temporalActive && !_temporal.Reset && _motion != 0 && _history[0] != 0
                && _historyShape.Format == _worldFormat;
            if (stretch)
            {
                (_oldMotion, _oldHistory) = (_motion, _history[_historyIndex]);
                _motion = _history[_historyIndex] = 0;
            }
            ReleaseTemporal(pipelines: false, keepOld: stretch);
            // The resolve writes the world format. Turning HDR on or off after temporal frames needs a new one.
            if (_temporalPipeline != 0 && _temporalFormat != _worldFormat)
            {
                ReleasePipeline(_temporalPipeline);
                _temporalPipeline = 0;
            }
            _motionPipeline = _motionPipeline != 0 ? _motionPipeline : CreateMotionPipeline(false);
            _mappedMotionPipeline = _mappedMotionPipeline != 0 ? _mappedMotionPipeline : CreateMotionPipeline(true);
            _farMotionPipeline = _farMotionPipeline != 0 ? _farMotionPipeline : CreateFarMotionPipeline();
            _temporalPipeline = _temporalPipeline != 0 ? _temporalPipeline
                : CreatePipeline("taa", 5, post: true, format: _temporalFormat = _worldFormat);
            _linearSampler = _linearSampler != 0 ? _linearSampler : LinearSampler();
            _motion = Target(RenderWidth, RenderHeight, FloatColor, SampledColor);
            _previousMotion = Target(RenderWidth, RenderHeight, FloatColor, SampledColor);
            if (!MotionInDepthPass)
                _motionDepth = Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget);
            if (_temporalActive)
            {
                _history[0] = Target(w, h, _worldFormat, SampledColor);
                _history[1] = Target(w, h, _worldFormat, SampledColor);
                _motionTiles = Target(Blocks(RenderWidth, MotionTile), Blocks(RenderHeight, MotionTile), _worldFormat, SampledColor);
            }
            _historyShape = shape;
            _freshHistory = !stretch;
            TemporalStatus = _temporalActive ? "active" : "off";
        }
        catch (InvalidOperationException)
        {
            // Anti-aliasing is optional. Draw the frame without it rather than failing.
            ReleaseTemporal(pipelines: false);
            TemporalStatus = _temporalActive ? "fallback" : "off";
        }
    }

    // Bring last frame's motion and history to a new render size, before any stage reads or replaces them.
    private void StretchTemporal(nint commands)
    {
        if (_oldHistory == 0) return;
        Stretch(_oldMotion, _motion, RenderWidth, RenderHeight, GPUFilter.Nearest);
        Stretch(_oldHistory, _history[_historyIndex], _historyShape.OutputWidth, _historyShape.OutputHeight, GPUFilter.Linear);
        ReleaseOldTemporal();

        void Stretch(nint source, nint target, int width, int height, GPUFilter filter) => BlitGPUTexture(commands, new GPUBlitInfo
        {
            Source = new() { Texture = source },
            Destination = new() { Texture = target, W = (uint)width, H = (uint)height },
            LoadOp = GPULoadOp.DontCare,
            Filter = filter
        });
    }

    private void ReleaseOldTemporal()
    {
        ReleaseTarget(_oldMotion);
        ReleaseTarget(_oldHistory);
        _oldMotion = _oldHistory = 0;
    }

    private nint LinearSampler() => Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
    {
        MinFilter = GPUFilter.Linear,
        MagFilter = GPUFilter.Linear,
        AddressModeU = GPUSamplerAddressMode.ClampToEdge,
        AddressModeV = GPUSamplerAddressMode.ClampToEdge,
        AddressModeW = GPUSamplerAddressMode.ClampToEdge
    }));

    // A resize keeps the pipelines and the previous buffers. Turning TAA off or disposing drops them.
    private void ReleaseTemporal(bool pipelines = false, bool keepOld = false)
    {
        if (!keepOld) ReleaseOldTemporal();
        ReleaseTarget(_motion);
        ReleaseTarget(_previousMotion);
        ReleaseTarget(_motionDepth);
        ReleaseTarget(_history[0]);
        ReleaseTarget(_history[1]);
        ReleaseTarget(_motionTiles);
        _motion = _previousMotion = _motionDepth = _motionTiles = _history[0] = _history[1] = 0;
        _historyShape = default;
        if (!_motionActive || pipelines)
        {
            ReleasePreviousBuffers();
            TemporalStatus = "off";
        }
        if (!pipelines) return;
        if (_motionPipeline != 0) ReleasePipeline(_motionPipeline);
        ReleaseCulled(_motionCulled);
        if (_mappedMotionPipeline != 0) ReleasePipeline(_mappedMotionPipeline);
        if (_farMotionPipeline != 0) ReleasePipeline(_farMotionPipeline);
        if (_temporalPipeline != 0) ReleasePipeline(_temporalPipeline);
        if (_impostorMotionPipeline != 0) ReleasePipeline(_impostorMotionPipeline);
        _impostorMotionPipeline = _motionPipeline = _mappedMotionPipeline = _farMotionPipeline = _temporalPipeline = 0;
    }

    private void ReleasePreviousBuffers()
    {
        if (_motionDownload != 0) ReleaseGPUTransferBuffer(_device, _motionDownload);
        _motionDownload = 0;
        _motionDownloadBytes = 0;
        foreach (var pose in _previousBuffers.Values) ReleaseGPUBuffer(_device, pose.Handle);
        _previousBuffers.Clear();
        _changedThisFrame.Clear();
    }

    // Before a changed vertex or instance array replaces its buffer, set the old contents aside.
    // The motion pass reads them as the previous frame's positions.
    // The buffers swap roles. A sparse upload must catch up from the destination's own revision,
    // typically two uploads ago. Revision zero denotes a fresh buffer that needs every instance.
    private (nint Handle, ulong Revision) KeepPrevious(object source, in GeometryUpload existing)
    {
        if (!KeepsPose(source)) return (existing.Handle, existing.Revision);
        // Another pane may still have it as the current pose.
        if (_previousBuffers.TryGetValue(source, out var other) && !Exclusive(source, other.Handle))
        {
            ReleaseGPUBuffer(_device, other.Handle);
            other = default;
        }
        if (other.Handle == 0)
            other.Handle = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Size = (uint)existing.Bytes, Usage = UsageOf(source) }));
        _previousBuffers[source] = (existing.Handle, existing.Revision);
        _changedThisFrame.Add(source);
        return other;
    }

    // The old contents are only the previous frame's data on the frame that changed the array.
    private void EndPreviousBuffers()
    {
        List<object>? stale = null;
        foreach (var (array, pose) in _previousBuffers)
            if (!_buffers.ContainsKey(array))
            {
                ReleaseGPUBuffer(_device, pose.Handle);
                (stale ??= []).Add(array);
            }
        if (stale != null) foreach (var array in stale) _previousBuffers.Remove(array);
    }

    private nint PreviousBuffer(object current, object? replaced)
    {
        // A new history has no previous frame. The old contents belong to the shot before it, and the next frame would
        // compare its own motion with a jump between the two.
        if (_temporal.Reset) return _buffers[current].Handle;
        if (replaced != null && !ReferenceEquals(replaced, current) && _buffers.TryGetValue(replaced, out var old))
            return old.Handle;
        if (_changedThisFrame.Contains(current) && _previousBuffers.TryGetValue(current, out var copy)) return copy.Handle;
        return _buffers[current].Handle;
    }

    private nint CreateMotionPipeline(bool mapped, string? vertexCode = null, string? surface = null, bool impostor = false,
        GPUCullMode cull = GPUCullMode.None)
    {
        string program = impostor ? "impostormotion" : mapped ? "motionmapped" : "motion";
        return Pooled(new(program, VertexCode: vertexCode, Cull: cull), () => BuildMotionPipeline(program, mapped, vertexCode, surface, impostor, cull));
    }

    private nint BuildMotionPipeline(string program, bool mapped, string? vertexCode, string? surface, bool impostor,
        GPUCullMode cull, ShaderVariant variant = default)
    {
        var vertex = vertexCode == null ? Shader($"{program}.vert", GPUShaderStage.Vertex, variant: variant)
            : VertexFunction(vertexCode, variant.Dissolve);
        nint fragment = 0;
        try
        {
            fragment = Shader($"{program}.frag", GPUShaderStage.Fragment, impostor ? 2u : mapped ? 1u : 0u, variant: variant);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName(program, surface, GPUSampleCount.SampleCount1, null, cull: cull, features: FeatureNames(variant)),
                AtFirstDraw = variant != default,
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new()
                {
                    CullMode = cull, EnableDepthClip = true, FrontFace = GPUFrontFace.CounterClockwise
                },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new()
                {
                    EnableDepthTest = true, EnableDepthWrite = variant.Cut == CutDraw.None,
                    CompareOp = variant.Cut == CutDraw.None ? GPUCompareOp.GreaterOrEqual : GPUCompareOp.Equal
                },
                TargetInfo = new() { HasDepthStencilTarget = true, DepthStencilFormat = Depth },
                FirstLayout = WorldLayout
            };
            uint vertexPitch = (uint)Unsafe.SizeOf<Vertex>(), instancePitch = (uint)Unsafe.SizeOf<Instance>();
            GPUVertexBufferDescription[] buffers =
            [
                new() { Slot = 0, Pitch = vertexPitch, InputRate = GPUVertexInputRate.Vertex },
                new() { Slot = 1, Pitch = instancePitch, InputRate = GPUVertexInputRate.Instance },
                new() { Slot = 2, Pitch = vertexPitch, InputRate = GPUVertexInputRate.Vertex },
                new() { Slot = 3, Pitch = instancePitch, InputRate = GPUVertexInputRate.Instance }
            ];
            GPUVertexAttribute[] attributes =
            [
                Attribute(0, 0, 0, GPUVertexElementFormat.Float3),
                Attribute(1, 0, 12, GPUVertexElementFormat.Float3),
                Attribute(2, 0, 24), Attribute(3, 0, 40, GPUVertexElementFormat.Float2),
                Attribute(4, 1, 0), Attribute(5, 1, 16), Attribute(6, 1, 32), Attribute(7, 1, 48),
                Attribute(8, 1, 64),
                Attribute(9, 2, 0, GPUVertexElementFormat.Float3),
                Attribute(10, 3, 0), Attribute(11, 3, 16), Attribute(12, 3, 32), Attribute(13, 3, 48)
            ];
            if (mapped)
            {
                buffers = [.. buffers, new() { Slot = 4, Pitch = 8, InputRate = GPUVertexInputRate.Vertex }];
                attributes = [.. attributes, Attribute(14, 4, 0, GPUVertexElementFormat.Float2)];
            }
            // A vertex function also reads the previous instance color.
            if (vertexCode != null) attributes = [.. attributes, Attribute(15, 3, 64)];
            ReadOnlySpan<GPUColorTargetDescription> targets = [new() { Format = FloatColor }];
            nint pipeline = Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, targets));
            if (variant == default)
                RegisterSpecializable(pipeline, copy => BuildMotionPipeline(program, mapped, vertexCode, surface, impostor, cull, copy));
            return pipeline;
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    // The background's motion, tested against the far plane and never written to depth.
    private nint CreateFarMotionPipeline() => Pooled(new("farmotion"), BuildFarMotionPipeline);

    private nint BuildFarMotionPipeline()
    {
        var vertex = Shader("farmotion.vert", GPUShaderStage.Vertex);
        nint fragment = 0;
        try
        {
            fragment = Shader("motion.frag", GPUShaderStage.Fragment);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = "farmotion",
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = true, CompareOp = GPUCompareOp.GreaterOrEqual },
                TargetInfo = new() { HasDepthStencilTarget = true, DepthStencilFormat = Depth }
            };
            ReadOnlySpan<GPUColorTargetDescription> targets = [new() { Format = FloatColor }];
            return Require(CreateGPUGraphicsPipeline(_device, info, [], [], targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    // Matches the Motion block in motion.vert.
    [StructLayout(LayoutKind.Sequential)]
    private struct MotionUniforms
    {
        public Matrix4x4 Current, Previous;
        public Vector4 JitterTime, Material, PbrBase, PbrRegion, Eye, PreviousEye;
        public Matrix4x4 RasterProjection;
        public ImpostorUniforms Impostor;
    }

    // Return the maps the motion program actually needs, independently of the mesh's material ID.
    private nint MotionProgram(in Batch batch, bool lit, out SurfaceMaps? maps)
    {
        var mesh = batch.Mesh;
        maps = mesh.Maps;
        if (mesh.Shading is { } shading)
        {
            var faces = lit ? MaterialFaces(batch, shading.State) : GPUCullMode.None;
            if (shading.Shader.Vertex != null || faces != GPUCullMode.None)
                return SurfacePipeline(shading.Shader, SurfaceProgram.Motion, maps != null, cull: faces);
        }
        if (maps != null)
        {
            var cull = FacesOf(batch, maps);
            if (!PlainCoverage(mesh, maps, cull)) return _mappedMotionPipeline;
            maps = null;
            if (cull == GPUCullMode.None) return _motionPipeline;
            ref nint handle = ref _motionCulled[(int)cull];
            if (handle == 0) handle = CreateMotionPipeline(false, cull: cull);
            return handle;
        }
        if (mesh.Impostor == null) return _motionPipeline;
        if (_impostorMotionPipeline == 0) _impostorMotionPipeline = CreateMotionPipeline(false, impostor: true);
        return _impostorMotionPipeline;
    }

    // Write velocity for the main camera. With a shared prepass, late Hi-Z survivors
    // load both attachments and keep the same current/previous frame pair.
    private void DrawMotion(nint commands, Scene scene, bool late = false)
    {
        if (_motion == 0) return;
        // Keep the previous frame's vectors for the resolve.
        if (!late) (_motion, _previousMotion) = (_previousMotion, _motion);
        var load = late ? GPULoadOp.Load : GPULoadOp.Clear;
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = _motion, LoadOp = load, StoreOp = GPUStoreOp.Store,
            ClearColor = new FColor { R = 0, G = 0, B = 0, A = 0 }
        }];
        var depth = new GPUDepthStencilTargetInfo
        {
            Texture = MotionInDepthPass ? WorldDepth : _motionDepth, ClearDepth = 0, LoadOp = load,
            StoreOp = MotionInDepthPass ? GPUStoreOp.Store : GPUStoreOp.DontCare,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, colors, 1, depth));
        try
        {
            var uniforms = new MotionUniforms
            {
                Current = ReversedDepth.Of(_temporal.Current),
                Previous = ReversedDepth.Of(_temporal.Previous),
                JitterTime = new(_temporal.JitterNdc, _temporal.CurrentTime, _temporal.PreviousTime),
                Eye = new(_temporal.CurrentEye, 0),
                PreviousEye = new(_temporal.PreviousEye, 0),
                RasterProjection = ReversedDepth.Of(scene.ViewProjection)
            };
            // Whatever no surface below covers, such as a sky that skips depth, moves with the camera's rotation.
            if (!late && TemporalAntialiasing.FarReprojection(_temporal.Current, _temporal.Previous) is { } far)
            {
                BindGPUGraphicsPipeline(pass, _farMotionPipeline);
                Push(commands, far);
                DrawGPUPrimitives(pass, 3, 1, 0, 0);
                DrawCalls++;
                Triangles++;
            }
            DrawCutDepth(commands, pass, scene, CutDraw.BesideMotion, late);
            nint bound = 0;
            bool firstPerson = false;
            Span<GPUBufferBinding> bindings = stackalloc GPUBufferBinding[5];
            var replaced = _temporal.ReplacedInstances;
            for (int i = 0; i < scene.Batches.Count; i++)
            {
                ref readonly var batch = ref CollectionsMarshal.AsSpan(scene.Batches)[i];
                var (mesh, instances) = batch;
                if ((batch.Passes & RenderPass.Color) == 0 || instances.Length == 0 || mesh.IndexCount == 0
                    || mesh.Surface is Surface.Smoke or Surface.Sky) continue;
                if (MotionInDepthPass && HierarchicalDepthActive && (batch.Resident is { Occluder: false }) != late) continue;
                // Blended shader materials and those that skip depth leave the vectors of the world behind them.
                if (mesh.Shading is { } material && !material.State.WritesDepth(RenderPass.Color)) continue;
                instances = DataInstances.Of(batch);
                var indirect = ResidentTargetFor(batch);
                var clusters = batch.Clusters == null ? null : ClustersFor(batch.Clusters, MainView);
                int runs = batch.Clusters != null ? clusters is { Indices: > 0 } || _preparing ? 1 : 0 : indirect == null ? VisibleRuns(batch, scene.ViewProjection, scene, CullInstances) : indirect.Empty && !_preparing ? 0 : 1;
                if (runs == 0)
                {
                    CulledInstances += instances.Length;
                    continue;
                }
                var moved = mesh.Shading?.Shader.Vertex != null ? mesh.Shading : null;
                nint wanted = MotionProgram(batch, scene.Lighting.HasValue, out var maps);
                nint general = wanted;
                bool cuts = Cuts(batch, scene.Lighting.HasValue);
                var cut = cuts ? CutDraw.Motion : CutDraw.None;
                bool sharp = _sharp && maps != null;
                if (cuts || sharp) wanted = Specialized(general, depth: true, sharp: sharp, cut: cut);
                if (wanted != bound)
                {
                    BindGPUGraphicsPipeline(pass, wanted);
                    bound = wanted;
                }
                SetDepthRange(pass, _firstPerson && batch.FirstPerson, ref firstPerson);
                if (maps != null) BindMaterial(pass, maps, true);
                uniforms.Material = new(mesh.Maps != null ? SurfaceMaps.ShaderId
                    : mesh.Material.HasValue && mesh.Surface != Surface.Sky ? PbrMaterial.ShaderId : (float)mesh.Surface,
                    mesh.Maps != null ? 1 : 0, MotionInDepthPass || cuts ? 1 : 0, 0);
                if (maps != null)
                {
                    var pbr = maps.Uniforms(mesh.Material!.Value, mesh.Shading != null);
                    (uniforms.PbrBase, uniforms.PbrRegion) = (pbr.BaseColor, pbr.Region);
                }
                if (mesh.Impostor is { } impostor)
                {
                    BindImpostor(pass, impostor, 0);
                    uniforms.Impostor = impostor.Uniforms;
                }
                Push(commands, uniforms);
                if (moved != null)
                {
                    _surfaceInputs.Z = instances != batch.Instances ? 1 : 0;
                    PushVertexSurface(commands, moved);
                    BindVertexTextures(pass, moved);
                }
                bindings[0] = batch.Clusters != null ? ClusterVertices : new() { Buffer = VertexBuffer(mesh) };
                bindings[1] = indirect != null ? VisibleInstances(pass, indirect) : PlainInstances(pass, instances);
                bindings[2] = batch.Clusters != null ? bindings[0] : new() { Buffer = PreviousVertexBuffer(mesh) };
                // Resident pages are immutable and their visible transforms can be reordered.
                // Direct draws can animate the data packed into a static transform's last row.
                bindings[3] = batch.StaticTransforms && (indirect != null || instances == batch.Instances) ? bindings[1]
                    : new() { Buffer = PreviousBuffer(instances, i < replaced.Count ? replaced[i] : null) };
                if (maps != null) bindings[4] = batch.Clusters != null ? bindings[0] : new() { Buffer = _buffers[mesh.Uv1!].Handle };
                BindGPUVertexBuffers(pass, 0, bindings, maps != null ? 5u : 4u);
                if (batch.Clusters != null)
                {
                    DrawClusters(pass, clusters);
                    continue;
                }
                BindGeometry(pass, mesh, scene.Lighting.HasValue ? DepthIndices(mesh) : mesh.IndexStore);
                if (indirect != null)
                {
                    var stage = MotionInDepthPass ? FrameStage.Depth : FrameStage.Motion;
                    DrawResident(pass, indirect, stage);
                    if (indirect.Blends)
                    {
                        BindGPUGraphicsPipeline(pass, bound = Specialized(general, dissolve: true, depth: true, sharp: sharp, cut: cut));
                        bindings[3] = bindings[1] = VisibleInstances(pass, indirect, dissolving: true);
                        BindGPUVertexBuffers(pass, 0, bindings, maps != null ? 5u : 4u);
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
                    drawn += count;
                    DrawCalls++;
                }
                Triangles += (long)(mesh.IndexCount / 3) * drawn;
                CulledInstances += instances.Length - drawn;
            }
        }
        finally { EndGPURenderPass(pass); }
    }

    // Blend the resolved world with the reprojected history. Returns the image the post pass grades.
    private nint ResolveTemporal(nint commands, Scene scene, float exposure)
    {
        if (_motion == 0 || _postColor == 0 || _history[0] == 0) return _postColor;
        nint previous = _history[_historyIndex], next = _history[_historyIndex ^ 1];
        _historyIndex ^= 1;
        bool reset = _temporal.Reset || _freshHistory;
        // The path that builds a larger picture has a search of its own.
        if (!reset && !_reconstruct)
        {
            // Under a moving camera hardly any pixel searches, so finding the few still tiles costs more than it saves.
            // Tiles that all claim motion leave out no search, and the picture stays the same.
            if (TemporalAntialiasing.CameraMoves(_temporal.Current, _temporal.Previous, RenderWidth, RenderHeight)) FillMotionTiles(commands);
            else TemporalStep(commands, _motionTiles, _postColor, _postColor, new(new(0, 1, 0, 2), Vector4.Zero));
        }
        var temporal = scene.Temporal.GetValueOrDefault();
        var jitter = _temporal.Jitter;
        TemporalStep(commands, next, previous, _motionTiles, new(new(temporal.Feedback, exposure > 0 ? exposure : 1, reset ? 1 : 0, _reconstruct ? 1 : 0),
            new(jitter.X, -jitter.Y, temporal.Reactive ? 1 : 0, 0)));
        return next;
    }

    private void FillMotionTiles(nint commands)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = _motionTiles, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store,
            ClearColor = new FColor { R = 1, G = 1, B = 0, A = 1 }
        }];
        EndGPURenderPass(Require(BeginGPURenderPass(commands, colors, 1, nint.Zero)));
    }

    // Draw the motion tiles or the resolve. Both are one program, so the tiles cost no pipeline of their own.
    private void TemporalStep(nint commands, nint target, nint history, nint tiles, PostUniforms uniforms)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = target, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _temporalPipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                new() { Texture = _postColor, Sampler = _sampler },
                new() { Texture = history, Sampler = _linearSampler },
                new() { Texture = _motion, Sampler = _sampler },
                new() { Texture = _previousMotion, Sampler = _sampler },
                new() { Texture = tiles, Sampler = _sampler }
            ];
            BindGPUFragmentSamplers(pass, 0, textures, 5);
            Push(commands, uniforms);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }
}
