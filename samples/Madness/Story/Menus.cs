using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Everything that can be chosen, as pages of the notebook: the title, the chapters, the settings, the buttons, and the page on which the player
/// stops to think. Each page puts its lines together anew, so that a changed value stands there.
/// </summary>
internal sealed class Menus(World world, Journey journey, Notebook book, Pages pages)
{
    /// <summary>Two pages: what lies on the left, and lines under a heading on the right, or another page.</summary>
    private readonly record struct Side(string Left, string? Name, Pick[] Rows, string? Right = null);
    private Settings Set => world.Settings;
    private Func<Side>? _page; private readonly Stack<(Func<Side> Page, int Chosen)> _before = new(); private string _left = "title";

    private void Show(Func<Side> page, int turn, int chosen = 0) { _page = page; var (left, name, rows, right) = page(); _left = left; book.Open(left, right ?? Write(name, rows), turn, rows: rows, chosen: chosen); }
    private string Write(string? name, Pick[] rows) { var lines = rows; int corner = (_page == Now || _page == Way) && world.Chapter.Number != 13 ? world.Chapter.Number : 0; return pages.Set("menu", sheet => Pages.Menu(sheet, name, lines, corner)); }
    private void Into(Func<Side> page) { _before.Push((_page!, book.Chosen)); Show(page, 1); book.Leave = Back; }
    private void Back() { var (page, chosen) = _before.Pop(); Show(page, -1, chosen); if (_before.Count == 0) book.Leave = _leave; else book.Leave = Back; }
    private Action? _leave;
    /// <summary>The same page after something changed.</summary>
    private void Again() { var (left, name, rows, right) = _page!(); book.Renew(left, right ?? Write(name, rows), rows); }

    public void Title(bool turn) { Calls = false; _before.Clear(); _leave = null; Show(Front, turn ? -1 : 0); book.Leave = null; }
    private Side Front()
    {
        var rows = new List<Pick>(); if (journey.Saved) rows.Add(new("Go on", () => journey.Start(true))); rows.Add(new("Begin", () => { if (journey.Saved) Into(Anew); else journey.Start(false); }));
        if (journey.Reached > 1) rows.Add(new("Chapters", () => Into(Chapters))); rows.Add(new("Settings", () => Into(Options))); rows.Add(new("Buttons", () => Into(Buttons))); if (!OperatingSystem.IsBrowser()) rows.Add(new("Close the book", journey.Close)); return new("title", null, [.. rows]);
    }
    private Side Anew() => new("title", "Begin anew?", [new("No, keep what is written", Back), new("Yes, from the first page", () => journey.Start(false))]);

    private int _chapters;
    private Side Chapters()
    {
        const int most = 11; var rows = new List<Pick>(); int from = _chapters, last = Math.Min(journey.Reached, from + most); for (int n = from + 1; n <= last; n++) { int number = n; rows.Add(new($"{n}.  {Book.Open(n).Title}", () => journey.Return(number))); }
        if (journey.Reached > most) rows.Add(from == 0 ? new("Further on", () => { _chapters = most; Again(); }) : new("Further back", () => { _chapters = 0; Again(); })); rows.Add(new("Back", Back)); return new("title", "Chapters", [.. rows]);
    }

    private Side Options()
    {
        Pick Amount(string text, float value, Action<float> set) { int now = (int)MathF.Round(value * 10); return new(text, Amount: now, Turn: d => { set(Math.Clamp(now + d, 0, 10) / 10f); Changed(); }); }
        Pick Switch(string text, bool value, Action<bool> set, string yes = "yes", string no = "no") => new(text, Value: value ? yes : no, Turn: _ => { set(!value); Changed(); });
        Pick Choice(string text, int value, string[] names, Action<int> set) => new(text, Value: names[value], Turn: d => { set(Math.Clamp(value + d, 0, names.Length - 1)); Changed(); });
        return new(_left, "Settings",
        [
            Amount("Music", Set.Music, v => Set.Music = v), Amount("Voices", Set.Voices, v => Set.Voices = v), Amount("Sounds", Set.Effects, v => Set.Effects = v), Switch("Subtitles", Set.Subtitles, v => Set.Subtitles = v), Amount("Brightness", Set.Bright, v => Set.Bright = v),
            Choice("Picture", Set.Detail, ["plain", "fine", "finest"], v => Set.Detail = v), Amount("Turning", Set.Turning / 2, v => Set.Turning = Math.Max(.1f, v * 2)), Switch("Up is down", Set.Upside, v => Set.Upside = v), Amount("Width of view", (Set.Field - .9f) / .5f, v => Set.Field = .9f + .5f * v), Amount("Unsteady view", Set.Shake, v => Set.Shake = v), Amount("Gamepad shakes", Set.Rumble, v => Set.Rumble = v),
            Choice("Marks at the goal", Set.Marks, ["off", "when I ask", "on"], v => Set.Marks = v), Choice("The fight", Set.Hard, ["mild", "hard", "merciless"], v => Set.Hard = v), .. (Pick[])(OperatingSystem.IsBrowser() ? [] : [Switch("Whole screen", Set.Full, v => Set.Full = v)]), new("Back", Back),
        ]);
    }
    private void Changed() { journey.Keep(); Again(); }

