using System.Runtime.InteropServices.JavaScript;
using Mantis.Graphics;
using Mantis.Rendering;

namespace Mantis.Web;

/// <summary>
/// Draws scenes into the page canvas with the same WebGPU renderer as the desktop. The page installs gpu.js
/// with createRenderer in webgpu.js before .NET draws. The host is created on the first frame.
/// </summary>
internal sealed partial class WebRenderer : IDisposable
{
    private GpuHost? _host;
    private int _generation;
    private DebugView _debug;
    private static bool _profiling, _tracing;

    /// <summary>The renderer behind the canvas, with the same counters and statuses as a desktop host.</summary>
    public GpuHost Host
    {
        get
        {
            // The page replaced a lost device. Everything the old renderer uploaded went with it.
            if (_host != null && Generation() != _generation)
            {
                var previous = _host;
                _host = null;
                previous.Dispose();
                Open(previous);
            }
            return _host ?? Open(null);
        }
    }

    private GpuHost Open(GpuHost? previous)
    {
        _generation = Generation();
        _host = Open();
        if (previous != null) _host.ContinueFrom(previous);
        return _host;
    }

    /// <summary>The frame trace, or null before the first frame opened the renderer.</summary>
    public FrameTrace? Trace => _host?.Trace;

    /// <summary>Whether frame traces include pose changes, for ?trace-frames=1 on the page. See docs/frame-traces.md.</summary>
    [JSExport]
    public static void EnableTracing() => _tracing = true;

    // A capturing page, such as a test, draws offscreen and reads each frame back instead of presenting.
    private static GpuHost Open()
    {
        var host = new GpuHost(Math.Max(CanvasWidth(), 1), Math.Max(CanvasHeight(), 1), Quality(),
            Capture() ? null : new CanvasWindow())
        {
            ProfileFrames = _profiling
        };
        host.Trace.Detailed = _tracing;
        // A page can turn these on before its first frame. A game changes them on the host later.
        if (PageHdr()) host.HdrOutput = new();
        host.SmoothEdges = PageSmoothEdges();
        try
        {
            // Film playback's defaults apply over the host's, and the page's budget and scale parameters over those,
            // each only for the half it sets, as the desktop's environment does. A budget alone keeps the film's range.
            var resolution = ResolutionSettings.Layer(PageResolution(), ResolutionSettings.Layer(FilmResolution(), host.Resolution));
            if (resolution != host.Resolution) host.Resolution = resolution;
        }
        catch
        {
            host.Dispose();
            throw;
        }
        return host;
    }

    /// <summary>
    /// The dynamic resolution of the canvas: its frame budget and scale limits. Tests and pages may change it
    /// between frames. See docs/dynamic-resolution.md.
    /// </summary>
    public ResolutionSettings Resolution
    {
        get => Host.Resolution;
        set => Host.Resolution = value;
    }

    [JSImport("resolution", "renderer")]
    private static partial string? PageResolution();

    [JSImport("hdr", "renderer")]
    private static partial bool PageHdr();

    [JSImport("smoothEdges", "renderer")]
    private static partial bool PageSmoothEdges();

    [JSImport("filmResolution", "renderer")]
    private static partial string? FilmResolution();

    /// <summary>History resets of temporal anti-aliasing since the renderer started, and the latest reason.</summary>
    public int TemporalResets => _host?.TemporalResets ?? 0;
    public string? TemporalResetReason => _host?.TemporalResetReason;
    /// <summary>Frames blended since the last reset in the last drawn frame.</summary>
    public int TemporalFrame => _host?.TemporalFrame ?? 0;

    /// <summary>Reflection history resets since the renderer started, and the latest reason.</summary>
    public int ReflectionResets => _host?.ReflectionResets ?? 0;
    public string? ReflectionResetReason => _host?.ReflectionResetReason;

    /// <summary>
    /// Start new temporal and reflection histories and jump automatic exposure to its metered
    /// value on the next frame, for example after a replay seek.
    /// </summary>
    public void ResetHistory() => _host?.ResetHistory();

    /// <summary>Draw one channel of the lit world instead of the shaded frame, as on the desktop. See docs/render-debug.md.</summary>
    public DebugView Debug
    {
        get => _debug;
        set
        {
            _debug = Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
            if (_host != null) _host.Debug = value;
        }
    }

    /// <summary>Measure command recording on the performance clock, as NativeHost.ProfileFrames does.</summary>
    [JSExport]
    public static void EnableProfiling() => _profiling = true;

    /// <summary>Canvas drawing buffer size in pixels. Hosts resize the canvas before drawing.</summary>
    public int OutputWidth => CanvasWidth();
    public int OutputHeight => CanvasHeight();

    [JSImport("canvasWidth", "renderer")]
    private static partial int CanvasWidth();

    [JSImport("canvasHeight", "renderer")]
    private static partial int CanvasHeight();

    [JSImport("quality", "renderer")]
    private static partial string Quality();

    /// <summary>Whether the page lost its device and has not opened another one yet.</summary>
    [JSImport("lost", "renderer")]
    private static partial bool Lost();

    /// <summary>How often the page opened another device after a lost one.</summary>
    [JSImport("generation", "renderer")]
    private static partial int Generation();

    [JSImport("beginSubmission", "renderer")]
    private static partial void BeginSubmission();

    /// <summary>Publish the last frame's profile as window.mantisProfile.</summary>
    [JSImport("profile", "renderer")]
    private static partial void Profile(string json);

    [JSImport("capture", "renderer")]
    private static partial bool Capture();

    /// <summary>Hand the drawn frame to the page, which copies it into a readable buffer.</summary>
    [JSImport("frame", "renderer")]
    private static partial void Frame(nint texture, int width, int height, bool hdr);

    public void Render(Scene scene)
    {
        // The canvas keeps its last picture until the page has another device. Then the page draws again.
        if (Lost()) return;
        if (_profiling) BeginSubmission();
        var host = Host;
        host.Debug = _debug;
        if (host.Windowed) host.FollowWindow();
        else if (CanvasWidth() > 0 && CanvasHeight() > 0) host.Resize(CanvasWidth(), CanvasHeight());
        var camera = scene.ViewProjection;
        long before = _profiling ? GC.GetAllocatedBytesForCurrentThread() : 0;
        host.Draw(scene);
        long allocated = _profiling ? GC.GetAllocatedBytesForCurrentThread() - before : 0;
        if (!host.Windowed) Frame(Mantis.Gpu.Api.GetGPUTextureNative(host.OutputTexture), host.Width, host.Height, host.HdrOutputStatus == "active");
        if (_profiling) Profile(WithCamera(host.ProfileJson(), camera, allocated));
    }

    // The scene's camera, in the desktop profile's row order, so tests can compare views between frames and hosts.
    private static string WithCamera(string json, System.Numerics.Matrix4x4 m, long allocated)
    {
        var text = new System.Text.StringBuilder("{\"recordAllocatedBytes\":").Append(allocated).Append(",\"viewProjection\":[");
        float[] values = [m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24,
            m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44];
        for (int i = 0; i < values.Length; i++)
            text.Append(i == 0 ? "" : ",").Append(values[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        return text.Append("],").Append(json, 1, json.Length - 1).ToString();
    }

    public void Dispose() => _host?.Dispose();
}
