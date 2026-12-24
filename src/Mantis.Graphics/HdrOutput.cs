using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>What a player's settings ask of an HDR screen. See <see cref="GpuHost.HdrOutput"/>.</summary>
/// <param name="Brightness">
/// The brightness of white, such as the text of a menu, as a multiple of the desktop's own white. From 0.25 to 4.
/// </param>
/// <param name="Peak">
/// How many times brighter than white the brightest highlight may be, from 1 to 100. Null uses what the screen reports,
/// or <see cref="DefaultPeak"/> where it reports nothing, as in a browser.
/// </param>
public sealed record HdrOutput(float Brightness = 1, float? Peak = null)
{
    /// <summary>The peak where neither the player nor the screen gives one.</summary>
    public const float DefaultPeak = 4;

    internal void Validate()
    {
        if (!(Brightness is >= .25f and <= 4)) throw new ArgumentOutOfRangeException(nameof(Brightness), "Expected 0.25 to 4.");
        if (Peak is { } peak && !(peak is >= 1 and <= 100)) throw new ArgumentOutOfRangeException(nameof(Peak), "Expected 1 to 100.");
    }
}

/// <summary>The screen that a window is on, as its system describes it now.</summary>
/// <param name="Active">Whether it shows HDR. A screen that can but is switched to standard output in the system settings does not.</param>
/// <param name="White">The value of the desktop's white in linear light, where the window's surface has 1 at 80 nits. Otherwise 1.</param>
/// <param name="Headroom">How many times brighter than that white the screen can get, or null when unknown.</param>
public readonly record struct HdrScreen(bool Active, float White = 1, float? Headroom = null);

// The picture between the end of the world and the window: smoothed edges, and more range than eight bits on an HDR
// screen. Without either nothing here compiles, allocates or records anything, and the other passes stay the same.
public partial class GpuHost
{
    private const long ScreenCheckMs = 2000;
    // What the output, and everything drawn over the world, is stored in.
    private GPUTextureFormat _outputFormat = Rgba;
    private HdrOutput? _hdrOutput;
    private HdrScreen _hdrScreen;
    // How far above white this frame may go. 1 on a standard output.
    private float _headroom = 1;
    private bool _surfaceHdr, _swapHdr;
    private long _surfaceChecked = long.MinValue;
    private nint _overlayPipeline, _presentPipeline, _smoothPipeline;
    // Where the world's finished picture is at the moment, and the targets between it and the output.
    private nint _picture, _graded, _smoothed;
    private (int Width, int Height, GPUTextureFormat Format) _gradedShape, _smoothedShape;
    private bool _smoothing;

    /// <summary>
    /// Show highlights brighter than white on an HDR screen. Null, the default, keeps the standard output. With a value the
    /// host switches as soon as the window is on a screen that shows HDR, and back when it is not, so a game can leave
    /// it on. Only scenes with <see cref="Scene.HdrExposure"/> have such highlights. The rest keeps its look, and white in the
    /// interface is the desktop's white. A change between frames, such as from a settings screen, takes effect with the
    /// next one. An offscreen host draws as if for a screen with the given peak. See docs/hdr.md.
    /// </summary>
    public HdrOutput? HdrOutput
    {
        get => _hdrOutput;
        set
        {
            value?.Validate();
            _hdrOutput = value;
        }
    }

    /// <summary>off, active, or unavailable while the screen or the window cannot show HDR.</summary>
    public string HdrOutputStatus { get; private set; } = "off";
    /// <summary>Why the output is unavailable, otherwise null.</summary>
    public string? HdrOutputReason { get; private set; }
    /// <summary>How many times brighter than white the last frame could get. 1 without an active HDR output.</summary>
    public float HdrHeadroom => _headroom;

    /// <summary>
    /// The screen the window is on now. A settings page offers <see cref="HdrOutput"/> while it is active. Players can move
    /// the window or switch HDR in the system settings at any time, so ask again when the page draws.
    /// </summary>
    public HdrScreen HdrScreen
    {
        get
        {
            if (_window == null || !_claimed) return default;
            var screen = _window.HdrScreen;
            if (screen is { Active: false }) return screen.Value;
            // Asking a surface can take a driver a while. One that already shows HDR needs it only where nothing else tells.
            long now = Environment.TickCount64;
            if ((!_swapHdr || screen == null) && (_surfaceChecked == long.MinValue || now - _surfaceChecked >= ScreenCheckMs))
            {
                _surfaceChecked = now;
                _surfaceHdr = GPUSwapchainSupportsHdr(_device, _surface);
            }
            return (screen ?? new(true)) with { Active = _surfaceHdr };
        }
    }