    /// <summary>What every button does, on the keyboard and on a gamepad.</summary>
    public static readonly (string Does, string Keys, string Pad)[] Keys =
    [
        ("Walk", "W A S D", "left stick"), ("Look", "mouse", "right stick"), ("Use, help, take", "F", "Y"), ("Run", "Shift", "left stick, press"), ("Jump, climb", "Space", "A"), ("Crouch, crawl", "C", "B"),
        ("Fire, strike", "left button", "RT"), ("Aim", "right button", "LT"), ("Load", "R", "X"), ("Next weapon", "V", "up"), ("Torch", "X", "down"), ("What was I doing?", "Q", "LB"), ("This book", "Tab or Esc", "Start"),
    ];
    private Side Buttons() => new(pages.Set("buttons", Table), null, [new("Back", Back)]);
    private static void Table(Sheet sheet)
    {
        Pages.Head(sheet, true); float y = sheet.Write("Buttons", Pages.Hand, 96, 180, 84, 1000, strong: 1.1f, pace: 0, slope: -.012f) + 40;
        foreach (var (does, keys, pad) in Keys) { sheet.Write(does, Pages.Hand, 96, y, 42, 500, pace: 0); sheet.Write(keys, Pages.Typed, 520, y + 12, 38, 330, Ink.Pencil, .95f, 0); sheet.Write(pad, Pages.Typed, 820, y + 12, 38, 360, Ink.Pencil, .8f, 0); y += 102; sheet.Line([new(90, y - 14), new(1110, y - 16)], 2.5f, strong: .35f, pace: 0); }
    }

    // ---- The page on which the player stops to think

    /// <summary>Open the book in the middle of play. Older leaves lie before this one: turn them with left and right.</summary>
    public void Pause() { Calls = false; _before.Clear(); _leave = journey.GoOn; Show(Now, 0); book.Leave = _leave; if (_fresh) book.Write(); }
    private Side Now() => new(pages.Set("notes", Notes()), null, [new("Go on", journey.GoOn), new("Turn back the leaves", () => Into(Leaves)), .. (Pick[])(journey.Survey.Any(world) ? [new("The way so far", () => Into(Way))] : []), .. (Pick[])(Crew.Known(world) ? [new("With Lake", () => { (_man, _mounds) = (-1, null); Into(Men); })] : []), .. (Pick[])(world.Chapter.Number > 5 && Album.Took(world) ? [new("The photographs", () => Into(Prints))] : []), new("From the last safe place", journey.Again), new("Settings", () => Into(Options)), new("Buttons", () => Into(Buttons)), new("Leave", () => Into(Leaving))]);
    // ---- The men who went with Lake, see Crew

