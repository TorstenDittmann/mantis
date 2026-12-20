using System.Runtime.InteropServices;

namespace Mantis.Platform.Windows;

/// <summary>
/// Gamepads and joysticks that XInput does not see, read as raw HID reports: PlayStation 4 and 5 controllers, the
/// Switch Pro Controller and generic DirectInput pads. Reports are decoded with the device's own HID descriptor
/// through hid.dll, then mapped to positions: Sony pads put Cross at button 2, Nintendo pads put B at button 1 and
/// generic pads follow the common DirectInput order. XInput devices (paths with IG_) are left to XInput, so no pad
/// appears twice. Rumble works for PlayStation pads over USB.
/// </summary>
internal sealed unsafe partial class HidPads : PadBackend
{
    private readonly HashSet<string> _open = new(StringComparer.OrdinalIgnoreCase);

    public override IEnumerable<PadDevice> Scan()
    {
        var found = new List<PadDevice>();
        foreach (string path in Paths())
        {
            lock (_open)
                if (_open.Contains(path)) continue;
            if (path.Contains("IG_", StringComparison.OrdinalIgnoreCase)) continue;
            if (HidPad.TryOpen(path, () => { lock (_open) _open.Remove(path); }) is { } pad)
            {
                lock (_open) _open.Add(path);
                found.Add(pad);
            }
        }
        return found;
    }

