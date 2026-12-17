using System.Runtime.InteropServices;
using Mantis.Rendering;
using static SDL3.SDL;

namespace MantisProject;

// Physical events only. Fail immediately on a leaked shortcut or a stretched
// projection. This file is compiled into the temporary SDL project alone.
public sealed partial class ProjectGame
{
    private int _phase, _frozen;
    private uint _device;
    private nint _stick;

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Send(Event e) => Require(PushEvent(ref e), GetError());

    private static void Key(Scancode code, bool down = true) =>
        Send(new() { Key = new() { Type = down ? EventType.KeyDown : EventType.KeyUp, Scancode = code, Down = down } });

    private static void Tap(Scancode code)
    {
        Key(code);
        Key(code, false);
    }

    private readonly List<nint> _strings = [];
    private void Text(string value)
    {
        nint bytes = Marshal.StringToCoTaskMemUTF8(value);
        _strings.Add(bytes);
        Send(new() { Text = new() { Type = EventType.TextInput, Text = bytes } });
    }

    partial void DriveWindow(float aspect, Scene scene)
    {
        string? mode = Environment.GetEnvironmentVariable("MANTIS_WINDOW");
        if (mode == null) return;
        foreach (nint text in _strings) Marshal.FreeCoTaskMem(text);
        _strings.Clear();
        var window = GetKeyboardFocus();
        Require(window != 0, "No keyboard focus");
        Require(GetWindowSizeInPixels(window, out int width, out int height), GetError());
        Require(Math.Abs(aspect - (float)width / height) < .0001, $"Stale projection {aspect} at {width} x {height}");
        if (_phase == 0)
        {
            Require(GetWindowFlags(window).HasFlag(WindowFlags.Resizable), "Fixed window");
            float scale = GetWindowDisplayScale(window);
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

    private void Keyboard(nint window, int phase)
    {
        switch (phase)
        {
            case 0: Tap(Scancode.Pause); break;
            case 1:
                Require(_paused && _menu.Focus == 0, "Pause");
                _frozen = _elapsed;
                Key(Scancode.Down);
                Require(SetWindowSize(window, 420, 420) && SyncWindow(window), GetError());
                break;
            case 2:
                Require(_menu.Focus == 2, "Skip disabled row");
                break;
            case 3:
                Require(_menu.Focus == 2 && _elapsed == _frozen, "Held navigation repeated");
                Key(Scancode.Down, false);
                Tap(Scancode.Space);
                Require(SetWindowSize(window, 360, 520) && SyncWindow(window), GetError());
                break;
            case 4: Require(_editing, "Did not enter editor"); break;
            case 5:
                Require(TextInputActive(window) && !GetWindowRelativeMouseMode(window), "No text focus");
                Tap(Scancode.P);
                Tap(Scancode.M);
                Tap(Scancode.W);
                Text("mPw Å🍀");
                Tap(Scancode.Backspace);
                Text("🪶");
                Tap(Scancode.Return);
                break;
            case < 12: break;
            case 12:
                Require(_paused && !_editing && _name == "mPw Å🪶" && _elapsed == _frozen, "Text input " + _name);
                Key(Scancode.Up);
                break;
            case 13:
                Key(Scancode.Up, false);
                Tap(Scancode.Space);
                break;
            case 14: Require(!_paused, "Resume"); break;
            case 15:
                Require(_elapsed > _frozen, "World clock stalled");
                Tap(Scancode.Pause);
                break;
            case 16: Key(Scancode.Up); break;
            case 17:
                Require(_menu.Focus == 3, "Menu wrap");
                Key(Scancode.Up, false);
                Tap(Scancode.Space);
                break;
            case 18: Send(new() { Type = (uint)EventType.Quit }); break;
        }
    }

    private void Button(GamepadButton button, bool down) =>
        Require(SetJoystickVirtualButton(_stick, (int)button, down), GetError());
    private void Axis(GamepadAxis axis, short value) =>
        Require(SetJoystickVirtualAxis(_stick, (int)axis, value), GetError());

    private void Controller(int phase)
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
                Require(_stick != 0, GetError());
                break;
            case 1: Button(GamepadButton.Start, true); break;
            case 2:
                Require(_paused, "Start");
                _frozen = _elapsed;
                Button(GamepadButton.Start, false);
                Axis(GamepadAxis.LeftY, 32767);
                break;
            case 3:
                Require(_menu.Focus == 2, "Stick navigation");
                Axis(GamepadAxis.LeftY, 0);
                break;
            case 4: Axis(GamepadAxis.LeftY, 32767); break;
            case 5:
                Require(_menu.Focus == 3 && _elapsed == _frozen, "Controller menu");
                Axis(GamepadAxis.LeftY, 0);
                Button(GamepadButton.South, true);
                break;
            case 6:
                Require(!_paused && _restarts == 1, "Confirm restart");
                Button(GamepadButton.South, false);
                Axis(GamepadAxis.RightTrigger, 32767);
                break;
            case 7:
                Require(_firing, "Held trigger");
                CloseJoystick(_stick);
                Require(DetachVirtualJoystick(_device), GetError());
                break;
            case 9: Send(new() { Type = (uint)EventType.Quit }); break;
        }
    }
}
