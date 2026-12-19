using static SDL3.SDL;

namespace Mantis.Sdl;

/// <summary>Button values are 0 or 1. Sticks use [-1,1]. Mouse motion carries relative pixel deltas.</summary>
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
        ObjectDisposedException.ThrowIf(Disposed, this);
        if (playerInput && !_playerInput)
        {
            if (_sdlWindow == 0) throw new InvalidOperationException("Player input requires a window.");
            _playerInput = true;
            CheckSdl(SetWindowRelativeMouseMode(_sdlWindow, !editing));
            _gamepads = InitSubSystem(InitFlags.Gamepad);
            if (_gamepads) ConnectPad();
        }
        else if (!playerInput && _playerInput) ReleasePlatform();

        if (_playerInput && editing != _editing)
        {
            CheckSdl(editing ? StartTextInput(_sdlWindow) : StopTextInput(_sdlWindow));
            _editing = editing;
            if (_focused) CheckSdl(SetWindowRelativeMouseMode(_sdlWindow, !editing));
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
            if (_sdlWindow != 0 && type is EventType.WindowPixelSizeChanged or
                EventType.WindowDisplayScaleChanged or EventType.WindowResized)
            {
                resize = true;
                continue;
            }
            if (!playerInput)
            {
                if (type == EventType.KeyDown && !e.Key.Repeat)
                    yield return new(e.Key.Key.ToString().ToLowerInvariant());
                continue;
            }

            switch (type)
            {
                case EventType.WindowFocusLost:
                    _focused = false;
                    SetWindowRelativeMouseMode(_sdlWindow, false);
                    yield return new("blur");
                    break;
                case EventType.WindowFocusGained:
                    if (!_focused && !_editing) CheckSdl(SetWindowRelativeMouseMode(_sdlWindow, true));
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

    protected override void ReleasePlatform()
    {
        if (!_playerInput) return;
        if (_editing) StopTextInput(_sdlWindow);
        _editing = false;
        SetWindowRelativeMouseMode(_sdlWindow, false);
        if (_pad != 0) CloseGamepad(_pad);
        if (_gamepads) QuitSubSystem(InitFlags.Gamepad);
        _pad = 0;
        _gamepads = _playerInput = false;
        _focused = true;
    }
}