    // Device interface paths of present HID devices.
    private static List<string> Paths()
    {
        var paths = new List<string>();
        HidD_GetHidGuid(out var guid);
        nint set = SetupDiGetClassDevsW(&guid, null, 0, 0x12); // DIGCF_PRESENT | DIGCF_DEVICEINTERFACE
        if (set == -1) return paths;
        try
        {
            // SP_DEVICE_INTERFACE_DATA: cbSize, Guid, Flags, Reserved (pointer).
            int dataSize = 4 + 16 + 4 + nint.Size;
            byte* data = stackalloc byte[32];
            for (uint index = 0; ; index++)
            {
                new Span<byte>(data, 32).Clear();
                *(uint*)data = (uint)dataSize;
                if (!SetupDiEnumDeviceInterfaces(set, 0, &guid, index, data)) break;
                uint required = 0;
                SetupDiGetDeviceInterfaceDetailW(set, data, null, 0, &required, 0);
                if (required == 0) continue;
                byte* detail = (byte*)NativeMemory.AllocZeroed(required);
                try
                {
                    // SP_DEVICE_INTERFACE_DETAIL_DATA_W: cbSize (8 on 64-bit, 6 on 32-bit), then the path.
                    *(uint*)detail = nint.Size == 8 ? 8u : 6u;
                    if (SetupDiGetDeviceInterfaceDetailW(set, data, detail, required, null, 0))
                        paths.Add(new string((char*)(detail + 4)));
                }
                finally { NativeMemory.Free(detail); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return paths;
    }

    [LibraryImport("hid.dll")] private static partial void HidD_GetHidGuid(out Guid guid);
    [LibraryImport("setupapi.dll")] private static partial nint SetupDiGetClassDevsW(Guid* guid, char* enumerator, nint parent, uint flags);
    [LibraryImport("setupapi.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiEnumDeviceInterfaces(nint set, nint info, Guid* guid, uint index, void* data);
    [LibraryImport("setupapi.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiGetDeviceInterfaceDetailW(nint set, void* data, void* detail, uint size, uint* required, nint info);
    [LibraryImport("setupapi.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetupDiDestroyDeviceInfoList(nint set);
}

internal sealed unsafe partial class HidPad : PadDevice
{
    private enum Layout { Sony, Nintendo, Generic }

    private const uint GenericRead = 0x80000000, GenericWrite = 0x40000000, Overlapped = 0x40000000;
    private const int IoPending = 997, IoIncomplete = 996;
    private const ushort X = 0x30, Y = 0x31, Z = 0x32, Rx = 0x33, Ry = 0x34, Rz = 0x35, Hat = 0x39;

    private nint _file;
    private readonly nint _preparsed, _event, _overlapped, _writeEvent, _writeOverlapped;
    private readonly byte* _report;
    private readonly int _reportLength, _outputLength;
    private readonly Layout _layout;
    private readonly string _name;
    private readonly Action _closed;
    private readonly Dictionary<ushort, (int Min, int Max, int Bits)> _values = [];
    private readonly bool _writable;
    private PadState _state;
    private bool _reading, _gone;

    private HidPad(nint file, nint preparsed, int reportLength, int outputLength, Layout layout, string name, bool writable, Action closed)
    {
        (_file, _preparsed, _reportLength, _outputLength, _layout, _name, _writable, _closed) =
            (file, preparsed, reportLength, outputLength, layout, name, writable, closed);
        _report = (byte*)NativeMemory.AllocZeroed((nuint)reportLength);
        _event = CreateEventW(0, 1, 0, 0);
        _overlapped = (nint)NativeMemory.AllocZeroed(32);
        _writeEvent = CreateEventW(0, 1, 0, 0);
        _writeOverlapped = (nint)NativeMemory.AllocZeroed(32);
        ReadValueCaps();
    }

    public override string Name => _name;

    public static HidPad? TryOpen(string path, Action closed)
    {
        bool writable = true;
        nint file = CreateFileW(path, GenericRead | GenericWrite, 3, 0, 3, Overlapped, 0); // share read and write, OPEN_EXISTING
        if (file == -1)
        {
            writable = false;
            file = CreateFileW(path, GenericRead, 3, 0, 3, Overlapped, 0);
        }
        if (file == -1) return null;
        nint preparsed = 0;
        try
        {
            if (!HidD_GetPreparsedData(file, out preparsed)) return Fail();
            // HIDP_CAPS: Usage, UsagePage, InputReportByteLength, OutputReportByteLength, ...
            byte* caps = stackalloc byte[64];
            if (HidP_GetCaps(preparsed, caps) != HidpSuccess) return Fail();
            ushort usage = *(ushort*)caps, page = *(ushort*)(caps + 2);
            int input = *(ushort*)(caps + 4), output = *(ushort*)(caps + 6);
            if (page != 1 || usage is not (4 or 5) || input == 0) return Fail(); // Generic desktop joystick or gamepad.
            // HIDD_ATTRIBUTES: Size, VendorID, ProductID, VersionNumber.
            byte* attributes = stackalloc byte[12];
            *(uint*)attributes = 12;
            HidD_GetAttributes(file, attributes);
            ushort vendor = *(ushort*)(attributes + 4);
            char* text = stackalloc char[128];
            new Span<char>(text, 128).Clear();
            string name = HidD_GetProductString(file, text, 254) && new string(text) is { Length: > 0 } product ? product : "HID Gamepad";
            var layout = vendor switch { 0x054c => Layout.Sony, 0x057e => Layout.Nintendo, _ => Layout.Generic };
            return new HidPad(file, preparsed, input, output, layout, name, writable, closed);
        }
        catch
        {
            return Fail();
        }

        HidPad? Fail()
        {
            if (preparsed != 0) HidD_FreePreparsedData(preparsed);
            CloseHandle(file);
            return null;
        }
    }

    // HIDP_VALUE_CAPS are 72 bytes: UsagePage at 0, BitSize at 18, LogicalMin at 40, LogicalMax at 44,
    // IsRange at 12 and the usage (or range minimum) at 56.
    private void ReadValueCaps()
    {
        ushort count = 32;
        byte* caps = stackalloc byte[72 * 32];
        if (HidP_GetValueCaps(0, caps, &count, _preparsed) != HidpSuccess) return;
        for (int i = 0; i < count; i++)
        {
            byte* c = caps + i * 72;
            if (*(ushort*)c != 1) continue;
            int min = *(int*)(c + 40), max = *(int*)(c + 44), bits = *(ushort*)(c + 18);
            ushort first = *(ushort*)(c + 56), last = c[12] != 0 ? *(ushort*)(c + 58) : first;
            for (int u = first; u <= last; u++) _values.TryAdd((ushort)u, (min, max, bits));
        }
    }

    public override bool Read(ref PadState state)
    {
        if (_gone) return false;
        // Take every report that arrived since the last update, then queue the next read.
        for (int i = 0; i < 64; i++)
        {
            if (!_reading)
            {
                NativeMemory.Clear((void*)_overlapped, 32);
                *(nint*)(_overlapped + 24) = _event;
                ResetEvent(_event);
                uint read;
                if (ReadFile(_file, _report, (uint)_reportLength, &read, (void*)_overlapped))
                {
                    Decode();
                    continue;
                }
                if (Marshal.GetLastPInvokeError() != IoPending) return Lost();
                _reading = true;
            }
            uint done;
            if (!GetOverlappedResult(_file, (void*)_overlapped, &done, 0))
            {
                if (Marshal.GetLastPInvokeError() == IoIncomplete) break;
                return Lost();
            }
            _reading = false;
            Decode();
        }
        state = _state;
        return true;
    }

    private bool Lost()
    {
        _gone = true;
        return false;
    }

    private void Decode()
    {
        uint length = (uint)_reportLength;
        ushort* pressed = stackalloc ushort[64];
        uint count = 64;
        uint buttons = 0;
        if (HidP_GetUsages(0, 9, 0, pressed, &count, _preparsed, _report, length) == HidpSuccess)
            for (int i = 0; i < count; i++)
                if (Button(pressed[i]) is { } b) buttons |= 1u << (int)b;
        var state = _state;
        state.Buttons = buttons;
        state.LeftX = Stick(X);
        state.LeftY = Stick(Y);
        // Sony pads keep the right stick on Z and Rz and the analog triggers on Rx and Ry. Others usually use Rx and Ry.
        bool rotated = _layout != Layout.Sony && _values.ContainsKey(Rx) && _values.ContainsKey(Ry);
        state.RightX = Stick(rotated ? Rx : Z);
        state.RightY = Stick(rotated ? Ry : Rz);
        if (_layout == Layout.Sony)
        {
            state.LeftTrigger = Trigger(Rx);
            state.RightTrigger = Trigger(Ry);
        }
        else
        {
            // Nintendo and most generic pads report the triggers as buttons 7 and 8.
            state.LeftTrigger = (short)((buttons & 1u << (int)PadButton.Misc5) != 0 ? 32767 : 0);
            state.RightTrigger = (short)((buttons & 1u << (int)PadButton.Misc6) != 0 ? 32767 : 0);
            state.Buttons &= ~(1u << (int)PadButton.Misc5 | 1u << (int)PadButton.Misc6);
        }
        // The hat switch: 0 is up, then clockwise in eighths. Values outside the range are centered.
        if (Value(Hat, out int hat) && _values.TryGetValue(Hat, out var range) && hat >= range.Min && hat <= range.Max)
        {
            int direction = hat - range.Min;
            if (direction is 7 or 0 or 1) state.Buttons |= 1u << (int)PadButton.DPadUp;
            if (direction is 1 or 2 or 3) state.Buttons |= 1u << (int)PadButton.DPadRight;
            if (direction is 3 or 4 or 5) state.Buttons |= 1u << (int)PadButton.DPadDown;
            if (direction is 5 or 6 or 7) state.Buttons |= 1u << (int)PadButton.DPadLeft;
        }
        _state = state;
    }

    // HID buttons are numbered from 1. Digital triggers borrow Misc5 and Misc6 until Decode turns them into axes.
    private PadButton? Button(ushort number) => _layout switch
    {
        Layout.Sony => number switch
        {
            1 => PadButton.West, 2 => PadButton.South, 3 => PadButton.East, 4 => PadButton.North,
            5 => PadButton.LeftShoulder, 6 => PadButton.RightShoulder, 9 => PadButton.Back, 10 => PadButton.Start,
            11 => PadButton.LeftStick, 12 => PadButton.RightStick, 13 => PadButton.Guide, 14 => PadButton.Touchpad,
            15 => PadButton.Misc1, _ => null
        },
        Layout.Nintendo => number switch
        {
            1 => PadButton.South, 2 => PadButton.East, 3 => PadButton.West, 4 => PadButton.North,
            5 => PadButton.LeftShoulder, 6 => PadButton.RightShoulder, 7 => PadButton.Misc5, 8 => PadButton.Misc6,
            9 => PadButton.Back, 10 => PadButton.Start, 11 => PadButton.LeftStick, 12 => PadButton.RightStick,
            13 => PadButton.Guide, 14 => PadButton.Misc1, _ => null
        },
        _ => number switch
        {
            1 => PadButton.South, 2 => PadButton.East, 3 => PadButton.West, 4 => PadButton.North,
            5 => PadButton.LeftShoulder, 6 => PadButton.RightShoulder, 7 => PadButton.Misc5, 8 => PadButton.Misc6,
            9 => PadButton.Back, 10 => PadButton.Start, 11 => PadButton.LeftStick, 12 => PadButton.RightStick,
            13 => PadButton.Guide, _ => null
        }
    };

    private bool Value(ushort usage, out int value)
    {
        value = 0;
        if (!_values.TryGetValue(usage, out var range)) return false;
        if (HidP_GetUsageValue(0, 1, 0, usage, out uint raw, _preparsed, _report, (uint)_reportLength) != HidpSuccess) return false;
        // Signed fields arrive unextended.
        value = range.Min < 0 && range.Bits is > 0 and < 32 && (raw & 1u << (range.Bits - 1)) != 0 ? (int)(raw | ~0u << range.Bits) : (int)raw;
        return true;
    }

    private short Stick(ushort usage)
    {
        if (!Value(usage, out int value) || !_values.TryGetValue(usage, out var range) || range.Max <= range.Min) return 0;
        long scaled = (long)(Math.Clamp(value, range.Min, range.Max) - range.Min) * 65535 / (range.Max - range.Min) - 32768;
        return (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
    }

    private short Trigger(ushort usage)
    {
        if (!Value(usage, out int value) || !_values.TryGetValue(usage, out var range) || range.Max <= range.Min) return 0;
        return (short)((long)(Math.Clamp(value, range.Min, range.Max) - range.Min) * 32767 / (range.Max - range.Min));
    }

    // USB output reports: DualShock 4 report 5 (32 bytes) and DualSense report 2 (48 bytes). Bluetooth reports need a
    // checksum and another layout, and are left alone.
    public override bool CanRumble => _writable && !_gone && _layout == Layout.Sony && _outputLength is 32 or 48;

    public override bool Rumble(ushort strong, ushort weak)
    {
        if (!CanRumble) return false;
        byte* report = stackalloc byte[_outputLength];
        new Span<byte>(report, _outputLength).Clear();
        if (_outputLength == 32)
        {
            report[0] = 0x05;
            report[1] = 0x01; // Rumble only, so the light bar keeps its color.
            report[4] = (byte)(weak >> 8);
            report[5] = (byte)(strong >> 8);
        }
        else
        {
            report[0] = 0x02;
            report[1] = 0x03; // Compatible vibration through the haptic actuators.
            report[3] = (byte)(weak >> 8);
            report[4] = (byte)(strong >> 8);
        }
        NativeMemory.Clear((void*)_writeOverlapped, 32);
        *(nint*)(_writeOverlapped + 24) = _writeEvent;
        ResetEvent(_writeEvent);
        uint written;
        if (WriteFile(_file, report, (uint)_outputLength, &written, (void*)_writeOverlapped)) return true;
        if (Marshal.GetLastPInvokeError() != IoPending) return false;
        if (WaitForSingleObject(_writeEvent, 100) == 0) return GetOverlappedResult(_file, (void*)_writeOverlapped, &written, 0);
        CancelIoEx(_file, (void*)_writeOverlapped);
        GetOverlappedResult(_file, (void*)_writeOverlapped, &written, 1);
        return false;
    }

    public override void Close()
    {
        if (_file == 0) return;
        if (CanRumble) Rumble(0, 0);
        _gone = true;
        // The pending read must finish before its buffer and OVERLAPPED are freed.
        CancelIoEx(_file, null);
        if (_reading)
        {
            uint done;
            GetOverlappedResult(_file, (void*)_overlapped, &done, 1);
        }
        CloseHandle(_file);
        CloseHandle(_event);
        CloseHandle(_writeEvent);
        HidD_FreePreparsedData(_preparsed);
        NativeMemory.Free(_report);
        NativeMemory.Free((void*)_overlapped);
        NativeMemory.Free((void*)_writeOverlapped);
        _closed();
        _file = 0;
    }

    private const int HidpSuccess = 0x00110000;

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial nint CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);
    [LibraryImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ReadFile(nint file, void* buffer, uint size, uint* read, void* overlapped);
    [LibraryImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WriteFile(nint file, void* buffer, uint size, uint* written, void* overlapped);
    [LibraryImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetOverlappedResult(nint file, void* overlapped, uint* transferred, int wait);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool CancelIoEx(nint file, void* overlapped);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool CloseHandle(nint handle);
    [LibraryImport("kernel32.dll")] private static partial nint CreateEventW(nint security, int manualReset, int initial, nint name);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool ResetEvent(nint handle);
    [LibraryImport("kernel32.dll")] private static partial uint WaitForSingleObject(nint handle, uint milliseconds);
    [LibraryImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] private static partial bool HidD_GetPreparsedData(nint file, out nint preparsed);
    [LibraryImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] private static partial bool HidD_FreePreparsedData(nint preparsed);
    [LibraryImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] private static partial bool HidD_GetAttributes(nint file, void* attributes);
    [LibraryImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] private static partial bool HidD_GetProductString(nint file, void* buffer, uint size);
    [LibraryImport("hid.dll")] private static partial int HidP_GetCaps(nint preparsed, void* caps);
    [LibraryImport("hid.dll")] private static partial int HidP_GetValueCaps(int type, void* caps, ushort* length, nint preparsed);
    [LibraryImport("hid.dll")]
    private static partial int HidP_GetUsages(int type, ushort page, ushort collection, ushort* usages, uint* length, nint preparsed,
        void* report, uint reportLength);
    [LibraryImport("hid.dll")]
    private static partial int HidP_GetUsageValue(int type, ushort page, ushort collection, ushort usage, out uint value, nint preparsed,
        void* report, uint reportLength);
}
