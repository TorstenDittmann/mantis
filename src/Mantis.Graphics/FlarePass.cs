using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Scene.LensFlares. Flares add to the glow that the last pass puts over the world, after temporal anti-aliasing, so they
// leave no trails and its history never sees them. A pass over a few pixels first finds how much of each light the camera
// depth covers. Scenes without flares compile, allocate and record nothing here.
public partial class GpuHost
{
    // Share of the last frame's cover that stays while temporal anti-aliasing moves the camera.
    private const float KeptCover = .9f;
    private nint _flarePipeline, _coverPipeline, _flareBuffer, _flareColor, _flareCover, _lastFlareCover;
    private readonly FlareInstance[] _flares = new FlareInstance[LensFlares.Limit * LensFlares.ElementLimit];
    private readonly Vector4[] _flareSources = new Vector4[LensFlares.Limit], _lastFlareSources = new Vector4[LensFlares.Limit];
    private int _flareCount, _lastFlareLights;

    /// <summary>Parts of lens flares that the most recent frame drew.</summary>
    public int FlareElements => _flareCount;

    // Match the Frame blocks in flare.vert.wgsl and flarecover.frag.wgsl.
    [StructLayout(LayoutKind.Sequential)]
    private struct FlareFrame
    {
        public Matrix4x4 ViewProjection;
        public Vector4 Picture;
    }

    [InlineArray(LensFlares.Limit)]
    private struct FlareLights
    {
        private Vector4 _first;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CoverFrame
    {
        public Matrix4x4 ViewProjection;
        public Vector4 Eye, Picture, CloudLayer, CloudMap;
        public FlareLights Sources, Earlier;
    }

    private long FlareBytes
    {
        get
        {
            var (w, h) = Bloom.LevelSize(RenderWidth, RenderHeight, 0);
            return (_flareColor != 0 ? 8L * w * h : 0) + (_flareCover != 0 ? 2 * 8L * LensFlares.Limit : 0);
        }
    }

    private bool FlaresActive(Scene scene) => scene.LensFlares is { Strength: > 0 } && _worldFormat == FloatColor && _postColor != 0;

    // Bloom scales the glow by its intensity. One near zero leaves no room for the flares.
    private static bool OwnGlow(Scene scene) => scene.Bloom is not { Intensity: > 1e-3f };

