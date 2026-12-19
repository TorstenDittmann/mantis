using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using static Mantis.Platform.Linux.Xlib;

namespace Mantis.Platform.Linux;

/// <summary>
/// An X11 window on its own display connection. Keycodes are read as evdev codes plus 8, as on
/// every current Xorg, XWayland and Xvfb server, with a keysym fallback for other key maps.
/// </summary>
internal sealed unsafe class X11Window : WindowBackend
{
    private static bool _threads;
    private readonly nint _display, _root, _window, _deleteWindow, _resourceManager;
    private readonly bool _detectableRepeat;
    private readonly HashSet<Key> _down = [];
    private nint _cursor, _im, _ic;
    private int _width, _height, _lastX = int.MinValue, _lastY;
    private float _scale;
    private bool _mapped, _focused, _relative, _grabbed, _text;

    public X11Window(string title, int width, int height, bool resizable)
    {
        if (!_threads)
        {
            // Vulkan's WSI may talk to the same display from driver threads.
            XInitThreads();
            _threads = true;
        }
        _display = XOpenDisplay(0);
        if (_display == 0)
            throw new InvalidOperationException("Could not open the X11 display. Set DISPLAY, or run under Xvfb or XWayland.");
        // The default handler exits the process. A window that vanished mid-request is not fatal.
        XSetErrorHandler(&IgnoreErrors);
        int screen = XDefaultScreen(_display);
        _root = XRootWindow(_display, screen);
        _width = width;
        _height = height;
        _window = XCreateSimpleWindow(_display, _root, 0, 0, (uint)width, (uint)height, 0, XBlackPixel(_display, screen),
            XBlackPixel(_display, screen));
        if (_window == 0)
        {
            XCloseDisplay(_display);
            throw new InvalidOperationException("XCreateSimpleWindow failed.");
        }
        XSelectInput(_display, _window, (nint)(KeyPressMask | KeyReleaseMask | ButtonPressMask | ButtonReleaseMask |
            PointerMotionMask | ExposureMask | StructureNotifyMask | FocusChangeMask));
        // Xft.dpi lives in the root window's RESOURCE_MANAGER property.
        XSelectInput(_display, _root, (nint)PropertyChangeMask);
        _resourceManager = XInternAtom(_display, "RESOURCE_MANAGER", 0);
        _deleteWindow = XInternAtom(_display, "WM_DELETE_WINDOW", 0);
        nint delete = _deleteWindow;
        XSetWMProtocols(_display, _window, &delete, 1);
        // Tools such as xdotool find windows by _NET_WM_PID.
        nint pid = Environment.ProcessId;
        XChangeProperty(_display, _window, XInternAtom(_display, "_NET_WM_PID", 0), XA_CARDINAL, 32, PropModeReplace, &pid, 1);
        byte[] wmClass = "mantis\0Mantis\0"u8.ToArray();
        fixed (byte* p = wmClass)
            XChangeProperty(_display, _window, XInternAtom(_display, "WM_CLASS", 0), XA_STRING, 8, PropModeReplace, p, wmClass.Length);
        if (!resizable) FixSize(width, height);
        SetTitle(title);
        XkbSetDetectableAutoRepeat(_display, 1, out int supported);
        _detectableRepeat = supported != 0;
        OpenInputMethod();
        _scale = ReadScale();
        XMapWindow(_display, _window);
        // Wait for the map so the first surface and pointer grab find a viewable window.
        long deadline = Environment.TickCount64 + 2000;
        while (!_mapped && Environment.TickCount64 < deadline)
        {
            XSync(_display, 0);
            Pump();
            if (!_mapped) Thread.Sleep(1);
        }
        XGetGeometry(_display, _window, out _, out _, out _, out uint w, out uint h, out _, out _);
        if (w > 0 && h > 0) (_width, _height) = ((int)w, (int)h);
    }

    public override (int Width, int Height) PixelSize => (_width, _height);
    public override float DisplayScale => _scale;
    public override bool HasFocus => _focused;

    public override NativeSurface Surface() => new(SurfaceKind.Xlib, _display, _window);

