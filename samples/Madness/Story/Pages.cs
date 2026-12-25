using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Where the notebook lies: how much of the light is the lamp's and how much the day's, and what weather has done to the paper. All from 0 to 1.</summary>
internal readonly record struct Mood(float Lamp, float Day, float Damp, float Frost, float Snow = 0);

/// <summary>What stands on the pages of the notebook. A name such as "text:4" or "draw:4" is a page, and it is written when somebody opens it.</summary>
internal sealed class Pages
{
    public static readonly Typeface Hand = new(Stock.Core.Font("story_hand")), Quick = new(Stock.Core.Font("story_quick")), Typed = new(Stock.Core.Font("story_typed")), Print = new(Stock.Core.Font("story_text")), Slant = new(Stock.Core.Font("story_italic"));
    private readonly Dictionary<string, Task<Sheet>> _sheets = [];
    public Mood Mood { get; private set; } = new(1, 1, .5f, 0);
    /// <summary>Whether Gedney's pencil lies beside the book, see <see cref="Desk.Pencil"/>.</summary>
    public bool Bitten { get; set; }

    /// <summary>Where the values of a menu stand.</summary>
    public const float Value = 700;
    public static float Width(string text) => Sheet.Width(text, Hand, Notebook.Size);
    private int _count;
    /// <summary>A page that says something about this moment. Returns its name.</summary>
    public string Set(string name, Action<Sheet> write) { string full = $"{name}#{_count++}"; Begin(full, write); return full; }

    /// <summary>Begin to write a page, so that it is ready when the leaf turns.</summary>
    public void Prepare(string name) { if (!_sheets.ContainsKey(name)) { var parts = name.Split(':', '#'); int chapter = parts.Length > 1 && int.TryParse(parts[1], out int n) ? n : 0; Begin(name, sheet => Make(sheet, parts[0], chapter)); } }
    private void Begin(string name, Action<Sheet> write)
    {
        _order.Enqueue(name); while (_order.Count > (OperatingSystem.IsBrowser() ? 8 : 14)) _sheets.Remove(_order.Dequeue());
        Sheet Do() { var sheet = new Sheet(); write(sheet); return sheet.Finish(); } _sheets[name] = OperatingSystem.IsBrowser() ? Task.FromResult(Do()) : Task.Run(Do);
    }
    private readonly Queue<string> _order = new();
    public Sheet Get(string name) { Prepare(name); return _sheets[name].GetAwaiter().GetResult(); }

    private static void Make(Sheet sheet, string what, int chapter)
    {
        switch (what) { case "text": Text(sheet, chapter, false); break; case "words": Text(sheet, chapter, true); break; case "draw": Draw(sheet, chapter); break; case "title": Name(sheet); break; case "last": Last(sheet, chapter == 1); break; case "plates": Plates(sheet, chapter); break; case "plain" or "torn": Head(sheet, false); break; }
    }

    /// <summary>Lines to choose from.</summary>
    /// <param name="chapter">The chapter whose drawing stands below them.</param>
    public static void Menu(Sheet sheet, string? name, Pick[] rows, int chapter = 0)
    {
        Head(sheet, false); if (chapter > 0 && Drawing.Of($"chapter{chapter:00}") is { } drawing) { float wide = Math.Min(700, 640 / drawing.Tall); sheet.Sketch(drawing, 1130 - wide, 1090, wide, 0, 1.15f); } if (name != null) { sheet.Write(name, Hand, 96, 180, 84, 1000, strong: 1.1f, pace: 0, slope: -.012f); }
        for (int i = 0; i < rows.Length; i++)
        {
            float y = Notebook.First + i * Notebook.Step; sheet.Write(rows[i].Text, Hand, 106, y, Notebook.Size, 1080, pace: 0, line: 1.2f); if (rows[i].Value is { } value) sheet.Write(value, Hand, Value, y, Notebook.Size, 480, pace: 0, line: 1.2f);
            // Four strokes and one across.
            for (int k = 0; k < rows[i].Amount; k++) { float x = Value + 14 + k / 5 * 128 + k % 5 * 21, lean = Sheet.Noise(k * 3.1f, i) * 8 - 4; if (k % 5 < 4) sheet.Line([new(x + lean, y + 20), new(x - lean * .5f, y + 74)], 5.5f, pace: 0); else sheet.Line([new(x - 100, y + 62), new(x - 6, y + 32)], 5.5f, pace: 0); }
            if (rows[i].Amount == 0) sheet.Write("none", Hand, Value, y, Notebook.Size, 480, strong: .7f, pace: 0, line: 1.2f);
        }
    }

