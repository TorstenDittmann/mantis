using System.Runtime.InteropServices;
using static Mantis.Platform.MacOS.ObjC;

namespace Mantis.Platform.MacOS;

/// <summary>
/// Pads with an extended gamepad profile from Apple's GameController framework (macOS 11 or later for the
/// Options and Home buttons): Xbox, PlayStation, Switch Pro and MFi controllers. Connection notifications need
/// the main run loop, which the window's event pump runs.
/// </summary>
internal sealed class GameControllerPads : PadBackend
{
    private readonly List<nint> _known = [];

    public GameControllerPads()
    {
        LoadFramework("Foundation");
        LoadFramework("GameController");
    }

    private static nint Controllers() => Send(Class("GCController"), Sel("controllers"));

    // The framework keeps its own list, so reading it is quick, and it changes with the main run loop.
    public override bool ScansOnGameThread => true;

    public override IEnumerable<PadDevice> Scan()
    {
        using var pool = new Pool();
        nint list = Controllers();
        var found = new List<PadDevice>();
        lock (_known) _known.RemoveAll(c => SendBool(list, Sel("containsObject:"), c) == 0);
        nuint count = SendUInt(list, Sel("count"));
        for (nuint i = 0; i < count; i++)
        {
            nint controller = Send(list, Sel("objectAtIndex:"), i);
            lock (_known)
                if (_known.Contains(controller)) continue;
            if (Send(controller, Sel("extendedGamepad")) == 0) continue;
            lock (_known) _known.Add(controller);
            found.Add(new Pad(this, Send(controller, Sel("retain"))));
        }
        return found;
    }

    // Core Haptics names and GameController's haptic localities, read from the frameworks' exported constants.
    private static nint _continuous, _intensity, _left, _right, _everywhere;
    private static float _infinite;
    private static bool? _haptics;

    private static bool Haptics()
    {
        if (_haptics is { } known) return known;
        try
        {
            nint core = NativeLibrary.Load("/System/Library/Frameworks/CoreHaptics.framework/CoreHaptics");
            nint pads = NativeLibrary.Load("/System/Library/Frameworks/GameController.framework/GameController");
            unsafe
            {
                _continuous = *(nint*)NativeLibrary.GetExport(core, "CHHapticEventTypeHapticContinuous");
                _intensity = *(nint*)NativeLibrary.GetExport(core, "CHHapticEventParameterIDHapticIntensity");
                _left = *(nint*)NativeLibrary.GetExport(pads, "GCHapticsLocalityLeftHandle");
                _right = *(nint*)NativeLibrary.GetExport(pads, "GCHapticsLocalityRightHandle");
                _everywhere = *(nint*)NativeLibrary.GetExport(pads, "GCHapticsLocalityDefault");
                _infinite = *(float*)NativeLibrary.GetExport(pads, "GCHapticDurationInfinite");
            }
            _haptics = true;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            _haptics = false;
        }
        return _haptics.Value;
    }

    /// <summary>One haptic engine and its playing pattern, for a handle or the whole pad.</summary>
    private sealed class Motor(nint engine)
    {
        private nint _player;

        public static Motor? Create(nint haptics, nint locality)
        {
            if (haptics == 0 || locality == 0) return null;
            nint engine = Send(haptics, Sel("createEngineWithLocality:"), locality);
            if (engine == 0) return null;
            Send(engine, Sel("retain"));
            Send(engine, Sel("startAndReturnError:"), (nint)0);
            return new Motor(engine);
        }

        public bool Play(float level)
        {
            Stop();
            if (level <= 0) return true;
            nint parameter = Send(Send(Class("CHHapticEventParameter"), Sel("alloc")), Sel("initWithParameterID:value:"), _intensity, level);
            nint parameters = Send(Class("NSArray"), Sel("arrayWithObject:"), parameter);
            nint hapticEvent = Send(Send(Class("CHHapticEvent"), Sel("alloc")), Sel("initWithEventType:parameters:relativeTime:duration:"),
                _continuous, parameters, 0.0, (double)_infinite);
            nint events = Send(Class("NSArray"), Sel("arrayWithObject:"), hapticEvent);
            nint pattern = Send(Send(Class("CHHapticPattern"), Sel("alloc")), Sel("initWithEvents:parameters:error:"), events,
                Send(Class("NSArray"), Sel("array")), (nint)0);
            Send(parameter, Sel("release"));
            Send(hapticEvent, Sel("release"));
            if (pattern == 0) return false;
            nint player = Send(engine, Sel("createPlayerWithPattern:error:"), pattern, (nint)0);
            Send(pattern, Sel("release"));
            if (player == 0) return false;
            _player = Send(player, Sel("retain"));
            return SendBool(_player, Sel("startAtTime:error:"), 0.0, 0) != 0;
        }

        public void Stop()
        {
            if (_player == 0) return;
            SendBool(_player, Sel("stopAtTime:error:"), 0.0, 0);
            Send(_player, Sel("release"));
            _player = 0;
        }

