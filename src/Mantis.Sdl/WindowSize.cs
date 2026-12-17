using static SDL3.SDL;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    // SDL window coordinates may be points. Projection and GPU targets both
    // need the drawable's pixel dimensions. Coalesce resize bursts in PollInputs.
    private void RefreshWindowSize()
    {
        Check(GetWindowSizeInPixels(_window, out int width, out int height));
        if (width <= 0 || height <= 0 || (width == Width && height == Height)) return;

        nint color = Texture(width, height, Rgba, GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler);
        nint depth;
        try { depth = Texture(width, height, Depth, GPUTextureUsageFlags.DepthStencilTarget); }
        catch
        {
            ReleaseGPUTexture(_device, color);
            throw;
        }
        // SDL defers destruction until pending command buffers finish. The
        // shader programs, shadow map and geometry cache survive a resize.
        ReleaseGPUTexture(_device, _color);
        ReleaseGPUTexture(_device, _depth);
        if (_download != 0) ReleaseGPUTransferBuffer(_device, _download);
        (_color, _depth, _download) = (color, depth, 0);
        (Width, Height) = (width, height);
        if (_multisampleColor == 0) return;

        var samples = LitSamples == 4 ? GPUSampleCount.SampleCount4 : GPUSampleCount.SampleCount2;
        ReleaseGPUTexture(_device, _multisampleColor);
        ReleaseGPUTexture(_device, _multisampleDepth);
        _multisampleColor = _multisampleDepth = 0;
        try
        {
            _multisampleColor = Texture(width, height, Rgba, GPUTextureUsageFlags.ColorTarget, samples);
            _multisampleDepth = Texture(width, height, Depth, GPUTextureUsageFlags.DepthStencilTarget, samples);
        }
        catch (InvalidOperationException)
        {
            // Re-negotiate a supported sample count on the next lit frame.
            ReleaseMultisample();
            ReleaseGPUGraphicsPipeline(_device, _litPipeline);
            _litPipeline = 0;
        }
    }
}
