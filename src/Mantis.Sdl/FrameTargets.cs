using System.Numerics;
using Mantis.Rendering;
using static SDL3.SDL;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    private nint _postColor, _postPipeline, _alphaPipeline, _litAlphaPipeline;

    /// <summary>Live render attachments owned by the host, excluding the atlas and swapchain.</summary>
    public int TargetCount { get; private set; }
    /// <summary>Lifetime release requests. SDL defers destruction while commands are in flight.</summary>
    public int TargetReleases { get; private set; }

    /// <summary>RGBA8 atlas payload. Excludes any internal driver copies.</summary>
    public long AtlasBytes => _texture?.Pixels.LongLength ?? 0;
    /// <summary>Logical size of currently owned RGBA8 and D32 attachments, excluding padding.</summary>
    public long TargetBytes
    {
        get
        {
            if (TargetCount == 0) return 0;
            long pixels = (long)Width * Height;
            long samples = (_color != 0 ? 1 : 0) + (_depth != 0 ? 1 : 0) + (_postColor != 0 ? 1 : 0)
                + (_multisampleColor != 0 ? LitSamples : 0) + (_multisampleDepth != 0 ? LitSamples : 0);
            return 4 * (pixels * samples + (_shadowMap != 0 ? (long)ShadowSize * ShadowSize : 0));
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

    private void ReleaseLighting()
    {
        if (_litPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _litPipeline);
        if (_litAlphaPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _litAlphaPipeline);
        if (_shadowPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _shadowPipeline);
        ReleaseTarget(_shadowMap);
        _litPipeline = _litAlphaPipeline = _shadowPipeline = _shadowMap = 0;
        ReleaseMultisample();
    }

    private void PrepareFrame(RenderPlan plan)
    {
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
                _litAlphaPipeline = CreatePipeline("lit", 2, samples: samples, transparent: true);
            }
            if (!lit && _alphaPipeline == 0)
                _alphaPipeline = CreatePipeline("scene", 1, transparent: true);
        }

        if (plan.Has(FrameStage.PostProcess))
        {
            if (_postPipeline == 0) _postPipeline = CreatePipeline("post", 1, post: true);
            if (_postColor == 0)
                _postColor = Target(Width, Height, Rgba, GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler);
        }
        else if (_postColor != 0)
        {
            ReleaseTarget(_postColor);
            _postColor = 0;
        }
    }

    private void DrawPost(nint commands, Vector3 tint)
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
            Push(commands, new Vector4(tint, 1));
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }
}
