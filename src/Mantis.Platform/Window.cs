using System.Runtime.InteropServices;

namespace Mantis.Platform;

public enum SurfaceKind { Xlib, Wayland, Win32, MetalLayer, AndroidWindow }

/// <summary>
/// Native handles for a GPU surface: X11 Display and Window, Win32 HINSTANCE and HWND, a CAMetalLayer or an ANativeWindow.
/// </summary>
public readonly record struct NativeSurface(SurfaceKind Kind, nint Display, nint Handle);

/// <summary>
/// A top-level window with a high-density drawable. Create, poll and dispose it on one thread; on macOS
/// that must be the main thread. Linux uses X11 (XWayland on Wayland desktops) or native Wayland, Windows uses
/// Win32 and macOS uses Cocoa with a CAMetalLayer. On Android and iOS it is the whole screen of the app, see <see cref="Phone"/>.
/// </summary>
public sealed class Window : IDisposable
{
    private static readonly List<Window> Windows = [];
    private static PosixSignalRegistration[]? _signals;
    internal readonly WindowBackend Backend;
    private string _title;
    private bool _relative, _text, _holdsDisplay;
    private CursorState _cursor = new(true, CursorShape.Arrow, false);
    private WindowMode _mode;

    private Window(string title, WindowBackend backend)
    {
        _title = title;
        Backend = backend;
    }

    /// <summary>
    /// Open a window whose client area has the given size in window units: pixels on X11 and Windows, points on
    /// macOS (where the drawable is larger on Retina displays), as with SDL.
    /// </summary>
    public static Window Open(string title, int width, int height, bool resizable = true) =>
        Open(title, width, height, new WindowOptions { Resizable = resizable });

    /// <summary>Open a window on a chosen monitor, optionally straight into fullscreen.</summary>
    public static Window Open(string title, int width, int height, WindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (options.DisplayMode != null && options.Mode != WindowMode.ExclusiveFullscreen)
            throw new ArgumentException("A display mode needs exclusive fullscreen.", nameof(options));
        WindowBackend backend;
        bool resizable = options.Resizable;
        if (Phone.Enabled) backend = new PhoneWindow();
        else if (OperatingSystem.IsWindows()) backend = new Windows.Win32Window(title, width, height, resizable);
        else if (OperatingSystem.IsMacOS()) backend = new MacOS.CocoaWindow(title, width, height, resizable);
        else backend = LinuxDriver() == "wayland"
            ? new Linux.WaylandWindow(title, width, height, resizable)
            : new Linux.X11Window(title, width, height, resizable);
        var window = new Window(title, backend) { Resizable = resizable };
        lock (Windows)
        {
            Windows.Add(window);
            // Like SDL, turn SIGINT and SIGTERM into a quit event while a window is open.
            if (!OperatingSystem.IsWindows() && !Phone.Enabled && _signals == null)
                _signals = [PosixSignalRegistration.Create(PosixSignal.SIGINT, Interrupt),
                    PosixSignalRegistration.Create(PosixSignal.SIGTERM, Interrupt)];
        }
        try
        {
            var monitor = options.Monitor == null ? null : backend.Monitors().FirstOrDefault(m => m.Id == options.Monitor)
                ?? throw new ArgumentException($"No monitor '{options.Monitor}' is connected.", nameof(options));
            if (options.Mode != WindowMode.Windowed) window.SetMode(options.Mode, monitor, options.DisplayMode);
            else if (monitor != null) backend.MoveToMonitor(monitor);
        }
        catch
        {
            window.Dispose();
            throw;
        }
        return window;
    }

