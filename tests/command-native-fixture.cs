using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static SDL3.SDL;

namespace MantisProject;

// Temporary project for command-native-smoke.py. The live host receives SDL
// events after drawing, so no test hooks or synthetic paths enter the engine.
public sealed class ProjectGame : CommandGame
{
    public override string Title => "Input Probe";
    public override bool IsComplete => false;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([
        new(1, new(MoveX: -1)), new(8, new(Held: PlayerButtons.Reload)), new(12, default)
    ]);

    private readonly List<PlayerCommand> _history = [];
    private readonly Scene _scene = new();
    private int _phase;
    private uint _device;
    private nint _stick;

    protected override void OnReset() => _history.Clear();
    protected override void OnCommand(PlayerCommand command) => _history.Add(command);
    public override JsonObject State => new()
    {
        ["probe"] = new JsonObject { ["samples"] = new JsonArray(_history.Select(c => (JsonNode)c.ToJson()).ToArray()) }
    };

    private static void Send(Event e)
    {
        if (!PushEvent(ref e)) throw new InvalidOperationException(GetError());
    }

    private static void Key(Scancode key, bool down = true) =>
        Send(new() { Key = new() { Type = down ? EventType.KeyDown : EventType.KeyUp, Scancode = key, Down = down } });

    public override Scene Draw(bool is3D, float aspect, float yaw)
    {
        string? mode = Environment.GetEnvironmentVariable("MANTIS_PROBE");
        if (mode == null) return _scene;
        if (_phase == 0 && !GetWindowRelativeMouseMode(GetKeyboardFocus()))
            throw new InvalidOperationException("Mouse capture is off.");
        switch (mode)
        {
            case "remapped": Controls(_phase++, true); break;
            case "controls": Controls(_phase++, false); break;
            case "rebound-pad": Controller(_phase++, Scancode.J); break;
            case "pad": Controller(_phase++, Scancode.Space); break;
            case "replay":
                switch (_phase++)
                {
                    case 0: Key(Scancode.C); break;
                    case 1: Key(Scancode.P); break;
                    default: if (Tick >= 12) Key(Scancode.Escape); break;
                }
                break;
            case "live":
                switch (_phase++)
                {
                    case 0: Key(Scancode.Backspace); break;
                    default: if (Tick >= 12) Key(Scancode.Escape); break;
                }
                break;
        }
        Thread.Sleep(65); // force several 60 Hz ticks per poll
        return _scene;
    }

    private static void Controls(int phase, bool remapped)
    {
        Scancode forward = remapped ? Scancode.I : Scancode.W;
        Scancode reload = remapped ? Scancode.J : Scancode.R;
        switch (phase)
        {
            case 0:
                foreach (var key in new[] { forward, Scancode.Right, Scancode.Q, Scancode.LShift, Scancode.C,
                         Scancode.LCtrl, reload, Scancode.F, Scancode.X, Scancode.V, Scancode.Tab, Scancode.Z })
                    Key(key);
                Key(Scancode.Space);
                Key(Scancode.Space, false);
                Send(new() { Motion = new() { Type = EventType.MouseMotion, XRel = 7, YRel = -2 } });
                Send(new() { Motion = new() { Type = EventType.MouseMotion, XRel = 3, YRel = -3 } });
                foreach (byte button in new byte[] { ButtonLeft, ButtonRight })
                    Send(new() { Button = new() { Type = EventType.MouseButtonDown, Button = button, Down = true } });
                break;
            case 1:
                Key(Scancode.LCtrl, false); // C is still held
                Key(forward, false);
                if (remapped) Key(Scancode.W); // The old position must now be inert.
                break;
            case 2:
                Send(new() { Type = (uint)EventType.WindowFocusLost });
                Key(Scancode.W);
                break;
            case 3: Send(new() { Type = (uint)EventType.WindowFocusGained }); break;
            case 4: Key(Scancode.Escape); break;
        }
    }

    private void Controller(int phase, Scancode keyboardAlias)
    {
        switch (phase)
        {
            case 0:
                VirtualJoystickDesc desc = default;
                InitInterface(ref desc);
                desc.Type = JoystickType.Gamepad;
                desc.NAxes = (ushort)GamepadAxis.Count;
                desc.NButtons = (ushort)GamepadButton.Count;
                _device = AttachVirtualJoystick(desc);
                _stick = OpenJoystick(_device);
                if (_stick == 0) throw new InvalidOperationException(GetError());
                SetJoystickVirtualAxis(_stick, (int)GamepadAxis.LeftX, 1000);
                break;
            case 1:
                if (GetGamepadFromID(_device) == 0) throw new InvalidOperationException("Controller not opened");
                SetJoystickVirtualAxis(_stick, (int)GamepadAxis.LeftX, 16384);
                SetJoystickVirtualAxis(_stick, (int)GamepadAxis.LeftY, -32768);
                SetJoystickVirtualAxis(_stick, (int)GamepadAxis.RightX, 32767);
                SetJoystickVirtualAxis(_stick, (int)GamepadAxis.RightY, -16384);
                SetJoystickVirtualAxis(_stick, (int)GamepadAxis.LeftTrigger, 32767);
                SetJoystickVirtualAxis(_stick, (int)GamepadAxis.RightTrigger, 32767);
                foreach (var b in new[] { GamepadButton.South, GamepadButton.Start, GamepadButton.Back,
                             GamepadButton.RightShoulder, GamepadButton.LeftStick })
                    SetJoystickVirtualButton(_stick, (int)b, true);
                break;
            case 2: Key(keyboardAlias); break;
            case 3:
                CloseJoystick(_stick);
                DetachVirtualJoystick(_device);
                break;
            case 4: Key(keyboardAlias, false); break;
            case 5: Key(Scancode.Escape); break;
        }
    }
}
