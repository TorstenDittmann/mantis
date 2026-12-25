using Mantis.Platform;
using Mantis.Rendering;
using Code = Mantis.Platform.Key;
using PlatformWindow = Mantis.Platform.Window;

namespace MantisProject;

// Physical events only. Fail immediately on a leaked shortcut or a stretched
// projection. This file is compiled into the temporary native project alone.
public sealed partial class ProjectGame
{
    private int _phase, _frozen;
    private bool _opened;
    private VirtualGamepad? _stick;

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Send(Event e) => EventQueue.Push(e);

    private static void Key(Code code, bool down = true) => Send(down ? Event.KeyDown(code) : Event.KeyUp(code));

    private static void Tap(Code code)
    {
        Key(code);
        Key(code, false);
    }

    private static void Text(string value) => Send(Event.TextOf(value));

    partial void DriveWindow(float aspect, Scene scene)
    {
        string? mode = Environment.GetEnvironmentVariable("MANTIS_WINDOW");
        if (mode == null) return;
        var window = PlatformWindow.Current;
        Require(window != null, "No window");
        var (width, height) = window!.PixelSize;
        Require(Math.Abs(aspect - (float)width / height) < .0001, $"Stale projection {aspect} at {width} x {height}");
        if (_phase == 0 && !window.RelativeMouse)
        {
            // The host draws the opening once while it prepares shaders, before it takes the mouse. Play starts after that.
            Require(!_opened, "Mouse capture is off");
            _opened = true;
            return;
        }
        if (_phase == 0)
        {
            Require(window.Resizable, "Fixed window");
            float scale = window.DisplayScale;
            Require(MathF.Abs(scale - (mode == "keyboard" ? 1.5f : 1)) < .01f, $"Unexpected scale {scale}");
        }
        if (mode == "keyboard")
        {
            // Exercise multisample attachments on resize, even in software.
            scene.Lighting = new Lighting();
            Keyboard(window, _phase++);
        }
        else Controller(_phase++);
        Thread.Sleep(32); // Each poll spans one or more simulation ticks.
    }

    private void Keyboard(PlatformWindow window, int phase)
    {
        switch (phase)
        {
            case 0: Tap(Code.Pause); break;
            case 1:
                Require(_paused && _menu.Focus == 0, "Pause");
                _frozen = _elapsed;
                Key(Code.Down);
                Require(window.Resize(420, 420), "Resize");
                break;
            case 2:
                Require(_menu.Focus == 2, "Skip disabled row");
                break;
            case 3:
                Require(_menu.Focus == 2 && _elapsed == _frozen, "Held navigation repeated");
                Key(Code.Down, false);
                Tap(Code.Space);
                Require(window.Resize(360, 520), "Resize");
                break;
            case 4: Require(_editing, "Did not enter editor"); break;
            case 5:
                Require(window.TextInput && !window.RelativeMouse, "No text focus");
                Tap(Code.P);
                Tap(Code.M);
                Tap(Code.W);
                Text("mPw Å🍀");
                Tap(Code.Backspace);
                Text("🪶");
                Tap(Code.Return);
                break;
            case < 12: break;
            case 12:
                Require(_paused && !_editing && _name == "mPw Å🪶" && _elapsed == _frozen, "Text input " + _name);
                Key(Code.Up);
                break;
            case 13:
                Key(Code.Up, false);
                Tap(Code.Return);
                break;
            case 14: Require(!_paused, "Resume"); break;
            case 15:
                Require(_elapsed > _frozen, "World clock stalled");
                Tap(Code.Pause);
                break;
            case 16: Key(Code.Up); break;
            case 17:
                Require(_menu.Focus == 3, "Menu wrap");
                Key(Code.Up, false);
                Tap(Code.Space);
                break;
            // One frame shows what the restart asked of the host.
            case 19: Send(Event.Of(EventKind.Quit)); break;
        }
    }

    private void Button(PadButton button, bool down) => _stick!.SetButton(button, down);
    private void Axis(PadAxis axis, short value) => _stick!.SetAxis(axis, value);

    private void Controller(int phase)
    {
        switch (phase)
        {
            case 0:
                _stick = Gamepads.AttachVirtual();
                break;
            case 1: Button(PadButton.Start, true); break;
            case 2:
                Require(_paused, "Start");
                _frozen = _elapsed;
                Button(PadButton.Start, false);
                Axis(PadAxis.LeftY, 32767);
                break;
            case 3:
                Require(_menu.Focus == 2, "Stick navigation");
                Axis(PadAxis.LeftY, 0);
                break;
            case 4: Axis(PadAxis.LeftY, 32767); break;
            case 5:
                Require(_menu.Focus == 3 && _elapsed == _frozen, "Controller menu");
                Axis(PadAxis.LeftY, 0);
                Button(PadButton.South, true);
                break;
            case 6:
                Require(!_paused && _restarts == 1, "Confirm restart");
                Button(PadButton.South, false);
                Axis(PadAxis.RightTrigger, 32767);
                break;
            case 7:
                Require(_firing, "Held trigger");
                _stick!.Detach();
                break;
            case 9: Send(Event.Of(EventKind.Quit)); break;
        }
    }
}