    /// <summary>
    /// The Linux window system: MANTIS_VIDEO_DRIVER when set, X11 when DISPLAY is set (XWayland on Wayland desktops,
    /// which keeps title bars on GNOME), otherwise Wayland.
    /// </summary>
    internal static string LinuxDriver()
    {
        string? driver = Environment.GetEnvironmentVariable("MANTIS_VIDEO_DRIVER");
        if (driver is "x11" or "wayland") return driver;
        if (!string.IsNullOrEmpty(driver))
            throw new PlatformNotSupportedException($"Unknown MANTIS_VIDEO_DRIVER '{driver}'. Linux supports x11 and wayland.");
        return string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) &&
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) ? "wayland" : "x11";
    }

    /// <summary>
    /// Keep the screen from dimming, sleeping or locking while this window has the focus and is not minimized. Off by
    /// default. A desktop does not count gamepad input as activity, so a game wants this on. It takes effect as events
    /// are polled.
    /// </summary>
    public bool KeepDisplayOn { get; set; }

    private void HoldDisplay(bool hold)
    {
        if (_holdsDisplay == hold) return;
        _holdsDisplay = hold;
        if (hold) DisplaySleep.Hold();
        else DisplaySleep.Release();
        Backend.HoldDisplay(hold);
    }

    private static void Interrupt(PosixSignalContext context)
    {
        context.Cancel = true;
        EventQueue.Push(Event.Of(EventKind.Quit));
    }

    /// <summary>The first open window, or null.</summary>
    public static Window? Current
    {
        get { lock (Windows) return Windows.Count > 0 ? Windows[0] : null; }
    }

    public bool Disposed { get; private set; }
    public bool Resizable { get; private init; }

    /// <summary>The window system in use: win32, cocoa, x11, wayland, android or ios.</summary>
    public string Driver => Backend.Driver;

    public string Title
    {
        get => _title;
        set
        {
            ObjectDisposedException.ThrowIf(Disposed, this);
            Backend.SetTitle(_title = value);
        }
    }

    /// <summary>The drawable size in pixels, or zero while minimized.</summary>
    public (int Width, int Height) PixelSize => Disposed ? (0, 0) : Backend.PixelSize;

    /// <summary>The ratio of pixels to the desktop's nominal 96 DPI units, such as 1.5 at 144 DPI.</summary>
    public float DisplayScale => Disposed ? 1 : Backend.DisplayScale;

    public bool HasFocus => !Disposed && Backend.HasFocus;

    /// <summary>The native handles for a GPU surface. On macOS the first call attaches a CAMetalLayer.</summary>
    public NativeSurface Surface()
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        return Backend.Surface();
    }

    /// <summary>Hide and confine the pointer and report only relative motion.</summary>
    public bool RelativeMouse
    {
        get => _relative;
        set
        {
            ObjectDisposedException.ThrowIf(Disposed, this);
            if (_relative == value) return;
            _relative = value;
            Backend.SetRelativeMouse(value);
        }
    }

    /// <summary>Emit <see cref="EventKind.TextInput"/> for typed characters, including composed ones where supported.</summary>
    public bool TextInput
    {
        get => _text;
        set
        {
            ObjectDisposedException.ThrowIf(Disposed, this);
            if (_text == value) return;
            _text = value;
            Backend.SetTextInput(value);
        }
    }

    /// <summary>Resize the client area, in window units, and wait briefly until the window system applies it.</summary>
    public bool Resize(int width, int height)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        return Backend.Resize(width, height);
    }

    /// <summary>Windowed, borderless fullscreen or exclusive fullscreen.</summary>
    public WindowMode Mode => _mode;

    /// <summary>The monitor that holds most of the window, or null when the platform cannot tell.</summary>
    public Monitor? Monitor
    {
        get
        {
            ObjectDisposedException.ThrowIf(Disposed, this);
            return Backend.CurrentMonitor();
        }
    }

    /// <summary>
    /// How the window's screen shows HDR now, or null when the platform cannot tell, as on Linux. Cheap enough to read
    /// every frame.
    /// </summary>
    public HdrDisplay? Hdr => Disposed ? null : Backend.Hdr;

    /// <summary>
    /// Tell the window that its GPU surface holds linear light with values above white, or standard colors again. Only
    /// macOS needs to know.
    /// </summary>
    public void ShowHdr(bool hdr)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        Backend.ShowHdr(hdr);
    }

    /// <summary>
    /// Switch between windowed and fullscreen modes at runtime. <paramref name="monitor"/> picks the monitor to cover
    /// (or, when windowed, to move to); null keeps the current one. <paramref name="displayMode"/> changes the
    /// monitor's resolution and only applies to <see cref="WindowMode.ExclusiveFullscreen"/>. Returns false when the
    /// window system refused, leaving the previous mode.
    /// </summary>
    public bool SetMode(WindowMode mode, Monitor? monitor = null, DisplayMode? displayMode = null)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        if (displayMode != null && mode != WindowMode.ExclusiveFullscreen)
            throw new ArgumentException("A display mode needs exclusive fullscreen.", nameof(displayMode));
        monitor ??= Backend.CurrentMonitor() ?? Monitors.Primary;
        if (!Backend.SetMode(mode, monitor, displayMode)) return false;
        _mode = mode;
        return true;
    }

    /// <summary>
    /// Set the window, taskbar and dock icon from straight RGBA pixels, rows top to bottom. Square sizes such as
    /// 32, 64 or 256 work best. macOS shows it in the Dock, since its windows have no icons.
    /// </summary>
    public void SetIcon(int width, int height, ReadOnlySpan<byte> rgba)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (rgba.Length != checked(width * height * 4))
            throw new ArgumentException($"Expected {width * height * 4} bytes of RGBA for a {width}x{height} icon.", nameof(rgba));
        Backend.SetIcon(width, height, rgba);
    }

    /// <summary>Show the pointer over the window. Relative mouse mode hides it regardless.</summary>
    public bool CursorVisible
    {
        get => _cursor.Visible;
        set => UpdateCursor(_cursor with { Visible = value });
    }

    /// <summary>Keep the pointer inside the client area while the window has focus.</summary>
    public bool CursorConfined
    {
        get => _cursor.Confined;
        set => UpdateCursor(_cursor with { Confined = value });
    }

    /// <summary>The pointer's shape over the client area.</summary>
    public CursorShape Cursor
    {
        get => _cursor.Shape;
        set => UpdateCursor(_cursor with { Shape = value });
    }

    private void UpdateCursor(CursorState state)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        if (state == _cursor) return;
        _cursor = state;
        Backend.SetCursor(state);
    }

    /// <summary>
    /// The pointer's position over the client area in window units from the top left, or null when it is
    /// elsewhere or unknown.
    /// </summary>
    public (double X, double Y)? CursorPosition => Disposed ? null : Backend.CursorPosition();

    /// <summary>
    /// Move the pointer to a point in the client area, in window units from the top left. Returns false where the
    /// window system does not let applications move the pointer, as on Wayland outside relative mode.
    /// </summary>
    public bool WarpCursor(double x, double y)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        return Backend.WarpCursor(x, y);
    }

    internal static void PumpAll()
    {
        Window[] open;
        lock (Windows) open = [.. Windows];
        foreach (var window in open)
        {
            window.Backend.Pump();
            if (!window.Disposed) window.HoldDisplay(window.KeepDisplayOn && window.HasFocus && window.PixelSize.Width > 0);
        }
    }

    public void Dispose()
    {
        if (Disposed) return;
        Disposed = true;
        HoldDisplay(false);
        Backend.Dispose();
        lock (Windows)
        {
            Windows.Remove(this);
            if (Windows.Count == 0 && _signals != null)
            {
                foreach (var signal in _signals) signal.Dispose();
                _signals = null;
            }
        }
    }
}

