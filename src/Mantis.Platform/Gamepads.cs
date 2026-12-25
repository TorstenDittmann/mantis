namespace Mantis.Platform;

/// <summary>A snapshot of one pad: a bit per <see cref="PadButton"/> and a value per <see cref="PadAxis"/>.</summary>
internal struct PadState
{
    public uint Buttons;
    public short LeftX, LeftY, RightX, RightY, LeftTrigger, RightTrigger;

    public readonly short Axis(int axis) => axis switch
    {
        0 => LeftX, 1 => LeftY, 2 => RightX, 3 => RightY, 4 => LeftTrigger, _ => RightTrigger
    };

    public void Set(PadAxis axis, short value)
    {
        switch (axis)
        {
            case PadAxis.LeftX: LeftX = value; break;
            case PadAxis.LeftY: LeftY = value; break;
            case PadAxis.RightX: RightX = value; break;
            case PadAxis.RightY: RightY = value; break;
            case PadAxis.LeftTrigger: LeftTrigger = value; break;
            case PadAxis.RightTrigger: RightTrigger = value; break;
        }
    }

    public void Set(PadButton button, bool down)
    {
        uint bit = 1u << (int)button;
        Buttons = down ? Buttons | bit : Buttons & ~bit;
    }
}

/// <summary>A connected pad from one backend. Read returns false once the device is gone.</summary>
internal abstract class PadDevice
{
    public uint Id { get; set; }
    public virtual string Name => "Gamepad";
    public abstract bool Read(ref PadState state);
    /// <summary>Whether the device has rumble motors this backend can drive.</summary>
    public virtual bool CanRumble => false;
    /// <summary>Drive the low-frequency (strong) and high-frequency (weak) motors until changed. False when unsupported.</summary>
    public virtual bool Rumble(ushort strong, ushort weak) => false;
    public virtual void Close() { }
}

/// <summary>Finds pads for one platform and reports new ones.</summary>
internal abstract class PadBackend
{
    /// <summary>
    /// Return devices that appeared since the last scan. After the first call it runs on a background thread, one
    /// call at a time, unless <see cref="ScansOnGameThread"/> is true.
    /// </summary>
    public abstract IEnumerable<PadDevice> Scan();
    public virtual bool ScansOnGameThread => false;
    public virtual void Dispose() { }
}

/// <summary>Several backends at once, such as XInput and HID pads on Windows.</summary>
internal sealed class CombinedPads(params PadBackend?[] backends) : PadBackend
{
    private readonly PadBackend[] _backends = [.. backends.OfType<PadBackend>()];

    public override IEnumerable<PadDevice> Scan() => [.. _backends.SelectMany(b => b.Scan())];

    public override void Dispose()
    {
        foreach (var backend in _backends) backend.Dispose();
    }
}

/// <summary>
/// Gamepads with a standard layout. Windows reads XInput and HID pads such as PlayStation and Switch controllers, Linux reads evdev (/dev/input/event*, which needs
/// read access, usually granted to the seat's user) and macOS and iOS use the GameController framework. An Android app reports its controllers through <see cref="Phone"/>.
/// Initialize, then poll <see cref="EventQueue"/>: each pad reports <see cref="EventKind.PadAdded"/> and sends
/// button and axis events once opened. Virtual pads work without hardware, for tests.
/// </summary>
public static class Gamepads
{
    private sealed class Slot(PadDevice device)
    {
        public readonly PadDevice Device = device;
        public PadState State;
        public bool Open;
        public long RumbleUntil;
    }

    private static readonly object Sync = new();
    private static readonly List<Slot> Slots = [];
    private static PadBackend? _backend;
    private static bool _initialized;
    private static uint _nextId;
    private static long _nextScan;
    private static Task<PadDevice[]>? _scan;

    public static bool Initialized
    {
        get { lock (Sync) return _initialized; }
    }

    /// <summary>Start watching for pads. Returns false when the platform has no gamepad support.</summary>
    public static bool Init() => Init(null);

    /// <summary>Watch a test's backend instead of the platform's.</summary>
    internal static bool Init(PadBackend? backend)
    {
        lock (Sync)
        {
            if (_initialized) return true;
            try
            {
                _backend = backend ?? (OperatingSystem.IsWindows() ? new CombinedPads(Windows.XInputPads.TryCreate(), new Windows.HidPads()) :
                    OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() ? new MacOS.GameControllerPads() :
                    OperatingSystem.IsLinux() ? new Linux.EvdevPads() : null);
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or PlatformNotSupportedException)
            {
                _backend = null;
            }
            _initialized = true;
            _nextScan = Environment.TickCount64 + ScanInterval;
            // The pads that are there already, before the first frame.
            if (_backend != null) Add(_backend.Scan());
            return true;
        }
    }

