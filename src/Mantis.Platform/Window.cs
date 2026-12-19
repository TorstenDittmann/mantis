using System.Runtime.InteropServices;

namespace Mantis.Platform;

public enum SurfaceKind { Xlib, Wayland, Win32, MetalLayer }

/// <summary>Native handles for a GPU surface: X11 Display and Window, Win32 HINSTANCE and HWND, or a CAMetalLayer.</summary>
public readonly record struct NativeSurface(SurfaceKind Kind, nint Display, nint Handle);

/// <summary>
/// A top-level window with a high-density drawable. Create, poll and dispose it on one thread; on macOS
/// that must be the main thread. Linux uses X11 (XWayland on Wayland desktops), Windows uses Win32 and
/// macOS uses Cocoa with a CAMetalLayer.
/// </summary>
public sealed class Window : IDisposable
{
    private static readonly List<Window> Windows = [];
    private static PosixSignalRegistration[]? _signals;
    private readonly WindowBackend _backend;
    private string _title;
    private bool _relative, _text;

    private Window(string title, WindowBackend backend)
    {
        _title = title;
        _backend = backend;
    }

    /// <summary>
    /// Open a window whose client area has the given size in window units: pixels on X11 and Windows, points on
    /// macOS (where the drawable is larger on Retina displays), as with SDL.
    /// </summary>
    public static Window Open(string title, int width, int height, bool resizable = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        WindowBackend backend;
        if (OperatingSystem.IsWindows()) backend = new Windows.Win32Window(title, width, height, resizable);
        else if (OperatingSystem.IsMacOS()) backend = new MacOS.CocoaWindow(title, width, height, resizable);
        else
        {
            string? driver = Environment.GetEnvironmentVariable("MANTIS_VIDEO_DRIVER");
            if (driver is not (null or "" or "x11"))
                throw new PlatformNotSupportedException($"Unknown MANTIS_VIDEO_DRIVER '{driver}'. Linux supports x11.");
            backend = new Linux.X11Window(title, width, height, resizable);
        }
        var window = new Window(title, backend) { Resizable = resizable };
        lock (Windows)
        {
            Windows.Add(window);
            // Like SDL, turn SIGINT and SIGTERM into a quit event while a window is open.
            if (!OperatingSystem.IsWindows() && _signals == null)
                _signals = [PosixSignalRegistration.Create(PosixSignal.SIGINT, Interrupt),
                    PosixSignalRegistration.Create(PosixSignal.SIGTERM, Interrupt)];
        }
        return window;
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

    public string Title
    {
        get => _title;
        set
        {
            ObjectDisposedException.ThrowIf(Disposed, this);
            _backend.SetTitle(_title = value);
        }
    }

    /// <summary>The drawable size in pixels, or zero while minimized.</summary>
    public (int Width, int Height) PixelSize => Disposed ? (0, 0) : _backend.PixelSize;

    /// <summary>The ratio of pixels to the desktop's nominal 96 DPI units, such as 1.5 at 144 DPI.</summary>
    public float DisplayScale => Disposed ? 1 : _backend.DisplayScale;

    public bool HasFocus => !Disposed && _backend.HasFocus;

    /// <summary>The native handles for a GPU surface. On macOS the first call attaches a CAMetalLayer.</summary>
    public NativeSurface Surface()
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        return _backend.Surface();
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
            _backend.SetRelativeMouse(value);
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
            _backend.SetTextInput(value);
        }
    }

    /// <summary>Resize the client area, in window units, and wait briefly until the window system applies it.</summary>
    public bool Resize(int width, int height)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        return _backend.Resize(width, height);
    }

    internal static void PumpAll()
    {
        Window[] open;
        lock (Windows) open = [.. Windows];
        foreach (var window in open) window._backend.Pump();
    }

    public void Dispose()
    {
        if (Disposed) return;
        Disposed = true;
        _backend.Dispose();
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

/// <summary>One window-system implementation. Called only from the thread that owns the window.</summary>
internal abstract class WindowBackend : IDisposable
{
    public abstract (int Width, int Height) PixelSize { get; }
    public abstract float DisplayScale { get; }
    public abstract bool HasFocus { get; }
    public abstract NativeSurface Surface();
    public abstract void SetTitle(string title);
    public abstract void SetRelativeMouse(bool enabled);
    public abstract void SetTextInput(bool enabled);
    public abstract bool Resize(int width, int height);
    public abstract void Pump();
    public abstract void Dispose();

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