    private string? _mounds; private int _man = -1; private bool _gedney; private int _crossed;
    /// <summary>The player holds the pencil over the names, and the book does not close before they are crossed out.</summary>
    public bool Calls { get; private set; }
    public void Call(bool gedney) { _before.Clear(); _mounds = null; (_gedney, _man, Calls) = (gedney, -1, true); Show(Men, 0, gedney ? Crew.Gedney : 0); book.Leave = null; }
    private Side Men() => new(_mounds ??= pages.Set("mounds", sheet => Pages.Draw(sheet, _gedney ? 10 : 6, 0)), null, Calls ? [.. Crew.Men.Select((name, i) => new Pick(name, () => Cross(i)))] : [new("", Back)], pages.Set("men", Crew.Page(world, _man)));
    private void Cross(int man)
    {
        if (Crew.Done(world, _gedney)) { if (journey.Age - _crossed > 75) { Calls = false; if (!_gedney) world.Facts.Add(Crew.Counted); journey.GoOn(); } return; }
        // Nobody crosses out a man whom nobody has found.
        if (Crew.Out(world, man) || (man == Crew.Gedney) != _gedney) return; world.Facts.Add($"men.{man}"); (_man, _crossed) = (man, journey.Age); world.Say("scratch", world.Hero.Eye, who: "book");
        int next = man; if (!Crew.Done(world, _gedney)) for (int i = 1; i < Crew.Men.Length; i++) if ((man + i) % Crew.Men.Length is var n && n != Crew.Gedney && !Crew.Out(world, n)) { next = n; break; } Show(Men, 0, next); book.Write(); book.Leave = null;
    }
    private Side Prints() { var (left, right) = Album.Camp(world); return new(left, null, [new("", Back)], right); }
    private Side Way() => new(pages.Set("way", journey.Survey.Draw(world)), "The way so far", [new("Back", Back)]);
    private Side Leaving() => new(_left, "Leave?", [new("No", Back), new("Yes, it is all written down", journey.ToTitle)]);
    // Entries that the player has already seen being written.
    private readonly HashSet<string> _seen = []; private bool _fresh;
    private Action<Sheet> Notes()
    {
        string caption = world.Chapter.Caption, title = world.Chapter.Title; var goal = world.Goal?.Text; string[] said = [.. world.Talk.Last.Select(l => $"{Overlay.Name(l.Who)}: {l.Text}")];
        var notes = Jotting.Until(world.Chapter, world.Beat, world.Facts); string? fresh = notes.Count > 0 && !_seen.Contains(notes[^1].Beat) ? notes[^1].Beat : null; _fresh = fresh != null; foreach (var (beat, _) in notes) _seen.Add(beat); var hand = Pages.Whose(world.Chapter.Number);
        return sheet =>
        {
            Pages.Head(sheet, true); float y = sheet.Write(caption, Pages.Hand, 100, 160, 36, 990, strong: .8f, pace: 0, align: TextAlign.Right); y = sheet.Write(title, Pages.Hand, 100, y + 8, 68, 990, strong: 1.05f, pace: 0, slope: -.01f) + 34;
            // The last four entries, as many as there is room for above the goal.
            foreach (var (beat, note) in notes.TakeLast(4))
            {
                float wide = 980; var drawing = note.Sketch != null ? Drawing.Of(note.Sketch) : null; if (drawing != null) { wide = 640; sheet.Sketch(drawing, 742, y - 10, 350, beat == fresh ? 2.5f : 0, 1.5f); } float size = (hand == Pages.Quick ? 58 : 45) * (1 + .35f * note.Haste);
                float low = sheet.Write(note.Text, hand, 104, y, size, wide, strong: .95f + .15f * note.Haste, pace: beat == fresh ? .026f - .010f * note.Haste : 0, line: hand == Pages.Quick ? 1.12f : 1.42f, slope: -.004f + .05f * note.Haste * note.Haste, shake: 1 + 3.5f * note.Haste); y = MathF.Max(low, drawing != null ? y + 350 * drawing.Tall : 0) + 40;
            }
            if (goal != null) { y = MathF.Max(y + 10, 1130); sheet.Line([new(98, y + 8), new(90, y + 50), new(101, y + 92)], 5, pace: 0); y = sheet.Write(goal, Pages.Hand, 130, y, 54, 940, strong: 1.1f, pace: 0, line: 1.3f) + 34; }
            if (said.Length > 0) { y = MathF.Max(y, 1290); sheet.Line([new(100, y), new(700, y - 4)], 3, strong: .4f, pace: 0); y += 28; foreach (string line in said) { if (y > 1640) break; y = sheet.Write(line, Pages.Quick, 104, y, 45, 980, strong: .85f, pace: 0, line: 1.1f) + 10; } }
        };
    }

    private int _leaf;
    private Side Leaves() { _leaf = world.Chapter.Number; return Leaf(); }
    private Side Leaf()
    {
        void Go(int way) { int to = Math.Clamp(_leaf + way, 1, world.Chapter.Number); if (to == _leaf) return; _leaf = to; Show(Leaf, way); book.Leave = Back; world.Say("page", world.Hero.Eye, who: "book"); }
        return new($"draw:{_leaf}", null, [new("", Back, Turn: Go)], $"text:{_leaf}");
    }
}