    /// <summary>
    /// Smooth the edges in the finished picture of a lit scene with FXAA, before menus and the HUD. It costs one small pass at
    /// any scene size and blurs fine detail a little. It is for players who want neither multisampling nor
    /// <see cref="Scene.Temporal"/>, and frames with temporal anti-aliasing or a pixelated <see cref="Lens"/> skip it.
    /// A change between frames takes effect with the next one. See docs/edge-smoothing.md.
    /// </summary>
    public bool SmoothEdges { get; set; }

    private int OutputPixelBytes => _outputFormat == FloatColor ? 8 : 4;

    private long PictureBytes => Bytes(_graded, _gradedShape) + Bytes(_smoothed, _smoothedShape);
    private static long Bytes(nint target, (int Width, int Height, GPUTextureFormat Format) shape) =>
        target == 0 ? 0 : (shape.Format == FloatColor ? 8L : 4) * shape.Width * shape.Height;

    // Before anything of the frame asks for the window's image or a program that draws into the output.
    private void ApplyHdrOutput()
    {
        // Debug captures hold exact values of eight bits.
        var wanted = _debug == DebugView.None ? _hdrOutput : null;
        string? reason = null;
        if (wanted != null)
        {
            _hdrScreen = _window == null ? new(true) : HdrScreen;
            if (!GPUTextureSupportsFormat(_device, FloatColor, GPUTextureType.TextureType2D, SampledColor))
                reason = "The device cannot render to a sampled RGBA16F texture.";
            else if (!_hdrScreen.Active)
                reason = "The window is not on a screen that shows HDR, or HDR is off in the system settings.";
        }
        bool active = wanted != null && reason == null;
        HdrOutputStatus = active ? "active" : wanted != null ? "unavailable" : "off";
        HdrOutputReason = reason;
        _headroom = active ? Math.Clamp(wanted!.Peak ?? _hdrScreen.Headroom / wanted.Brightness ?? Mantis.Graphics.HdrOutput.DefaultPeak, 1, 100) : 1;
        if (_claimed && _swapHdr != active)
        {
            _swapHdr = active;
            SetGPUSwapchainHdr(_surface, active);
            _window!.ShowHdr(active);
        }
        SetOutputFormat(active ? FloatColor : Rgba);
    }

    private void SetOutputFormat(GPUTextureFormat format)
    {
        if (_outputFormat != format)
        {
            _outputFormat = format;
            // Programs stay in the pool, so switching back compiles nothing.
            if (_postPipeline != 0) ReleasePipeline(_postPipeline);
            if (_uiPipeline != 0) ReleasePipeline(_uiPipeline);
            if (_overlayPipeline != 0) ReleasePipeline(_overlayPipeline);
            if (_shapePipeline != 0) ReleasePipeline(_shapePipeline);
            if (_smoothPipeline != 0) ReleasePipeline(_smoothPipeline);
            _postPipeline = _uiPipeline = _overlayPipeline = _shapePipeline = _smoothPipeline = 0;
            ReleaseCanvasOutput();
            ReleaseScreens();
            if (_download != 0) ReleaseGPUTransferBuffer(_device, _download);
            _download = 0;
        }
        ResizeOutput();
    }

    // Plain overlay meshes. The program for the world draws them while both have eight bits.
    private nint OverlayPipeline => _outputFormat == Rgba ? _pipeline
        : _overlayPipeline != 0 ? _overlayPipeline : _overlayPipeline = CreatePipeline("scene", 1, format: _outputFormat);

