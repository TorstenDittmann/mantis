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
    private nint _localAtlas, _lightData, _lightTransfer;
    private int _lightDataRows;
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
    private int TileSize => ShadowSize / 8;
    /// <summary>Point lights use six shadow faces, spotlights one, disabled sources none.</summary>
    public int LocalShadowFaces => _localLights.ShadowFaces;

    private void PrepareLocalShadows()
    {
        if (LocalShadowFaces == 0)
        {
            ReleaseTarget(_localAtlas);
            _localAtlas = 0;
        }
        else if (_localAtlas == 0)
        {
            _localAtlas = Target(TileSize * LocalLightBuffer.Columns, TileSize * LocalLightBuffer.Rows,
                Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
        }
    }

    // Copy this frame's light records and cluster lists into a nearest-sampled RGBA32F texture.
    private void UploadLocalLights(nint commands) =>
        LocalLightBytes = UploadLights(commands, _localLights, ref _lightData, ref _lightTransfer, ref _lightDataRows);

    // Camera views keep their own copy, since the clusters follow each camera.
    private unsafe int UploadLights(nint commands, LocalLightBuffer lights, ref nint texture, ref nint transfer,
        ref int capacity)
    {
        int rows = lights.TextureRows;
        if (rows == 0) return 0;
        const int rowBytes = LocalLightBuffer.TextureWidth * 16;
        if (rows > capacity)
        {
            ReleaseLightData(ref texture, ref transfer, ref capacity);
            capacity = (rows + 15) / 16 * 16;
            texture = Texture(LocalLightBuffer.TextureWidth, capacity,
                GPUTextureFormat.R32G32B32A32Float, GPUTextureUsageFlags.Sampler);
            transfer = Transfer(capacity * rowBytes, GPUTransferBufferUsage.Upload);
        }
        int bytes = rows * rowBytes;
        var mapped = Require(MapGPUTransferBuffer(_device, transfer, true));
        try
        {
            MemoryMarshal.AsBytes(lights.Texels.AsSpan()).Slice(0, bytes).CopyTo(new Span<byte>((void*)mapped, bytes));
        }
        finally { UnmapGPUTransferBuffer(_device, transfer); }
        var pass = Require(BeginGPUCopyPass(commands));
        // Shaders read only the rows written this frame, so cycling may discard the rest.
        UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = transfer },
            Region(texture, LocalLightBuffer.TextureWidth, rows), true);
        EndGPUCopyPass(pass);
        return bytes;
    }

    private void ReleaseLightData() => ReleaseLightData(ref _lightData, ref _lightTransfer, ref _lightDataRows);

    private void ReleaseLightData(ref nint texture, ref nint transfer, ref int capacity)
    {
        if (texture != 0) ReleaseGPUTexture(_device, texture);
        if (transfer != 0) ReleaseGPUTransferBuffer(_device, transfer);
        texture = transfer = 0;
        capacity = 0;
    }

    private nint _postColor, _postPipeline, _alphaPipeline, _litAlphaPipeline;
    // Single-sample copy of the opaque world for transmissive materials, in the world format.
    private nint _refractionColor;
    private (int Width, int Height, GPUTextureFormat Format) _refractionShape;

    /// <summary>Live render attachments owned by the host, excluding the atlas and swapchain.</summary>
    public int TargetCount { get; private set; }
    /// <summary>Lifetime release requests. SDL defers destruction while commands are in flight.</summary>
    public int TargetReleases { get; private set; }

    /// <summary>RGBA8 atlas payload. Excludes any internal driver copies.</summary>
    public long AtlasBytes => _texture?.Pixels.LongLength ?? 0;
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
            return pixels * bytesPerPixel + ViewBytes + SunTargetBytes + BloomBytes + TemporalBytes + EffectBytes + ReflectionBytes
                + AccumulationBytes + OutputBytes
                + (_localAtlas != 0 ? 4L * TileSize * TileSize * LocalLightBuffer.Columns * LocalLightBuffer.Rows : 0);
        }
    }

    private nint Target(int width, int height, GPUTextureFormat format, GPUTextureUsageFlags usage,
        GPUSampleCount samples = GPUSampleCount.SampleCount1, uint layers = 1)
    {
        var texture = Texture(width, height, format, usage, samples, layers);
        TargetCount++;
        return texture;
    }

    private void ReleaseTarget(nint texture)
    {
        if (texture == 0) return;
        ReleaseGPUTexture(_device, texture);
        TargetCount--;
        TargetReleases++;
    }

    private void ReleaseLitColor()
    {
        if (_litPipeline != 0) ReleasePipeline(_litPipeline);
        if (_litAlphaPipeline != 0) ReleasePipeline(_litAlphaPipeline);
        _litPipeline = _litAlphaPipeline = 0;
        if (_mappedPipeline != 0) ReleasePipeline(_mappedPipeline);
        if (_mappedAlphaPipeline != 0) ReleasePipeline(_mappedAlphaPipeline);
        _mappedPipeline = _mappedAlphaPipeline = 0;
        ReleaseCulled(_mappedCulled);
        ReleaseCulled(_mappedAlphaCulled);
        ReleaseSurfaces();
        ReleaseAtmosphere();
        ReleasePrepass();
        ReleaseMultisample();
    }

    private void ReleaseLighting()
    {
        ReleaseLitColor();
        if (_shadowPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _shadowPipeline);
        if (_cutoutPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _cutoutPipeline);
        _cutoutPipeline = 0;
        ReleaseCulled(_cutoutCulled);
        ReleaseTarget(_localAtlas);
        _localAtlas = 0;
        ReleaseLightData();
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
            if (_postPipeline == 0) _postPipeline = CreatePipeline("post", 3, post: true);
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

        bool lit = plan.Has(FrameStage.Shadow);
        if (lit) EnsureLighting();
        else if (_shadowMap != 0) ReleaseLighting();

        if (plan.Has(FrameStage.Transparent))
        {
            if (lit && _litAlphaPipeline == 0)
            {
                var samples = LitSamples switch
                {
                    4 => GPUSampleCount.SampleCount4,
                    2 => GPUSampleCount.SampleCount2,
                    _ => GPUSampleCount.SampleCount1
                };
                _litAlphaPipeline = CreatePipeline("lit", LitSamplers, samples: samples, transparent: true);
            }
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
            BindGPUFragmentSamplers(pass, 0, textures, 3);
            Push(commands, uniforms);
            if (effect != null) PushScreen(commands, effect, lens!.Value.Time);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }
}
