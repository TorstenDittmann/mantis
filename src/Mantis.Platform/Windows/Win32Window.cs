using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static Mantis.Platform.Windows.User32;

namespace Mantis.Platform.Windows;

/// <summary>
/// A Win32 window in a per-monitor DPI aware (v2) process. Sizes are client-area pixels. Relative mouse
/// mode reads raw input and clips the hidden cursor to the client area. Text comes from WM_CHAR, which
/// includes text committed by an IME.
/// </summary>
internal sealed unsafe partial class Win32Window : WindowBackend
{
    private const string ClassName = "MantisWindow";
    private static readonly Dictionary<nint, Win32Window> Live = [];
    private static Win32Window? _creating;
    private static bool _registered;

    private readonly nint _instance, _hwnd;
    private readonly uint _style;
    private readonly HashSet<Key> _down = [];
    private int _width, _height, _lastX = int.MinValue, _lastY;
    private bool _minimized, _focused, _relative, _text;
    private char _highSurrogate;

    public Win32Window(string title, int width, int height, bool resizable)
    {
        _instance = GetModuleHandleW(null);
        if (!_registered)
        {
            // Ignored when a manifest already chose an awareness or on Windows before 10 1703.
            try { SetProcessDpiAwarenessContext(-4); } // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2
            catch (EntryPointNotFoundException) { }
            fixed (char* name = ClassName)
            {
                var windowClass = new WndClassEx
                {
                    Size = (uint)sizeof(WndClassEx), Style = 0x0020 | 0x0002 | 0x0001, // CS_OWNDC | CS_HREDRAW | CS_VREDRAW
                    WndProc = &WndProc, Instance = _instance, Cursor = LoadCursorW(0, 32512), // IDC_ARROW
                    ClassName = name
                };
                if (RegisterClassExW(&windowClass) == 0)
                    throw new InvalidOperationException($"RegisterClassExW failed with error {Marshal.GetLastPInvokeError()}.");
            }
            _registered = true;
        }
        _style = resizable ? WS_OVERLAPPEDWINDOW : WS_OVERLAPPEDWINDOW & ~(WS_THICKFRAME | WS_MAXIMIZEBOX);
        _creating = this;
        try
        {
            _hwnd = CreateWindowExW(0, ClassName, title, _style, CW_USEDEFAULT, CW_USEDEFAULT, width, height, 0, 0, _instance, 0);
        }
        finally { _creating = null; }
        if (_hwnd == 0) throw new InvalidOperationException($"CreateWindowExW failed with error {Marshal.GetLastPInvokeError()}.");
        Live[_hwnd] = this;
        Resize(width, height);
        ShowWindow(_hwnd, SW_SHOW);
        SetForegroundWindow(_hwnd);
        _focused = GetFocus() == _hwnd;
    }

    public override string Driver => "win32";
    public override (int Width, int Height) PixelSize => _minimized ? (0, 0) : (_width, _height);
    public override float DisplayScale => GetDpiForWindow(_hwnd) is var dpi and > 0 ? dpi / 96f : 1;
    public override bool HasFocus => _focused;
    public override NativeSurface Surface() => new(SurfaceKind.Win32, _instance, _hwnd);
    public override void SetTitle(string title) => SetWindowTextW(_hwnd, title);
    public override void SetTextInput(bool enabled) => _text = enabled;

    public override void SetRelativeMouse(bool enabled)
    {
        _relative = enabled;
        var mouse = new RawInputDevice { UsagePage = 1, Usage = 2, Flags = enabled ? 0 : RIDEV_REMOVE, Target = enabled ? _hwnd : 0 };
        RegisterRawInputDevices(&mouse, 1, (uint)sizeof(RawInputDevice));
        UpdateClip();
    }

    // Confine the cursor while relative mode or confinement is on and the window has focus. Relative mode also hides it.
    private void UpdateClip()
    {
        if ((_relative || _pointer.Confined) && _focused)
        {
            GetClientRect(_hwnd, out var client);
            var topLeft = new Point { X = client.Left, Y = client.Top };
            var bottomRight = new Point { X = client.Right, Y = client.Bottom };
            ClientToScreen(_hwnd, ref topLeft);
            ClientToScreen(_hwnd, ref bottomRight);
            var clip = new Rect { Left = topLeft.X, Top = topLeft.Y, Right = bottomRight.X, Bottom = bottomRight.Y };
            ClipCursor(&clip);
        }
        else ClipCursor(null);
        if (CursorInClient()) User32.SetCursor(ClientCursor());
        _lastX = int.MinValue;
    }

