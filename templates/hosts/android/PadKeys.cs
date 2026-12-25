using Android.Views;
using Mantis.Platform;

namespace MantisApp;

/// <summary>Android's key codes as the engine's controller buttons and keys.</summary>
internal static class PadKeys
{
    public static PadButton? Button(Keycode code) => code switch
    {
        Keycode.ButtonA => PadButton.South, Keycode.ButtonB => PadButton.East, Keycode.ButtonX => PadButton.West, Keycode.ButtonY => PadButton.North,
        Keycode.ButtonL1 => PadButton.LeftShoulder, Keycode.ButtonR1 => PadButton.RightShoulder,
        Keycode.ButtonThumbl => PadButton.LeftStick, Keycode.ButtonThumbr => PadButton.RightStick,
        Keycode.ButtonStart => PadButton.Start, Keycode.ButtonSelect => PadButton.Back, Keycode.ButtonMode => PadButton.Guide,
        _ => null
    };

    public static Key? Key(Keycode code) => code switch
    {
        >= Keycode.A and <= Keycode.Z => Mantis.Platform.Key.A + (code - Keycode.A),
        >= Keycode.Num1 and <= Keycode.Num9 => Mantis.Platform.Key.Alpha1 + (code - Keycode.Num1),
        Keycode.Num0 => Mantis.Platform.Key.Alpha0,
        >= Keycode.F1 and <= Keycode.F12 => Mantis.Platform.Key.F1 + (code - Keycode.F1),
        >= Keycode.Numpad1 and <= Keycode.Numpad9 => Mantis.Platform.Key.Kp1 + (code - Keycode.Numpad1),
        Keycode.Numpad0 => Mantis.Platform.Key.Kp0,
        Keycode.DpadUp => Mantis.Platform.Key.Up, Keycode.DpadDown => Mantis.Platform.Key.Down,
        Keycode.DpadLeft => Mantis.Platform.Key.Left, Keycode.DpadRight => Mantis.Platform.Key.Right,
        Keycode.DpadCenter or Keycode.Enter => Mantis.Platform.Key.Return, Keycode.NumpadEnter => Mantis.Platform.Key.KpEnter,
        Keycode.Space => Mantis.Platform.Key.Space, Keycode.Tab => Mantis.Platform.Key.Tab, Keycode.Escape => Mantis.Platform.Key.Escape,
        Keycode.Del => Mantis.Platform.Key.Backspace, Keycode.ForwardDel => Mantis.Platform.Key.Delete, Keycode.Insert => Mantis.Platform.Key.Insert,
        Keycode.MoveHome => Mantis.Platform.Key.Home, Keycode.MoveEnd => Mantis.Platform.Key.End,
        Keycode.PageUp => Mantis.Platform.Key.Pageup, Keycode.PageDown => Mantis.Platform.Key.Pagedown,
        Keycode.ShiftLeft => Mantis.Platform.Key.LShift, Keycode.ShiftRight => Mantis.Platform.Key.RShift,
        Keycode.CtrlLeft => Mantis.Platform.Key.LCtrl, Keycode.CtrlRight => Mantis.Platform.Key.RCtrl,
        Keycode.AltLeft => Mantis.Platform.Key.LAlt, Keycode.AltRight => Mantis.Platform.Key.RAlt,
        Keycode.Minus => Mantis.Platform.Key.Minus, Keycode.Equals => Mantis.Platform.Key.Equals,
        Keycode.LeftBracket => Mantis.Platform.Key.Leftbracket, Keycode.RightBracket => Mantis.Platform.Key.Rightbracket,
        Keycode.Backslash => Mantis.Platform.Key.Backslash, Keycode.Semicolon => Mantis.Platform.Key.Semicolon,
        Keycode.Apostrophe => Mantis.Platform.Key.Apostrophe, Keycode.Grave => Mantis.Platform.Key.Grave,
        Keycode.Comma => Mantis.Platform.Key.Comma, Keycode.Period => Mantis.Platform.Key.Period, Keycode.Slash => Mantis.Platform.Key.Slash,
        _ => null
    };
}
