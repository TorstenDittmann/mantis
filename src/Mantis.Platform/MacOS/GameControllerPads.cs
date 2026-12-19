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

    private sealed class Pad(GameControllerPads owner, nint controller) : PadDevice
    {
        private bool _closed;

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

        public override void Close()
        {
            if (_closed) return;
            _closed = true;
            lock (owner._known) owner._known.Remove(controller);
            Send(controller, Sel("release"));
        }
    }
}
