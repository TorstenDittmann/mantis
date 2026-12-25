using Mantis.Platform;

namespace Mantis.Native;

/// <summary>
/// Button values are 0 or 1. Sticks use [-1,1]. Mouse motion and drags carry relative pixel deltas.
/// Wheel values are steps, positive away from the viewer.
/// </summary>
public readonly record struct NativeInput(string Name, double Value = 1, double Y = 0)
{
    public string? Text { get; init; }
    /// <summary>The control's name in <see cref="Mantis.Game.CommandBindings"/>, or a stick such as PadLeftX.</summary>
    public string? Code { get; init; }
    /// <summary>The controller it came from, or 0 for the keyboard, the mouse and the window.</summary>
    public uint Pad { get; init; }
    /// <summary>The finger of touchdown, touchmove, touchup and touchcancel, whose values are fractions of the window.</summary>
    public long Finger { get; init; }
}

public sealed partial class NativeHost
{
    private bool _playerInput, _focused = true, _gamepads, _editing;
    private readonly List<uint> _pads = [];
    // Pointer gestures for viewers: a held left button drags, the wheel zooms, a double-click resets.
    private bool _dragging;
    private long _lastClick = long.MinValue;
    private const double DoubleClickMs = 500;

    /// <summary>
    /// Report the input of every connected controller, with <see cref="NativeInput.Pad"/>, for several players at one
    /// screen. Otherwise player input follows one controller. Set it before the first poll.
    /// </summary>
    public bool EveryPad { get; init; }

    /// <summary>Command games additionally capture relative mouse movement and monitor hot-pluggable controllers.</summary>
    public IEnumerable<NativeInput> PollInputs(bool playerInput) => PollInputs(playerInput, false);

    /// <summary>While editing, emit committed text and editing keys instead of gameplay controls.</summary>
    public IEnumerable<NativeInput> PollInputs(bool playerInput, bool editing)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        if (playerInput && !_playerInput)
        {
            if (_platformWindow == null) throw new InvalidOperationException("Player input requires a window.");
            _playerInput = true;
            _platformWindow.RelativeMouse = !editing;
            _gamepads = Gamepads.Init();
            if (_gamepads) ConnectPad();
        }
        else if (!playerInput && _playerInput) ReleasePlatform();

        if (_playerInput && editing != _editing)
        {
            _platformWindow!.TextInput = editing;
            _editing = editing;
            if (_focused) _platformWindow.RelativeMouse = !editing;
        }

