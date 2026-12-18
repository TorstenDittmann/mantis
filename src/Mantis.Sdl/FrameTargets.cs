using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static SDL3.SDL;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    private const GPUTextureFormat FloatColor = GPUTextureFormat.R16G16B16A16Float;
    private const GPUTextureUsageFlags SampledColor = GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler;
    private GPUTextureFormat _worldFormat = Rgba;

    public string WorldFormat => _worldFormat == FloatColor ? "rgba16f" : "rgba8";
    public string HdrStatus { get; private set; } = "off";
    public string? HdrReason { get; private set; }

    private readonly LocalLightBuffer _localLights = new();
    private nint _localAtlas, _lightData, _lightTransfer;
    private int _lightDataRows, _lightTransferBytes;
    /// <summary>Lights inside the view and their light-cluster pairs in the most recent frame.</summary>
    public int VisibleLocalLights => _localLights.VisibleLights;
    public int LocalLightAssignments => _localLights.Assignments;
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
    private unsafe void UploadLocalLights(nint commands)
    {
        int rows = _localLights.TextureRows;
        LocalLightBytes = 0;
        if (rows == 0) return;
        const int rowBytes = LocalLightBuffer.TextureWidth * 16;
        if (rows > _lightDataRows)
        {
            ReleaseLightData();
            _lightDataRows = (rows + 15) / 16 * 16;
            _lightData = Texture(LocalLightBuffer.TextureWidth, _lightDataRows,
                GPUTextureFormat.R32G32B32A32Float, GPUTextureUsageFlags.Sampler);
            _lightTransferBytes = _lightDataRows * rowBytes;
            _lightTransfer = Transfer(_lightTransferBytes, GPUTransferBufferUsage.Upload);
        }
        int bytes = rows * rowBytes;
        var mapped = Require(MapGPUTransferBuffer(_device, _lightTransfer, true));
        try
        {
            MemoryMarshal.AsBytes(_localLights.Texels.AsSpan()).Slice(0, bytes).CopyTo(new Span<byte>((void*)mapped, bytes));
        }
        finally { UnmapGPUTransferBuffer(_device, _lightTransfer); }
        var pass = Require(BeginGPUCopyPass(commands));
        // Shaders read only the rows written this frame, so cycling may discard the rest.
        UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _lightTransfer },
            Region(_lightData, LocalLightBuffer.TextureWidth, rows), true);
        EndGPUCopyPass(pass);
        LocalLightBytes = bytes;
    }

    private void ReleaseLightData()
    {
        if (_lightData != 0) ReleaseGPUTexture(_device, _lightData);
        if (_lightTransfer != 0) ReleaseGPUTransferBuffer(_device, _lightTransfer);
        _lightData = _lightTransfer = 0;
        _lightDataRows = _lightTransferBytes = 0;
    }

    private nint _postColor, _postPipeline, _alphaPipeline, _litAlphaPipeline;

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
            long pixels = (long)Width * Height;
            long colorBytes = _worldFormat == FloatColor ? 8 : 4;
            long bytesPerPixel = (_color != 0 ? 4 : 0) + (_depth != 0 ? 4 : 0) + (_postColor != 0 ? colorBytes : 0)
                + (_multisampleColor != 0 ? LitSamples * colorBytes : 0) + (_multisampleDepth != 0 ? LitSamples * 4 : 0);
            return pixels * bytesPerPixel + (_shadowMap != 0 ? 4L * ShadowSize * ShadowSize : 0)
                + (_localAtlas != 0 ? 4L * TileSize * TileSize * LocalLightBuffer.Columns * LocalLightBuffer.Rows : 0);
        }
    }

    private nint Target(int width, int height, GPUTextureFormat format, GPUTextureUsageFlags usage,
        GPUSampleCount samples = GPUSampleCount.SampleCount1)
    {
        var texture = Texture(width, height, format, usage, samples);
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
        if (_litPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _litPipeline);
        if (_litAlphaPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _litAlphaPipeline);
        _litPipeline = _litAlphaPipeline = 0;
        if (_mappedPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _mappedPipeline);
        if (_mappedAlphaPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _mappedAlphaPipeline);
        _mappedPipeline = _mappedAlphaPipeline = 0;
        ReleaseSurfaces();
        ReleaseMultisample();
    }

    private void ReleaseLighting()
    {
        ReleaseLitColor();
        if (_shadowPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _shadowPipeline);
        if (_cutoutPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _cutoutPipeline);
        _cutoutPipeline = 0;
        ReleaseTarget(_localAtlas);
        _localAtlas = 0;
        ReleaseLightData();
        ReleaseTarget(_shadowMap);
        _shadowPipeline = _shadowMap = 0;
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

    private void PrepareFrame(RenderPlan plan, bool hdr)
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
            if (_postPipeline == 0) _postPipeline = CreatePipeline("post", 1, post: true);
            if (_postColor == 0)
            {
                try { _postColor = Target(Width, Height, _worldFormat, SampledColor); }
                catch (InvalidOperationException error) when (_worldFormat == FloatColor)
                {
                    HdrStatus = "fallback";
                    HdrReason = error.Message;
                    SetWorldFormat(Rgba);
                    _postColor = Target(Width, Height, Rgba, SampledColor);
                }
            }
        }
        else if (_postColor != 0)
        {
            ReleaseTarget(_postColor);
            _postColor = 0;
        }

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

    private void DrawPost(nint commands, Vector3 tint, float exposure)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = _color, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _postPipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures = [new() { Texture = _postColor, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, textures, 1);
            Push(commands, new Vector4(tint, exposure));
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }
}
