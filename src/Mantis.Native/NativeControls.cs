using Mantis.Game;
using Mantis.Platform;

namespace Mantis.Native;

/// <summary>Names platform input the way <see cref="InputControls"/> does and feeds it to an <see cref="ActionInput"/>.</summary>
public static class NativeControls
{
    /// <summary>The browser <c>KeyboardEvent.code</c> for a physical key, such as <c>KeyW</c> or <c>Digit1</c>.</summary>
    public static string KeyName(Key key) => key switch
    {
        >= Key.A and <= Key.Z => "Key" + (char)('A' + (key - Key.A)),
        >= Key.Alpha1 and <= Key.Alpha9 => "Digit" + (char)('1' + (key - Key.Alpha1)),
        Key.Alpha0 => "Digit0",
        >= Key.F1 and <= Key.F12 => "F" + (1 + (key - Key.F1)),
        >= Key.F13 and <= Key.F24 => "F" + (13 + (key - Key.F13)),
        >= Key.Kp1 and <= Key.Kp9 => "Numpad" + (char)('1' + (key - Key.Kp1)),
        Key.Kp0 => "Numpad0",
        Key.Return => "Enter", Key.Escape => "Escape", Key.Backspace => "Backspace", Key.Tab => "Tab",
        Key.Space => "Space", Key.Minus => "Minus", Key.Equals => "Equal", Key.Leftbracket => "BracketLeft",
        Key.Rightbracket => "BracketRight", Key.Backslash => "Backslash", Key.NonUsHash => "Backslash",
        Key.Semicolon => "Semicolon", Key.Apostrophe => "Quote", Key.Grave => "Backquote", Key.Comma => "Comma",
        Key.Period => "Period", Key.Slash => "Slash", Key.Capslock => "CapsLock", Key.Printscreen => "PrintScreen",
        Key.Scrolllock => "ScrollLock", Key.Pause => "Pause", Key.Insert => "Insert", Key.Home => "Home",
        Key.Pageup => "PageUp", Key.Delete => "Delete", Key.End => "End", Key.Pagedown => "PageDown",
        Key.Right => "ArrowRight", Key.Left => "ArrowLeft", Key.Down => "ArrowDown", Key.Up => "ArrowUp",
        Key.NumLockClear => "NumLock", Key.KpDivide => "NumpadDivide", Key.KpMultiply => "NumpadMultiply",
        Key.KpMinus => "NumpadSubtract", Key.KpPlus => "NumpadAdd", Key.KpEnter => "NumpadEnter",
        Key.KpPeriod => "NumpadDecimal", Key.NonUsBackSlash => "IntlBackslash", Key.Application => "ContextMenu",
        Key.KpEquals => "NumpadEqual",
        Key.LCtrl => "ControlLeft", Key.LShift => "ShiftLeft", Key.LAlt => "AltLeft", Key.LGUI => "MetaLeft",
        Key.RCtrl => "ControlRight", Key.RShift => "ShiftRight", Key.RAlt => "AltRight", Key.RGUI => "MetaRight",
        _ => "Key" + key
    };

    /// <summary>The browser's button number: 0 left, 1 middle, 2 right, 3 back and 4 forward.</summary>
    public static string MouseName(MouseButton button) => button switch
    {
        MouseButton.Left => "Mouse0", MouseButton.Middle => "Mouse1", MouseButton.Right => "Mouse2",
        MouseButton.X1 => "Mouse3", MouseButton.X2 => "Mouse4", _ => "MouseUnknown"
    };

    public static string PadName(PadButton button) => "Pad" + button;
    public static string PadName(PadAxis axis) => "Pad" + axis;

    /// <summary>
    /// Apply one platform event: keys (without repeats), mouse buttons, motion and wheel, and gamepad buttons
    /// and axes. Losing focus releases every control and removing a pad releases the pad controls.
    /// Returns whether the event changed a bound control.
    /// </summary>
    public static bool Apply(this ActionInput input, in Event e)
    {
        switch (e.Kind)
        {
            case EventKind.KeyDown when !e.Repeat: return input.Set(KeyName(e.Key), 1);
            case EventKind.KeyUp: return input.Set(KeyName(e.Key), 0);
            case EventKind.MouseButtonDown: return input.Set(MouseName(e.Button), 1);
            case EventKind.MouseButtonUp: return input.Set(MouseName(e.Button), 0);
            case EventKind.MouseMotion:
                return input.Add("MouseX", (float)e.X) | input.Add("MouseY", (float)e.Y);
            case EventKind.MouseWheel:
                return input.Add("WheelX", (float)e.X) | input.Add("WheelY", (float)e.Y);
            case EventKind.PadButtonDown: return input.Set(PadName(e.PadButton), 1);
            case EventKind.PadButtonUp: return input.Set(PadName(e.PadButton), 0);
            case EventKind.PadAxisMotion:
                return input.Set(PadName(e.PadAxis), e.AxisValue / (e.AxisValue < 0 ? 32768f : 32767f));
            case EventKind.FocusLost:
                input.ReleaseAll();
                return true;
            case EventKind.PadRemoved:
                input.ReleasePads();
                return true;
            default: return false;
        }
    }
}
