using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Platform;
using Mantis.Rendering;
using Code = Mantis.Platform.Key;

namespace MantisProject;

// Temporary project for command-native-smoke.py. The live host receives platform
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
    private bool _opened;
    private VirtualGamepad? _stick;

    protected override void OnReset() => _history.Clear();
    protected override void OnCommand(PlayerCommand command) => _history.Add(command);
    public override JsonObject State => new()
    {
        ["probe"] = new JsonObject { ["samples"] = new JsonArray(_history.Select(c => (JsonNode)c.ToJson()).ToArray()) }
    };

    private static void Send(Event e) => EventQueue.Push(e);

    private static void Key(Code key, bool down = true) => Send(down ? Event.KeyDown(key) : Event.KeyUp(key));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        string? mode = Environment.GetEnvironmentVariable("MANTIS_PROBE");
        if (mode == null) return _scene;
        if (_phase == 0 && Mantis.Platform.Window.Current?.RelativeMouse != true)
        {
            // The host draws the opening once while it prepares shaders, before it takes the mouse. Play starts after that.
            if (_opened) throw new InvalidOperationException("Mouse capture is off.");
            _opened = true;
            return _scene;
        }
        switch (mode)
        {
            case "remapped": Controls(_phase++, true); break;
            case "controls": Controls(_phase++, false); break;
            case "rebound-pad": Controller(_phase++, Code.J); break;
            case "pad": Controller(_phase++, Code.Space); break;
            case "replay":
                switch (_phase++)
                {
                    case 0: Key(Code.C); break;
                    case 1: Key(Code.P); break;
                    default: if (Tick >= 12) Key(Code.Escape); break;
                }
                break;
            case "live":
                switch (_phase++)
                {
                    case 0: Key(Code.Backspace); break;
                    default: if (Tick >= 12) Key(Code.Escape); break;
                }
                break;
        }
        Thread.Sleep(65); // force several 60 Hz ticks per poll
        return _scene;
    }

    private static void Controls(int phase, bool remapped)
    {
        Code forward = remapped ? Code.I : Code.W;
        Code reload = remapped ? Code.J : Code.R;
        switch (phase)
        {
            case 0:
                foreach (var key in new[] { forward, Code.Right, Code.Q, Code.LShift, Code.C,
                         Code.LCtrl, reload, Code.F, Code.X, Code.V, Code.Tab, Code.Z })
                    Key(key);
                Key(Code.Space);
                Key(Code.Space, false);
                Send(Event.Motion(7, -2));
                Send(Event.Motion(3, -3));
                foreach (var button in new[] { MouseButton.Left, MouseButton.Right })
                    Send(Event.MouseDown(button));
                break;
            case 1:
                Key(Code.LCtrl, false); // C is still held
                Key(forward, false);
                if (remapped) Key(Code.W); // The old position must now be inert.
                break;
            case 2:
                Send(Event.Of(EventKind.FocusLost));
                Key(Code.W);
                break;
            case 3: Send(Event.Of(EventKind.FocusGained)); break;
            case 4: Key(Code.Escape); break;
        }
    }

    private void Controller(int phase, Code keyboardAlias)
    {
        switch (phase)
        {
            case 0:
                _stick = Gamepads.AttachVirtual();
                _stick.SetAxis(PadAxis.LeftX, 1000);
                break;
            case 1:
                if (!Gamepads.IsOpen(_stick!.Id)) throw new InvalidOperationException("Controller not opened");
                _stick.SetAxis(PadAxis.LeftX, 16384);
                _stick.SetAxis(PadAxis.LeftY, -32768);
                _stick.SetAxis(PadAxis.RightX, 32767);
                _stick.SetAxis(PadAxis.RightY, -16384);
                _stick.SetAxis(PadAxis.LeftTrigger, 32767);
                _stick.SetAxis(PadAxis.RightTrigger, 32767);
                foreach (var b in new[] { PadButton.South, PadButton.Start, PadButton.Back,
                             PadButton.RightShoulder, PadButton.LeftStick })
                    _stick.SetButton(b, true);
                break;
            case 2: Key(keyboardAlias); break;
            case 3:
                _stick!.Detach();
                break;
            case 4: Key(keyboardAlias, false); break;
            case 5: Key(Code.Escape); break;
        }
    }
}