    public static void Head(Sheet sheet, bool left) { sheet.Write("Miskatonic University", Slant, 90, 62, 34, 1020, Ink.Print, .8f, 0, left ? TextAlign.Left : TextAlign.Right); sheet.Write("Antarctic Expedition  1930–31", Slant, 90, 62, 34, 1020, Ink.Print, .8f, 0, left ? TextAlign.Right : TextAlign.Left); sheet.Line([new(85, 118), new(1115, 118)], 2.4f, Ink.Print, .7f, 0, .3f); }

    /// <summary>How long the torn page before chapter 5 has the light for itself, in seconds. After that somebody writes beside it.</summary>
    private const float Torn = 11;

    /// <summary>The page before a chapter.</summary>
    /// <param name="beside">It stands on the left, because something lies on the right page.</param>
    private static void Text(Sheet sheet, int number, bool beside)
    {
        var chapter = Book.Open(number); Head(sheet, beside); if (beside) sheet.Wait(Torn); const float left = 110, wide = 990;
        float y = sheet.Write(chapter.Caption, Hand, left, 160, Math.Min(40, 40 * 960 / Sheet.Width(chapter.Caption, Hand, 40)), wide, strong: .8f, align: TextAlign.Right, slope: -.004f);
        y = sheet.Write(chapter.Title, Hand, left, y + 34, 82, wide, strong: 1.1f, pace: .05f, line: 1.25f, slope: -.012f); float end = left + Math.Min(wide, Sheet.Width(chapter.Title, Hand, 82)); sheet.Line([new(left - 6, y - 4), new((left + end) / 2, y - 14), new(end + 20, y - 17)], 5, pace: .3f);
        bool young = Gedney(number); float size = young ? 68 : 53; string[] parts = Script.Page(number).Text.Split("\n\n"); if (Script.Page(number).Text.Length > 420) size *= .88f;
        y += 40; foreach (string part in parts) y = sheet.Write(part, young ? Quick : Hand, left, y, size, wide, line: young ? 1.08f : 1.5f, slope: -.004f) + 24;
        sheet.Write("go on", Hand, left, 1655, 50, wide, strong: .95f, pace: Sheet.Late, align: TextAlign.Right); sheet.Line([new(985, 1742), new(1040, 1738), new(1110, 1741)], 4, pace: Sheet.Late);
    }

    /// <summary>What stands below the photographs, or where they should be.</summary>
    // Four corners are glued in for a print that never came.
    private static void Empty(Sheet sheet)
    {
        const float x = 600, y = 760, w = 330, h = 222, side = 92, lean = .03f; Vector2 At(float a, float b) => new(x + a + b * lean, y + b - a * lean);
        foreach (var (u, v) in ((float, float)[])[(-1, -1), (1, -1), (1, 1), (-1, 1)])
        {
            Vector2 tip = At(u * w, v * h), along = At(u * (w - side), v * h), down = At(u * w, v * (h - side)); sheet.Line([tip, along, down, tip], 4, strong: .9f, pace: 0, shake: 1);
            for (int k = 1; k < 12; k++) sheet.Line([Vector2.Lerp(tip, along, k / 12f), Vector2.Lerp(tip, down, k / 12f)], 5, strong: .55f, pace: 0, shake: 1);
        }
        sheet.Write("None of these came out.", Hand, 110, y + h + 50, 50, 980, strong: .9f, pace: 0, align: TextAlign.Center, slope: -.02f);
    }
    private static void Plates(Sheet sheet, int mask)
    {
        Head(sheet, true); if (mask == 0) { Empty(sheet); return; }
        for (int i = 0; i < Album.Plates.Length; i++) if ((mask & 1 << i) != 0) { var (at, _) = Album.Spot(i); sheet.Write(Album.Plates[i].Note, Hand, at.X * Sheet.Wide - 420, at.Y * Sheet.Tall + 240, 40, 840, strong: .9f, pace: 0, align: TextAlign.Center, slope: -.005f); }
    }

