using System.Reflection;
using Mantis.Graphics;
using static Mantis.Gpu.Api;
using PlatformWindow = Mantis.Platform.Window;

namespace Mantis.Native;

/// <summary>A <see cref="GpuHost"/> that opens a desktop window for presentation and input. Use it on one thread.</summary>
public sealed partial class NativeHost : GpuHost
{
    /// <summary>The engine source commit when known. Module IDs distinguish local changes at the same commit.</summary>
    public static string? SourceRevision { get; } = BuildRevision.Parse(
        typeof(NativeHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>Identify each renderer assembly independently, including local rebuilds.</summary>
    public static System.Text.Json.Nodes.JsonObject RendererModules() => new()
    {
        ["native"] = typeof(NativeHost).Module.ModuleVersionId,
        ["graphics"] = typeof(GpuHost).Module.ModuleVersionId,
        ["gpu"] = typeof(Mantis.Gpu.Api).Module.ModuleVersionId
    };

    private readonly PlatformWindow? _platformWindow;

    public NativeHost(int width, int height, bool offscreen) : this(width, height, offscreen, "Mantis") { }

    public NativeHost(int width, int height, bool offscreen, string title)
        : this(width, height, offscreen, title, "auto") { }

    public NativeHost(int width, int height, bool offscreen, string title, string quality)
        : this(width, height, ValidateQuality(quality), offscreen ? null : DesktopWindow.Open(title, width, height)) { }

    private NativeHost(int width, int height, string quality, DesktopWindow? window)
        : base(width, height, quality, window)
    {
        _platformWindow = window?.Window;
        if (window == null) return;
        window.Window.KeepDisplayOn = true;
        // Players and tests can pace a build without code: MANTIS_VSYNC=0 and MANTIS_MAX_FPS=144.
        if (Environment.GetEnvironmentVariable("MANTIS_VSYNC") == "0") Vsync = false;
        if (double.TryParse(Environment.GetEnvironmentVariable("MANTIS_MAX_FPS"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double rate) && rate > 0)
            MaxFrameRate = rate;
        // Likewise MANTIS_HDR=1 and MANTIS_SMOOTH_EDGES=1.
        if (Environment.GetEnvironmentVariable("MANTIS_HDR") == "1") HdrOutput = new();
        if (Environment.GetEnvironmentVariable("MANTIS_SMOOTH_EDGES") == "1") SmoothEdges = true;
    }

    /// <summary>
    /// The desktop window, or null for an offscreen host. Game-owned loops use it for mouse capture and text input,
    /// and any game for fullscreen modes, monitors, the icon, the pointer and the clipboard.
    /// </summary>
    public PlatformWindow? Window => _platformWindow;

    /// <summary>Change the window caption, for example to report a failed hot reload. Offscreen hosts ignore it.</summary>
    public void SetTitle(string title)
    {
        if (_platformWindow != null) _platformWindow.Title = title;
    }

    public IEnumerable<string> Poll()
    {
        foreach (var input in PollInputs(false)) yield return input.Name;
    }

    /// <summary>A resizable Mantis.Platform window with a high-density drawable.</summary>
    private sealed class DesktopWindow(PlatformWindow window) : IGpuWindow
    {
        public PlatformWindow Window => window;

        public static DesktopWindow Open(string title, int width, int height) =>
            new(PlatformWindow.Open(title, width, height));

        public (uint Width, uint Height) Pixels() =>
            window.PixelSize is var (w, h) && w > 0 && h > 0 ? ((uint)w, (uint)h) : (0, 0);

        public double? RefreshRate => !window.Disposed && window.Monitor is { Current.RefreshRate: > 0 } monitor ? monitor.Current.RefreshRate : null;

        public HdrScreen? HdrScreen => window.Hdr is { } hdr ? new(hdr.Active, hdr.White, hdr.Headroom) : null;

        public void ShowHdr(bool hdr)
        {
            if (!window.Disposed) window.ShowHdr(hdr);
        }

        // The native handles behind the window, for the WebGPU surface.
        public SurfaceSource Surface()
        {
            var surface = window.Surface();
            var kind = surface.Kind switch
            {
                Mantis.Platform.SurfaceKind.Win32 => SurfaceKind.Win32,
                Mantis.Platform.SurfaceKind.MetalLayer => SurfaceKind.MetalLayer,
                Mantis.Platform.SurfaceKind.AndroidWindow => SurfaceKind.AndroidWindow,
                Mantis.Platform.SurfaceKind.Wayland => SurfaceKind.Wayland,
                _ => SurfaceKind.Xlib
            };
            return new(kind, surface.Display, surface.Handle);
        }

        public void Dispose() => window.Dispose();
    }
}