/// <summary>The pointer settings a backend applies outside relative mouse mode.</summary>
internal readonly record struct CursorState(bool Visible, CursorShape Shape, bool Confined);

/// <summary>One window-system implementation. Called only from the thread that owns the window.</summary>
internal abstract class WindowBackend : IDisposable
{
    public abstract string Driver { get; }
    public abstract (int Width, int Height) PixelSize { get; }
    public abstract float DisplayScale { get; }
    public abstract bool HasFocus { get; }
    public abstract NativeSurface Surface();
    public abstract void SetTitle(string title);
    public abstract void SetRelativeMouse(bool enabled);
    public abstract void SetTextInput(bool enabled);
    public abstract bool Resize(int width, int height);
    public abstract IReadOnlyList<Monitor> Monitors();
    public abstract Monitor? CurrentMonitor();
    public abstract void MoveToMonitor(Monitor monitor);
    public abstract bool SetMode(WindowMode mode, Monitor? monitor, DisplayMode? displayMode);
    public abstract void SetIcon(int width, int height, ReadOnlySpan<byte> rgba);
    public abstract void SetCursor(CursorState state);
    public abstract (double X, double Y)? CursorPosition();
    public abstract bool WarpCursor(double x, double y);
    public abstract string? GetClipboard();
    public abstract bool SetClipboard(string text);
    public abstract void Pump();
    public abstract void Dispose();

    public virtual HdrDisplay? Hdr => null;
    public virtual void ShowHdr(bool hdr) { }

    /// <summary>Keep the display on through the window system itself, next to what <see cref="DisplaySleep"/> asks for.</summary>
    public virtual void HoldDisplay(bool hold) { }

    /// <summary>The monitor whose bounds overlap a rectangle the most, or the primary one.</summary>
    protected static Monitor? MostOverlap(IReadOnlyList<Monitor> monitors, int x, int y, int width, int height)
    {
        Monitor? best = null;
        long bestArea = -1;
        foreach (var m in monitors)
        {
            long w = Math.Min(x + width, m.X + m.Width) - Math.Max(x, m.X);
            long h = Math.Min(y + height, m.Y + m.Height) - Math.Max(y, m.Y);
            long area = w > 0 && h > 0 ? w * h : 0;
            if (area > bestArea || area == bestArea && m.Primary && best is { Primary: false })
            {
                best = m;
                bestArea = area;
            }
        }
        return best;
    }

    /// <summary>Queue text without control characters, as typed text events never carry them.</summary>
    protected static void PushText(string? text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Span<char> kept = text.Length <= 64 ? stackalloc char[text.Length] : new char[text.Length];
        int n = 0;
        foreach (char c in text)
            if (c >= ' ' && c != '\u007f') kept[n++] = c;
        if (n > 0) EventQueue.Push(Event.TextOf(new string(kept[..n])));
    }
}