    /// <summary>Close every pad and stop watching. Virtual pads stay attached.</summary>
    public static void Quit()
    {
        lock (Sync)
        {
            if (!_initialized) return;
            for (int i = Slots.Count - 1; i >= 0; i--)
            {
                StopRumble(Slots[i]);
                if (Slots[i].Device is VirtualGamepad.Device) Slots[i].Open = false;
                else
                {
                    Slots[i].Device.Close();
                    Slots.RemoveAt(i);
                }
            }
            if (_scan is { } scan && _backend is { } backend)
                scan.ContinueWith(done =>
                {
                    if (done.IsCompletedSuccessfully)
                        foreach (var device in done.Result) device.Close();
                    backend.Dispose();
                }, TaskScheduler.Default);
            else _backend?.Dispose();
            (_backend, _scan) = (null, null);
            _initialized = false;
        }
    }

    /// <summary>The instance IDs of connected pads, in connection order.</summary>
    public static uint[] Connected()
    {
        lock (Sync) return _initialized ? Slots.Select(s => s.Device.Id).ToArray() : [];
    }

    public static string? Name(uint id)
    {
        lock (Sync) return Find(id)?.Device.Name;
    }

    /// <summary>Start sending events for a pad. Its current state is the baseline.</summary>
    public static bool Open(uint id)
    {
        lock (Sync)
        {
            if (!_initialized || Find(id) is not { } slot) return false;
            if (!slot.Open)
            {
                slot.State = default;
                if (!slot.Device.Read(ref slot.State)) return false;
                slot.Open = true;
            }
            return true;
        }
    }

    public static bool IsOpen(uint id)
    {
        lock (Sync) return Find(id)?.Open == true;
    }

    public static void Close(uint id)
    {
        lock (Sync)
            if (Find(id) is { } slot)
            {
                StopRumble(slot);
                slot.Open = false;
            }
    }

    /// <summary>Whether a pad has rumble motors Mantis can drive.</summary>
    public static bool CanRumble(uint id)
    {
        lock (Sync) return Find(id)?.Device.CanRumble == true;
    }

    /// <summary>
    /// Rumble a pad: <paramref name="strong"/> drives the low-frequency motor and <paramref name="weak"/> the
    /// high-frequency one, each from 0 to 1, for a duration. A new call replaces the previous one, and zero
    /// intensities stop it. Returns false when the pad is unknown or has no motors Mantis can drive.
    /// </summary>
    public static bool Rumble(uint id, float strong, float weak, TimeSpan duration)
    {
        lock (Sync)
        {
            if (!_initialized || Find(id) is not { } slot) return false;
            ushort low = Motor(strong), high = Motor(weak);
            bool off = (low == 0 && high == 0) || duration <= TimeSpan.Zero;
            if (!slot.Device.Rumble(off ? (ushort)0 : low, off ? (ushort)0 : high)) return false;
            slot.RumbleUntil = off ? 0 : Environment.TickCount64 + (long)Math.Ceiling(Math.Min(duration.TotalMilliseconds, int.MaxValue));
            return true;
        }
    }

    private static ushort Motor(float value) =>
        float.IsNaN(value) ? (ushort)0 : (ushort)Math.Round(Math.Clamp(value, 0, 1) * ushort.MaxValue);

    private static void StopRumble(Slot slot)
    {
        if (slot.RumbleUntil == 0) return;
        slot.RumbleUntil = 0;
        slot.Device.Rumble(0, 0);
    }

    /// <summary>Attach a software pad, like SDL's virtual joystick. It reports PadAdded on the next poll.</summary>
    public static VirtualGamepad AttachVirtual(string name = "Virtual Gamepad")
    {
        lock (Sync)
        {
            var pad = new VirtualGamepad(name);
            pad.Pad.Id = ++_nextId;
            Slots.Add(new Slot(pad.Pad));
            if (_initialized) EventQueue.Push(new() { Kind = EventKind.PadAdded, Pad = pad.Id });
            return pad;
        }
    }

    internal static void Detach(VirtualGamepad pad)
    {
        lock (Sync)
        {
            int index = Slots.FindIndex(s => s.Device == pad.Pad);
            if (index < 0) return;
            Slots.RemoveAt(index);
            if (_initialized) EventQueue.Push(new() { Kind = EventKind.PadRemoved, Pad = pad.Id });
        }
    }

