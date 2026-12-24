using System.Runtime.InteropServices;

namespace Mantis.Platform.Linux;

/// <summary>
/// Gamepads from Linux evdev nodes. A node counts as a gamepad when it reports BTN_SOUTH (BTN_GAMEPAD) and
/// a left stick. Buttons follow the kernel's gamepad layout (Documentation/input/gamepad.rst). Drivers disagree
/// on the two upper face buttons: xpad and most others send BTN_X (0x133) for the west button, as SDL assumes,
/// while the Sony and Nintendo drivers send it for the north button, as the kernel's document asks. Pads of vendors
/// 054c and 057e are therefore swapped back.
/// </summary>
internal sealed unsafe partial class EvdevPads : PadBackend
{
    private readonly HashSet<string> _open = [];

    public override IEnumerable<PadDevice> Scan()
    {
        string[] nodes;
        try { nodes = Directory.GetFiles("/dev/input", "event*"); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
        var found = new List<PadDevice>();
        lock (_open) _open.RemoveWhere(path => !nodes.Contains(path));
        foreach (string path in nodes.Order(StringComparer.Ordinal))
        {
            lock (_open)
                if (_open.Contains(path)) continue;
            if (EvdevPad.TryOpen(path, () => { lock (_open) _open.Remove(path); }) is { } pad)
            {
                lock (_open) _open.Add(path);
                found.Add(pad);
            }
        }
        return found;
    }

    internal static partial class Libc
    {
        public const int O_RDONLY = 0, O_RDWR = 2, O_NONBLOCK = 0x800, O_CLOEXEC = 0x80000, EAGAIN = 11, EINTR = 4;

        [LibraryImport("libc", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        public static partial int open(string path, int flags);
        [LibraryImport("libc", SetLastError = true)] public static partial nint read(int fd, void* buffer, nint count);
        [LibraryImport("libc", SetLastError = true)] public static partial nint write(int fd, void* buffer, nint count);
        [LibraryImport("libc")] public static partial int close(int fd);
        [LibraryImport("libc", SetLastError = true)] public static partial int ioctl(int fd, nuint request, void* argument);

        // _IOC(_IOC_READ, 'E', nr, size)
        public static nuint Read(int nr, int size) => (nuint)((2u << 30) | ((uint)size << 16) | ('E' << 8) | (uint)nr);

        // _IOC(_IOC_WRITE, 'E', nr, size)
        public static nuint Write(int nr, int size) => (nuint)((1u << 30) | ((uint)size << 16) | ('E' << 8) | (uint)nr);
    }
}

internal sealed unsafe class EvdevPad : PadDevice
{
    private const int EV_SYN = 0, EV_KEY = 1, EV_ABS = 3, EV_FF = 0x15, SYN_DROPPED = 3, FF_RUMBLE = 0x50;
    private const int ABS_X = 0, ABS_Y = 1, ABS_Z = 2, ABS_RX = 3, ABS_RY = 4, ABS_RZ = 5, ABS_HAT0X = 0x10, ABS_HAT0Y = 0x11;
    private const int BTN_SOUTH = 0x130, BTN_TL2 = 0x138, BTN_TR2 = 0x139;

    private readonly int _fd;
    private readonly Action _closed;
    private readonly string _name;
    private readonly (int Min, int Max)[] _range = new (int, int)[0x40];
    private readonly bool _northFirst, _analogTriggers, _rumble;
    private short _effect = -1;
    private PadState _state;
    private int _hatX, _hatY;
    private bool _closedOnce;

    private EvdevPad(int fd, string name, bool northFirst, bool analogTriggers, bool rumble, Action closed)
    {
        _rumble = rumble;
        _fd = fd;
        _name = name;
        _northFirst = northFirst;
        _analogTriggers = analogTriggers;
        _closed = closed;
    }

    public override string Name => _name;

    public static EvdevPad? TryOpen(string path, Action closed)
    {
        // Rumble needs write access. Seats usually grant both, but a read-only node still reports input.
        const int flags = EvdevPads.Libc.O_NONBLOCK | EvdevPads.Libc.O_CLOEXEC;
        bool writable = true;
        int fd = EvdevPads.Libc.open(path, EvdevPads.Libc.O_RDWR | flags);
        if (fd < 0)
        {
            writable = false;
            fd = EvdevPads.Libc.open(path, EvdevPads.Libc.O_RDONLY | flags);
        }
        if (fd < 0) return null; // Usually no permission on this node.
        byte* keys = stackalloc byte[96];
        byte* axes = stackalloc byte[8];
        new Span<byte>(keys, 96).Clear();
        new Span<byte>(axes, 8).Clear();
        bool pad = EvdevPads.Libc.ioctl(fd, EvdevPads.Libc.Read(0x20 + EV_KEY, 96), keys) >= 0
            && EvdevPads.Libc.ioctl(fd, EvdevPads.Libc.Read(0x20 + EV_ABS, 8), axes) >= 0
            && Has(keys, BTN_SOUTH) && Has(axes, ABS_X) && Has(axes, ABS_Y);
        if (!pad)
        {
            EvdevPads.Libc.close(fd);
            return null;
        }
        byte* name = stackalloc byte[128];
        new Span<byte>(name, 128).Clear();
        EvdevPads.Libc.ioctl(fd, EvdevPads.Libc.Read(0x06, 127), name);
        ushort* id = stackalloc ushort[4];
        new Span<ushort>(id, 4).Clear();
        EvdevPads.Libc.ioctl(fd, EvdevPads.Libc.Read(0x02, 8), id);
        bool analog = Has(axes, ABS_Z) && Has(axes, ABS_RZ);
        byte* effects = stackalloc byte[16];
        new Span<byte>(effects, 16).Clear();
        bool rumble = writable && EvdevPads.Libc.ioctl(fd, EvdevPads.Libc.Read(0x20 + EV_FF, 16), effects) >= 0 && Has(effects, FF_RUMBLE);
        var device = new EvdevPad(fd, Marshal.PtrToStringUTF8((nint)name) is { Length: > 0 } s ? s : "Gamepad",
            northFirst: NorthFirst(id[1]), analog, rumble, closed);
        for (int axis = 0; axis < 0x20; axis++)
            if (Has(axes, axis)) device.ReadAxis(axis);
        return device;
    }

    private static bool Has(byte* bits, int bit) => (bits[bit / 8] & (1 << (bit % 8))) != 0;

    // struct input_absinfo { value, minimum, maximum, fuzz, flat, resolution }
    private void ReadAxis(int axis)
    {
        int* info = stackalloc int[6];
        if (EvdevPads.Libc.ioctl(_fd, EvdevPads.Libc.Read(0x40 + axis, 24), info) < 0) return;
        _range[axis] = (info[1], info[2]);
        Axis(axis, info[0]);
    }

    public override bool Read(ref PadState state)
    {
        if (_closedOnce) return false;
        // struct input_event on 64-bit: timeval (16 bytes), u16 type, u16 code, s32 value.
        byte* buffer = stackalloc byte[24 * 64];
        while (true)
        {
            nint n = EvdevPads.Libc.read(_fd, buffer, 24 * 64);
            if (n < 0)
            {
                int error = Marshal.GetLastPInvokeError();
                if (error == EvdevPads.Libc.EINTR) continue;
                if (error == EvdevPads.Libc.EAGAIN) break;
                Close(); // ENODEV once unplugged
                return false;
            }
            if (n == 0) break;
            for (nint offset = 0; offset + 24 <= n; offset += 24)
            {
                ushort type = *(ushort*)(buffer + offset + 16), code = *(ushort*)(buffer + offset + 18);
                int value = *(int*)(buffer + offset + 20);
                if (type == EV_KEY) Button(code, value != 0);
                else if (type == EV_ABS) Axis(code, value);
                else if (type == EV_SYN && code == SYN_DROPPED) Resync();
            }
            if (n < 24 * 64) break;
        }
        state = _state;
        return true;
    }

    private void Resync()
    {
        for (int axis = 0; axis < 0x20; axis++)
            if (_range[axis] != default) ReadAxis(axis);
        byte* keys = stackalloc byte[96];
        new Span<byte>(keys, 96).Clear();
        // EVIOCGKEY: the current key state bitmap.
        if (EvdevPads.Libc.ioctl(_fd, EvdevPads.Libc.Read(0x18, 96), keys) < 0) return;
        for (int code = BTN_SOUTH; code < 0x2c0; code++) Button(code, Has(keys, code));
    }

    /// <summary>Whether a vendor's driver sends BTN_X (0x133) for the north button instead of the west one.</summary>
    internal static bool NorthFirst(ushort vendor) => vendor is 0x054c or 0x057e;

    internal static PadButton? ButtonOf(int code, bool northFirst) => code switch
    {
        0x130 => PadButton.South, 0x131 => PadButton.East,
        0x133 => northFirst ? PadButton.North : PadButton.West,
        0x134 => northFirst ? PadButton.West : PadButton.North,
        0x136 => PadButton.LeftShoulder, 0x137 => PadButton.RightShoulder,
        0x13a => PadButton.Back, 0x13b => PadButton.Start, 0x13c => PadButton.Guide,
        0x13d => PadButton.LeftStick, 0x13e => PadButton.RightStick,
        0x220 => PadButton.DPadUp, 0x221 => PadButton.DPadDown, 0x222 => PadButton.DPadLeft, 0x223 => PadButton.DPadRight,
        _ => null
    };

    private void Button(int code, bool down)
    {
        if (ButtonOf(code, _northFirst) is { } b) _state.Set(b, down);
        // Pads without analog triggers report them as buttons.
        else if (!_analogTriggers && code is BTN_TL2 or BTN_TR2)
            _state.Set(code == BTN_TL2 ? PadAxis.LeftTrigger : PadAxis.RightTrigger, (short)(down ? 32767 : 0));
    }

    private void Axis(int code, int value)
    {
        switch (code)
        {
            case ABS_X: _state.LeftX = Stick(code, value); break;
            case ABS_Y: _state.LeftY = Stick(code, value); break;
            case ABS_RX: _state.RightX = Stick(code, value); break;
            case ABS_RY: _state.RightY = Stick(code, value); break;
            case ABS_Z: _state.LeftTrigger = Trigger(code, value); break;
            case ABS_RZ: _state.RightTrigger = Trigger(code, value); break;
            case ABS_HAT0X:
                _hatX = Math.Sign(value);
                _state.Set(PadButton.DPadLeft, _hatX < 0);
                _state.Set(PadButton.DPadRight, _hatX > 0);
                break;
            case ABS_HAT0Y:
                _hatY = Math.Sign(value);
                _state.Set(PadButton.DPadUp, _hatY < 0);
                _state.Set(PadButton.DPadDown, _hatY > 0);
                break;
        }
    }

    // Map [min, max] onto the full signed range, as SDL does for joystick axes.
    private short Stick(int code, int value)
    {
        var (min, max) = _range[code];
        if (max <= min) return 0;
        long scaled = (long)(Math.Clamp(value, min, max) - min) * 65535 / (max - min) - 32768;
        return (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
    }

    private short Trigger(int code, int value)
    {
        var (min, max) = _range[code];
        if (max <= min) return 0;
        return (short)((long)(Math.Clamp(value, min, max) - min) * 32767 / (max - min));
    }

    public override bool CanRumble => _rumble && !_closedOnce;

    // Upload one FF_RUMBLE effect, replace it on each change and play it until stopped.
    public override bool Rumble(ushort strong, ushort weak)
    {
        if (!CanRumble) return false;
        if (strong == 0 && weak == 0) return _effect < 0 || Play(0);
        // struct ff_effect on 64-bit: type, id, direction, trigger, replay { length, delay }, then the union at 16.
        byte* effect = stackalloc byte[48];
        new Span<byte>(effect, 48).Clear();
        *(ushort*)effect = FF_RUMBLE;
        *(short*)(effect + 2) = _effect;
        *(ushort*)(effect + 10) = 0; // No length: play until stopped.
        *(ushort*)(effect + 16) = strong;
        *(ushort*)(effect + 18) = weak;
        if (EvdevPads.Libc.ioctl(_fd, EvdevPads.Libc.Write(0x80, 48), effect) < 0) return false; // EVIOCSFF
        _effect = *(short*)(effect + 2);
        return Play(1);
    }

    private bool Play(int value)
    {
        byte* e = stackalloc byte[24];
        new Span<byte>(e, 24).Clear();
        *(ushort*)(e + 16) = EV_FF;
        *(ushort*)(e + 18) = (ushort)_effect;
        *(int*)(e + 20) = value;
        return EvdevPads.Libc.write(_fd, e, 24) == 24;
    }

    public override void Close()
    {
        if (_closedOnce) return;
        if (_effect >= 0) Play(0);
        _closedOnce = true;
        EvdevPads.Libc.close(_fd);
        _closed();
    }
}
