using System.Runtime.InteropServices;
using static Mantis.Platform.Windows.User32;

namespace Mantis.Platform.Windows;

// Monitors, window modes, the icon and the pointer of the Win32 window.
internal sealed unsafe partial class Win32Window
{
    private const int DevModeSize = 220, MonitorInfoSize = 104;
    private CursorState _pointer = new(true, CursorShape.Arrow, false);
    private WindowMode _mode;
    private Rect _windowed;
    private (int Width, int Height) _windowedClient;
    private nint _icon, _smallIcon;
    // The device whose mode exclusive fullscreen changed, and the mode it asked for.
    private (string Device, DisplayMode Mode)? _changed;
    private bool _modeApplied;

    private static List<nint>? _enumerated;

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    private static int CollectMonitor(nint monitor, nint hdc, Rect* rect, nint data)
    {
        _enumerated?.Add(monitor);
        return 1;
    }

    public static IReadOnlyList<Monitor> ListMonitors()
    {
        _enumerated = [];
        try
        {
            EnumDisplayMonitors(0, null, &CollectMonitor, 0);
            return [.. _enumerated.Select(Describe).OfType<Monitor>()];
        }
        finally { _enumerated = null; }
    }

    private static Monitor? Describe(nint handle)
    {
        byte* info = stackalloc byte[MonitorInfoSize];
        new Span<byte>(info, MonitorInfoSize).Clear();
        *(uint*)info = MonitorInfoSize;
        if (!GetMonitorInfoW(handle, info)) return null;
        var bounds = *(Rect*)(info + 4);
        bool primary = (*(uint*)(info + 36) & 1) != 0;
        string device = new((char*)(info + 40));
        float scale = 1;
        try
        {
            if (GetDpiForMonitor(handle, 0, out uint dpi, out _) == 0 && dpi > 0) scale = dpi / 96f;
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
        var modes = new List<DisplayMode>();
        byte* mode = stackalloc byte[DevModeSize];
        DisplayMode current = new(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, 0);
        fixed (char* name = device)
        {
            for (int i = -1; ; i++)
            {
                new Span<byte>(mode, DevModeSize).Clear();
                *(ushort*)(mode + 68) = DevModeSize;
                if (!EnumDisplaySettingsW(name, i, mode))
                {
                    if (i < 0) continue;
                    break;
                }
                var found = new DisplayMode((int)*(uint*)(mode + 172), (int)*(uint*)(mode + 176), *(uint*)(mode + 184));
                if (i < 0) current = found; // ENUM_CURRENT_SETTINGS
                else if (*(uint*)(mode + 168) == 32) modes.Add(found);
            }
        }
        if (!modes.Contains(current)) modes.Add(current);
        return new Monitor(device, FriendlyName(device), bounds.Left, bounds.Top, bounds.Right - bounds.Left,
            bounds.Bottom - bounds.Top, scale, primary, current, Platform.Monitors.Sorted(modes));
    }

    // DISPLAY_DEVICEW: cb, DeviceName[32], DeviceString[128], StateFlags, DeviceID[128], DeviceKey[128].
    private static string FriendlyName(string device)
    {
        byte* display = stackalloc byte[840];
        new Span<byte>(display, 840).Clear();
        *(uint*)display = 840;
        fixed (char* name = device)
            if (EnumDisplayDevicesW(name, 0, display, 0) && new string((char*)(display + 68)) is { Length: > 0 } text)
                return text;
        return device.TrimStart('\\', '.');
    }

    public override IReadOnlyList<Monitor> Monitors() => ListMonitors();

    public override Monitor? CurrentMonitor() => Describe(MonitorFromWindow(_hwnd, MONITOR_DEFAULTTONEAREST));

    public override void MoveToMonitor(Monitor monitor)
    {
        if (_mode != WindowMode.Windowed || !GetWindowRect(_hwnd, out var rect)) return;
        int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;
        SetWindowPos(_hwnd, 0, monitor.X + Math.Max(0, (monitor.Width - width) / 2), monitor.Y + Math.Max(0, (monitor.Height - height) / 2),
            0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        Pump();
    }

    public override bool SetMode(WindowMode mode, Monitor? monitor, DisplayMode? displayMode)
    {
        monitor ??= CurrentMonitor();
        if (_mode == WindowMode.Windowed && mode != WindowMode.Windowed)
        {
            GetWindowRect(_hwnd, out _windowed);
            _windowedClient = (_width, _height);
        }
        if (_changed != null && (mode != WindowMode.ExclusiveFullscreen || displayMode == null || _changed.Value.Device != monitor?.Id))
            RestoreMode();
        if (mode == WindowMode.Windowed)
        {
            if (_mode == WindowMode.Windowed)
            {
                if (monitor != null) MoveToMonitor(monitor);
                return true;
            }
            _mode = WindowMode.Windowed;
            SetWindowLongPtr(_hwnd, GWL_STYLE, (nint)(_style | WS_VISIBLE));
            SetWindowPos(_hwnd, 0, _windowed.Left, _windowed.Top, _windowed.Right - _windowed.Left, _windowed.Bottom - _windowed.Top,
                SWP_FRAMECHANGED | SWP_NOOWNERZORDER | SWP_NOACTIVATE);
            // The frame may differ at the monitor's DPI. Restore the client size the game asked for.
            Resize(_windowedClient.Width, _windowedClient.Height);
            UpdateClip();
            return true;
        }
        if (monitor == null) return false;
        if (mode == WindowMode.ExclusiveFullscreen && displayMode is { } wanted)
        {
            if (!ApplyMode(monitor.Id, wanted)) return false;
            _changed = (monitor.Id, wanted);
            _modeApplied = true;
            monitor = ListMonitors().FirstOrDefault(m => m.Id == monitor.Id) ?? monitor;
        }
        _mode = mode;
        SetWindowLongPtr(_hwnd, GWL_STYLE, unchecked((nint)(WS_POPUP | WS_VISIBLE)));
        SetWindowPos(_hwnd, 0, monitor.X, monitor.Y, monitor.Width, monitor.Height, SWP_FRAMECHANGED | SWP_NOOWNERZORDER);
        if (ReadClientSize()) EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
        UpdateClip();
        return true;
    }

    private static bool ApplyMode(string device, DisplayMode wanted)
    {
        byte* mode = stackalloc byte[DevModeSize];
        new Span<byte>(mode, DevModeSize).Clear();
        *(ushort*)(mode + 68) = DevModeSize;
        *(uint*)(mode + 72) = DM_PELSWIDTH | DM_PELSHEIGHT | (wanted.RefreshRate > 0 ? DM_DISPLAYFREQUENCY : 0);
        *(uint*)(mode + 172) = (uint)wanted.Width;
        *(uint*)(mode + 176) = (uint)wanted.Height;
        *(uint*)(mode + 184) = (uint)Math.Round(wanted.RefreshRate);
        fixed (char* name = device)
            return ChangeDisplaySettingsExW(name, mode, 0, CDS_FULLSCREEN, 0) == 0;
    }

    private void RestoreMode()
    {
        if (_changed is not { } changed) return;
        if (_modeApplied)
            fixed (char* name = changed.Device)
                ChangeDisplaySettingsExW(name, null, 0, 0, 0);
        _changed = null;
        _modeApplied = false;
    }

    // An exclusive mode gives the desktop its resolution back and minimizes while the player is elsewhere.
    private void FocusMode(bool focused)
    {
        if (_changed is not { } changed || _mode != WindowMode.ExclusiveFullscreen || focused == _modeApplied) return;
        if (focused)
        {
            if (!ApplyMode(changed.Device, changed.Mode)) return;
            _modeApplied = true;
            if (ListMonitors().FirstOrDefault(m => m.Id == changed.Device) is { } monitor)
                SetWindowPos(_hwnd, 0, monitor.X, monitor.Y, monitor.Width, monitor.Height, SWP_NOOWNERZORDER | SWP_NOACTIVATE);
        }
        else
        {
            fixed (char* name = changed.Device)
                ChangeDisplaySettingsExW(name, null, 0, 0, 0);
            _modeApplied = false;
            ShowWindow(_hwnd, SW_MINIMIZE);
        }
    }

    public override void SetIcon(int width, int height, ReadOnlySpan<byte> rgba)
    {
        nint big = CreateIcon(width, height, rgba);
        if (big == 0) return;
        nint small = CreateIcon(width, height, rgba);
        SendMessageW(_hwnd, WM_SETICON, 1, big); // ICON_BIG: the taskbar and Alt-Tab.
        SendMessageW(_hwnd, WM_SETICON, 0, small != 0 ? small : big); // ICON_SMALL: the title bar.
        if (_icon != 0) DestroyIcon(_icon);
        if (_smallIcon != 0) DestroyIcon(_smallIcon);
        (_icon, _smallIcon) = (big, small);
    }

    private static nint CreateIcon(int width, int height, ReadOnlySpan<byte> rgba)
    {
        // BITMAPINFOHEADER for a top-down 32-bit BGRA DIB.
        byte* header = stackalloc byte[40];
        new Span<byte>(header, 40).Clear();
        *(uint*)header = 40;
        *(int*)(header + 4) = width;
        *(int*)(header + 8) = -height;
        *(ushort*)(header + 12) = 1;
        *(ushort*)(header + 14) = 32;
        nint color = CreateDIBSection(0, header, 0, out nint bits, 0, 0);
        if (color == 0) return 0;
        byte* pixels = (byte*)bits;
        for (int i = 0; i < width * height; i++)
        {
            pixels[i * 4] = rgba[i * 4 + 2];
            pixels[i * 4 + 1] = rgba[i * 4 + 1];
            pixels[i * 4 + 2] = rgba[i * 4];
            pixels[i * 4 + 3] = rgba[i * 4 + 3];
        }
        // A 32-bit color bitmap with alpha ignores the mask, but the icon still needs one.
        var mask = new byte[(width + 15) / 16 * 2 * height];
        nint maskBitmap;
        fixed (byte* m = mask) maskBitmap = CreateBitmap(width, height, 1, 1, m);
        var info = new IconInfo { Icon = 1, Mask = maskBitmap, Color = color };
        nint icon = CreateIconIndirect(&info);
        DeleteObject(color);
        DeleteObject(maskBitmap);
        return icon;
    }

    public override void SetCursor(CursorState state)
    {
        _pointer = state;
        UpdateClip();
    }

    private nint ClientCursor()
    {
        if (_relative && _focused || !_pointer.Visible) return 0;
        int id = _pointer.Shape switch
        {
            CursorShape.Text => 32513, CursorShape.Wait => 32514, CursorShape.Crosshair => 32515, CursorShape.Hand => 32649,
            CursorShape.ResizeHorizontal => 32644, CursorShape.ResizeVertical => 32645, CursorShape.Move => 32646,
            CursorShape.NotAllowed => 32648, _ => 32512
        };
        return LoadCursorW(0, id);
    }

    private bool CursorInClient() => CursorPosition() != null;

    public override (double X, double Y)? CursorPosition()
    {
        if (!GetCursorPos(out var point) || !ScreenToClient(_hwnd, ref point)) return null;
        return point.X >= 0 && point.Y >= 0 && point.X < _width && point.Y < _height ? (point.X, point.Y) : null;
    }

    public override bool WarpCursor(double x, double y)
    {
        var point = new Point { X = (int)Math.Round(x), Y = (int)Math.Round(y) };
        if (!ClientToScreen(_hwnd, ref point) || !SetCursorPos(point.X, point.Y)) return false;
        _lastX = int.MinValue;
        return true;
    }

    public override string? GetClipboard() => Win32Clipboard.Get(_hwnd);
    public override bool SetClipboard(string text) => Win32Clipboard.Set(_hwnd, text);
}

/// <summary>CF_UNICODETEXT on the Windows clipboard.</summary>
internal static unsafe partial class Win32Clipboard
{
    private const uint UnicodeText = 13, Moveable = 2;

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool OpenClipboard(nint owner);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool CloseClipboard();
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool EmptyClipboard();
    [LibraryImport("user32.dll")] private static partial nint GetClipboardData(uint format);
    [LibraryImport("user32.dll")] private static partial nint SetClipboardData(uint format, nint data);
    [LibraryImport("kernel32.dll")] private static partial nint GlobalAlloc(uint flags, nuint bytes);
    [LibraryImport("kernel32.dll")] private static partial nint GlobalFree(nint memory);
    [LibraryImport("kernel32.dll")] private static partial void* GlobalLock(nint memory);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GlobalUnlock(nint memory);
    [LibraryImport("kernel32.dll")] private static partial nuint GlobalSize(nint memory);

    // Another process may hold the clipboard for a moment.
    private static bool Open(nint owner)
    {
        for (int i = 0; i < 10; i++)
        {
            if (OpenClipboard(owner)) return true;
            Thread.Sleep(5);
        }
        return false;
    }

    public static string? Get(nint owner)
    {
        if (!Open(owner)) return null;
        try
        {
            nint data = GetClipboardData(UnicodeText);
            if (data == 0) return null;
            char* text = (char*)GlobalLock(data);
            if (text == null) return null;
            try
            {
                int max = (int)Math.Min(GlobalSize(data) / 2, int.MaxValue);
                int length = new ReadOnlySpan<char>(text, max).IndexOf('\0');
                return new string(text, 0, length < 0 ? max : length);
            }
            finally { GlobalUnlock(data); }
        }
        finally { CloseClipboard(); }
    }

    public static bool Set(nint owner, string value)
    {
        nint memory = GlobalAlloc(Moveable, (nuint)(value.Length + 1) * 2);
        if (memory == 0) return false;
        char* target = (char*)GlobalLock(memory);
        if (target == null)
        {
            GlobalFree(memory);
            return false;
        }
        value.AsSpan().CopyTo(new Span<char>(target, value.Length));
        target[value.Length] = '\0';
        GlobalUnlock(memory);
        if (!Open(owner))
        {
            GlobalFree(memory);
            return false;
        }
        try
        {
            EmptyClipboard();
            if (SetClipboardData(UnicodeText, memory) != 0) return true;
            GlobalFree(memory);
            return false;
        }
        finally { CloseClipboard(); }
    }
}
