using System.Runtime.InteropServices;
using System.Text;
using static Mantis.Platform.Linux.Wl;

namespace Mantis.Platform.Linux;

/// <summary>
/// A native Wayland toplevel through xdg-shell. Window units are the compositor's logical pixels and the drawable
/// has one pixel per unit, which the compositor scales on high-density outputs, as on macOS. Keys come from evdev
/// codes, text and dead keys from xkbcommon with the locale's compose table. Relative mouse mode locks the pointer
/// with pointer-constraints and reads relative-pointer motion. Server-side decorations need xdg-decoration, which
/// GNOME does not offer: there the window has no title bar, which is why X11 stays the default where DISPLAY is set.
/// </summary>
internal sealed unsafe partial class WaylandWindow : WindowBackend
{
    private enum Kind
    {
        Registry = 1, Output, Seat, Pointer, Keyboard, WmBase, XdgSurface, Toplevel, Decoration, Relative, Locked, Confined,
        Surface, DataDevice, DataOffer, DataSource, IconManager, Ignore
    }

    private sealed class Output(nint proxy, uint name)
    {
        public readonly nint Proxy = proxy;
        public readonly uint Name = name;
        public int X, Y, Width, Height, Scale = 1, Transform;
        public double Refresh;
        public string? Id, Description, Model;

        public Monitor Describe(bool primary)
        {
            bool turned = Transform % 2 == 1;
            int pixelsWide = turned ? Height : Width, pixelsHigh = turned ? Width : Height;
            var mode = new DisplayMode(Width, Height, Refresh);
            string id = Id ?? $"wl_output-{Name}";
            return new Monitor(id, Description ?? Model ?? id, X, Y, pixelsWide / Math.Max(1, Scale), pixelsHigh / Math.Max(1, Scale),
                Scale, primary, mode, [mode]);
        }
    }

    private const int SupportedCompositor = 4, SupportedSeat = 7, SupportedOutput = 4, SupportedData = 3;
    private const string Utf8Text = "text/plain;charset=utf-8";

    private readonly GCHandle _self;
    private readonly nint _display, _registry;
    private readonly List<Output> _outputs = [];
    private readonly List<Output> _entered = [];
    private readonly HashSet<Key> _down = [];
    private readonly Dictionary<nint, List<string>> _offers = [];
    private readonly bool _resizable;
    private nint _compositor, _wmBase, _seat, _shm, _decorationManager, _relativeManager, _constraints, _shapeManager;
    private nint _dataManager, _iconManager;
    private nint _surface, _xdgSurface, _toplevel, _decoration, _pointer, _keyboard, _shapeDevice, _relativePointer;
    private nint _locked, _confined, _dataDevice, _selection, _source, _cursorSurface, _cursorTheme;
    private nint _iconPool, _iconBuffer;
    private nint _xkb, _keymap, _xkbState, _composeTable, _compose;
    private int _width, _height, _pendingWidth, _pendingHeight, _scale = 1;
    private bool _configured, _focused, _relative, _text, _fullscreen, _pendingFullscreen, _closed;
    private (int Width, int Height) _windowed;
    private CursorState _pointerState = new(true, CursorShape.Arrow, false);
    private WindowMode _mode;
    private uint _serial, _pointerSerial;
    private bool _pointerInside;
    private double _x, _y, _lastX = double.NaN, _lastY;
    private double _wheelX, _wheelY, _stepsX, _stepsY;
    private bool _wheelPending;
    private string? _clipboardText;
    private int _repeatRate = 25, _repeatDelay = 600;
    private uint _repeatCode;
    private long _repeatNext;

    // A connection that only reads outputs, for listing monitors without a window.
    private WaylandWindow()
    {
        _self = GCHandle.Alloc(this);
        _display = wl_display_connect(null);
        if (_display == 0) throw new InvalidOperationException("Could not connect to the Wayland display. Set WAYLAND_DISPLAY.");
        _registry = Request(_display, 1, Core("wl_registry"), [default]);
        Listen(_registry, Kind.Registry);
        wl_display_roundtrip(_display);
        wl_display_roundtrip(_display);
    }

