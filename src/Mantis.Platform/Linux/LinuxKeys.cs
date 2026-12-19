namespace Mantis.Platform.Linux;

/// <summary>Linux input event key codes (KEY_*) to physical keys. X11 keycodes are these plus 8 on evdev servers.</summary>
internal static class LinuxKeys
{
    private static readonly Key[] Table = Build();

    public static Key FromEvdev(int code) => (uint)code < (uint)Table.Length ? Table[code] : Key.Unknown;

    private static Key[] Build()
    {
        var t = new Key[256];
        Key[] letters1 = [Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P];
        Key[] letters2 = [Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L];
        Key[] letters3 = [Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M];
        t[1] = Key.Escape;
        for (int i = 0; i < 10; i++) t[2 + i] = Key.Alpha1 + i; // KEY_1 .. KEY_0
        t[12] = Key.Minus; t[13] = Key.Equals; t[14] = Key.Backspace; t[15] = Key.Tab;
        for (int i = 0; i < letters1.Length; i++) t[16 + i] = letters1[i];
        t[26] = Key.Leftbracket; t[27] = Key.Rightbracket; t[28] = Key.Return; t[29] = Key.LCtrl;
        for (int i = 0; i < letters2.Length; i++) t[30 + i] = letters2[i];
        t[39] = Key.Semicolon; t[40] = Key.Apostrophe; t[41] = Key.Grave; t[42] = Key.LShift; t[43] = Key.Backslash;
        for (int i = 0; i < letters3.Length; i++) t[44 + i] = letters3[i];
        t[51] = Key.Comma; t[52] = Key.Period; t[53] = Key.Slash; t[54] = Key.RShift; t[55] = Key.KpMultiply;
        t[56] = Key.LAlt; t[57] = Key.Space; t[58] = Key.Capslock;
        for (int i = 0; i < 10; i++) t[59 + i] = Key.F1 + i;
        t[69] = Key.NumLockClear; t[70] = Key.Scrolllock;
        t[71] = Key.Kp7; t[72] = Key.Kp8; t[73] = Key.Kp9; t[74] = Key.KpMinus;
        t[75] = Key.Kp4; t[76] = Key.Kp5; t[77] = Key.Kp6; t[78] = Key.KpPlus;
        t[79] = Key.Kp1; t[80] = Key.Kp2; t[81] = Key.Kp3; t[82] = Key.Kp0; t[83] = Key.KpPeriod;
        t[85] = Key.Lang5; t[86] = Key.NonUsBackSlash; t[87] = Key.F11; t[88] = Key.F12;
        t[89] = Key.International1; t[90] = Key.Lang3; t[91] = Key.Lang4; t[92] = Key.International4;
        t[93] = Key.International2; t[94] = Key.International5;
        t[96] = Key.KpEnter; t[97] = Key.RCtrl; t[98] = Key.KpDivide; t[99] = Key.Printscreen; t[100] = Key.RAlt;
        t[102] = Key.Home; t[103] = Key.Up; t[104] = Key.Pageup; t[105] = Key.Left; t[106] = Key.Right;
        t[107] = Key.End; t[108] = Key.Down; t[109] = Key.Pagedown; t[110] = Key.Insert; t[111] = Key.Delete;
        t[113] = Key.Mute; t[114] = Key.VolumeDown; t[115] = Key.VolumeUp; t[116] = Key.Power; t[117] = Key.KpEquals;
        t[118] = Key.KpPlusMinus; t[119] = Key.Pause; t[121] = Key.KpComma; t[122] = Key.Lang1; t[123] = Key.Lang2;
        t[124] = Key.International3; t[125] = Key.LGUI; t[126] = Key.RGUI; t[127] = Key.Application;
        t[128] = Key.Stop; t[129] = Key.Again; t[131] = Key.Undo; t[133] = Key.Copy; t[134] = Key.ACOpen;
        t[135] = Key.Paste; t[136] = Key.Find; t[137] = Key.Cut; t[138] = Key.Help; t[139] = Key.Menu;
        t[142] = Key.Sleep; t[143] = Key.Wake; t[158] = Key.ACBack; t[159] = Key.ACForward;
        t[163] = Key.MediaNextTrack; t[164] = Key.MediaPlayPause; t[165] = Key.MediaPreviousTrack;
        t[166] = Key.MediaStop; t[172] = Key.ACHome; t[173] = Key.ACRefresh;
        for (int i = 0; i < 12; i++) t[183 + i] = Key.F13 + i;
        return t;
    }

    /// <summary>Physical keys for common X keysyms, for servers whose keycodes don't follow evdev.</summary>
    public static Key FromKeysym(nint keysym) => keysym switch
    {
        >= 0x61 and <= 0x7a => Key.A + (int)(keysym - 0x61),
        >= 0x41 and <= 0x5a => Key.A + (int)(keysym - 0x41),
        0x30 => Key.Alpha0,
        >= 0x31 and <= 0x39 => Key.Alpha1 + (int)(keysym - 0x31),
        0x20 => Key.Space,
        0xff08 => Key.Backspace, 0xff09 => Key.Tab, 0xff0d => Key.Return, 0xff13 => Key.Pause,
        0xff1b => Key.Escape, 0xffff => Key.Delete,
        0xff50 => Key.Home, 0xff51 => Key.Left, 0xff52 => Key.Up, 0xff53 => Key.Right, 0xff54 => Key.Down,
        0xff55 => Key.Pageup, 0xff56 => Key.Pagedown, 0xff57 => Key.End, 0xff63 => Key.Insert,
        0xff8d => Key.KpEnter,
        >= 0xffbe and <= 0xffc9 => Key.F1 + (int)(keysym - 0xffbe),
        0xffe1 => Key.LShift, 0xffe2 => Key.RShift, 0xffe3 => Key.LCtrl, 0xffe4 => Key.RCtrl,
        0xffe9 => Key.LAlt, 0xffea => Key.RAlt, 0xffeb => Key.LGUI, 0xffec => Key.RGUI,
        _ => Key.Unknown
    };

    /// <summary>The layout's letter or digit for an unshifted keysym, or Unknown.</summary>
    public static Key Layout(nint keysym) => keysym switch
    {
        >= 0x61 and <= 0x7a => Key.A + (int)(keysym - 0x61),
        0x30 => Key.Alpha0,
        >= 0x31 and <= 0x39 => Key.Alpha1 + (int)(keysym - 0x31),
        _ => Key.Unknown
    };
}
