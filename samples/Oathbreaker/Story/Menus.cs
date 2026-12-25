namespace MantisProject;

/// <summary>A line of a menu. Choosing it does something, and turning it left or right changes a value.</summary>
internal sealed record Row(string Text, Action? Choose = null, string? Value = null, Action<int>? Turn = null, bool Enabled = true);

/// <summary>A page of the menu. Its lines are made anew whenever a value changes.</summary>
internal sealed record Page(string Name, Func<Tale, Row[]> Rows)
{
    /// <summary>The way in units from the start of a line to the middle of its value, and between two steps of an amount.</summary>
    public const float Value = 330, Notch = 15;
    /// <summary>Where the first line of a page stands on a screen of this height, how far the next one is below it, and the size of its letters.</summary>
    public (float X, float Y, float Step, float Size) Place(bool title, float height) =>
        this == Controls ? (title ? 100 : 146, height * .13f + 118 + Buttons.Length * 33, 40, 27) : title && (this == Title || this == End) ? (100, height * .60f, 40, 27)
        : this == Options ? (title ? 100 : 146, height * .13f + 92, 36, 23) : title ? (100, height * .13f + 94, 42, 25) : this == Pause ? (146, height * .13f + 150, 42, 28) : (146, height * .13f + 94, 42, 25);
    private static Row Amount(string text, int value, Action<int> set) => new(text, Value: $"{value}", Turn: d => set(Math.Clamp(value + d, 0, Settings.Steps)));
    private static Row Switch(string text, bool value, Action<bool> set) => new(text, Value: value ? "On" : "Off", Turn: _ => set(!value));

    public static readonly Page Options = new("Settings", tale =>
    {
        var s = tale.World.Settings; string[] details = ["Plain", "Fine", "Cinematic"], edges = ["Soft", "Crisp", "Off"];
        return
        [
            Amount("Sound", s.Sound, v => s.Sound = v), Amount("Music", s.Music, v => s.Music = v), Amount("Voices", s.Voices, v => s.Voices = v),
            Switch("Subtitles", s.Subtitles, v => s.Subtitles = v), Amount("Look speed", s.Look, v => s.Look = v), Switch("Look upside down", s.Invert, v => s.Invert = v),
            Switch("Camera shake", s.Shake, v => s.Shake = v), .. (Row[])(OperatingSystem.IsBrowser() ? [] : [Switch("Full screen", s.Full, v => s.Full = v)]), new("Detail", Value: details[s.Detail], Turn: d => s.Detail = Math.Clamp(s.Detail + d, 0, 2)),
            new("Smooth edges", Value: edges[s.Edges], Turn: d => s.Edges = Math.Clamp(s.Edges - d, 0, 2)), Switch("HDR screen", s.Hdr, v => s.Hdr = v), new("Back", tale.Back),
        ];
    });

    public static readonly Page Controls = new("Controls", tale => [new("Back", tale.Back)]);

    /// <summary>Asked before a new game, because it takes the place of the one that is kept.</summary>
    public static readonly Page Anew = new("Begin anew", tale => [new("Keep the way you have come", tale.Back), new("Forget it and begin anew", tale.NewGame)]);

    public static readonly Page Title = new("Title", tale =>
        [.. (Row[])(tale.CanContinue ? [new("Go on", tale.Continue)] : []), new("Begin", tale.CanContinue ? () => tale.Show(Anew) : tale.NewGame), new("Settings", () => tale.Show(Options)), new("Controls", () => tale.Show(Controls)), new("Leave", tale.Leave)]);

    /// <summary>The scene stands still, and the player flies around it. It has no lines.</summary>
    public static readonly Page Photo = new("Take a picture", tale => []);

    public static readonly Page Pause = new("Pause", tale =>
        [new("Go on", tale.Back), new("Back to the last safe place", tale.Return), new("Settings", () => tale.Show(Options)), new("Controls", () => tale.Show(Controls)), new("Take a picture", () => tale.Show(Photo)), new("Leave for the title", tale.ToTitle)]);

    /// <summary>How to fly, for the line at the bottom of the picture.</summary>
    public static readonly (string Does, string Keys, string PadKeys)[] Flying =
        [("Fly", "W A S D", "LS"), ("Up", "Space", "A"), ("Down", "C", "B"), ("Faster", "Shift", "L3"), ("Closer", "mouse-right", "LB"), ("Wider", "Z", "LT"), ("Tilt", "Q E", "R3 RT"), ("Hide this", "F", "Y"), ("Back", "Esc", "Start")];

    /// <summary>After the credits: once more, or enough.</summary>
    public static readonly Page End = new("End", tale => [new("Begin again", tale.NewGame), new("Return to the title", tale.ToTitle), new("Close the book", tale.Leave)]);

    /// <summary>What every button does, for the page of controls and the prompts. See the Fight piece for the rules.</summary>
    public static readonly (string Does, string Keys, string PadKeys)[] Buttons =
    [
        ("Walk", "W A S D", "LS"), ("Look", "mouse", "RS"), ("Strike", "mouse-left", "RB"), ("Heavy blow", "mouse-left hold", "RT"), ("Guard, or parry in time", "mouse-right", "LB"),
        ("Strike with the shield", "V", "LB RB"), ("Step aside, climb", "Space", "A"), ("Run", "Shift", "L3"), ("Walk softly", "C", "B"), ("Face a foe", "Q", "R3"), ("Drink", "R", "X"), ("Use, rest, read", "F", "Y"), ("Pause", "Esc Tab", "Start"),
    ];
}
