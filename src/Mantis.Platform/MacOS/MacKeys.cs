namespace Mantis.Platform.MacOS;

/// <summary>macOS virtual key codes (kVK_* in HIToolbox/Events.h) to physical keys.</summary>
internal static class MacKeys
{
    private static readonly Key[] Table = Build();

    public static Key From(ushort code) => code < Table.Length ? Table[code] : Key.Unknown;

    private static Key[] Build()
    {
        var t = new Key[128];
        (int Code, Key Key)[] pairs =
        [
            (0x00, Key.A), (0x01, Key.S), (0x02, Key.D), (0x03, Key.F), (0x04, Key.H), (0x05, Key.G), (0x06, Key.Z),
            (0x07, Key.X), (0x08, Key.C), (0x09, Key.V), (0x0A, Key.NonUsBackSlash), (0x0B, Key.B), (0x0C, Key.Q),
            (0x0D, Key.W), (0x0E, Key.E), (0x0F, Key.R), (0x10, Key.Y), (0x11, Key.T), (0x12, Key.Alpha1),
            (0x13, Key.Alpha2), (0x14, Key.Alpha3), (0x15, Key.Alpha4), (0x16, Key.Alpha6), (0x17, Key.Alpha5),
            (0x18, Key.Equals), (0x19, Key.Alpha9), (0x1A, Key.Alpha7), (0x1B, Key.Minus), (0x1C, Key.Alpha8),
            (0x1D, Key.Alpha0), (0x1E, Key.Rightbracket), (0x1F, Key.O), (0x20, Key.U), (0x21, Key.Leftbracket),
            (0x22, Key.I), (0x23, Key.P), (0x24, Key.Return), (0x25, Key.L), (0x26, Key.J), (0x27, Key.Apostrophe),
            (0x28, Key.K), (0x29, Key.Semicolon), (0x2A, Key.Backslash), (0x2B, Key.Comma), (0x2C, Key.Slash),
            (0x2D, Key.N), (0x2E, Key.M), (0x2F, Key.Period), (0x30, Key.Tab), (0x31, Key.Space), (0x32, Key.Grave),
            (0x33, Key.Backspace), (0x35, Key.Escape), (0x36, Key.RGUI), (0x37, Key.LGUI), (0x38, Key.LShift),
            (0x39, Key.Capslock), (0x3A, Key.LAlt), (0x3B, Key.LCtrl), (0x3C, Key.RShift), (0x3D, Key.RAlt),
            (0x3E, Key.RCtrl), (0x40, Key.F17), (0x41, Key.KpPeriod), (0x43, Key.KpMultiply), (0x45, Key.KpPlus),
            (0x47, Key.NumLockClear), (0x48, Key.VolumeUp), (0x49, Key.VolumeDown), (0x4A, Key.Mute),
            (0x4B, Key.KpDivide), (0x4C, Key.KpEnter), (0x4E, Key.KpMinus), (0x4F, Key.F18), (0x50, Key.F19),
            (0x51, Key.KpEquals), (0x52, Key.Kp0), (0x53, Key.Kp1), (0x54, Key.Kp2), (0x55, Key.Kp3), (0x56, Key.Kp4),
            (0x57, Key.Kp5), (0x58, Key.Kp6), (0x59, Key.Kp7), (0x5A, Key.F20), (0x5B, Key.Kp8), (0x5C, Key.Kp9),
            (0x5D, Key.International3), (0x5E, Key.International1), (0x5F, Key.KpComma), (0x60, Key.F5),
            (0x61, Key.F6), (0x62, Key.F7), (0x63, Key.F3), (0x64, Key.F8), (0x65, Key.F9), (0x66, Key.Lang2),
            (0x67, Key.F11), (0x68, Key.Lang1), (0x69, Key.F13), (0x6A, Key.F16), (0x6B, Key.F14), (0x6D, Key.F10),
            (0x6E, Key.Application), (0x6F, Key.F12), (0x71, Key.F15), (0x72, Key.Insert), (0x73, Key.Home),
            (0x74, Key.Pageup), (0x75, Key.Delete), (0x76, Key.F4), (0x77, Key.End), (0x78, Key.F2),
            (0x79, Key.Pagedown), (0x7A, Key.F1), (0x7B, Key.Left), (0x7C, Key.Right), (0x7D, Key.Down), (0x7E, Key.Up)
        ];
        foreach (var (code, key) in pairs) t[code] = key;
        return t;
    }

    /// <summary>The device-dependent modifier bit (NX_DEVICE*KEYMASK) for a modifier key, or 0.</summary>
    public static ulong ModifierBit(Key key) => key switch
    {
        Key.LCtrl => 0x0001, Key.LShift => 0x0002, Key.RShift => 0x0004, Key.LGUI => 0x0008, Key.RGUI => 0x0010,
        Key.LAlt => 0x0020, Key.RAlt => 0x0040, Key.RCtrl => 0x2000, _ => 0
    };
}