    public override void SetTitle(string title)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(title);
        fixed (byte* p = utf8)
            XChangeProperty(_display, _window, XInternAtom(_display, "_NET_WM_NAME", 0),
                XInternAtom(_display, "UTF8_STRING", 0), 8, PropModeReplace, p, utf8.Length);
        // WM_NAME is Latin-1 by convention. Keep ASCII and replace the rest.
        var ascii = new StringBuilder(title.Length);
        foreach (char c in title) ascii.Append(c is >= ' ' and < '\u007f' ? c : '?');
        XStoreName(_display, _window, ascii.ToString());
        XFlush(_display);
    }

    // WM_NORMAL_HINTS with equal minimum and maximum sizes.
    private void FixSize(int width, int height)
    {
        nint* hints = stackalloc nint[18];
        new Span<nint>(hints, 18).Clear();
        // Format 32 properties hold C longs: flags, x, y, width, height, min_width, min_height, max_width, ...
        hints[0] = 16 | 32; // PMinSize | PMaxSize
        hints[5] = hints[7] = width;
        hints[6] = hints[8] = height;
        XChangeProperty(_display, _window, XInternAtom(_display, "WM_NORMAL_HINTS", 0),
            XInternAtom(_display, "WM_SIZE_HINTS", 0), 32, PropModeReplace, hints, 18);
    }

    private void OpenInputMethod()
    {
        XSetLocaleModifiers("");
        _im = XOpenIM(_display, 0, 0, 0);
        if (_im == 0) return;
        nint style = Marshal.StringToCoTaskMemUTF8("inputStyle");
        nint client = Marshal.StringToCoTaskMemUTF8("clientWindow");
        nint focus = Marshal.StringToCoTaskMemUTF8("focusWindow");
        try
        {
            const nint PreeditNothing = 0x0008, StatusNothing = 0x0400;
            _ic = XCreateIC(_im, style, PreeditNothing | StatusNothing, client, _window, focus, _window, 0);
        }
        finally
        {
            Marshal.FreeCoTaskMem(style);
            Marshal.FreeCoTaskMem(client);
            Marshal.FreeCoTaskMem(focus);
        }
        if (_ic == 0)
        {
            XCloseIM(_im);
            _im = 0;
        }
    }

    private float ReadScale()
    {
        nint resources = XResourceManagerString(_display);
        if (resources == 0) return 1;
        foreach (string line in Marshal.PtrToStringUTF8(resources)!.Split('\n'))
        {
            int colon = line.IndexOf(':');
            if (colon < 0 || line[..colon].Trim() != "Xft.dpi") continue;
            if (double.TryParse(line[(colon + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double dpi) && dpi > 0)
                return (float)(dpi / 96);
        }
        return 1;
    }

    public override void SetRelativeMouse(bool enabled)
    {
        _relative = enabled;
        UpdateGrab();
    }

    public override void SetTextInput(bool enabled)
    {
        _text = enabled;
        if (_ic == 0) return;
        if (enabled && _focused) XSetICFocus(_ic);
        else XUnsetICFocus(_ic);
    }

    // Relative mode grabs the pointer while focused, hides it and warps it back to the center after each move.
    private void UpdateGrab()
    {
        bool want = _relative && _focused && _mapped;
        if (want == _grabbed) return;
        if (want)
        {
            if (_cursor == 0)
            {
                byte zero = 0;
                XColor black = default;
                nint blank = XCreateBitmapFromData(_display, _window, &zero, 1, 1);
                _cursor = XCreatePixmapCursor(_display, blank, blank, &black, &black, 0, 0);
                XFreePixmap(_display, blank);
            }
            const uint mask = (uint)(ButtonPressMask | ButtonReleaseMask | PointerMotionMask);
            if (XGrabPointer(_display, _window, 1, mask, GrabModeAsync, GrabModeAsync, _window, _cursor, 0) != GrabSuccess)
                return; // Retried on the next focus or map change.
            XDefineCursor(_display, _window, _cursor);
            XWarpPointer(_display, 0, _window, 0, 0, 0, 0, _width / 2, _height / 2);
            _grabbed = true;
        }
        else
        {
            XUngrabPointer(_display, 0);
            XUndefineCursor(_display, _window);
            _grabbed = false;
        }
        _lastX = int.MinValue;
        XFlush(_display);
    }

    public override bool Resize(int width, int height)
    {
        XResizeWindow(_display, _window, (uint)width, (uint)height);
        long deadline = Environment.TickCount64 + 1000;
        while (Environment.TickCount64 < deadline)
        {
            XSync(_display, 0);
            Pump();
            if ((_width, _height) == (width, height)) return true;
            Thread.Sleep(1);
        }
        return false;
    }

    public override void Pump()
    {
        XEvent e;
        while (XPending(_display) > 0)
        {
            XNextEvent(_display, &e);
            if (_ic != 0 && XFilterEvent(&e, 0) != 0) continue;
            Handle(&e);
        }
    }

    private void Handle(XEvent* e)
    {
        switch (e->Type)
        {
            case MapNotify when e->Window == _window:
                _mapped = true;
                // Without a window manager nobody else gives the new window the keyboard.
                if (!_focused) XSetInputFocus(_display, _window, RevertToParent, 0);
                UpdateGrab();
                break;
            case UnmapNotify when e->Window == _window:
                _mapped = false;
                UpdateGrab();
                break;
            case ConfigureNotify when e->Window == _window:
                int width = e->Int(56), height = e->Int(60);
                if (width > 0 && height > 0 && (width, height) != (_width, _height))
                {
                    (_width, _height) = (width, height);
                    EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
                }
                break;
            case PropertyNotify when e->Window == _root && (nint)e->Long(40) == _resourceManager:
                float scale = ReadScale();
                if (scale != _scale)
                {
                    _scale = scale;
                    EventQueue.Push(Event.Of(EventKind.ScaleChanged));
                }
                break;
            case ClientMessage when e->Window == _window && (nint)e->Long(56) == _deleteWindow:
                EventQueue.Push(Event.Of(EventKind.CloseRequested));
                break;
            case FocusIn or FocusOut when e->Window == _window:
                int mode = e->Int(40), detail = e->Int(44);
                if (mode is NotifyGrab or NotifyUngrab || detail is NotifyInferior or NotifyPointer) break;
                bool focused = e->Type == FocusIn;
                if (focused == _focused) break;
                _focused = focused;
                if (!focused) ReleaseKeys();
                if (_ic != 0 && _text)
                {
                    if (focused) XSetICFocus(_ic);
                    else XUnsetICFocus(_ic);
                }
                UpdateGrab();
                EventQueue.Push(Event.Of(focused ? EventKind.FocusGained : EventKind.FocusLost));
                break;
            case KeyPress or KeyRelease:
                Key(e);
                break;
            case ButtonPress or ButtonRelease:
                Button(e);
                break;
            case MotionNotify:
                Motion(e->X, e->Y);
                break;
        }
    }

    // Keys still held when focus leaves never send a release to this window.
    private void ReleaseKeys()
    {
        foreach (var key in _down) EventQueue.Push(Event.KeyUp(key));
        _down.Clear();
    }

    private void Key(XEvent* e)
    {
        int code = (int)e->Detail;
        nint keysym = XLookupKeysym(e, 0);
        var key = EvdevLayout ? LinuxKeys.FromEvdev(code - 8) : Mantis.Platform.Key.Unknown;
        if (key == Mantis.Platform.Key.Unknown) key = LinuxKeys.FromKeysym(keysym);
        var layout = LinuxKeys.Layout(keysym);
        if (layout == Mantis.Platform.Key.Unknown) layout = key;
        if (e->Type == KeyRelease)
        {
            // Without detectable auto-repeat, a repeat is a release followed by a press with the same time.
            if (!_detectableRepeat && XEventsQueued(_display, 1) > 0)
            {
                XEvent next;
                XPeekEvent(_display, &next);
                if (next.Type == KeyPress && next.Detail == e->Detail && next.Time == e->Time) return;
            }
            if (key != Mantis.Platform.Key.Unknown && _down.Remove(key))
                EventQueue.Push(new() { Kind = EventKind.KeyUp, Key = key, LayoutKey = layout });
            return;
        }
        if (key != Mantis.Platform.Key.Unknown)
        {
            bool repeat = !_down.Add(key);
            EventQueue.Push(new() { Kind = EventKind.KeyDown, Key = key, LayoutKey = layout, Repeat = repeat });
        }
        if (!_text) return;
        byte* buffer = stackalloc byte[128];
        int length;
        if (_ic != 0)
        {
            length = Xutf8LookupString(_ic, e, buffer, 127, out _, out int status);
            const int XBufferOverflow = -1;
            if (status == XBufferOverflow) length = 0;
        }
        else length = XLookupString(e, buffer, 127, out _, 0);
        if (length > 0) PushText(Encoding.UTF8.GetString(buffer, length));
    }

    private bool? _evdevLayout;

    // Every modern server uses evdev keycodes, where Escape is 9 and Up is 111. Fall back to keysyms otherwise.
    private bool EvdevLayout => _evdevLayout ??= XKeysymToKeycode(_display, 0xff1b) == 9 && XKeysymToKeycode(_display, 0xff52) == 111;

    private void Button(XEvent* e)
    {
        bool down = e->Type == ButtonPress;
        switch (e->Detail)
        {
            case 4 or 5 or 6 or 7:
                if (down)
                    EventQueue.Push(new()
                    {
                        Kind = EventKind.MouseWheel,
                        X = e->Detail switch { 6 => -1, 7 => 1, _ => 0 },
                        Y = e->Detail switch { 4 => 1, 5 => -1, _ => 0 }
                    });
                break;
            default:
                var button = e->Detail switch
                {
                    1 => MouseButton.Left, 2 => MouseButton.Middle, 3 => MouseButton.Right,
                    8 => MouseButton.X1, 9 => MouseButton.X2, _ => MouseButton.None
                };
                if (button != MouseButton.None) EventQueue.Push(down ? Event.MouseDown(button) : Event.MouseUp(button));
                break;
        }
    }

    private void Motion(int x, int y)
    {
        if (_grabbed)
        {
            int cx = _width / 2, cy = _height / 2;
            if (x == cx && y == cy) return; // Our own warp.
            EventQueue.Push(Event.Motion(x - cx, y - cy));
            XWarpPointer(_display, 0, _window, 0, 0, 0, 0, cx, cy);
            XFlush(_display);
            return;
        }
        if (_lastX != int.MinValue && (x != _lastX || y != _lastY)) EventQueue.Push(Event.Motion(x - _lastX, y - _lastY));
        (_lastX, _lastY) = (x, y);
    }

    public override void Dispose()
    {
        if (_grabbed) XUngrabPointer(_display, 0);
        if (_ic != 0) XDestroyIC(_ic);
        if (_im != 0) XCloseIM(_im);
        if (_cursor != 0) XFreeCursor(_display, _cursor);
        XDestroyWindow(_display, _window);
        XSync(_display, 0);
        XCloseDisplay(_display);
    }
}