    public override bool Resize(int width, int height)
    {
        if (_mode != WindowMode.Windowed)
        {
            _windowed = _windowed with { Right = _windowed.Left + width, Bottom = _windowed.Top + height };
            _windowedClient = (width, height);
            return false;
        }
        var rect = new Rect { Right = width, Bottom = height };
        uint dpi = GetDpiForWindow(_hwnd);
        if (dpi == 0 || !AdjustWindowRectExForDpi(ref rect, _style, false, 0, dpi)) AdjustWindowRectEx(ref rect, _style, false, 0);
        SetWindowPos(_hwnd, 0, 0, 0, rect.Right - rect.Left, rect.Bottom - rect.Top, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
        // WM_SIZE arrives inside SetWindowPos.
        ReadClientSize();
        return (_width, _height) == (width, height);
    }

    private bool ReadClientSize()
    {
        if (!GetClientRect(_hwnd, out var client)) return false;
        int width = client.Right - client.Left, height = client.Bottom - client.Top;
        if (width <= 0 || height <= 0 || (width, height) == (_width, _height)) return false;
        (_width, _height) = (width, height);
        return true;
    }

    public override void Pump()
    {
        Msg msg;
        while (PeekMessageW(&msg, 0, 0, 0, PM_REMOVE))
        {
            TranslateMessage(&msg);
            DispatchMessageW(&msg);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WndProc(nint hwnd, uint message, nuint wParam, nint lParam)
    {
        if (!Live.TryGetValue(hwnd, out var window)) window = _creating;
        if (window == null) return DefWindowProcW(hwnd, message, wParam, lParam);
        try
        {
            return window.Handle(hwnd, message, wParam, lParam);
        }
        catch
        {
            // An exception must not cross the native frame.
            return DefWindowProcW(hwnd, message, wParam, lParam);
        }
    }

    private nint Handle(nint hwnd, uint message, nuint wParam, nint lParam)
    {
        switch (message)
        {
            case WM_CLOSE:
                EventQueue.Push(Event.Of(EventKind.CloseRequested));
                return 0;
            case WM_ERASEBKGND:
                return 1;
            case WM_SIZE:
                _minimized = wParam == 1; // SIZE_MINIMIZED
                if (!_minimized && ReadClientSize()) EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
                if (_relative) UpdateClip();
                return 0;
            case WM_DISPLAYCHANGE:
                _hdrMonitor = 0;
                break;
            case WM_DPICHANGED:
                var suggested = *(Rect*)lParam;
                SetWindowPos(hwnd, 0, suggested.Left, suggested.Top, suggested.Right - suggested.Left,
                    suggested.Bottom - suggested.Top, SWP_NOZORDER | SWP_NOACTIVATE);
                EventQueue.Push(Event.Of(EventKind.ScaleChanged));
                return 0;
            case WM_SETFOCUS:
                if (!_focused)
                {
                    _focused = true;
                    FocusMode(true);
                    UpdateClip();
                    EventQueue.Push(Event.Of(EventKind.FocusGained));
                }
                return 0;
            case WM_KILLFOCUS:
                if (_focused)
                {
                    _focused = false;
                    FocusMode(false);
                    foreach (var key in _down) EventQueue.Push(Event.KeyUp(key));
                    _down.Clear();
                    UpdateClip();
                    EventQueue.Push(Event.Of(EventKind.FocusLost));
                }
                return 0;
            case WM_SETCURSOR when (lParam & 0xffff) == 1: // HTCLIENT
                User32.SetCursor(ClientCursor());
                return 1;
            case WM_KEYDOWN or WM_SYSKEYDOWN or WM_KEYUP or WM_SYSKEYUP:
                KeyMessage(message, wParam, lParam);
                return 0; // Keep F10 and Alt from opening the system menu.
            case WM_CHAR:
                Character((char)wParam);
                return 0;
            case WM_SYSCHAR:
                return 0;
            case WM_INPUT:
                RawMotion(lParam);
                return DefWindowProcW(hwnd, message, wParam, lParam);
            case WM_MOUSEMOVE:
                if (!_relative)
                {
                    int x = (short)(lParam & 0xffff), y = (short)((lParam >> 16) & 0xffff);
                    if (_lastX != int.MinValue && (x != _lastX || y != _lastY)) EventQueue.Push(Event.Motion(x - _lastX, y - _lastY));
                    (_lastX, _lastY) = (x, y);
                }
                return 0;
            case WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN or WM_XBUTTONDOWN:
                SetCapture(hwnd);
                EventQueue.Push(Event.MouseDown(ButtonOf(message, wParam)));
                return message == WM_XBUTTONDOWN ? 1 : 0;
            case WM_LBUTTONUP or WM_RBUTTONUP or WM_MBUTTONUP or WM_XBUTTONUP:
                // Keep the capture while another button is down, or its release outside the window never arrives.
                if ((wParam & 0x73) == 0) ReleaseCapture(); // MK_LBUTTON, MK_RBUTTON, MK_MBUTTON, MK_XBUTTON1 and 2
                EventQueue.Push(Event.MouseUp(ButtonOf(message, wParam)));
                return message == WM_XBUTTONUP ? 1 : 0;
            case WM_MOUSEWHEEL or WM_MOUSEHWHEEL:
                double steps = (short)((wParam >> 16) & 0xffff) / 120.0;
                EventQueue.Push(message == WM_MOUSEWHEEL
                    ? new Event { Kind = EventKind.MouseWheel, Y = steps }
                    : new Event { Kind = EventKind.MouseWheel, X = steps });
                return 0;
        }
        return DefWindowProcW(hwnd, message, wParam, lParam);
    }

    private static MouseButton ButtonOf(uint message, nuint wParam) => message switch
    {
        WM_LBUTTONDOWN or WM_LBUTTONUP => MouseButton.Left,
        WM_RBUTTONDOWN or WM_RBUTTONUP => MouseButton.Right,
        WM_MBUTTONDOWN or WM_MBUTTONUP => MouseButton.Middle,
        _ => ((wParam >> 16) & 0xffff) == 1 ? MouseButton.X1 : MouseButton.X2
    };

    // AltGr on European layouts makes Windows send a left Ctrl message just before right Alt, with the same
    // time stamp. Drop it, as SDL did, so games bound to left Ctrl don't fire on AltGr.
    private static bool AltGrControl(uint message)
    {
        Msg next;
        if (!PeekMessageW(&next, 0, WM_KEYDOWN, WM_SYSKEYUP, 0)) return false;
        bool sameDirection = (message is WM_KEYDOWN or WM_SYSKEYDOWN) == (next.Message is WM_KEYDOWN or WM_SYSKEYDOWN);
        return sameDirection && next.Message != WM_CHAR && next.Message != WM_SYSCHAR && next.WParam == 0x12
            && ((next.LParam >> 24) & 1) != 0 && next.Time == (uint)GetMessageTime();
    }

    private void KeyMessage(uint message, nuint wParam, nint lParam)
    {
        bool down = message is WM_KEYDOWN or WM_SYSKEYDOWN;
        // Alt+F4 closes, as DefWindowProc would have done.
        if (message == WM_SYSKEYDOWN && wParam == 0x73 && ((lParam >> 29) & 1) != 0)
            EventQueue.Push(Event.Of(EventKind.CloseRequested));
        var key = WindowsKeys.From(lParam, wParam);
        if (key == Key.Unknown || (key == Key.LCtrl && AltGrControl(message))) return;
        var layout = WindowsKeys.Layout(wParam);
        if (layout == Key.Unknown) layout = key;
        if (down)
        {
            bool repeat = !_down.Add(key);
            EventQueue.Push(new() { Kind = EventKind.KeyDown, Key = key, LayoutKey = layout, Repeat = repeat });
        }
        else
        {
            // Print Screen arrives only as a key-up.
            if (!_down.Remove(key) && key == Key.Printscreen) EventQueue.Push(new() { Kind = EventKind.KeyDown, Key = key, LayoutKey = key });
            EventQueue.Push(new() { Kind = EventKind.KeyUp, Key = key, LayoutKey = layout });
        }
    }

    private void Character(char c)
    {
        if (!_text) return;
        if (char.IsHighSurrogate(c))
        {
            _highSurrogate = c;
            return;
        }
        string text = char.IsLowSurrogate(c) && _highSurrogate != 0 ? new string([_highSurrogate, c]) : c.ToString();
        _highSurrogate = '\0';
        if (char.IsSurrogate(text[0]) && text.Length == 1) return;
        PushText(text);
    }

    // RAWINPUTHEADER is 16 bytes on 32-bit Windows and 24 on 64-bit. RAWMOUSE follows it.
    private void RawMotion(nint input)
    {
        if (!_relative || !_focused) return;
        uint headerSize = (uint)(8 + 2 * nint.Size);
        byte* data = stackalloc byte[64];
        uint size = 64;
        if (GetRawInputData(input, RID_INPUT, data, &size, headerSize) == unchecked((uint)-1)) return;
        if (*(uint*)data != 0) return; // RIM_TYPEMOUSE
        byte* mouse = data + headerSize;
        ushort flags = *(ushort*)mouse;
        if ((flags & 1) != 0) return; // MOUSE_MOVE_ABSOLUTE, as from remote desktop sessions
        int dx = *(int*)(mouse + 12), dy = *(int*)(mouse + 16);
        if (dx != 0 || dy != 0) EventQueue.Push(Event.Motion(dx, dy));
    }

    public override void Dispose()
    {
        RestoreMode();
        if (_relative) SetRelativeMouse(false);
        ClipCursor(null);
        if (_icon != 0) DestroyIcon(_icon);
        Live.Remove(_hwnd);
        DestroyWindow(_hwnd);
        Pump();
    }
}