    private static Slot? Find(uint id)
    {
        foreach (var slot in Slots)
            if (slot.Device.Id == id) return slot;
        return null;
    }

    private const int ScanInterval = 1000;

    // Look for new pads once a second. Asking the system for its devices can take longer than a frame, so that runs
    // on another thread and its result arrives here on a later update.
    private static void ScanLocked()
    {
        if (_scan is { IsCompleted: true } done)
        {
            _scan = null;
            if (done.IsCompletedSuccessfully) Add(done.Result);
        }
        long now = Environment.TickCount64;
        if (_backend is not { } backend || _scan != null || now < _nextScan) return;
        _nextScan = now + ScanInterval;
        if (backend.ScansOnGameThread) Add(backend.Scan());
        else _scan = Task.Run(() => backend.Scan().ToArray());
    }

    private static void Add(IEnumerable<PadDevice> devices)
    {
        foreach (var device in devices)
        {
            device.Id = ++_nextId;
            Slots.Add(new Slot(device));
            EventQueue.Push(new() { Kind = EventKind.PadAdded, Pad = device.Id });
        }
    }

    /// <summary>Read every open pad and queue changes as events. Called by <see cref="EventQueue.Pump"/>.</summary>
    internal static void Update()
    {
        lock (Sync)
        {
            if (!_initialized) return;
            ScanLocked();
            long now = Environment.TickCount64;
            for (int i = 0; i < Slots.Count; i++)
            {
                var slot = Slots[i];
                if (slot.RumbleUntil != 0 && now >= slot.RumbleUntil) StopRumble(slot);
                var next = slot.State;
                if (!slot.Device.Read(ref next))
                {
                    slot.Device.Close();
                    Slots.RemoveAt(i--);
                    EventQueue.Push(new() { Kind = EventKind.PadRemoved, Pad = slot.Device.Id });
                    continue;
                }
                if (slot.Open) Report(slot.Device.Id, slot.State, next);
                slot.State = next;
            }
        }
    }

    // Like SDL, report each changed button and axis once per update, buttons first.
    private static void Report(uint id, in PadState before, in PadState after)
    {
        uint changed = before.Buttons ^ after.Buttons;
        for (int b = 0; changed != 0 && b < (int)PadButton.Count; b++)
        {
            uint bit = 1u << b;
            if ((changed & bit) == 0) continue;
            EventQueue.Push(new()
            {
                Kind = (after.Buttons & bit) != 0 ? EventKind.PadButtonDown : EventKind.PadButtonUp,
                Pad = id, PadButton = (PadButton)b
            });
        }
        for (int a = 0; a < (int)PadAxis.Count; a++)
            if (before.Axis(a) != after.Axis(a))
                EventQueue.Push(new() { Kind = EventKind.PadAxisMotion, Pad = id, PadAxis = (PadAxis)a, AxisValue = after.Axis(a) });
    }
}

/// <summary>A software gamepad whose buttons and axes a test sets directly.</summary>
public sealed class VirtualGamepad
{
    internal sealed class Device(string name) : PadDevice
    {
        public readonly object Sync = new();
        public PadState State;
        public bool Attached = true;
        public (ushort Strong, ushort Weak) Motors;
        public override string Name => name;
        public override bool CanRumble => true;

        public override bool Rumble(ushort strong, ushort weak)
        {
            lock (Sync) Motors = (strong, weak);
            return true;
        }

        public override bool Read(ref PadState state)
        {
            lock (Sync)
            {
                state = State;
                return Attached;
            }
        }
    }

    internal readonly Device Pad;

    internal VirtualGamepad(string name) => Pad = new Device(name);

    /// <summary>The instance ID that pad events carry.</summary>
    public uint Id => Pad.Id;

    /// <summary>The motor levels the last rumble set, from 0 to 1. Zero once it ends or stops.</summary>
    public (float Strong, float Weak) Rumble
    {
        get
        {
            lock (Pad.Sync) return (Pad.Motors.Strong / 65535f, Pad.Motors.Weak / 65535f);
        }
    }

    public void SetButton(PadButton button, bool down)
    {
        lock (Pad.Sync) Pad.State.Set(button, down);
    }

    public void SetAxis(PadAxis axis, short value)
    {
        lock (Pad.Sync) Pad.State.Set(axis, value);
    }

    /// <summary>Unplug the pad. It reports PadRemoved on the next poll.</summary>
    public void Detach()
    {
        lock (Pad.Sync)
        {
            if (!Pad.Attached) return;
            Pad.Attached = false;
        }
        Gamepads.Detach(this);
    }
}