    // Choose where the post pass writes, or where the world is without one. Without smoothing or HDR that is always _color.
    private void PreparePicture(RenderPlan plan, Scene scene)
    {
        bool post = plan.Has(FrameStage.PostProcess), hdr = _outputFormat == FloatColor;
        _smoothing = SmoothEdges && _debug == DebugView.None && scene.Lighting.HasValue && scene.Panes.Count == 0
            && !(_temporalActive && _history[0] != 0) && (scene.Lens ?? new()).BlockSize(RenderHeight) <= 1;
        // One pass writes the output itself. An earlier one of two writes a target at the size of the world.
        bool between = _smoothing || Scaled;
        Keep(ref _graded, ref _gradedShape, post && hdr && between);
        Keep(ref _smoothed, ref _smoothedShape, _smoothing && Scaled);
        _picture = !post ? _color : !between ? Output : hdr ? _graded : _color;
        if (_smoothing && _smoothPipeline == 0) _smoothPipeline = PicturePipeline("smooth", _outputFormat);

        void Keep(ref nint target, ref (int, int, GPUTextureFormat) shape, bool wanted)
        {
            var size = (RenderWidth, RenderHeight, _outputFormat);
            if (target != 0 && (!wanted || shape != size))
            {
                ReleaseTarget(target);
                target = 0;
            }
            if (!wanted || target != 0) return;
            target = Target(RenderWidth, RenderHeight, _outputFormat, SampledColor);
            shape = size;
        }
    }

    private void ReleasePicture(bool pipelines)
    {
        ReleaseTarget(_graded);
        ReleaseTarget(_smoothed);
        _graded = _smoothed = 0;
        if (!pipelines) return;
        if (_overlayPipeline != 0) ReleasePipeline(_overlayPipeline);
        if (_presentPipeline != 0) ReleasePipeline(_presentPipeline);
        if (_smoothPipeline != 0) ReleasePipeline(_smoothPipeline);
        _overlayPipeline = _presentPipeline = _smoothPipeline = 0;
    }

    // Once per frame, after the last pass over the world.
    private void SmoothPicture(nint commands)
    {
        if (!_smoothing) return;
        _smoothing = false;
        nint target = Scaled ? _smoothed : Output;
        DrawPicture(commands, _smoothPipeline, _picture, target, default);
        _picture = target;
        _activeEffects.Add("smooth-edges");
    }

    // Desktop surfaces hold linear light. A canvas keeps the encoding of the output.
    private void PresentHdr(nint commands, nint screen, uint width, uint height)
    {
        if (_presentPipeline == 0) _presentPipeline = PicturePipeline("present", FloatColor);
        float white = _hdrScreen.White * (_hdrOutput?.Brightness ?? 1);
        DrawPicture(commands, _presentPipeline, Output, screen, new(1f / width, 1f / height, white, OperatingSystem.IsBrowser() ? 1 : 0),
            smooth: _fixedOutput && (Width > width || Height > height));
    }

    private void DrawPicture(nint commands, nint pipeline, nint source, nint target, Vector4 data, bool smooth = true)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = target, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, pipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> picture = [new() { Texture = source, Sampler = smooth ? UiSampler : _sampler }];
            BindGPUFragmentSamplers(pass, 0, picture, 1);
            var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in data, 1));
            PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    private nint PicturePipeline(string name, GPUTextureFormat format) =>
        Pooled(new(name, Format: format), () => BuildPicturePipeline(name, format));

    // One triangle over the whole target, without blending.
    private nint BuildPicturePipeline(string name, GPUTextureFormat format)
    {
        nint vertex = EngineShader("fill.vert", GPUShaderStage.Vertex, 0, 0), fragment = 0;
        try
        {
            fragment = EngineShader($"{name}.frag", GPUShaderStage.Fragment, 1, 1);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName(name, null, GPUSampleCount.SampleCount1, format),
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = false, EnableDepthWrite = false },
                TargetInfo = new() { HasDepthStencilTarget = false }
            };
            ReadOnlySpan<GPUColorTargetDescription> targets = [new() { Format = format }];
            return Require(CreateGPUGraphicsPipeline(_device, info, [], [], targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    // An HDR frame for a PNG: everything above white is white.
    private static byte[] Clip(ReadOnlySpan<Half> picture)
    {
        var bytes = new byte[picture.Length];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)MathF.Round(255 * Math.Clamp((float)picture[i], 0, 1));
        return bytes;
    }
}