    public WaylandWindow(string title, int width, int height, bool resizable) : this()
    {
        _resizable = resizable;
        try
        {
            if (_compositor == 0 || _wmBase == 0)
                throw new PlatformNotSupportedException("The Wayland compositor lacks wl_compositor or xdg_wm_base.");
            (_width, _height) = (width, height);
            _windowed = (width, height);
            _surface = Request(_compositor, 0, Core("wl_surface"), [default]);
            Listen(_surface, Kind.Surface);
            _xdgSurface = Request(_wmBase, 2, XdgSurface, [default, WlArgument.Pointer(_surface)]);
            Listen(_xdgSurface, Kind.XdgSurface);
            _toplevel = Request(_xdgSurface, 1, XdgToplevel, [default]);
            Listen(_toplevel, Kind.Toplevel);
            SetTitle(title);
            SetString(_toplevel, 3, "mantis");
            if (!resizable) FixSize(width, height);
            if (_decorationManager != 0)
            {
                _decoration = Request(_decorationManager, 1, ToplevelDecoration, [default, WlArgument.Pointer(_toplevel)]);
                Listen(_decoration, Kind.Ignore);
                Request(_decoration, 1, WlArgument.UInt(2)); // server_side
            }
            if (_dataManager != 0 && _seat != 0)
            {
                _dataDevice = Request(_dataManager, 1, Core("wl_data_device"), [default, WlArgument.Pointer(_seat)]);
                Listen(_dataDevice, Kind.DataDevice);
            }
            OpenKeyboardContext();
            Request(_surface, 6); // commit, which asks for the first configure.
            long deadline = Environment.TickCount64 + 2000;
            while (!_configured && Environment.TickCount64 < deadline)
            {
                if (wl_display_roundtrip(_display) < 0) break;
            }
            CheckError();
            if (!_configured) throw new InvalidOperationException("The Wayland compositor did not configure the window.");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public static IReadOnlyList<Monitor> ListMonitors()
    {
        try
        {
            using var probe = new WaylandWindow();
            return probe.Monitors();
        }
        catch (Exception e) when (e is InvalidOperationException or DllNotFoundException)
        {
            return [];
        }
    }

    private void CheckError()
    {
        int error = wl_display_get_error(_display);
        if (error != 0) throw new InvalidOperationException($"The Wayland connection failed with error {error}.");
    }

    private void Listen(nint proxy, Kind kind)
    {
        if (proxy != 0) wl_proxy_add_dispatcher(proxy, &Dispatch, (nint)kind, GCHandle.ToIntPtr(_self));
    }

    [LibraryImport("libwayland-client.so.0")] private static partial nint wl_proxy_get_user_data(nint proxy);

    [UnmanagedCallersOnly]
    private static int Dispatch(nint implementation, nint target, uint opcode, nint message, WlArgument* args)
    {
        try
        {
            nint data = wl_proxy_get_user_data(target);
            if (data != 0 && GCHandle.FromIntPtr(data).Target is WaylandWindow window)
                window.Handle((Kind)implementation, target, opcode, args);
        }
        catch
        {
            // An exception must not cross the native frame.
        }
        return 0;
    }

    private static string? Str(WlArgument a) => a.P == 0 ? null : Marshal.PtrToStringUTF8(a.P);

    private void SetString(nint proxy, uint opcode, string value)
    {
        nint text = Marshal.StringToCoTaskMemUTF8(value);
        try { Request(proxy, opcode, WlArgument.Pointer(text)); }
        finally { Marshal.FreeCoTaskMem(text); }
    }

    private nint Bind(uint name, nint iface, uint offered, uint supported)
    {
        uint version = Math.Min(offered, supported);
        nint label = Marshal.StringToCoTaskMemUTF8(NameOf(iface));
        try
        {
            // wl_registry.bind's new_id has no fixed interface, so it travels with its name and version.
            WlArgument* args = stackalloc WlArgument[4];
            args[0] = WlArgument.UInt(name);
            args[1] = WlArgument.Pointer(label);
            args[2] = WlArgument.UInt(version);
            args[3] = default;
            return wl_proxy_marshal_array_flags(_registry, 0, iface, version, 0, args);
        }
        finally { Marshal.FreeCoTaskMem(label); }
    }

    private void Handle(Kind kind, nint target, uint opcode, WlArgument* a)
    {
        switch (kind)
        {
            case Kind.Registry when opcode == 0:
                Global(a[0].U, Str(a[1]) ?? "", a[2].U);
                break;
            case Kind.Registry when opcode == 1:
                _outputs.RemoveAll(o => o.Name == a[0].U);
                break;
            case Kind.Output:
                OutputEvent(target, opcode, a);
                break;
            case Kind.Seat when opcode == 0:
                Capabilities(a[0].U);
                break;
            case Kind.WmBase when opcode == 0:
                Request(_wmBase, 3, a[0]); // pong
                break;
            case Kind.XdgSurface when opcode == 0:
                Configure(a[0].U);
                break;
            case Kind.Toplevel when opcode == 0:
                _pendingWidth = a[0].I;
                _pendingHeight = a[1].I;
                _pendingFullscreen = false;
                nint* array = (nint*)a[2].P;
                if (array != null)
                    for (nuint i = 0; i < (nuint)array[0] / 4; i++)
                        if (((uint*)array[2])[i] == 2) _pendingFullscreen = true; // XDG_TOPLEVEL_STATE_FULLSCREEN
                break;
            case Kind.Toplevel when opcode == 1:
                EventQueue.Push(Event.Of(EventKind.CloseRequested));
                break;
            case Kind.Surface when opcode is 0 or 1:
                var output = _outputs.FirstOrDefault(o => o.Proxy == a[0].P);
                if (output == null) break;
                if (opcode == 0) { if (!_entered.Contains(output)) _entered.Add(output); }
                else _entered.Remove(output);
                UpdateScale();
                break;
            case Kind.Pointer:
                PointerEvent(opcode, a);
                break;
            case Kind.Relative when opcode == 0 && _relative && _focused:
                // Unaccelerated deltas, like raw input on Windows.
                double dx = a[4].Fixed, dy = a[5].Fixed;
                if (dx != 0 || dy != 0) EventQueue.Push(Event.Motion(dx, dy));
                break;
            case Kind.Keyboard:
                KeyboardEvent(opcode, a);
                break;
            case Kind.DataDevice when opcode == 0:
                _offers[a[0].P] = [];
                Listen(a[0].P, Kind.DataOffer);
                break;
            case Kind.DataDevice when opcode == 5:
                foreach (var stale in _offers.Keys.Where(o => o != a[0].P && o != _selection).ToList()) DropOffer(stale);
                if (_selection != 0 && _selection != a[0].P) DropOffer(_selection);
                _selection = a[0].P;
                break;
            case Kind.DataOffer when opcode == 0:
                if (_offers.TryGetValue(target, out var types) && Str(a[0]) is { } type) types.Add(type);
                break;
            case Kind.DataSource when opcode == 1:
                SendSelection(Str(a[0]), a[1].I);
                break;
            case Kind.DataSource when opcode == 2 && target == _source:
                Destroy(ref _source, 1);
                _clipboardText = null;
                break;
        }
    }

    private void Global(uint name, string iface, uint version)
    {
        switch (iface)
        {
            case "wl_compositor": _compositor = Bind(name, Core("wl_compositor"), version, SupportedCompositor); break;
            case "xdg_wm_base":
                _wmBase = Bind(name, XdgWmBase, version, 4);
                Listen(_wmBase, Kind.WmBase);
                break;
            case "wl_seat" when _seat == 0:
                _seat = Bind(name, Core("wl_seat"), version, SupportedSeat);
                Listen(_seat, Kind.Seat);
                break;
            case "wl_output":
                var output = new Output(Bind(name, Core("wl_output"), version, SupportedOutput), name);
                _outputs.Add(output);
                Listen(output.Proxy, Kind.Output);
                break;
            case "wl_shm": _shm = Bind(name, Core("wl_shm"), version, 1); break;
            case "zxdg_decoration_manager_v1": _decorationManager = Bind(name, DecorationManager, version, 1); break;
            case "zwp_relative_pointer_manager_v1": _relativeManager = Bind(name, RelativePointerManager, version, 1); break;
            case "zwp_pointer_constraints_v1": _constraints = Bind(name, PointerConstraints, version, 1); break;
            case "wp_cursor_shape_manager_v1": _shapeManager = Bind(name, CursorShapeManager, version, 1); break;
            case "wl_data_device_manager": _dataManager = Bind(name, Core("wl_data_device_manager"), version, SupportedData); break;
            case "xdg_toplevel_icon_manager_v1":
                _iconManager = Bind(name, ToplevelIconManager, version, 1);
                Listen(_iconManager, Kind.IconManager);
                break;
        }
    }

    private void OutputEvent(nint proxy, uint opcode, WlArgument* a)
    {
        var output = _outputs.FirstOrDefault(o => o.Proxy == proxy);
        if (output == null) return;
        switch (opcode)
        {
            case 0: // geometry: x, y, physical size, subpixel, make, model, transform
                (output.X, output.Y) = (a[0].I, a[1].I);
                output.Model = Str(a[6]);
                output.Transform = a[7].I;
                break;
            case 1 when (a[0].U & 1) != 0: // the current mode
                (output.Width, output.Height) = (a[1].I, a[2].I);
                output.Refresh = Math.Round(a[3].I / 1000.0, 2);
                break;
            case 3:
                output.Scale = Math.Max(1, a[0].I);
                UpdateScale();
                break;
            case 4: output.Id = Str(a[0]); break;
            case 5: output.Description = Str(a[0]); break;
        }
    }

    private void UpdateScale()
    {
        int scale = _entered.Count > 0 ? _entered.Max(o => o.Scale) : _outputs.Count > 0 ? _outputs.Max(o => o.Scale) : 1;
        if (scale == _scale) return;
        _scale = scale;
        if (_surface != 0) EventQueue.Push(Event.Of(EventKind.ScaleChanged));
    }

    private void Configure(uint serial)
    {
        Request(_xdgSurface, 4, WlArgument.UInt(serial)); // ack_configure
        _fullscreen = _pendingFullscreen;
        int width = _pendingWidth > 0 ? _pendingWidth : _fullscreen ? _width : _windowed.Width;
        int height = _pendingHeight > 0 ? _pendingHeight : _fullscreen ? _height : _windowed.Height;
        if (!_resizable && !_fullscreen) (width, height) = _windowed;
        bool changed = (width, height) != (_width, _height);
        (_width, _height) = (width, height);
        if (!_fullscreen) _windowed = (width, height);
        if (changed && _configured) EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
        _configured = true;
        // Without a buffer yet, commit so the acknowledgement applies.
        Request(_surface, 6);
    }

    private void Capabilities(uint capabilities)
    {
        if ((capabilities & 1) != 0 && _pointer == 0)
        {
            _pointer = Request(_seat, 0, Core("wl_pointer"), [default]);
            Listen(_pointer, Kind.Pointer);
            if (_shapeManager != 0) _shapeDevice = Request(_shapeManager, 1, CursorShapeDevice, [default, WlArgument.Pointer(_pointer)]);
        }
        if ((capabilities & 2) != 0 && _keyboard == 0)
        {
            _keyboard = Request(_seat, 1, Core("wl_keyboard"), [default]);
            Listen(_keyboard, Kind.Keyboard);
        }
    }

    public override string Driver => "wayland";
    public override (int Width, int Height) PixelSize => (_width, _height);
    public override float DisplayScale => _scale;
    public override bool HasFocus => _focused;
    public override NativeSurface Surface() => new(SurfaceKind.Wayland, _display, _surface);
    public override void SetTitle(string title) => SetString(_toplevel, 2, title);

    private void FixSize(int width, int height)
    {
        Request(_toplevel, 7, WlArgument.Int(width), WlArgument.Int(height)); // set_max_size
        Request(_toplevel, 8, WlArgument.Int(width), WlArgument.Int(height)); // set_min_size
    }

    public override bool Resize(int width, int height)
    {
        _windowed = (width, height);
        if (_mode != WindowMode.Windowed) return false;
        if (!_resizable) FixSize(width, height);
        // Clients choose their own size on Wayland. The next frame commits it.
        if ((width, height) != (_width, _height))
        {
            (_width, _height) = (width, height);
            EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
        }
        return true;
    }

    public override void Pump()
    {
        if (_closed) return;
        while (wl_display_prepare_read(_display) != 0) wl_display_dispatch_pending(_display);
        wl_display_flush(_display);
        var poll = new Posix.PollFd { Fd = wl_display_get_fd(_display), Events = Posix.POLLIN };
        if (Posix.poll(&poll, 1, 0) > 0 && (poll.Revents & Posix.POLLIN) != 0) wl_display_read_events(_display);
        else wl_display_cancel_read(_display);
        wl_display_dispatch_pending(_display);
        RepeatKeys();
        if (wl_display_get_error(_display) != 0 && !_closed)
        {
            _closed = true;
            EventQueue.Push(Event.Of(EventKind.Quit));
        }
    }

    private void Roundtrip(Func<bool> done, int milliseconds = 1000)
    {
        long deadline = Environment.TickCount64 + milliseconds;
        while (!done() && Environment.TickCount64 < deadline)
            if (wl_display_roundtrip(_display) < 0) break;
    }

    // Monitors, modes and fullscreen. Clients cannot place windows or change modes on Wayland, so exclusive fullscreen
    // only accepts the monitor's current mode.
    public override IReadOnlyList<Monitor> Monitors() =>
        [.. _outputs.Where(o => o.Width > 0).Select((o, i) => o.Describe(i == 0))];

    public override Monitor? CurrentMonitor()
    {
        var output = _entered.FirstOrDefault() ?? _outputs.FirstOrDefault();
        return output == null ? null : Monitors().FirstOrDefault(m => m.Id == (output.Id ?? $"wl_output-{output.Name}"));
    }

    public override void MoveToMonitor(Monitor monitor) { }

    public override bool SetMode(WindowMode mode, Monitor? monitor, DisplayMode? displayMode)
    {
        if (mode == WindowMode.Windowed)
        {
            if (_mode != WindowMode.Windowed)
            {
                _mode = WindowMode.Windowed;
                if (!_resizable) FixSize(_windowed.Width, _windowed.Height);
                Request(_toplevel, 12); // unset_fullscreen
                Request(_surface, 6);
                Roundtrip(() => !_fullscreen);
                // Some compositors confirm only once the surface shows a new buffer. Windowed clients pick their size.
                if (_fullscreen)
                {
                    _fullscreen = false;
                    if ((_width, _height) != _windowed)
                    {
                        (_width, _height) = _windowed;
                        EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
                    }
                }
            }
            return true;
        }
        var output = monitor == null ? null : _outputs.FirstOrDefault(o => (o.Id ?? $"wl_output-{o.Name}") == monitor.Id);
        if (displayMode is { } wanted && monitor != null && wanted != monitor.Current) return false;
        if (_mode == WindowMode.Windowed) _windowed = (_width, _height);
        _mode = mode;
        if (!_resizable) FixSize(0, 0);
        Request(_toplevel, 11, WlArgument.Pointer(output?.Proxy ?? 0)); // set_fullscreen
        Request(_surface, 6);
        Roundtrip(() => _fullscreen);
        return _fullscreen;
    }

    public override void SetIcon(int width, int height, ReadOnlySpan<byte> rgba)
    {
        // xdg-toplevel-icon takes square buffers. Without it, compositors take the icon from the desktop entry for the app id.
        if (_iconManager == 0 || _shm == 0 || width != height) return;
        int size = width * height * 4;
        int fd = Posix.memfd_create("mantis-icon", 1);
        if (fd < 0) return;
        try
        {
            if (Posix.ftruncate(fd, size) != 0) return;
            nint map = Posix.mmap(0, (nuint)size, Posix.PROT_READ | Posix.PROT_WRITE, Posix.MAP_SHARED, fd, 0);
            if (map == -1) return;
            byte* pixels = (byte*)map;
            // WL_SHM_FORMAT_ARGB8888: premultiplied, little-endian B, G, R, A.
            for (int i = 0; i < width * height; i++)
            {
                int alpha = rgba[i * 4 + 3];
                pixels[i * 4] = (byte)((rgba[i * 4 + 2] * alpha + 127) / 255);
                pixels[i * 4 + 1] = (byte)((rgba[i * 4 + 1] * alpha + 127) / 255);
                pixels[i * 4 + 2] = (byte)((rgba[i * 4] * alpha + 127) / 255);
                pixels[i * 4 + 3] = (byte)alpha;
            }
            Posix.munmap(map, (nuint)size);
            ReleaseIcon();
            _iconPool = Request(_shm, 0, Core("wl_shm_pool"), [default, WlArgument.Int(fd), WlArgument.Int(size)]);
            _iconBuffer = Request(_iconPool, 0, Core("wl_buffer"),
                [default, WlArgument.Int(0), WlArgument.Int(width), WlArgument.Int(height), WlArgument.Int(width * 4), WlArgument.UInt(0)]);
            nint icon = Request(_iconManager, 1, ToplevelIcon, [default]);
            Request(icon, 2, WlArgument.Pointer(_iconBuffer), WlArgument.Int(1));
            Request(_iconManager, 2, WlArgument.Pointer(_toplevel), WlArgument.Pointer(icon));
            Destroy(ref icon, 0);
            wl_display_flush(_display);
        }
        finally { Posix.close(fd); }
    }

    private void ReleaseIcon()
    {
        Destroy(ref _iconBuffer, 0);
        Destroy(ref _iconPool, 1);
    }

    // The pointer: relative motion, constraints, shapes and position.
    private void PointerEvent(uint opcode, WlArgument* a)
    {
        switch (opcode)
        {
            case 0: // enter
                _pointerSerial = a[0].U;
                _pointerInside = true;
                (_x, _y) = (a[2].Fixed, a[3].Fixed);
                _lastX = double.NaN;
                ApplyCursor();
                break;
            case 1: // leave
                _pointerInside = false;
                break;
            case 2: // motion
                (_x, _y) = (a[1].Fixed, a[2].Fixed);
                if (!_relative && !double.IsNaN(_lastX) && (_x != _lastX || _y != _lastY))
                    EventQueue.Push(Event.Motion(_x - _lastX, _y - _lastY));
                (_lastX, _lastY) = (_x, _y);
                break;
            case 3: // button
                _serial = a[0].U;
                var button = a[2].U switch
                {
                    0x110 => MouseButton.Left, 0x111 => MouseButton.Right, 0x112 => MouseButton.Middle,
                    0x113 => MouseButton.X1, 0x114 => MouseButton.X2, _ => MouseButton.None
                };
                if (button != MouseButton.None) EventQueue.Push(a[3].U == 1 ? Event.MouseDown(button) : Event.MouseUp(button));
                break;
            case 4: // axis: 0 vertical (down positive), 1 horizontal (right positive), in surface units
                if (a[1].U == 0) _wheelY += a[2].Fixed;
                else _wheelX += a[2].Fixed;
                _wheelPending = true;
                if (wl_proxy_get_version(_pointer) < 5) Wheel();
                break;
            case 8: // axis_discrete: whole notches
                if (a[0].U == 0) _stepsY += a[1].I;
                else _stepsX += a[1].I;
                break;
            case 5: // frame
                if (_wheelPending) Wheel();
                break;
        }
    }

    private void Wheel()
    {
        // Notches when the device reports them, otherwise about ten surface units per notch.
        double x = _stepsX != 0 ? _stepsX : _wheelX / 10, y = _stepsY != 0 ? _stepsY : _wheelY / 10;
        if (x != 0 || y != 0) EventQueue.Push(new() { Kind = EventKind.MouseWheel, X = x, Y = -y });
        _wheelX = _wheelY = _stepsX = _stepsY = 0;
        _wheelPending = false;
    }

    public override void SetRelativeMouse(bool enabled)
    {
        _relative = enabled;
        if (enabled && _relativePointer == 0 && _relativeManager != 0 && _pointer != 0)
        {
            _relativePointer = Request(_relativeManager, 1, RelativePointer, [default, WlArgument.Pointer(_pointer)]);
            Listen(_relativePointer, Kind.Relative);
        }
        else if (!enabled) Destroy(ref _relativePointer, 0);
        UpdateConstraint();
        ApplyCursor();
        _lastX = double.NaN;
    }

    public override void SetCursor(CursorState state)
    {
        _pointerState = state;
        UpdateConstraint();
        ApplyCursor();
    }

    // A surface takes one constraint at a time: a lock for relative mode, otherwise a confinement if asked for.
    private void UpdateConstraint()
    {
        if (_constraints == 0 || _pointer == 0) return;
        bool lockIt = _relative, confine = !_relative && _pointerState.Confined;
        if (!lockIt) Destroy(ref _locked, 0);
        if (!confine) Destroy(ref _confined, 0);
        if (lockIt && _locked == 0)
        {
            _locked = Request(_constraints, 1, LockedPointer,
                [default, WlArgument.Pointer(_surface), WlArgument.Pointer(_pointer), default, WlArgument.UInt(2)]);
            Listen(_locked, Kind.Locked);
        }
        if (confine && _confined == 0)
        {
            _confined = Request(_constraints, 2, ConfinedPointer,
                [default, WlArgument.Pointer(_surface), WlArgument.Pointer(_pointer), default, WlArgument.UInt(2)]);
            Listen(_confined, Kind.Confined);
        }
        wl_display_flush(_display);
    }

    private void ApplyCursor()
    {
        if (!_pointerInside || _pointer == 0) return;
        if (_relative || !_pointerState.Visible)
        {
            Request(_pointer, 0, WlArgument.UInt(_pointerSerial), default, default, default); // set_cursor without a surface
        }
        else if (_shapeDevice != 0)
        {
            uint shape = _pointerState.Shape switch
            {
                CursorShape.Text => 9, CursorShape.Crosshair => 8, CursorShape.Hand => 4, CursorShape.ResizeHorizontal => 26,
                CursorShape.ResizeVertical => 27, CursorShape.Move => 13, CursorShape.NotAllowed => 15, CursorShape.Wait => 6, _ => 1
            };
            Request(_shapeDevice, 1, WlArgument.UInt(_pointerSerial), WlArgument.UInt(shape));
        }
        else ThemeCursor();
        wl_display_flush(_display);
    }

    // The XCURSOR theme through libwayland-cursor, for compositors without cursor-shape-v1.
    private void ThemeCursor()
    {
        try
        {
            if (_cursorTheme == 0 && _shm != 0)
            {
                int size = int.TryParse(Environment.GetEnvironmentVariable("XCURSOR_SIZE"), out int s) && s > 0 ? s : 24;
                _cursorTheme = WlCursor.wl_cursor_theme_load(Environment.GetEnvironmentVariable("XCURSOR_THEME"), size, _shm);
            }
            if (_cursorTheme == 0) return;
            string name = _pointerState.Shape switch
            {
                CursorShape.Text => "xterm", CursorShape.Crosshair => "crosshair", CursorShape.Hand => "hand2",
                CursorShape.ResizeHorizontal => "sb_h_double_arrow", CursorShape.ResizeVertical => "sb_v_double_arrow",
                CursorShape.Move => "fleur", CursorShape.NotAllowed => "crossed_circle", CursorShape.Wait => "watch", _ => "left_ptr"
            };
            nint cursor = WlCursor.wl_cursor_theme_get_cursor(_cursorTheme, name);
            if (cursor == 0) cursor = WlCursor.wl_cursor_theme_get_cursor(_cursorTheme, "left_ptr");
            if (cursor == 0 || *(uint*)cursor == 0) return;
            nint image = **(nint**)((byte*)cursor + 8);
            nint buffer = WlCursor.wl_cursor_image_get_buffer(image);
            if (buffer == 0) return;
            if (_cursorSurface == 0) _cursorSurface = Request(_compositor, 0, Core("wl_surface"), [default]);
            uint* info = (uint*)image;
            Request(_cursorSurface, 1, WlArgument.Pointer(buffer), WlArgument.Int(0), WlArgument.Int(0)); // attach
            Request(_cursorSurface, 2, WlArgument.Int(0), WlArgument.Int(0), WlArgument.Int((int)info[0]), WlArgument.Int((int)info[1]));
            Request(_cursorSurface, 6);
            Request(_pointer, 0, WlArgument.UInt(_pointerSerial), WlArgument.Pointer(_cursorSurface),
                WlArgument.Int((int)info[2]), WlArgument.Int((int)info[3]));
        }
        catch (DllNotFoundException) { }
    }

    public override (double X, double Y)? CursorPosition() =>
        _pointerInside && _x >= 0 && _y >= 0 && _x < _width && _y < _height ? (_x, _y) : null;

    // Wayland lets clients move the pointer only through a lock's position hint, applied when the lock ends.
    public override bool WarpCursor(double x, double y)
    {
        if (_locked == 0) return false;
        Request(_locked, 1, WlArgument.Int((int)Math.Round(x * 256)), WlArgument.Int((int)Math.Round(y * 256)));
        Request(_surface, 6);
        wl_display_flush(_display);
        return true;
    }

    // The keyboard: evdev codes for keys, xkbcommon for layout keys, text and compose sequences.
    private void OpenKeyboardContext()
    {
        try
        {
            _xkb = Xkb.xkb_context_new(0);
            string locale = Environment.GetEnvironmentVariable("LC_ALL") is { Length: > 0 } all ? all
                : Environment.GetEnvironmentVariable("LC_CTYPE") is { Length: > 0 } ctype ? ctype
                : Environment.GetEnvironmentVariable("LANG") is { Length: > 0 } lang ? lang : "C";
            _composeTable = Xkb.xkb_compose_table_new_from_locale(_xkb, locale, 0);
            if (_composeTable != 0) _compose = Xkb.xkb_compose_state_new(_composeTable, 0);
        }
        catch (DllNotFoundException)
        {
            _xkb = 0;
        }
    }

    private void KeyboardEvent(uint opcode, WlArgument* a)
    {
        switch (opcode)
        {
            case 0: // keymap: format, fd, size
                LoadKeymap(a[0].U, a[1].I, a[2].U);
                break;
            case 1: // enter
                _serial = a[0].U;
                if (!_focused)
                {
                    _focused = true;
                    EventQueue.Push(Event.Of(EventKind.FocusGained));
                }
                break;
            case 2: // leave
                if (_focused)
                {
                    _focused = false;
                    _repeatCode = 0;
                    foreach (var key in _down) EventQueue.Push(Event.KeyUp(key));
                    _down.Clear();
                    if (_compose != 0) Xkb.xkb_compose_state_reset(_compose);
                    EventQueue.Push(Event.Of(EventKind.FocusLost));
                }
                break;
            case 3: // key: serial, time, key, state
                _serial = a[0].U;
                Key(a[2].U, a[3].U == 1);
                break;
            case 4: // modifiers
                _serial = a[0].U;
                if (_xkbState != 0) Xkb.xkb_state_update_mask(_xkbState, a[1].U, a[2].U, a[3].U, 0, 0, a[4].U);
                break;
            case 5: // repeat_info
                (_repeatRate, _repeatDelay) = (a[0].I, a[1].I);
                break;
        }
    }

    private void LoadKeymap(uint format, int fd, uint size)
    {
        try
        {
            if (format != 1 || _xkb == 0) return; // XKB_V1
            nint map = Posix.mmap(0, size, Posix.PROT_READ, Posix.MAP_PRIVATE, fd, 0);
            if (map == -1) return;
            nint keymap = Xkb.xkb_keymap_new_from_string(_xkb, (byte*)map, 1, 0);
            Posix.munmap(map, size);
            if (keymap == 0) return;
            if (_xkbState != 0) Xkb.xkb_state_unref(_xkbState);
            if (_keymap != 0) Xkb.xkb_keymap_unref(_keymap);
            _keymap = keymap;
            _xkbState = Xkb.xkb_state_new(keymap);
        }
        finally { Posix.close(fd); }
    }

    private void Key(uint code, bool down)
    {
        var key = LinuxKeys.FromEvdev((int)code);
        var layout = key;
        if (_keymap != 0)
        {
            uint* syms;
            uint group = Xkb.xkb_state_key_get_layout(_xkbState, code + 8);
            if (Xkb.xkb_keymap_key_get_syms_by_level(_keymap, code + 8, group == uint.MaxValue ? 0 : group, 0, &syms) > 0)
                layout = LinuxKeys.Layout((nint)syms[0]) is var printed && printed != Mantis.Platform.Key.Unknown ? printed : key;
        }
        if (!down)
        {
            if (code == _repeatCode) _repeatCode = 0;
            if (key != Mantis.Platform.Key.Unknown && _down.Remove(key))
                EventQueue.Push(new() { Kind = EventKind.KeyUp, Key = key, LayoutKey = layout });
            return;
        }
        if (key != Mantis.Platform.Key.Unknown)
        {
            bool repeat = !_down.Add(key);
            EventQueue.Push(new() { Kind = EventKind.KeyDown, Key = key, LayoutKey = layout, Repeat = repeat });
        }
        Text(code);
        // Clients repeat keys themselves on Wayland.
        if (_repeatRate > 0 && _keymap != 0 && Xkb.xkb_keymap_key_repeats(_keymap, code + 8) != 0)
        {
            _repeatCode = code;
            _repeatNext = Environment.TickCount64 + _repeatDelay;
        }
        else _repeatCode = 0;
    }

    private void RepeatKeys()
    {
        if (_repeatCode == 0 || !_focused) return;
        long now = Environment.TickCount64;
        int interval = Math.Max(1, 1000 / Math.Max(1, _repeatRate));
        for (int i = 0; now >= _repeatNext && i < 8; i++)
        {
            var key = LinuxKeys.FromEvdev((int)_repeatCode);
            if (key != Mantis.Platform.Key.Unknown) EventQueue.Push(new() { Kind = EventKind.KeyDown, Key = key, LayoutKey = key, Repeat = true });
            Text(_repeatCode);
            _repeatNext += interval;
        }
        if (now >= _repeatNext) _repeatNext = now + interval;
    }

    private void Text(uint code)
    {
        if (!_text || _xkbState == 0) return;
        byte* buffer = stackalloc byte[64];
        uint sym = Xkb.xkb_state_key_get_one_sym(_xkbState, code + 8);
        if (_compose != 0 && Xkb.xkb_compose_state_feed(_compose, sym) == 1)
        {
            switch (Xkb.xkb_compose_state_get_status(_compose))
            {
                case 1: // composing: a dead key waits for the next one
                    return;
                case 2: // composed
                    int composed = Xkb.xkb_compose_state_get_utf8(_compose, buffer, 64);
                    Xkb.xkb_compose_state_reset(_compose);
                    if (composed > 0) PushText(Encoding.UTF8.GetString(buffer, Math.Min(composed, 63)));
                    return;
                case 3: // cancelled
                    Xkb.xkb_compose_state_reset(_compose);
                    return;
            }
        }
        int length = Xkb.xkb_state_key_get_utf8(_xkbState, code + 8, buffer, 64);
        if (length > 0) PushText(Encoding.UTF8.GetString(buffer, Math.Min(length, 63)));
    }

    public override void SetTextInput(bool enabled)
    {
        _text = enabled;
        if (_compose != 0) Xkb.xkb_compose_state_reset(_compose);
    }

    // The clipboard through wl_data_device. Reading another client's selection waits for it to write the text.
    public override string? GetClipboard()
    {
        if (_source != 0) return _clipboardText;
        if (_selection == 0 || !_offers.TryGetValue(_selection, out var types)) return null;
        string? type = new[] { Utf8Text, "UTF8_STRING", "text/plain", "TEXT", "STRING" }.FirstOrDefault(types.Contains);
        if (type == null) return null;
        int* fds = stackalloc int[2];
        if (Posix.pipe2(fds, Posix.O_CLOEXEC) != 0) return null;
        nint mime = Marshal.StringToCoTaskMemUTF8(type);
        try
        {
            Request(_selection, 1, WlArgument.Pointer(mime), WlArgument.Int(fds[1])); // receive
        }
        finally { Marshal.FreeCoTaskMem(mime); }
        wl_display_flush(_display);
        Posix.close(fds[1]);
        var bytes = new List<byte>();
        byte* chunk = stackalloc byte[4096];
        long deadline = Environment.TickCount64 + 1000;
        try
        {
            while (Environment.TickCount64 < deadline)
            {
                var poll = new Posix.PollFd { Fd = fds[0], Events = Posix.POLLIN };
                if (Posix.poll(&poll, 1, 10) <= 0) continue;
                nint n = Posix.read(fds[0], chunk, 4096);
                if (n <= 0) return Encoding.UTF8.GetString([.. bytes]);
                bytes.AddRange(new ReadOnlySpan<byte>(chunk, (int)n));
            }
            return null;
        }
        finally { Posix.close(fds[0]); }
    }

    public override bool SetClipboard(string text)
    {
        if (_dataManager == 0 || _dataDevice == 0) return false;
        if (_source != 0) Destroy(ref _source, 1);
        _clipboardText = text;
        _source = Request(_dataManager, 0, Core("wl_data_source"), [default]);
        Listen(_source, Kind.DataSource);
        foreach (string type in new[] { Utf8Text, "text/plain", "UTF8_STRING", "TEXT", "STRING" }) SetString(_source, 0, type);
        Request(_dataDevice, 1, WlArgument.Pointer(_source), WlArgument.UInt(_serial)); // set_selection
        wl_display_flush(_display);
        return true;
    }

    private void SendSelection(string? type, int fd)
    {
        try
        {
            if (_clipboardText == null) return;
            byte[] bytes = type is "STRING" ? Encoding.Latin1.GetBytes(_clipboardText) : Encoding.UTF8.GetBytes(_clipboardText);
            fixed (byte* p = bytes)
                for (int written = 0; written < bytes.Length;)
                {
                    nint n = Posix.write(fd, p + written, (nuint)(bytes.Length - written));
                    if (n <= 0) break;
                    written += (int)n;
                }
        }
        finally { Posix.close(fd); }
    }

    private void DropOffer(nint offer)
    {
        _offers.Remove(offer);
        Destroy(ref offer, 2);
    }

    public override void Dispose()
    {
        _closed = true;
        if (_display == 0)
        {
            if (_self.IsAllocated) _self.Free();
            return;
        }
        foreach (var offer in _offers.Keys.ToList()) DropOffer(offer);
        if (_selection != 0 && !_offers.ContainsKey(_selection)) _selection = 0;
        Destroy(ref _source, 1);
        Destroy(ref _locked, 0);
        Destroy(ref _confined, 0);
        Destroy(ref _relativePointer, 0);
        Destroy(ref _shapeDevice, 0);
        ReleaseIcon();
        Destroy(ref _decoration, 0);
        Destroy(ref _toplevel, 0);
        Destroy(ref _xdgSurface, 0);
        Destroy(ref _cursorSurface, 0);
        Destroy(ref _surface, 0);
        if (_cursorTheme != 0) WlCursor.wl_cursor_theme_destroy(_cursorTheme);
        if (_compose != 0) Xkb.xkb_compose_state_unref(_compose);
        if (_composeTable != 0) Xkb.xkb_compose_table_unref(_composeTable);
        if (_xkbState != 0) Xkb.xkb_state_unref(_xkbState);
        if (_keymap != 0) Xkb.xkb_keymap_unref(_keymap);
        if (_xkb != 0) Xkb.xkb_context_unref(_xkb);
        wl_display_flush(_display);
        wl_display_disconnect(_display);
        if (_self.IsAllocated) _self.Free();
    }
}
