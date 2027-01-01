using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private const GPUTextureFormat FloatColor = GPUTextureFormat.R16G16B16A16Float;
    private const GPUTextureUsageFlags SampledColor = GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler;
    private GPUTextureFormat _worldFormat = Rgba;

    public string WorldFormat => _worldFormat == FloatColor ? "rgba16f" : "rgba8";
    public string HdrStatus { get; private set; } = "off";
    public string? HdrReason { get; private set; }

    private readonly LocalLightBuffer _localLights = new();
    private nint _localAtlas;
    /// <summary>Lights inside the view and their light-cluster pairs in the most recent frame.</summary>
    public int VisibleLocalLights => _localLights.VisibleLights;
    public int LocalLightAssignments => _localLights.Assignments;
    /// <summary>The longest cluster list, pairs dropped to fit the light texture, and CPU time to build the clusters.</summary>
    public int PeakClusterLights => _localLights.PeakClusterLights;
    public int LocalLightOverflow => _localLights.Overflow;
    public double LocalLightBuildMs => _localLights.BuildMs;
    public int LocalLightCount => _localLights.Lights;
    /// <summary>Light records and cluster lists copied this frame. Not part of <see cref="UploadedBytes"/>.</summary>
    public int LocalLightBytes { get; private set; }
    public int MainLightBytes { get; private set; }
    private readonly List<int> _viewLightBytes = [], _reflectionLightBytes = [], _paneLightBytes = [];
    /// <summary>Light payloads in camera order and updated reflection face order.</summary>
    public IReadOnlyList<int> ViewLightBytes => _viewLightBytes;
    public IReadOnlyList<int> ReflectionLightBytes => _reflectionLightBytes;
    /// <summary>Each split-screen pane's total, including its views and reflections.</summary>
    public IReadOnlyList<int> PaneLightBytes => _paneLightBytes;
    /// <summary>Point lights use six shadow faces, spotlights one, disabled sources none.</summary>
    public int LocalShadowFaces => _localLights.ShadowFaces;

    private void UploadLocalLights(nint commands) =>
        LocalLightBytes = UploadLights(commands, _localLights, _lightData);

    private nint _postColor, _postPipeline, _alphaPipeline, _litAlphaPipeline;
    // Single-sample copy of the opaque world for transmissive materials, in the world format.
    private nint _refractionColor;
    private (int Width, int Height, GPUTextureFormat Format) _refractionShape;

    /// <summary>Live render attachments owned by the host, excluding the atlas and swapchain.</summary>
    public int TargetCount { get; private set; }
    /// <summary>Lifetime release requests. Destruction waits while commands are in flight.</summary>
    public int TargetReleases { get; private set; }

    /// <summary>RGBA8 atlas payload. Excludes any internal driver copies.</summary>
    public long AtlasBytes => _texture is { } atlas ? 4L * atlas.Width * atlas.Height : 0;
    /// <summary>Logical size of live RGBA8, RGBA16F and D32 attachments, excluding padding.</summary>
    public long TargetBytes
    {
        get
        {
            if (TargetCount == 0) return 0;
            long pixels = (long)RenderWidth * RenderHeight;
            long colorBytes = _worldFormat == FloatColor ? 8 : 4;
            long bytesPerPixel = (_color != 0 ? 4 : 0) + (_depth != 0 ? 4 : 0) + (_postColor != 0 ? colorBytes : 0)
                + (_refractionColor != 0 ? colorBytes : 0)
                + (_multisampleColor != 0 ? LitSamples * colorBytes : 0) + (_multisampleDepth != 0 ? LitSamples * 4 : 0);
            return _spareBytes + pixels * bytesPerPixel + ViewBytes + LiveReflectionBytes + SunTargetBytes + BloomBytes + FlareBytes + TemporalBytes + EffectBytes + ReflectionBytes
                + AccumulationBytes + SplatTargetBytes + OutputBytes + PictureBytes + AtmosphereBytes
                + LocalAtlasBytes + _panes.Sum(static pane => pane.TargetBytes);
        }
    }

    private nint Target(int width, int height, GPUTextureFormat format, GPUTextureUsageFlags usage,
        GPUSampleCount samples = GPUSampleCount.SampleCount1, uint layers = 1)
    {
        var shape = new TargetShape(width, height, format, usage, samples, layers);
        nint texture = 0;
        // The latest first: its shape is the likeliest to come back.
        for (int i = _spareTargets.Count - 1; i >= 0 && texture == 0; i--)
            if (_spareTargets[i].Shape == shape)
            {
                texture = _spareTargets[i].Texture;
                _spareTargets.RemoveAt(i);
                _spareBytes -= shape.Bytes;
            }
        if (texture == 0) texture = Texture(width, height, format, usage, samples, layers);
        if (KeepsTargets(shape)) _targetShapes[texture] = shape;
        TargetCount++;
        return texture;
    }

    // While the render scale adapts, a scale it leaves is often the one it returns to. Making a whole set of targets
    // takes a frame of its own, so the last sets stay for that, up to this many bytes.
    private const long SpareTargetLimit = 256 << 20;
    private readonly record struct TargetShape(int Width, int Height, GPUTextureFormat Format, GPUTextureUsageFlags Usage,
        GPUSampleCount Samples, uint Layers)
    {
        // An upper bound for every format a target has.
        public long Bytes => 8L * Width * Height * Layers << (int)Samples;
    }
    private readonly Dictionary<nint, TargetShape> _targetShapes = [];
    private readonly List<(nint Texture, TargetShape Shape)> _spareTargets = [];
    private long _spareBytes;

    // Small targets, such as the exposure, hold values from frame to frame and cost nothing to make.
    private bool KeepsTargets(in TargetShape shape) => _resolution.Settings.Adapts && shape.Width >= 64 && shape.Height >= 64;

    private void ReleaseSpareTargets(long limit)
    {
        int count = 0;
        for (; _spareBytes > limit; count++)
        {
            ReleaseGPUTexture(_device, _spareTargets[count].Texture);
            _spareBytes -= _spareTargets[count].Shape.Bytes;
        }
        _spareTargets.RemoveRange(0, count);
    }

    private void ReleaseTarget(nint texture)
    {
        if (texture == 0) return;
        TargetCount--;
        TargetReleases++;
        if (_targetShapes.Remove(texture, out var shape) && KeepsTargets(shape) && !_disposed)
        {
            _spareTargets.Add((texture, shape));
            _spareBytes += shape.Bytes;
            ReleaseSpareTargets(SpareTargetLimit);
        }
        else ReleaseGPUTexture(_device, texture);
    }

    private void ReleaseLitColor()
    {
        if (_litPipeline != 0) ReleasePipeline(_litPipeline);
        if (_litAlphaPipeline != 0) ReleasePipeline(_litAlphaPipeline);
        _litPipeline = _litAlphaPipeline = 0;
        if (_mappedPipeline != 0) ReleasePipeline(_mappedPipeline);
        if (_mappedAlphaPipeline != 0) ReleasePipeline(_mappedAlphaPipeline);
        _mappedPipeline = _mappedAlphaPipeline = 0;
        if (_impostorPipeline != 0) ReleasePipeline(_impostorPipeline);
        _impostorPipeline = 0;
        ReleaseCulled(_mappedCulled);
        ReleaseCulled(_mappedAlphaCulled);
        ReleaseSurfaces();
        ReleaseAtmosphere();
        ReleasePrepass();
        ReleaseSplatBlend();
        ReleaseMultisample();
    }

    private void ReleaseLighting()
    {
        ReleaseLitColor();
        if (_shadowPipeline != 0) ReleasePipeline(_shadowPipeline);
        if (_cutoutPipeline != 0) ReleasePipeline(_cutoutPipeline);
        _cutoutPipeline = 0;
        ReleaseCulled(_cutoutCulled);
        ReleaseCulled(_shadowCulled);
        ReleaseLocalAtlas();
        ReleaseLightData(_lightData);
        if (_noLightData != 0) ReleaseGPUTexture(_device, _noLightData);
        _noLightData = 0;
        ReleaseTarget(_shadowMap);
        _shadowPipeline = _shadowMap = 0;
        LayeredSunDepth = false;
        ReleaseCascadeTargets();
    }

    private void SetWorldFormat(GPUTextureFormat format)
    {
        if (_worldFormat == format) return;
        // The fixed shadow pass and the final RGBA8 presentation surface are independent.
        ReleaseLitColor();
        ReleaseTarget(_postColor);
        _postColor = 0;
        _worldFormat = format;
    }

    private void PrepareFrame(RenderPlan plan, Scene scene, bool hdr)
    {
        if (!hdr)
        {
            HdrStatus = "off";
            HdrReason = null;
            SetWorldFormat(Rgba);
        }
        else if (HdrStatus == "off" || _postColor == 0)
        {
            // Retry a failed allocation on resize or explicit re-enable, never on every frame.
            if (GPUTextureSupportsFormat(_device, FloatColor, GPUTextureType.TextureType2D, SampledColor))
            {
                SetWorldFormat(FloatColor);
                HdrStatus = "active";
                HdrReason = null;
            }
            else
            {
                HdrStatus = "fallback";
                HdrReason = "The device cannot render to a sampled RGBA16F texture.";
                SetWorldFormat(Rgba);
            }
        }

        if (plan.Has(FrameStage.PostProcess))
        {
            if (_postPipeline == 0) _postPipeline = CreatePipeline("post", 3, post: true, format: _outputFormat);
            if (_postColor == 0)
            {
                try { _postColor = Target(RenderWidth, RenderHeight, _worldFormat, SampledColor); }
                catch (InvalidOperationException error) when (_worldFormat == FloatColor)
                {
                    HdrStatus = "fallback";
                    HdrReason = error.Message;
                    SetWorldFormat(Rgba);
                    _postColor = Target(RenderWidth, RenderHeight, Rgba, SampledColor);
                }
            }
        }
        else if (_postColor != 0)
        {
            ReleaseTarget(_postColor);
            _postColor = 0;
        }

        bool refract = plan.Produces(FrameResource.RefractionColor);
        if (_refractionColor != 0 && (!refract || _refractionShape != (RenderWidth, RenderHeight, _worldFormat)))
        {
            ReleaseTarget(_refractionColor);
            _refractionColor = 0;
        }
        if (refract && _refractionColor == 0)
        {
            _refractionColor = Target(RenderWidth, RenderHeight, _worldFormat, SampledColor);
            _refractionShape = (RenderWidth, RenderHeight, _worldFormat);
        }
        PrepareBloom(plan.Has(FrameStage.PostProcess) ? scene.Bloom : null);
        PrepareFlares(scene);

        bool lit = plan.Has(FrameStage.Shadow);
        if (lit) EnsureLighting();
        else if (_shadowMap != 0) ReleaseLighting();

        if (plan.Has(FrameStage.Transparent))
        {
            if (lit && _litAlphaPipeline == 0)
                _litAlphaPipeline = CreatePipeline("lit", LitSamplers, samples: LitSampleCount, transparent: true);
            if (!lit && _alphaPipeline == 0)
                _alphaPipeline = CreatePipeline("scene", 1, transparent: true);
        }
    }

    // Matches the post vertex block: tint and exposure, the lens and linear output flag, bloom
    // intensity and the automatic exposure flag, then the four color grading vectors.
    private readonly record struct PostUniforms(Vector4 Grade, Vector4 Lens, Vector4 Glow = default)
    {
        public Vector4 Balance { get; init; }
        public Vector4 Lift { get; init; }
        public Vector4 Gamma { get; init; }
        public Vector4 Gain { get; init; }
    }

    private float Exposure(Scene scene) =>
        _worldFormat == FloatColor && scene.HdrExposure is { } stops ? MathF.Pow(2, stops) : 0;

    private void DrawPost(nint commands, nint source, nint destination, nint pipeline, PostUniforms uniforms,
        nint bloom = 0, Lens? lens = null, bool view = false, nint exposure = 0)
    {
        var effect = lens?.Screen;
        if (effect != null) pipeline = ScreenPipeline(effect.Shader, view);
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = destination, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, pipeline);
            // Without bloom or automatic exposure the slots repeat the source. The shader does not read them.
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                new() { Texture = source, Sampler = _sampler },
                bloom != 0 ? new() { Texture = bloom, Sampler = _linearSampler } : new() { Texture = source, Sampler = _sampler },
                new() { Texture = exposure != 0 ? exposure : source, Sampler = _sampler }
            ];
            BindGPUFragmentSamplers(pass, 0, textures, PostSamplers);
            if (effect != null) BindScreenTextures(pass, effect);
            Push(commands, uniforms);
            if (effect != null) PushScreen(commands, effect, lens!.Value.Time);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }
}
