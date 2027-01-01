using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // Window coordinates may be points. Projection and GPU targets both
    // need the drawable's pixel dimensions. Coalesce resize bursts in PollInputs.
    /// <summary>Resize the targets to the window's current drawable size, for hosts without resize events.</summary>
    public void FollowWindow() => RefreshWindowSize();

    /// <summary>
    /// Let go of the window's native surface before the system takes it away, as a phone does when the player leaves
    /// the app. Everything else stays on the GPU. Frames have nowhere to go until <see cref="RestoreSurface"/>.
    /// </summary>
    public void DropSurface()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_claimed) return;
        CancelProbe();
        DropGPUSwapchainSurface(_device, _surface);
    }

    /// <summary>Present to the window's current native surface again and follow its size.</summary>
    public void RestoreSurface()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_claimed || _window == null) return;
        Check(RestoreGPUSwapchainSurface(_device, _surface, _window.Surface()));
        RefreshWindowSize();
    }

    private bool _fixedOutput;

    /// <summary>Keep an exact output raster for benchmarks regardless of window constraints.
    /// Only the final presentation blit fits the drawable. Pass zeroes to follow the window again.</summary>
    public void SetFixedOutput(int width, int height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_window == null) throw new InvalidOperationException("Use Resize for offscreen hosts.");
        if (width == 0 && height == 0)
        {
            _fixedOutput = false;
            RefreshWindowSize();
            return;
        }
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (width != Width || height != Height) ResizeTargets(width, height);
        _fixedOutput = true;
    }

    protected void RefreshWindowSize()
    {
        if (_fixedOutput) return;
        var (pixelsWide, pixelsHigh) = WindowPixels();
        int width = (int)pixelsWide, height = (int)pixelsHigh;
        if (width <= 0 || height <= 0 || (width == Width && height == Height)) return;
        ResizeTargets(width, height);
    }

    /// <summary>
    /// Change the pixel size of an offscreen host, as a window resize would. Windowed hosts follow
    /// their window instead. Use the new size for the next scene's aspect ratio.
    /// </summary>
    public void Resize(int width, int height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_window != null) throw new InvalidOperationException("A windowed host follows its window size.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (width != Width || height != Height) ResizeTargets(width, height);
    }

    private void ResizeTargets(int width, int height)
    {
        var (renderWidth, renderHeight) = ResolutionSettings.Size(width, height, RenderScale);
        ResizeWorld(renderWidth, renderHeight);
        (Width, Height) = (width, height);
        (_outputResized, _keepHistory) = (true, false);
        if (_download != 0) ReleaseGPUTransferBuffer(_device, _download);
        _download = 0;
        ResizeOutput();
        // A new window size is a new cost. Measure it before changing the scale.
        _resolution.Restart();
    }

    // The world's targets follow the render size. The output keeps the window's size.
    private void ResizeWorld(int width, int height)
    {
        if (width == RenderWidth && height == RenderHeight) return;
        nint color = Target(width, height, Rgba, GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler);
        nint depth;
        try { depth = Target(width, height, Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler); }
        catch
        {
            ReleaseTarget(color);
            throw;
        }
        // Destruction waits until pending command buffers finish. The shader programs, shadow map and
        // geometry cache survive a resize.
        ReleaseTarget(_color);
        ReleaseTarget(_depth);
        ReleaseTarget(_postColor);
        _postColor = 0;
        ReleaseBloom();
        ReleaseFlares(pipeline: false);
        ReleaseEffects(keepExposure: true);
        (_color, _depth) = (color, depth);
        (RenderWidth, RenderHeight) = (width, height);
        if (_multisampleColor == 0) return;

        var samples = LitSamples == 4 ? GPUSampleCount.SampleCount4 : GPUSampleCount.SampleCount2;
        ReleaseTarget(_multisampleColor);
        ReleaseTarget(_multisampleDepth);
        _multisampleColor = _multisampleDepth = 0;
        try
        {
            _multisampleColor = Target(width, height, _worldFormat, GPUTextureUsageFlags.ColorTarget, samples);
            // Sampled when the camera depth is resolved from it, as in TryMultisample.
            _multisampleDepth = Target(width, height, Depth,
                GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler, samples);
        }
        catch (InvalidOperationException)
        {
            // Re-negotiate a supported sample count on the next lit frame.
            ReleaseLighting();
        }
    }
}