    /// <summary>The last page: he lends this book to the next man who sails there.</summary>
    private static string[] Farewell(bool honest) =>
    [
        "Mrs. Gedney has written. She asks if he was cold.", honest ? "I told the papers what it was. They were very kind about it." : "I told the papers that it was the wind. I told it well.",
        "Starkweather sails on Thursday. He has better drills than ours. He has asked me for this book.", "He shall have it. Let him read it on the way out, while he can still turn the ship.",
    ];
    private static void Last(Sheet sheet, bool honest)
    {
        Head(sheet, false); float y = sheet.Write("Arkham, in the autumn", Hand, 110, 190, 44, 980, strong: .8f, align: TextAlign.Right, slope: -.004f) + 90;
        foreach (string part in Farewell(honest)) { sheet.Wait(.9f); y = sheet.Write(part, Hand, 110, y, 60, 980, pace: .034f, line: 1.5f, slope: -.004f) + 54; }
    }
    /// <summary>How long the hand needs for the last page, in ticks.</summary>
    public static int Last(bool honest) => (int)(60 * (5 + Farewell(honest).Sum(p => .9f + p.Length * .034f)));

    /// <summary>How long the hand needs for the page before a chapter, in ticks.</summary>
    public static int Long(int number) => (int)(60 * (3.2f + (number == 5 ? Torn : 0) + Book.Open(number).Caption.Length * .021f + Book.Open(number).Title.Length * .05f + Script.Page(number).Text.Length * .021f));

    /// <summary>Gedney keeps his own book. After him it is Dyer's again.</summary>
    private static bool Gedney(int number) => number is 3 or 4;
    /// <summary>The handwriting of a chapter.</summary>
    public static Typeface Whose(int number) => Gedney(number) ? Quick : Hand;
    private static readonly string[] Captions =
    [
        "Erebus smoking. The ship is the Arkham, or the Miskatonic. Pabodie says I cannot draw ships.", "Pabodie's drill. Forty-one feet in an hour, and it weighs nothing.", "Down the hole. Thirty million years of bones and nobody had swept.", "Our street. That on the sledge is No. 7.",
        "What we saw at 10:30, upside down over the mountains. Sherman saw it too.", "Six of them. I counted the points twice.", "The pass. Every one of those mouths is square.", "From the rampart. I gave up counting towers at four hundred.", "From the walls. This is how they drew themselves.",
        "Sixty feet of ramp still stands. The sledges are ours.", "As it was. Nobody has seen this. I do not know why I can draw it.", "Six feet tall. They have not needed eyes for a long time.", "I did not see it well. This is not what it looked like.", "D. began this one in the aeroplane. He will not finish it.",
    ];

    /// <summary>The drawing before a chapter.</summary>
    /// <param name="seconds">How long the hand needs for it, or 0 if it is there already.</param>
    public static void Draw(Sheet sheet, int number, float seconds = 9)
    {
        Head(sheet, true); if (Drawing.Of($"chapter{number:00}") is not { } drawing) return; float y = 215 + Math.Max(0, 1.18f - drawing.Tall) * 260; sheet.Sketch(drawing, 65, y, 1070, seconds, 1.35f);
        sheet.Write(Captions[number - 1], Gedney(number) ? Quick : Hand, 150, y + drawing.Tall * 1070 + 20, Gedney(number) ? 56 : 44, 900, strong: .95f, pace: seconds > 0 ? .021f : 0, align: TextAlign.Center, line: Gedney(number) ? 1.05f : 1.45f, slope: -.006f);
    }

    /// <summary>The first page: the name of the game over the mountains.</summary>
    private static void Name(Sheet sheet)
    {
        Head(sheet, true); if (Drawing.Of("mountains") is { } range) sheet.Sketch(range, 50, 830, 1100, 0, 1.4f); float y = 250;
        foreach (string word in (string[])["At the", "Mountains", "of Madness"]) y = sheet.Write(word, Print, 90, y, word == "At the" ? 78 : 168, 1020, strong: 1.05f, pace: 0, align: TextAlign.Center, line: 1.02f, shake: .3f) + 6;
        sheet.Write("after the story by H. P. Lovecraft, 1936", Slant, 90, y + 26, 44, 1020, strong: .85f, pace: 0, align: TextAlign.Center, shake: 0); sheet.Write("W. Dyer, his book", Hand, 110, 1600, 50, 980, pace: 0, align: TextAlign.Right, slope: -.01f);
    }
}

internal static class Words
{
    /// <summary>The same number for the same word in every run.</summary>
    public static int GetHashCodeStable(this string text) { uint h = 2166136261; foreach (char c in text) h = (h ^ c) * 16777619; return (int)(h >> 1); }
}