        bool resize = false;
        while (EventQueue.Poll(out var e))
        {
            var type = e.Kind;
            if (type is EventKind.Quit or EventKind.CloseRequested)
            {
                yield return new("quit");
                continue;
            }
            if (_platformWindow != null && type is EventKind.PixelSizeChanged or EventKind.ScaleChanged)
            {
                resize = true;
                continue;
            }
            if (type is EventKind.TouchDown or EventKind.TouchMotion or EventKind.TouchUp or EventKind.TouchCancelled)
            {
                yield return new(type switch
                {
                    EventKind.TouchDown => "touchdown", EventKind.TouchMotion => "touchmove", EventKind.TouchUp => "touchup", _ => "touchcancel"
                }, e.X, e.Y) { Finger = e.Finger };
                continue;
            }
            if (!playerInput)
            {
                // Layout keys, so shortcuts follow the printed letters.
                if (type == EventKind.KeyDown && !e.Repeat)
                    yield return new(e.LayoutKey.ToString().ToLowerInvariant());
                else if (type == EventKind.MouseButtonDown && e.Button == MouseButton.Left)
                {
                    _dragging = true;
                    long now = System.Diagnostics.Stopwatch.GetTimestamp();
                    bool second = _lastClick != long.MinValue &&
                        System.Diagnostics.Stopwatch.GetElapsedTime(_lastClick, now).TotalMilliseconds <= DoubleClickMs;
                    _lastClick = second ? long.MinValue : now;
                    if (second) yield return new("doubleclick");
                }
                else if (type == EventKind.MouseButtonUp && e.Button == MouseButton.Left) _dragging = false;
                else if (type == EventKind.FocusLost) _dragging = false;
                else if (type == EventKind.MouseMotion && _dragging)
                    yield return new("drag", e.X, e.Y);
                else if (type == EventKind.MouseWheel && e.Y != 0)
                    yield return new("wheel", e.Y);
                continue;
            }

            switch (type)
            {
                case EventKind.FocusLost:
                    _focused = false;
                    _platformWindow!.RelativeMouse = false;
                    yield return new("blur");
                    break;
                case EventKind.FocusGained:
                    if (!_focused && !_editing) _platformWindow!.RelativeMouse = true;
                    _focused = true;
                    break;
                case EventKind.PadAdded when _gamepads && (EveryPad || _pads.Count == 0):
                    ConnectPad();
                    break;
                case EventKind.PadRemoved when _pads.Remove(e.Pad):
                    Gamepads.Close(e.Pad);
                    yield return new("disconnected") { Pad = e.Pad };
                    ConnectPad();
                    break;
                case EventKind.TextInput when _editing && _focused:
                    if (e.Text is { Length: > 0 } text)
                        yield return new("text") { Text = text };
                    break;
                case EventKind.KeyDown when _editing && _focused:
                    switch (e.Key)
                    {
                        case Key.Backspace: yield return new("text.backspace"); break;
                        case Key.Return or Key.KpEnter when !e.Repeat: yield return new("text.submit"); break;
                        case Key.Escape when !e.Repeat: yield return new("text.cancel"); break;
                    }
                    break;
                case var _ when _editing: break;
                case EventKind.KeyDown or EventKind.KeyUp when _focused && !e.Repeat:
                    // Physical keys, so bindings keep their positions on every layout.
                    yield return new(e.Key.ToString().ToLowerInvariant(), type == EventKind.KeyDown ? 1 : 0)
                        { Code = NativeControls.KeyName(e.Key) };
                    break;
                case EventKind.MouseMotion when _focused:
                    yield return new("motion", e.X, e.Y);
                    break;
                case EventKind.MouseButtonDown or EventKind.MouseButtonUp when _focused:
                    if (e.Button is MouseButton.Left or MouseButton.Right)
                        yield return new(e.Button == MouseButton.Left ? "mouse.left" : "mouse.right",
                            type == EventKind.MouseButtonDown ? 1 : 0) { Code = NativeControls.MouseName(e.Button) };
                    break;
                case EventKind.PadButtonDown or EventKind.PadButtonUp when _focused && _pads.Contains(e.Pad):
                    yield return new($"pad.{e.PadButton}", type == EventKind.PadButtonDown ? 1 : 0)
                        { Code = NativeControls.PadName(e.PadButton), Pad = e.Pad };
                    break;
                case EventKind.PadAxisMotion when _focused && _pads.Contains(e.Pad):
                    double value = e.AxisValue / (e.AxisValue < 0 ? 32768d : 32767d);
                    yield return new($"pad.{e.PadAxis}", value) { Code = NativeControls.PadName(e.PadAxis), Pad = e.Pad };
                    break;
            }
        }
        if (resize) RefreshWindowSize();
    }

    /// <summary>
    /// Rumble the controllers that player input follows: <paramref name="strong"/> drives the low-frequency motor and
    /// <paramref name="weak"/> the high-frequency one, from 0 to 1. Returns false without a pad that can rumble.
    /// </summary>
    public bool Rumble(float strong, float weak, TimeSpan duration)
    {
        bool any = false;
        foreach (uint pad in _pads) any |= Gamepads.Rumble(pad, strong, weak, duration);
        return any;
    }

    /// <summary>Rumble one controller, by the <see cref="NativeInput.Pad"/> of its input.</summary>
    public bool Rumble(uint pad, float strong, float weak, TimeSpan duration) =>
        _pads.Contains(pad) && Gamepads.Rumble(pad, strong, weak, duration);

    private void ConnectPad()
    {
        foreach (uint id in Gamepads.Connected())
        {
            if (_pads.Contains(id) || !Gamepads.Open(id)) continue;
            _pads.Add(id);
            if (!EveryPad) break;
        }
    }

    protected override void ReleasePlatform()
    {
        if (!_playerInput) return;
        if (_platformWindow is { Disposed: false } window)
        {
            window.TextInput = false;
            window.RelativeMouse = false;
        }
        _editing = false;
        foreach (uint pad in _pads) Gamepads.Close(pad);
        _pads.Clear();
        if (_gamepads) Gamepads.Quit();
        _gamepads = _playerInput = false;
        _focused = true;
    }
}
