using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // Dynamic resolution draws the world into smaller targets and stretches the finished image over
    // the output before menus and the HUD, which keep the output's size. See docs/dynamic-resolution.md.
    private DynamicResolution _resolution = new(ResolutionSettings.Off);
    private bool _rescale;
    private nint _output, _outputDepth;
    private long _drawStart;
    // The controller moved the scale since the last drawn frame, so its history is stretched instead of dropped.
    // A new output size or new settings still start again.
    private bool _keepHistory, _outputResized;

    // At scale 1 the world's own color and depth targets are the output, unless edge smoothing or an HDR screen needs
    // another one.
    private bool Scaled => RenderWidth != Width || RenderHeight != Height;
    private nint Output => _output != 0 ? _output : _color;
    private nint OutputDepth => _outputDepth != 0 ? _outputDepth : _depth;
    private long OutputBytes => _output != 0 ? ((_outputFormat == FloatColor ? 8L : 4) + (_outputDepth != 0 ? 4 : 0)) * Width * Height : 0;

    /// <summary>
    /// The frame budget and scale limits. Windows with the auto preset on a hardware device aim for 60 fps between
    /// half and full scale. Other presets, software devices and offscreen hosts keep full scale. MANTIS_FRAME_BUDGET and MANTIS_RENDER_SCALE
    /// override the defaults, and offscreen hosts only take the scale from them. Setting this restarts the
    /// controller at the maximum scale on the next frame.
    /// </summary>
    public ResolutionSettings Resolution
    {
        get => _resolution.Settings;
        set
        {
            _resolution = new(value);
            _rescale = true;
            if (!_resolution.Settings.Adapts) ReleaseSpareTargets(0);
        }
    }

    /// <summary>The scale of each axis in the last frame.</summary>
    public float RenderScale { get; private set; } = 1;
    /// <summary>The controller's counts, for receipts: scale changes down and up, and probes up that missed the budget.</summary>
    public int ScaleDrops => _resolution.Drops;
    public int ScaleRaises => _resolution.Raises;
    public int MissedScaleProbes => _resolution.MissedProbes;
    /// <summary>The lowest scale used since the settings were last set.</summary>
    public float LowestRenderScale => _resolution.LowestUsed;
    /// <summary>The median frame interval of the controller's last measurement, or zero.</summary>
    public double ScaleMedianMs => _resolution.MedianMs;
    /// <summary>
    /// The interval a lower scale could not shorten, such as the display's refresh or the simulation tick, or null.
    /// While it is set the scale aims for it instead of the budget. See docs/dynamic-resolution.md.
    /// </summary>
    public double? ScalePaceMs => _resolution.PaceMs;
    /// <summary>Times the controller went back to a higher scale because a lower one did not shorten the interval.</summary>
    public int ScalePaceHolds => _resolution.PaceHolds;

    private static ResolutionSettings DefaultResolution(bool windowed, string quality, bool software)
    {
        var budget = Environment.GetEnvironmentVariable("MANTIS_FRAME_BUDGET");
        var scale = Environment.GetEnvironmentVariable("MANTIS_RENDER_SCALE");
        // Captures, sequences and benchmarks must not depend on how fast the machine is.
        if (!windowed) return ResolutionSettings.Parse("off", scale, ResolutionSettings.Off);
        // Software rasterizers are slow everywhere and their timings say little about a player's device, so they keep
        // full scale. A budget turns adaptation on for them and for explicit presets, between the default limits.
        bool adapt = quality == "auto" && !software || !string.IsNullOrWhiteSpace(budget);
        return ResolutionSettings.Parse(budget, scale, adapt ? new ResolutionSettings() : ResolutionSettings.Off);
    }

    private void ApplyRenderScale(Scene scene)
    {
        float scale = _resolution.Scale;
        // The controller keeps its own scale, so that every step it takes still changes the picture's size.
        if (scene.Temporal is { Upscale: true, Detail: < 1 and var detail } && Reconstructs(scene))
            scale = MathF.Max(scale * detail, _resolution.Settings is { Adapts: true, MinScale: var least } ? MathF.Min(scale, least) : 0);
        if (!_rescale && MathF.Abs(scale - RenderScale) < 1e-4f) return;
        _keepHistory = !_rescale && !_outputResized;
        _rescale = false;
        RenderScale = scale;
        var (width, height) = ResolutionSettings.Size(Width, Height, RenderScale);
        ResizeWorld(width, height);
        ResizeOutput();
    }

    // Feed the controller one frame's interval. Only lit frames scale: menus and 2D views are cheap.
    private void TrackResolution(double intervalMs)
    {
        if (LastFrameLit) _resolution.Frame(intervalMs);
    }

    /// <summary>
    /// Report how long the last offscreen frame took until the device finished it, for a host that learns this
    /// after <see cref="Draw"/> returns, such as a browser page waiting for submitted work. Windows and native
    /// offscreen hosts measure their own frames. Only adapting settings react.
    /// </summary>
    public void RecordFrameTime(double milliseconds)
    {
        if (_window == null) TrackResolution(milliseconds);
    }

    // True while the scale can still drop, so a slow window gives up resolution before multisampling.
    private bool ResolutionCanDrop => _resolution.Settings.Adapts && _resolution.Scale > _resolution.Settings.MinScale + 1e-4f;

    // Keep a separate output only while the world is smaller than the window, or while the picture still changes after
    // the world is done.
    private void ResizeOutput()
    {
        bool apart = Scaled || SmoothEdges || _outputFormat != Rgba;
        if (_output != 0 && (!apart || _outputShape != (Width, Height, _outputFormat, Scaled))) ReleaseOutput();
        if (!apart || _output != 0) return;
        _output = Target(Width, Height, _outputFormat, GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler);
        if (Scaled) _outputDepth = Target(Width, Height, Depth, GPUTextureUsageFlags.DepthStencilTarget);
        _outputShape = (Width, Height, _outputFormat, Scaled);
    }

    private (int Width, int Height, GPUTextureFormat Format, bool Scaled) _outputShape;

    private void ReleaseOutput()
    {
        ReleaseTarget(_output);
        ReleaseTarget(_outputDepth);
        _output = _outputDepth = 0;
    }

    // Bring the finished world to the output, stretched with bilinear filtering when it is smaller. Returns true when done.
    private bool Upscale(nint commands)
    {
        SmoothPicture(commands);
        if (_picture == Output) return true;
        BlitGPUTexture(commands, new GPUBlitInfo
        {
            Source = new() { Texture = _picture, W = (uint)RenderWidth, H = (uint)RenderHeight },
            Destination = new() { Texture = _output, W = (uint)Width, H = (uint)Height },
            LoadOp = GPULoadOp.DontCare,
            Filter = Scaled ? GPUFilter.Linear : GPUFilter.Nearest
        });
        return true;
    }
}
