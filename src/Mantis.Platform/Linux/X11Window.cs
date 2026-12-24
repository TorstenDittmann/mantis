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
    private readonly nint _clipboard, _utf8, _targets, _transfer;
    private readonly bool _detectableRepeat, _resizable;
    private readonly HashSet<Key> _down = [];
    private readonly Dictionary<CursorShape, nint> _shapes = [];
    private nint _cursor, _im, _ic;
    private int _width, _height, _lastX = int.MinValue, _lastY, _fixedWidth, _fixedHeight;
    private float _scale;
    private bool _mapped, _focused, _relative, _grabbed, _text;
    private CursorState _pointer = new(true, CursorShape.Arrow, false);
    private WindowMode _mode;
    private (int X, int Y, int Width, int Height) _windowed;
    // An output whose mode exclusive fullscreen changed, with the mode to restore and the one it asked for.
    private (XRandr.Output Output, nint Desktop, nint Wanted)? _changed;
    private bool _modeApplied;
    private string? _clipboardText;

    public X11Window(string title, int width, int height, bool resizable)
    {
        _resizable = resizable;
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
            PointerMotionMask | ExposureMask | StructureNotifyMask | FocusChangeMask | PropertyChangeMask));
        // Xft.dpi lives in the root window's RESOURCE_MANAGER property.
        XSelectInput(_display, _root, (nint)PropertyChangeMask);
        _resourceManager = XInternAtom(_display, "RESOURCE_MANAGER", 0);
        _deleteWindow = XInternAtom(_display, "WM_DELETE_WINDOW", 0);
        _clipboard = XInternAtom(_display, "CLIPBOARD", 0);
        _utf8 = XInternAtom(_display, "UTF8_STRING", 0);
        _targets = XInternAtom(_display, "TARGETS", 0);
        _transfer = XInternAtom(_display, "MANTIS_SELECTION", 0);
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

    public override string Driver => "x11";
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
        (_fixedWidth, _fixedHeight) = (width, height);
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

    private float ReadScale() => ReadScale(_display);

    private static float ReadScale(nint display)
    {
        nint resources = XResourceManagerString(display);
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
    // Confinement grabs it too, with the chosen shape. Otherwise the window shows the chosen shape or nothing.
    private void UpdateGrab()
    {
        bool want = (_relative || _pointer.Confined) && _focused && _mapped;
        nint cursor = _relative || !_pointer.Visible ? Blank() : Shape(_pointer.Shape);
        if (want && _grabbed)
        {
            // Change the shape of an existing grab without releasing it.
            XDefineCursor(_display, _window, cursor);
            XUngrabPointer(_display, 0);
            _grabbed = false;
        }
        if (want == _grabbed)
        {
            XDefineCursor(_display, _window, cursor);
            XFlush(_display);
            return;
        }
        if (want)
        {
            const uint mask = (uint)(ButtonPressMask | ButtonReleaseMask | PointerMotionMask);
            if (XGrabPointer(_display, _window, 1, mask, GrabModeAsync, GrabModeAsync, _window, cursor, 0) != GrabSuccess)
            {
                XDefineCursor(_display, _window, cursor);
                XFlush(_display);
                return; // Retried on the next focus or map change.
            }
            XDefineCursor(_display, _window, cursor);
            if (_relative) XWarpPointer(_display, 0, _window, 0, 0, 0, 0, _width / 2, _height / 2);
            _grabbed = true;
        }
        else
        {
            XUngrabPointer(_display, 0);
            XDefineCursor(_display, _window, cursor);
            _grabbed = false;
        }
        _lastX = int.MinValue;
        XFlush(_display);
    }

    private nint Blank()
    {
        if (_cursor == 0)
        {
            byte zero = 0;
            XColor black = default;
            nint blank = XCreateBitmapFromData(_display, _window, &zero, 1, 1);
            _cursor = XCreatePixmapCursor(_display, blank, blank, &black, &black, 0, 0);
            XFreePixmap(_display, blank);
        }
        return _cursor;
    }

    // X cursor font glyphs, which every server has.
    private nint Shape(CursorShape shape)
    {
        if (shape == CursorShape.Arrow) return 0; // The parent's cursor, normally the theme's arrow.
        if (_shapes.TryGetValue(shape, out nint cursor)) return cursor;
        uint glyph = shape switch
        {
            CursorShape.Text => 152, CursorShape.Crosshair => 34, CursorShape.Hand => 60,
            CursorShape.ResizeHorizontal => 108, CursorShape.ResizeVertical => 116, CursorShape.Move => 52,
            CursorShape.NotAllowed => 88, CursorShape.Wait => 150, _ => 68
        };
        return _shapes[shape] = XCreateFontCursor(_display, glyph);
    }

    public override void SetCursor(CursorState state)
    {
        _pointer = state;
        UpdateGrab();
    }

    public override (double X, double Y)? CursorPosition()
    {
        if (XQueryPointer(_display, _window, out _, out _, out _, out _, out int x, out int y, out _) == 0) return null;
        return x >= 0 && y >= 0 && x < _width && y < _height ? (x, y) : null;
    }

    public override bool WarpCursor(double x, double y)
    {
        XWarpPointer(_display, 0, _window, 0, 0, 0, 0, (int)Math.Round(x), (int)Math.Round(y));
        XFlush(_display);
        if (!_relative) _lastX = int.MinValue;
        return true;
    }

    public override void SetIcon(int width, int height, ReadOnlySpan<byte> rgba)
    {
        // _NET_WM_ICON: width, height, then ARGB pixels, each in a C long.
        var data = new nint[2 + width * height];
        data[0] = width;
        data[1] = height;
        for (int i = 0; i < width * height; i++)
            data[2 + i] = (nint)(uint)(rgba[i * 4 + 3] << 24 | rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]);
        fixed (nint* p = data)
            XChangeProperty(_display, _window, XInternAtom(_display, "_NET_WM_ICON", 0), XA_CARDINAL, 32, PropModeReplace, p, data.Length);
        XFlush(_display);
    }

    public static IReadOnlyList<Monitor> ListMonitors()
    {
        nint display = XOpenDisplay(0);
        if (display == 0) return [];
        try { return ReadMonitors(display, XRootWindow(display, XDefaultScreen(display)), ReadScale(display)); }
        finally { XCloseDisplay(display); }
    }

    public override IReadOnlyList<Monitor> Monitors() => ReadMonitors(_display, _root, _scale);

    private static List<Monitor> ReadMonitors(nint display, nint root, float scale)
    {
        if (XRandr.Outputs(display, root) is { Count: > 0 } outputs)
            return [.. outputs.Select(o => new Monitor(o.Name, o.Name, o.X, o.Y, o.Width, o.Height, scale,
                o.Primary || outputs.All(p => !p.Primary) && o == outputs[0],
                o.Modes.FirstOrDefault(m => m.Id == o.Mode).Mode, Platform.Monitors.Sorted(o.Modes.Select(m => m.Mode))))];
        int screen = XDefaultScreen(display);
        var mode = new DisplayMode(XDisplayWidth(display, screen), XDisplayHeight(display, screen), 0);
        return [new Monitor("screen", "Screen", 0, 0, mode.Width, mode.Height, scale, true, mode, [mode])];
    }

    private (int X, int Y) RootPosition()
    {
        XTranslateCoordinates(_display, _window, _root, 0, 0, out int x, out int y, out _);
        return (x, y);
    }

    public override Monitor? CurrentMonitor()
    {
        var (x, y) = RootPosition();
        return MostOverlap(Monitors(), x, y, _width, _height);
    }

    public override void MoveToMonitor(Monitor monitor)
    {
        if (_mode != WindowMode.Windowed) return;
        XMoveWindow(_display, _window, monitor.X + Math.Max(0, (monitor.Width - _width) / 2),
            monitor.Y + Math.Max(0, (monitor.Height - _height) / 2));
        XSync(_display, 0);
        Pump();
    }

    // A window manager that implements EWMH advertises itself on the root window.
    private bool ManagerSupports(string atom)
    {
        var check = Property(_display, _root, XInternAtom(_display, "_NET_SUPPORTING_WM_CHECK", 0), XA_WINDOW, out _, out _);
        if (check is not { Length: > 0 }) return false;
        var supported = Property(_display, _root, XInternAtom(_display, "_NET_SUPPORTED", 0), XA_ATOM, out _, out _);
        if (supported == null) return false;
        nint wanted = XInternAtom(_display, atom, 0);
        return MemoryMarshal.Cast<byte, nint>(supported).Contains(wanted);
    }

    public override bool SetMode(WindowMode mode, Monitor? monitor, DisplayMode? displayMode)
    {
        monitor ??= CurrentMonitor();
        if (_mode == WindowMode.Windowed && mode != WindowMode.Windowed)
        {
            var (x, y) = RootPosition();
            _windowed = (x, y, _width, _height);
        }
        // Leave a changed mode before anything else moves.
        if (_changed != null && (mode != WindowMode.ExclusiveFullscreen || displayMode == null)) RestoreMode();
        if (mode == WindowMode.Windowed)
        {
            if (_mode == WindowMode.Windowed)
            {
                if (monitor != null) MoveToMonitor(monitor);
                return true;
            }
            Fullscreen(false, null);
            _mode = WindowMode.Windowed;
            if (!_resizable) FixSize(_windowed.Width, _windowed.Height);
            XMoveResizeWindow(_display, _window, _windowed.X, _windowed.Y, (uint)_windowed.Width, (uint)_windowed.Height);
            WaitForSize(_windowed.Width, _windowed.Height);
            return true;
        }
        if (monitor == null) return false;
        if (mode == WindowMode.ExclusiveFullscreen && displayMode is { } wanted)
        {
            var output = XRandr.Outputs(_display, _root)?.FirstOrDefault(o => o.Name == monitor.Id);
            var match = output?.Modes.Where(m => m.Mode.Width == wanted.Width && m.Mode.Height == wanted.Height)
                .OrderBy(m => Math.Abs(m.Mode.RefreshRate - wanted.RefreshRate)).FirstOrDefault();
            if (output == null || match is not { Id: not 0 } found) return false;
            nint desktop = _changed?.Output.Name == output.Name ? _changed.Value.Desktop : output.Mode;
            if (_changed != null && _changed.Value.Output.Name != output.Name) RestoreMode();
            if (found.Id != output.Mode && !XRandr.SetMode(_display, _root, output, found.Id)) return false;
            _changed = (output with { Mode = desktop }, desktop, found.Id);
            _modeApplied = true;
            XSync(_display, 0);
            // The monitor's bounds follow the new mode.
            monitor = Monitors().FirstOrDefault(m => m.Id == monitor.Id) ?? monitor;
        }
        _mode = mode;
        // Size hints of a fixed window would keep it from covering the monitor.
        if (!_resizable) XDeleteProperty(_display, _window, XInternAtom(_display, "WM_NORMAL_HINTS", 0));
        Fullscreen(true, monitor);
        SetBypassCompositor(mode == WindowMode.ExclusiveFullscreen);
        return true;
    }

    // With a window manager, ask it through _NET_WM_STATE. Without one, as under Xvfb, cover the monitor directly.
    private void Fullscreen(bool on, Monitor? monitor)
    {
        if (ManagerSupports("_NET_WM_STATE_FULLSCREEN"))
        {
            if (on && monitor != null)
            {
                // Window managers fullscreen a window on the monitor that holds it.
                XMoveWindow(_display, _window, monitor.X, monitor.Y);
                XSync(_display, 0);
            }
            XEvent e = default;
            e.SetInt(0, ClientMessage);
            e.SetLong(32, _window);
            e.SetLong(40, XInternAtom(_display, "_NET_WM_STATE", 0));
            e.SetInt(48, 32);
            e.SetLong(56, on ? 1 : 0); // _NET_WM_STATE_ADD or _NET_WM_STATE_REMOVE
            e.SetLong(64, XInternAtom(_display, "_NET_WM_STATE_FULLSCREEN", 0));
            e.SetLong(80, 1); // A normal application.
            XSendEvent(_display, _root, 0, (nint)(SubstructureRedirectMask | SubstructureNotifyMask), &e);
            if (on && monitor != null) WaitForSize(monitor.Width, monitor.Height);
            else XSync(_display, 0);
            return;
        }
        if (on && monitor != null)
        {
            XMoveResizeWindow(_display, _window, monitor.X, monitor.Y, (uint)monitor.Width, (uint)monitor.Height);
            XRaiseWindow(_display, _window);
            WaitForSize(monitor.Width, monitor.Height);
        }
    }

    private void SetBypassCompositor(bool bypass)
    {
        nint value = bypass ? 1 : 0;
        XChangeProperty(_display, _window, XInternAtom(_display, "_NET_WM_BYPASS_COMPOSITOR", 0), XA_CARDINAL, 32,
            PropModeReplace, &value, 1);
        XFlush(_display);
    }

    private void RestoreMode()
    {
        if (_changed is not { } changed) return;
        if (_modeApplied) XRandr.SetMode(_display, _root, changed.Output, changed.Desktop);
        _changed = null;
        _modeApplied = false;
        XSync(_display, 0);
    }

    // An exclusive mode gives the desktop its resolution back while the player is elsewhere.
    private void FocusMode(bool focused)
    {
        if (_changed is not { } changed || _mode != WindowMode.ExclusiveFullscreen || focused == _modeApplied) return;
        var output = changed.Output;
        _modeApplied = XRandr.SetMode(_display, _root, output, focused ? changed.Wanted : changed.Desktop) ? focused : _modeApplied;
        XFlush(_display);
    }

    private bool WaitForSize(int width, int height)
    {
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

    public override string? GetClipboard()
    {
        if (XGetSelectionOwner(_display, _clipboard) == _window) return _clipboardText;
        if (XGetSelectionOwner(_display, _clipboard) == 0) return null;
        XDeleteProperty(_display, _window, _transfer);
        XConvertSelection(_display, _clipboard, _utf8, _transfer, _window, 0);
        XFlush(_display);
        long deadline = Environment.TickCount64 + 1000;
        XEvent e;
        while (Environment.TickCount64 < deadline)
        {
            if (XCheckTypedWindowEvent(_display, _window, SelectionNotify, &e) == 0)
            {
                // Keep answering others meanwhile, including a clipboard manager asking this window.
                Pump();
                Thread.Sleep(1);
                continue;
            }
            if ((nint)e.Long(56) == 0) return null; // Refused or no text.
            var data = Property(_display, _window, _transfer, AnyPropertyType, out nint type, out _);
            XDeleteProperty(_display, _window, _transfer);
            if (data == null || type == XInternAtom(_display, "INCR", 0)) return null;
            return Encoding.UTF8.GetString(data);
        }
        return null;
    }

    public override bool SetClipboard(string text)
    {
        _clipboardText = text;
        XSetSelectionOwner(_display, _clipboard, _window, 0);
        XFlush(_display);
        return XGetSelectionOwner(_display, _clipboard) == _window;
    }

    // XSelectionRequestEvent: owner 32, requestor 40, selection 48, target 56, property 64, time 72.
    private void AnswerSelection(XEvent* request)
    {
        nint requestor = (nint)request->Long(40), selection = (nint)request->Long(48), target = (nint)request->Long(56);
        nint property = (nint)request->Long(64);
        if (property == 0) property = target; // Obsolete clients.
        bool ok = false;
        if (_clipboardText != null)
        {
            if (target == _targets)
            {
                nint* atoms = stackalloc nint[] { _targets, _utf8, XA_STRING, XInternAtom(_display, "TEXT", 0) };
                XChangeProperty(_display, requestor, property, XA_ATOM, 32, PropModeReplace, atoms, 4);
                ok = true;
            }
            else if (target == _utf8 || target == XA_STRING || target == XInternAtom(_display, "TEXT", 0))
            {
                byte[] bytes = target == XA_STRING ? Encoding.Latin1.GetBytes(_clipboardText) : Encoding.UTF8.GetBytes(_clipboardText);
                fixed (byte* p = bytes)
                    XChangeProperty(_display, requestor, property, target == XA_STRING ? XA_STRING : _utf8, 8, PropModeReplace, p, bytes.Length);
                ok = true;
            }
        }
        XEvent reply = default;
        reply.SetInt(0, SelectionNotify);
        reply.SetLong(32, requestor);
        reply.SetLong(40, selection);
        reply.SetLong(48, target);
        reply.SetLong(56, ok ? property : 0);
        reply.SetLong(64, request->Long(72));
        XSendEvent(_display, requestor, 0, 0, &reply);
        XFlush(_display);
    }

    public override bool Resize(int width, int height)
    {
        if (_mode != WindowMode.Windowed)
        {
            // Applies when the window returns to windowed mode.
            _windowed = (_windowed.X, _windowed.Y, width, height);
            return false;
        }
        if (!_resizable) FixSize(width, height);
        XResizeWindow(_display, _window, (uint)width, (uint)height);
        return WaitForSize(width, height);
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
            case SelectionRequest when e->Long(32) == _window:
                AnswerSelection(e);
                break;
            case SelectionClear when e->Window == _window && (nint)e->Long(40) == _clipboard:
                _clipboardText = null;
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
                FocusMode(focused);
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
            // Events count from the one before, because more can wait that happened before the last warp.
            if (_lastX != int.MinValue && (x != cx || y != cy || !_relative)) EventQueue.Push(Event.Motion(x - _lastX, y - _lastY));
            (_lastX, _lastY) = (x, y);
            if (!_relative || x == cx && y == cy) return;
            XWarpPointer(_display, 0, _window, 0, 0, 0, 0, cx, cy);
            XFlush(_display);
            return;
        }
        if (_lastX != int.MinValue && (x != _lastX || y != _lastY)) EventQueue.Push(Event.Motion(x - _lastX, y - _lastY));
        (_lastX, _lastY) = (x, y);
    }

    // The request goes over the window's own connection. A second connection on another thread would open and close
    // next to this one, and libXext does not guard the state its connections share.
    public override void HoldDisplay(bool hold)
    {
        try { XScreenSaverSuspend(_display, hold ? 1 : 0); }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return; }
        XFlush(_display);
    }

    public override void Dispose()
    {
        RestoreMode();
        if (_grabbed) XUngrabPointer(_display, 0);
        foreach (nint shape in _shapes.Values) XFreeCursor(_display, shape);
        if (_ic != 0) XDestroyIC(_ic);
        if (_im != 0) XCloseIM(_im);
        if (_cursor != 0) XFreeCursor(_display, _cursor);
        XDestroyWindow(_display, _window);
        XSync(_display, 0);
        XCloseDisplay(_display);
    }
}
