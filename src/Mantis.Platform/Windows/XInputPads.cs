using System.Runtime.InteropServices;

namespace Mantis.Platform.Windows;

/// <summary>
/// Up to four XInput controllers: Xbox pads and the many pads that emulate them. DirectInput-only pads, including
/// PlayStation and Switch pads without a translation layer such as Steam Input, are not reported.
/// </summary>
internal sealed unsafe class XInputPads : PadBackend
{
    private readonly delegate* unmanaged[Stdcall]<uint, byte*, uint> _getState;
    private readonly delegate* unmanaged[Stdcall]<uint, ushort*, uint> _setState;
    private readonly XInputPad?[] _slots = new XInputPad?[4];

    public static XInputPads? TryCreate()
    {
        try { return new XInputPads(); }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return null; }
    }

    public XInputPads()
    {
        // xinput1_4 ships with Windows 8 and later; xinput9_1_0 with Vista and 7.
        if (!NativeLibrary.TryLoad("xinput1_4.dll", out nint library) && !NativeLibrary.TryLoad("xinput9_1_0.dll", out library))
            throw new DllNotFoundException("XInput is not available.");
        _getState = (delegate* unmanaged[Stdcall]<uint, byte*, uint>)NativeLibrary.GetExport(library, "XInputGetState");
        _setState = (delegate* unmanaged[Stdcall]<uint, ushort*, uint>)NativeLibrary.GetExport(library, "XInputSetState");
    }

    // XINPUT_STATE: DWORD packet; XINPUT_GAMEPAD { WORD buttons; BYTE lt, rt; SHORT lx, ly, rx, ry }.
    internal bool Get(uint slot, byte* state) => _getState(slot, state) == 0;

    // XINPUT_VIBRATION: the left (low-frequency) motor, then the right (high-frequency) one.
    internal bool Set(uint slot, ushort strong, ushort weak)
    {
        ushort* vibration = stackalloc ushort[] { strong, weak };
        return _setState(slot, vibration) == 0;
    }

    // The scan runs at most once a second, since querying an empty slot is slow.
    public override IEnumerable<PadDevice> Scan()
    {
        var found = new List<PadDevice>();
        byte* state = stackalloc byte[16];
        for (uint slot = 0; slot < 4; slot++)
        {
            if (_slots[slot] is { Connected: true }) continue;
            if (_getState(slot, state) != 0) continue; // usually ERROR_DEVICE_NOT_CONNECTED
            var pad = new XInputPad(this, slot);
            _slots[slot] = pad;
            found.Add(pad);
        }
        return found;
    }

    private sealed class XInputPad(XInputPads owner, uint slot) : PadDevice
    {
        // The game thread reads and closes the pad while a scan looks for new ones.
        public volatile bool Connected = true;
        public override string Name => $"XInput Controller #{slot + 1}";

        public override bool Read(ref PadState state)
        {
            byte* raw = stackalloc byte[16];
            if (!Connected || !owner.Get(slot, raw))
            {
                Connected = false;
                return false;
            }
            ushort buttons = *(ushort*)(raw + 4);
            byte left = raw[6], right = raw[7];
            short lx = *(short*)(raw + 8), ly = *(short*)(raw + 10), rx = *(short*)(raw + 12), ry = *(short*)(raw + 14);
            uint bits = 0;
            void Map(int mask, PadButton button)
            {
                if ((buttons & mask) != 0) bits |= 1u << (int)button;
            }
            Map(0x0001, PadButton.DPadUp);
            Map(0x0002, PadButton.DPadDown);
            Map(0x0004, PadButton.DPadLeft);
            Map(0x0008, PadButton.DPadRight);
            Map(0x0010, PadButton.Start);
            Map(0x0020, PadButton.Back);
            Map(0x0040, PadButton.LeftStick);
            Map(0x0080, PadButton.RightStick);
            Map(0x0100, PadButton.LeftShoulder);
            Map(0x0200, PadButton.RightShoulder);
            Map(0x0400, PadButton.Guide); // Only reported by XInputGetStateEx; harmless here.
            Map(0x1000, PadButton.South);
            Map(0x2000, PadButton.East);
            Map(0x4000, PadButton.West);
            Map(0x8000, PadButton.North);
            state.Buttons = bits;
            // XInput's Y axes point up. Flip them like SDL, with ~ so the full range survives.
            state.LeftX = lx;
            state.LeftY = (short)~ly;
            state.RightX = rx;
            state.RightY = (short)~ry;
            state.LeftTrigger = (short)(left * 32767 / 255);
            state.RightTrigger = (short)(right * 32767 / 255);
            return true;
        }

        public override bool CanRumble => Connected;
        public override bool Rumble(ushort strong, ushort weak) => Connected && owner.Set(slot, strong, weak);

        public override void Close()
        {
            if (Connected) owner.Set(slot, 0, 0);
            Connected = false;
        }
    }
}