        public void Release()
        {
            Stop();
            Send(engine, Sel("stopWithCompletionHandler:"), (nint)0);
            Send(engine, Sel("release"));
        }
    }

    private sealed class Pad(GameControllerPads owner, nint controller) : PadDevice
    {
        private bool _closed, _motorsTried;
        // Strong on the left handle and weak on the right, as with an Xbox pad, or one engine for pads without handles.
        private Motor? _strong, _weak;

        public override string Name => ToManaged(Send(controller, Sel("vendorName"))) ?? "Gamepad";

        public override bool Read(ref PadState state)
        {
            if (_closed) return false;
            using var pool = new Pool();
            if (SendBool(Controllers(), Sel("containsObject:"), controller) == 0) return false;
            nint pad = Send(controller, Sel("extendedGamepad"));
            if (pad == 0) return false;
            uint bits = 0;
            void Button(string property, PadButton button)
            {
                // Messages to nil return zero, so buttons missing on older systems read as released.
                if (SendBool(pad, Sel("respondsToSelector:"), Sel(property)) == 0) return;
                if (SendBool(Send(pad, Sel(property)), Sel("isPressed")) != 0) bits |= 1u << (int)button;
            }
            Button("buttonA", PadButton.South);
            Button("buttonB", PadButton.East);
            Button("buttonX", PadButton.West);
            Button("buttonY", PadButton.North);
            Button("leftShoulder", PadButton.LeftShoulder);
            Button("rightShoulder", PadButton.RightShoulder);
            Button("buttonMenu", PadButton.Start);
            Button("buttonOptions", PadButton.Back);
            Button("buttonHome", PadButton.Guide);
            Button("leftThumbstickButton", PadButton.LeftStick);
            Button("rightThumbstickButton", PadButton.RightStick);
            nint dpad = Send(pad, Sel("dpad"));
            if (SendBool(Send(dpad, Sel("up")), Sel("isPressed")) != 0) bits |= 1u << (int)PadButton.DPadUp;
            if (SendBool(Send(dpad, Sel("down")), Sel("isPressed")) != 0) bits |= 1u << (int)PadButton.DPadDown;
            if (SendBool(Send(dpad, Sel("left")), Sel("isPressed")) != 0) bits |= 1u << (int)PadButton.DPadLeft;
            if (SendBool(Send(dpad, Sel("right")), Sel("isPressed")) != 0) bits |= 1u << (int)PadButton.DPadRight;
            state.Buttons = bits;
            nint left = Send(pad, Sel("leftThumbstick")), right = Send(pad, Sel("rightThumbstick"));
            // GameController's Y axes point up. Mantis, like SDL, uses negative values for up.
            state.LeftX = Stick(SendFloat(Send(left, Sel("xAxis")), Sel("value")));
            state.LeftY = Stick(-SendFloat(Send(left, Sel("yAxis")), Sel("value")));
            state.RightX = Stick(SendFloat(Send(right, Sel("xAxis")), Sel("value")));
            state.RightY = Stick(-SendFloat(Send(right, Sel("yAxis")), Sel("value")));
            state.LeftTrigger = Trigger(SendFloat(Send(pad, Sel("leftTrigger")), Sel("value")));
            state.RightTrigger = Trigger(SendFloat(Send(pad, Sel("rightTrigger")), Sel("value")));
            return true;
        }

        private static short Stick(float value) => (short)Math.Clamp(MathF.Round(value * 32767), -32768, 32767);
        private static short Trigger(float value) => (short)Math.Clamp(MathF.Round(value * 32767), 0, 32767);

        private nint Haptics() =>
            GameControllerPads.Haptics() && SendBool(controller, Sel("respondsToSelector:"), Sel("haptics")) != 0
                ? Send(controller, Sel("haptics")) : 0;

        public override bool CanRumble => !_closed && Haptics() != 0;

        public override bool Rumble(ushort strong, ushort weak)
        {
            if (_closed) return false;
            using var pool = new Pool();
            if (!_motorsTried)
            {
                _motorsTried = true;
                nint haptics = Haptics();
                nint localities = haptics == 0 ? 0 : Send(haptics, Sel("supportedLocalities"));
                bool handles = localities != 0 && SendBool(localities, Sel("containsObject:"), _left) != 0
                    && SendBool(localities, Sel("containsObject:"), _right) != 0;
                _strong = Motor.Create(haptics, handles ? _left : _everywhere);
                _weak = handles ? Motor.Create(haptics, _right) : null;
            }
            if (_strong == null) return false;
            if (_weak == null) return _strong.Play(Math.Max(strong, weak) / 65535f);
            return _strong.Play(strong / 65535f) & _weak.Play(weak / 65535f);
        }

        public override void Close()
        {
            if (_closed) return;
            _strong?.Release();
            _weak?.Release();
            _closed = true;
            lock (owner._known) owner._known.Remove(controller);
            Send(controller, Sel("release"));
        }
    }
}
