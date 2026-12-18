using System.Numerics;
using Mantis.Rendering;
using static SDL3.SDL;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    // Halving levels of the thresholded world, then the blended upsample chain. Level zero of the
    // upsample chain is what the post pass adds. Both use the world's RGBA16F format.
    private readonly nint[] _bloomDown = new nint[Bloom.MaxLevels], _bloomUp = new nint[Bloom.MaxLevels - 1];
    private nint _bloomPipeline, _linearSampler;
    private int _bloomLevels;

    /// <summary>Bloom levels allocated for the most recent frame. Zero when bloom is off or HDR fell back.</summary>
    public int BloomLevels => _bloomLevels;

    private long BloomBytes
    {
        get
        {
            long bytes = 0;
            for (int i = 0; i < _bloomLevels; i++)
            {
                var (w, h) = Bloom.LevelSize(Width, Height, i);
                bytes += 8L * w * h * (i < _bloomLevels - 1 ? 2 : 1);
            }
            return bytes;
        }
    }

    // Bloom reads exposed linear light, so it runs only while the world is RGBA16F.
    private void PrepareBloom(Bloom? bloom)
    {
        if (bloom == null || _worldFormat != FloatColor || _postColor == 0)
        {
            ReleaseBloom();
            return;
        }
        int levels = Bloom.Levels(Width, Height);
        if (levels == _bloomLevels) return;
        ReleaseBloom();
        _bloomPipeline = _bloomPipeline != 0 ? _bloomPipeline : CreatePipeline("bloom", 2, post: true, format: FloatColor);
        _linearSampler = _linearSampler != 0 ? _linearSampler : Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
        {
            MinFilter = GPUFilter.Linear,
            MagFilter = GPUFilter.Linear,
            AddressModeU = GPUSamplerAddressMode.ClampToEdge,
            AddressModeV = GPUSamplerAddressMode.ClampToEdge,
            AddressModeW = GPUSamplerAddressMode.ClampToEdge
        }));
        try
        {
            for (int i = 0; i < levels; i++)
            {
                var (w, h) = Bloom.LevelSize(Width, Height, i);
                _bloomDown[i] = Target(w, h, FloatColor, SampledColor);
                if (i < levels - 1) _bloomUp[i] = Target(w, h, FloatColor, SampledColor);
                _bloomLevels = i + 1;
            }
        }
        catch (InvalidOperationException)
        {
            // Glow is optional. Draw the frame without it rather than failing.
            ReleaseBloom();
        }
    }

    private void ReleaseBloom(bool pipeline = false)
    {
        for (int i = 0; i < Bloom.MaxLevels; i++)
        {
            ReleaseTarget(_bloomDown[i]);
            _bloomDown[i] = 0;
            if (i < _bloomUp.Length)
            {
                ReleaseTarget(_bloomUp[i]);
                _bloomUp[i] = 0;
            }
        }
        _bloomLevels = 0;
        if (!pipeline) return;
        if (_bloomPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _bloomPipeline);
        if (_linearSampler != 0) ReleaseGPUSampler(_device, _linearSampler);
        _bloomPipeline = _linearSampler = 0;
    }

    // Prefilter the world into level zero, halve it down the chain, then blend each level back
    // into the next larger one. Returns the half-resolution result, or zero without targets.
    private nint DrawBloom(nint commands, Bloom bloom, float exposure)
    {
        if (_bloomLevels == 0 || exposure <= 0) return 0;
        var parameters = bloom.Uniforms;
        BloomStep(commands, _postColor, _postColor, _bloomDown[0], new(parameters, new(0, exposure, 0, 0)));
        for (int i = 1; i < _bloomLevels; i++)
            BloomStep(commands, _bloomDown[i - 1], _bloomDown[i - 1], _bloomDown[i], new(parameters, new(1, 0, 0, 0)));
        nint smaller = _bloomDown[_bloomLevels - 1];
        for (int i = _bloomLevels - 2; i >= 0; i--)
        {
            BloomStep(commands, smaller, _bloomDown[i], _bloomUp[i], new(parameters, new(2, 0, 0, 0)));
            smaller = _bloomUp[i];
        }
        return smaller;
    }

    private void BloomStep(nint commands, nint source, nint detail, nint destination, PostUniforms uniforms)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = destination, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _bloomPipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                new() { Texture = source, Sampler = _linearSampler },
                new() { Texture = detail, Sampler = _linearSampler }
            ];
            BindGPUFragmentSamplers(pass, 0, textures, 2);
            Push(commands, uniforms);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }
}
