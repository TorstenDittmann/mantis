namespace Mantis.Platform.Windows;

/// <summary>PC/AT set 1 scancodes, as Win32 key messages report them in lParam bits 16-24, to physical keys.</summary>
internal static class WindowsKeys
{
    private static readonly Key[] Plain = BuildPlain(), Extended = BuildExtended();

    public static Key From(nint lParam, nuint virtualKey)
    {
        int code = (int)((lParam >> 16) & 0xff);
        bool extended = ((lParam >> 24) & 1) != 0;
        // These keys share scancodes with others or arrive without one.
        switch ((int)virtualKey)
        {
            case 0x13: return Key.Pause;          // VK_PAUSE shares 0x45 with Num Lock
            case 0x90: return Key.NumLockClear;   // VK_NUMLOCK
            case 0x2C: return Key.Printscreen;    // VK_SNAPSHOT
        }
        return extended ? Extended[code] : Plain[code];
    }

    /// <summary>The layout's letter or digit from the virtual key, or Unknown.</summary>
    public static Key Layout(nuint virtualKey) => virtualKey switch
    {
        >= 'A' and <= 'Z' => Key.A + (int)(virtualKey - 'A'),
        '0' => Key.Alpha0,
        >= '1' and <= '9' => Key.Alpha1 + (int)(virtualKey - '1'),
        _ => Key.Unknown
    };

    private static Key[] BuildPlain()
    {
        var t = new Key[256];
        Key[] row1 = [Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P];
        Key[] row2 = [Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L];
        Key[] row3 = [Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M];
        t[0x01] = Key.Escape;
        for (int i = 0; i < 10; i++) t[0x02 + i] = Key.Alpha1 + i;
        t[0x0C] = Key.Minus; t[0x0D] = Key.Equals; t[0x0E] = Key.Backspace; t[0x0F] = Key.Tab;
        for (int i = 0; i < row1.Length; i++) t[0x10 + i] = row1[i];
        t[0x1A] = Key.Leftbracket; t[0x1B] = Key.Rightbracket; t[0x1C] = Key.Return; t[0x1D] = Key.LCtrl;
        for (int i = 0; i < row2.Length; i++) t[0x1E + i] = row2[i];
        t[0x27] = Key.Semicolon; t[0x28] = Key.Apostrophe; t[0x29] = Key.Grave; t[0x2A] = Key.LShift; t[0x2B] = Key.Backslash;
        for (int i = 0; i < row3.Length; i++) t[0x2C + i] = row3[i];
        t[0x33] = Key.Comma; t[0x34] = Key.Period; t[0x35] = Key.Slash; t[0x36] = Key.RShift; t[0x37] = Key.KpMultiply;
        t[0x38] = Key.LAlt; t[0x39] = Key.Space; t[0x3A] = Key.Capslock;
        for (int i = 0; i < 10; i++) t[0x3B + i] = Key.F1 + i;
        t[0x45] = Key.NumLockClear; t[0x46] = Key.Scrolllock;
        t[0x47] = Key.Kp7; t[0x48] = Key.Kp8; t[0x49] = Key.Kp9; t[0x4A] = Key.KpMinus;
        t[0x4B] = Key.Kp4; t[0x4C] = Key.Kp5; t[0x4D] = Key.Kp6; t[0x4E] = Key.KpPlus;
        t[0x4F] = Key.Kp1; t[0x50] = Key.Kp2; t[0x51] = Key.Kp3; t[0x52] = Key.Kp0; t[0x53] = Key.KpPeriod;
        t[0x56] = Key.NonUsBackSlash; t[0x57] = Key.F11; t[0x58] = Key.F12; t[0x59] = Key.KpEquals;
        for (int i = 0; i < 11; i++) t[0x64 + i] = Key.F13 + i; // F13 .. F23
        t[0x70] = Key.International2; t[0x73] = Key.International1; t[0x76] = Key.F24;
        t[0x79] = Key.International4; t[0x7B] = Key.International5; t[0x7D] = Key.International3;
        t[0xF1] = Key.Lang2; t[0xF2] = Key.Lang1;
        return t;
    }

    private static Key[] BuildExtended()
    {
        var t = new Key[256];
        t[0x10] = Key.MediaPreviousTrack; t[0x19] = Key.MediaNextTrack;
        t[0x1C] = Key.KpEnter; t[0x1D] = Key.RCtrl; t[0x20] = Key.Mute; t[0x22] = Key.MediaPlayPause;
        t[0x24] = Key.MediaStop; t[0x2E] = Key.VolumeDown; t[0x30] = Key.VolumeUp; t[0x35] = Key.KpDivide;
        t[0x36] = Key.RShift; t[0x37] = Key.Printscreen; t[0x38] = Key.RAlt; t[0x45] = Key.NumLockClear; t[0x46] = Key.Pause;
        t[0x47] = Key.Home; t[0x48] = Key.Up; t[0x49] = Key.Pageup; t[0x4B] = Key.Left; t[0x4D] = Key.Right;
        t[0x4F] = Key.End; t[0x50] = Key.Down; t[0x51] = Key.Pagedown; t[0x52] = Key.Insert; t[0x53] = Key.Delete;
        t[0x5B] = Key.LGUI; t[0x5C] = Key.RGUI; t[0x5D] = Key.Application;
        return t;
    }
}