    private void PrepareFlares(Scene scene)
    {
        _flareCount = 0;
        if (!FlaresActive(scene))
        {
            ReleaseFlares(pipeline: false);
            return;
        }
        if (_flarePipeline == 0) _flarePipeline = Pooled(new("flare", Format: FloatColor), () => BuildFlarePipeline(cover: false));
        if (_coverPipeline == 0) _coverPipeline = Pooled(new("flarecover", Format: FloatColor), () => BuildFlarePipeline(cover: true));
        _linearSampler = _linearSampler != 0 ? _linearSampler : LinearSampler();
        if (!OwnGlow(scene) && _bloomLevels > 0)
        {
            ReleaseTarget(_flareColor);
            _flareColor = 0;
        }
        else if (_flareColor == 0)
        {
            var (w, h) = Bloom.LevelSize(RenderWidth, RenderHeight, 0);
            _flareColor = Target(w, h, FloatColor, SampledColor);
        }
        if (_flareCover == 0) _flareCover = Target(LensFlares.Limit, 1, FloatColor, SampledColor);
        if (_lastFlareCover == 0)
        {
            _lastFlareCover = Target(LensFlares.Limit, 1, FloatColor, SampledColor);
            _lastFlareLights = 0;
        }
        if (_flareBuffer == 0)
            _flareBuffer = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
            {
                Usage = GPUBufferUsageFlags.Vertex, Size = (uint)(_flares.Length * Unsafe.SizeOf<FlareInstance>())
            }));
    }

    // Add the flares to the bloom, or to an empty image of the same size. Returns the glow for the last pass and its scale.
    private (nint Glow, float Intensity) DrawFlares(nint commands, Scene scene, in Matrix4x4 camera, nint bloom, float exposure)
    {
        float intensity = bloom != 0 ? scene.Bloom!.Value.Intensity : 0;
        if (scene.LensFlares is not { } flares || _flarePipeline == 0 || _sceneDepth == 0 || exposure <= 0) return (bloom, intensity);
        bool own = _flareColor != 0;
        int count = flares.Collect(scene, _flares, _flareSources, out int lights);
        if (lights == 0) _lastFlareLights = 0;
        // A frame that prepares programs draws one flare nobody sees, so the first one in the game does not wait.
        if (count == 0 && !_preparing) return own ? (0, 0) : (bloom, intensity);
        nint target = own ? _flareColor : bloom;
        if (target == 0) return (bloom, intensity);
        if (count > 0)
        {
            var bytes = MemoryMarshal.AsBytes(_flares.AsSpan(0, count));
            var copy = Require(BeginGPUCopyPass(commands));
            bytes.CopyTo(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = _flareBuffer, Size = (uint)bytes.Length }));
            EndGPUCopyPass(copy);
        }
        DrawFlareCover(commands, scene, camera, lights);

        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = target, LoadOp = own ? GPULoadOp.Clear : GPULoadOp.Load, StoreOp = GPUStoreOp.Store }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _flarePipeline);
            Push(commands, new FlareFrame
            {
                ViewProjection = ReversedDepth.Of(camera),
                Picture = new(RenderWidth, RenderHeight, own ? exposure : exposure / intensity, ExposureMap != 0 ? 1 : 0)
            });
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
                [new() { Texture = _flareCover, Sampler = _sampler }, new() { Texture = ExposureMap != 0 ? ExposureMap : _flareCover, Sampler = _sampler }];
            BindGPUVertexSamplers(pass, 0, textures, 2);
            ReadOnlySpan<GPUBufferBinding> instances = [new() { Buffer = _flareBuffer }];
            BindGPUVertexBuffers(pass, 0, instances, 1);
            DrawGPUPrimitives(pass, 6, (uint)Math.Max(count, 1), 0, 0);
            DrawCalls++;
            Triangles += 2 * count;
        }
        finally { EndGPURenderPass(pass); }
        _flareCount = count;
        if (count > 0) _activeEffects.Add("lensFlares");
        (_flareCover, _lastFlareCover) = (_lastFlareCover, _flareCover);
        _flareSources.AsSpan(0, lights).CopyTo(_lastFlareSources);
        _lastFlareLights = _preparing ? 0 : lights;
        return (target, own ? 1 : intensity);
    }

    private void DrawFlareCover(nint commands, Scene scene, in Matrix4x4 camera, int lights)
    {
        var place = scene.Lighting!.Value.EyeTime;
        var eye = new Vector3(place.X, place.Y, place.Z);
        bool moving = _temporalActive && _temporal.Frame > 0;
        var jitter = moving ? _temporal.JitterNdc : default;
        var clouds = _atmosphere.CloudShadow;
        var frame = new CoverFrame
        {
            ViewProjection = ReversedDepth.Of(camera), Eye = new(eye, 0), Picture = new(RenderWidth, RenderHeight, jitter.X, jitter.Y),
            CloudLayer = new(clouds[0], clouds[1], clouds[2], clouds[3]), CloudMap = new(clouds[4], CloudColumn, clouds[6], clouds[7])
        };
        _flareSources.AsSpan(0, lights).CopyTo(frame.Sources);
        if (moving && !_temporal.Reset)
        {
            Span<int> places = stackalloc int[LensFlares.Limit];
            LensFlares.Match(_flareSources.AsSpan(0, lights), _lastFlareSources.AsSpan(0, _lastFlareLights), eye, places);
            for (int i = 0; i < lights; i++)
                if (places[i] >= 0) frame.Earlier[i] = new(places[i], KeptCover, 0, 0);
        }
        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = _flareCover, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _coverPipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures = [SceneDepthBinding, LightData, new() { Texture = _lastFlareCover, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, textures, 3);
            var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in frame, 1));
            PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }

    private nint BuildFlarePipeline(bool cover)
    {
        string name = cover ? "flarecover" : "flare";
        nint vertex = EngineShader(name + ".vert", GPUShaderStage.Vertex, cover ? 0u : 2, cover ? 0u : 1), fragment = 0;
        try
        {
            fragment = EngineShader(name + ".frag", GPUShaderStage.Fragment, cover ? 3u : 0, cover ? 1u : 0);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName(name, null, GPUSampleCount.SampleCount1, null),
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = false, EnableDepthWrite = false },
                TargetInfo = new() { HasDepthStencilTarget = false }
            };
            GPUVertexBufferDescription[] buffers = cover ? []
                : [new() { Slot = 0, Pitch = (uint)Unsafe.SizeOf<FlareInstance>(), InputRate = GPUVertexInputRate.Instance }];
            GPUVertexAttribute[] attributes = cover ? [] : [Attribute(0, 0, 0), Attribute(1, 0, 16), Attribute(2, 0, 32)];
            ReadOnlySpan<GPUColorTargetDescription> targets = [new()
            {
                Format = FloatColor,
                BlendState = new()
                {
                    EnableBlend = !cover,
                    SrcColorBlendFactor = GPUBlendFactor.One, DstColorBlendFactor = GPUBlendFactor.One,
                    SrcAlphaBlendFactor = GPUBlendFactor.Zero, DstAlphaBlendFactor = GPUBlendFactor.One,
                    ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add
                }
            }];
            return Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    private void ReleaseFlares(bool pipeline)
    {
        foreach (nint target in new[] { _flareColor, _flareCover, _lastFlareCover }) ReleaseTarget(target);
        if (_flareBuffer != 0) ReleaseGPUBuffer(_device, _flareBuffer);
        _flareColor = _flareCover = _lastFlareCover = _flareBuffer = 0;
        _lastFlareLights = 0;
        if (!pipeline) return;
        if (_flarePipeline != 0) ReleasePipeline(_flarePipeline);
        if (_coverPipeline != 0) ReleasePipeline(_coverPipeline);
        _flarePipeline = _coverPipeline = 0;
    }
}
