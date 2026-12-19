using static SDL3.SDL;

namespace Mantis.Sdl;

/// <summary>
/// Button values are 0 or 1. Sticks use [-1,1]. Mouse motion and drags carry relative pixel deltas.
/// Wheel values are steps, positive away from the viewer.
/// </summary>
public readonly record struct SdlInput(string Name, double Value = 1, double Y = 0)
{
    public string? Text { get; init; }
}

public sealed partial class SdlHost
{
    private bool _playerInput, _focused = true, _gamepads, _editing;
    private nint _pad;
    private uint _padId;

    /// <summary>Command games additionally capture relative mouse movement and monitor one hot-pluggable controller.</summary>
    public IEnumerable<SdlInput> PollInputs(bool playerInput) => PollInputs(playerInput, false);

    /// <summary>While editing, emit committed text and editing keys instead of gameplay controls.</summary>
    public IEnumerable<SdlInput> PollInputs(bool playerInput, bool editing)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (playerInput && !_playerInput)
        {
            if (_window == 0) throw new InvalidOperationException("Player input requires a window.");
            _playerInput = true;
            Check(SetWindowRelativeMouseMode(_window, !editing));
            _gamepads = InitSubSystem(InitFlags.Gamepad);
            if (_gamepads) ConnectPad();
        }
        else if (!playerInput && _playerInput) ReleaseInput();

        if (_playerInput && editing != _editing)
        {
            Check(editing ? StartTextInput(_window) : StopTextInput(_window));
            _editing = editing;
            if (_focused) Check(SetWindowRelativeMouseMode(_window, !editing));
        }

        bool resize = false;
        while (PollEvent(out var e))
        {
            var type = (EventType)e.Type;
            if (type is EventType.Quit or EventType.WindowCloseRequested)
            {
                yield return new("quit");
                continue;
            }
            if (_window != 0 && type is EventType.WindowPixelSizeChanged or
                EventType.WindowDisplayScaleChanged or EventType.WindowResized)
            {
                resize = true;
                continue;
            }
            if (!playerInput)
            {
                if (type == EventType.KeyDown && !e.Key.Repeat)
                    yield return new(e.Key.Key.ToString().ToLowerInvariant());
                // Pointer gestures for viewers: a held left button drags, the wheel zooms, a double-click resets.
                else if (type == EventType.MouseMotion && (e.Motion.State & MouseButtonFlags.Left) != 0)
                    yield return new("drag", e.Motion.XRel, e.Motion.YRel);
                else if (type == EventType.MouseWheel)
                    yield return new("wheel", e.Wheel.Direction == MouseWheelDirection.Flipped ? -e.Wheel.Y : e.Wheel.Y);
                else if (type == EventType.MouseButtonDown && e.Button.Button == ButtonLeft && e.Button.Clicks == 2)
                    yield return new("doubleclick");
                continue;
            }

            switch (type)
            {
                case EventType.WindowFocusLost:
                    _focused = false;
                    SetWindowRelativeMouseMode(_window, false);
                    yield return new("blur");
                    break;
                case EventType.WindowFocusGained:
                    if (!_focused && !_editing) Check(SetWindowRelativeMouseMode(_window, true));
                    _focused = true;
                    break;
                case EventType.GamepadAdded when _gamepads && _pad == 0:
                    ConnectPad();
                    break;
                case EventType.GamepadRemoved when _pad != 0 && e.GDevice.Which == _padId:
                    CloseGamepad(_pad);
                    _pad = 0;
                    yield return new("disconnected");
                    ConnectPad();
                    break;
                case EventType.TextInput when _editing && _focused:
                    if (Committed(e.Text) is { Length: > 0 } text)
                        yield return new("text") { Text = text };
                    break;
                case EventType.KeyDown when _editing && _focused:
                    switch (e.Key.Scancode)
                    {
                        case Scancode.Backspace: yield return new("text.backspace"); break;
                        case Scancode.Return or Scancode.KpEnter when !e.Key.Repeat: yield return new("text.submit"); break;
                        case Scancode.Escape when !e.Key.Repeat: yield return new("text.cancel"); break;
                    }
                    break;
                case var _ when _editing: break;
                case EventType.KeyDown or EventType.KeyUp when _focused && !e.Key.Repeat:
                    yield return new(e.Key.Scancode.ToString().ToLowerInvariant(), type == EventType.KeyDown ? 1 : 0);
                    break;
                case EventType.MouseMotion when _focused:
                    yield return new("motion", e.Motion.XRel, e.Motion.YRel);
                    break;
                case EventType.MouseButtonDown or EventType.MouseButtonUp when _focused:
                    if (e.Button.Button is ButtonLeft or ButtonRight)
                        yield return new(e.Button.Button == ButtonLeft ? "mouse.left" : "mouse.right",
                            type == EventType.MouseButtonDown ? 1 : 0);
                    break;
                case EventType.GamepadButtonDown or EventType.GamepadButtonUp
                    when _focused && _pad != 0 && e.GButton.Which == _padId:
                    yield return new($"pad.{(GamepadButton)e.GButton.Button}", type == EventType.GamepadButtonDown ? 1 : 0);
                    break;
                case EventType.GamepadAxisMotion when _focused && _pad != 0 && e.GAxis.Which == _padId:
                    var axis = (GamepadAxis)e.GAxis.Axis;
                    double value = e.GAxis.Value / (e.GAxis.Value < 0 ? 32768d : 32767d);
                    yield return new($"pad.{axis}", value);
                    break;
            }
        }
        if (resize) RefreshWindowSize();
    }

    private static string? Committed(TextInputEvent input) =>
        System.Runtime.InteropServices.Marshal.PtrToStringUTF8(input.Text);

    private void ConnectPad()
    {
        foreach (var id in GetGamepads(out _) ?? [])
        {
            _pad = OpenGamepad(id);
            if (_pad == 0) continue;
            _padId = id;
            break;
        }
    }

    private void ReleaseInput()
    {
        if (!_playerInput) return;
        if (_editing) StopTextInput(_window);
        _editing = false;
        SetWindowRelativeMouseMode(_window, false);
        if (_pad != 0) CloseGamepad(_pad);
        if (_gamepads) QuitSubSystem(InitFlags.Gamepad);
        _pad = 0;
        _gamepads = _playerInput = false;
        _focused = true;
    }
}
