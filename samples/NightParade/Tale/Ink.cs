using System.Numerics;
using Mantis.Game;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Tale;

/// <summary>
/// The hand that writes everything on the picture: one typeface for words, one brush for names, strokes instead of bars and
/// red stamps for the keys. Nothing gets a box. A soft shadow keeps light words readable on snow and on a white mane.
/// </summary>
internal sealed class Ink
{
    public static readonly Vector4 Paper = new(.95f, .92f, .84f, 1), Warm = new(1, .90f, .70f, 1), Faint = new(.80f, .78f, .72f, 1), Vermilion = new(.76f, .17f, .10f, 1), Black = new(.055f, .045f, .04f, 1);
    private static readonly Typeface Mincho = new(Assets.Load(typeof(ProjectGame).Assembly).Font("mincho")), Brush = new(Assets.Load(typeof(ProjectGame).Assembly).Font("brush"));
    private static readonly Dictionary<(string, float, bool, float, float), TextLayout> Laid = [];

    public Hud Hud { get; } = new(640, 360);
    public float Wide => Hud.Width;
    public float High => Hud.Height;
    /// <summary>Where the words in the middle have their middle. While one plays it lies a little to the left, because the arm comes in from the right.</summary>
    public float Axis;

    // ---------------------------------------------------------------- words

    public static TextLayout Lay(string text, float size, float width = 9999, bool brush = false, float lines = 1.42f)
    {
        var key = (text, size, brush, width, lines);
        if (Laid.TryGetValue(key, out var known)) return known;
        if (Laid.Count > 900) Laid.Clear();
        return Laid[key] = TextLayout.Create(text, new TextStyle(brush ? Brush : Mincho, size) { LineHeight = brush ? 1.1f : lines, LetterSpacing = brush ? 0 : size * .012f }, width);
    }

    /// <summary>Light words on the world, with a shadow that has no edge.</summary>
    public void Say(TextLayout text, float x, float y, Vector4 color)
    {
        float s = text.Style.Size;
        for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathF.Tau / 8 + ring * .39f, r = s * (ring == 0 ? .055f : .13f);
                Hud.Text(text, x + MathF.Cos(a) * r, y + MathF.Sin(a) * r + s * .03f, new(0, 0, 0, color.W * (ring == 0 ? .17f : .07f)));
            }
        Hud.Text(text, x, y, color);
    }
    public void Say(string text, float x, float y, float size, Vector4 color) => Say(Lay(text, size), x, y, color);

    /// <summary>Dark words on paper.</summary>
    public float Write(string text, float x, float y, float size, Vector4 color, float width = 9999, bool brush = false, float lines = 1.3f)
    {
        var laid = Lay(text, size, width, brush, lines); Hud.Text(laid, x, y, color); return laid.Height;
    }

    /// <summary>Signs of the brush from top to bottom. They appear one after the other while <paramref name="shown"/> goes from 0 to 1.</summary>
    public float Column(string signs, float x, float y, float size, Vector4 color, float shown = 1, bool shadow = true)
    {
        for (int i = 0; i < signs.Length; i++)
        {
            float a = Math.Clamp(shown * (signs.Length + 1.5f) - i, 0, 1.5f) / 1.5f; if (a <= 0) break;
            var sign = Lay(signs[i].ToString(), size, brush: true);
            if (shadow) Say(sign, x - sign.Width / 2, y + i * size * 1.02f, color with { W = color.W * a }); else Hud.Text(sign, x - sign.Width / 2, y + i * size * 1.02f, color with { W = color.W * a });
        }
        return signs.Length * size * 1.02f;
    }

    // ---------------------------------------------------------------- words with keys in them

    /// <summary>What the hands press for a word in brackets. Mouse buttons are drawn, everything else is a stamp.</summary>
    private static readonly Dictionary<string, string[]> Keys = new()
    {
        ["fire"] = ["<"], ["guard"] = [">"], ["guard-key"] = ["X"], ["step"] = ["A", "D", "Space"], ["leap"] = ["W", "Space"], ["rise"] = ["Space"], ["thrust"] = ["W", "<"], ["dog"] = ["Q"], ["rope"] = ["G"], ["lamp"] = ["G"], ["look"] = ["E"], ["scroll"] = ["R"], ["bow"] = ["Tab"], ["charm"] = ["F"], ["low"] = ["C"], ["run"] = ["Shift"], ["move"] = ["W", "A", "S", "D"]
    };
    /// <summary>The same for a controller: o is the stick, ^ pushes it, v presses it in, and + is the cross with one arm inked.</summary>
    private static readonly Dictionary<string, string[]> Buttons = new()
    {
        ["fire"] = ["RT"], ["guard"] = ["LT"], ["step"] = ["o", "A"], ["leap"] = ["^", "A"], ["rise"] = ["A"], ["thrust"] = ["^", "RT"], ["dog"] = ["RB"], ["rope"] = ["LB"], ["lamp"] = ["LB"], ["look"] = ["Y"], ["scroll"] = ["X"], ["bow"] = ["+r"], ["charm"] = ["+d"], ["low"] = ["B"], ["run"] = ["v"], ["move"] = ["o"]
    };
    /// <summary>Whether the player holds a controller now.</summary>
    public static bool Pad;
    private readonly record struct Piece(string Word, string Key, float Width, bool Glued);

    private static List<List<Piece>> Break(string text, float size, float width)
    {
        if (Pad) text = text.Replace(" or [guard-key]", ""); // The second key for the guard is only for a mouse with one button.
        var rows = new List<List<Piece>> { new() }; float x = 0, gap = size * .30f;
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var pieces = new List<Piece>();
            if (word == "~") { rows[^1].Add(new("", "", size * 1.5f, true)); x += size * 1.5f; continue; }
            if (word.StartsWith('[') && word.IndexOf(']') is > 0 and var end && (Pad ? Buttons : Keys).TryGetValue(word[1..end], out var keys))
            {
                foreach (string key in keys) pieces.Add(new("", key, KeyWidth(key, size), false));
                if (end + 1 < word.Length) pieces.Add(new(word[(end + 1)..], "", Lay(word[(end + 1)..], size).Width, true));
            }
            else pieces.Add(new(word, "", Lay(word, size).Width, false));
            float all = pieces.Sum(p => p.Width + (p.Glued ? 0 : gap));
            if (x > 0 && x + all - gap > width) { rows.Add([]); x = 0; }
            rows[^1].AddRange(pieces); x += all;
        }
        return rows;
    }
    private static float Length(List<Piece> row, float size) => row.Sum(p => p.Width) + row.Skip(1).Count(p => !p.Glued) * size * .30f;

    /// <summary>
    /// Words in the middle that grow upward from <paramref name="bottom"/>, with a key in place of each [word in brackets]. A lone ~ is a wide gap.
    /// The rows are about equally long, because one single word on a line of its own is ugly. Returns where they begin.
    /// </summary>
    public float Middle(string text, float bottom, float size, Vector4 color, float width = 330)
    {
        if (color.W <= .01f || text == "") return bottom;
        var rows = Break(text, size, width);
        if (rows.Count > 1) for (float less = width - 12; less > width * .5f && Break(text, size, less) is var even && even.Count == rows.Count; less -= 12) rows = even;
        float step = size * 1.42f, top = bottom - rows.Count * step, widest = rows.Max(r => Length(r, size));
        Pool(Axis, (top + bottom) / 2, widest / 2 + size * 6, rows.Count * step / 2 + size * 2.0f, .34f * color.W);
        for (int i = 0; i < rows.Count; i++) Row(rows[i], Axis - Length(rows[i], size) / 2, top + i * step, size, color);
        return top;
    }
    /// <summary>One line with keys in it, from the left. Returns its length.</summary>
    public float Line(string text, float x, float y, float size, Vector4 color, bool measure = false)
    {
        var row = Break(text, size, 9999)[0]; if (!measure) Row(row, x, y, size, color); return Length(row, size);
    }
    private void Row(List<Piece> row, float x, float y, float size, Vector4 color)
    {
        bool first = true;
        foreach (var p in row)
        {
            if (!first && !p.Glued) x += size * .30f; first = false;
            if (p.Key != "") Key(p.Key, x, y + size * .10f, size, color.W); else if (p.Word != "") Say(Lay(p.Word, size), x, y, color);
            x += p.Width;
        }
    }

    private static float KeyWidth(string key, float size) => key is "<" or ">" ? size * .86f : key is "o" or "^" or "v" or "+r" or "+d" ? size * 1.18f : MathF.Max(size * 1.18f, Lay(key, size * .78f).Width + size * .62f);

    /// <summary>A key as a stamp: vermilion, a little worn, the letter in paper.</summary>
    public void Key(string key, float x, float y, float size, float strength)
    {
        float wide = KeyWidth(key, size), high = size * 1.18f;
        if (key is "<" or ">")
        {
            // A mouse with one button inked in.
            Hud.Panel(new(x + .3f, y + .4f, wide, high), new(new(0, 0, 0, .35f * strength), Radius: wide / 2));
            Hud.PushClip(new(key == "<" ? x : x + wide / 2, y, wide / 2, high * .46f)); Hud.Panel(new(x, y, wide, high), new(Vermilion with { W = strength }, Radius: wide / 2)); Hud.PopClip();
            Hud.Panel(new(x, y, wide, high), new(default, Paper with { W = .92f * strength }, size * .075f, wide / 2));
            Hud.Fill(new(x + wide / 2 - size * .035f, y, size * .07f, high * .46f), Paper with { W = .92f * strength });
            return;
        }
        if (key is "o" or "^" or "v")
        {
            // A stick from above: the ring that it moves in, and the head.
            float r = wide / 2, head = wide * (key == "v" ? .40f : .30f), up = key == "^" ? wide * .24f : 0; var ring = Paper with { W = .92f * strength };
            Hud.Panel(new(x + .3f, y + .4f, wide, wide), new(new(0, 0, 0, .35f * strength), Radius: r)); Hud.Panel(new(x, y, wide, wide), new(default, ring, size * .075f, r));
            Hud.Panel(new(x + r - head, y + r - head - up, head * 2, head * 2), new(Vermilion with { W = strength }, Radius: head)); return;
        }
        if (key is "+r" or "+d")
        {
            float arm = wide / 3; var pale = Paper with { W = .92f * strength }; var red = Vermilion with { W = strength };
            Hud.Fill(new(x + .4f, y + arm + .5f, wide, arm), new(0, 0, 0, .35f * strength)); Hud.Fill(new(x + arm + .4f, y + .5f, arm, wide), new(0, 0, 0, .35f * strength));
            Hud.Fill(new(x, y + arm, wide, arm), pale); Hud.Fill(new(x + arm, y, arm, arm), pale); Hud.Fill(new(x + arm, y + arm * 2, arm, arm), pale);
            Hud.Fill(key == "+r" ? new(x + arm * 2, y + arm, arm, arm) : new(x + arm, y + arm * 2, arm, arm), red); return;
        }
        Hud.Image(new(x - .4f, y - .2f, wide + 1.4f, high + 1.4f), Strokes.Stamp, tint: new(0, 0, 0, .4f * strength));
        Hud.Image(new(x, y, wide, high), Strokes.Stamp, tint: Vermilion with { W = strength });
        var letter = Lay(key, size * .78f);
        Hud.Text(letter, x + (wide - letter.Width) / 2, y + high / 2 - size * .78f * .74f, new(1, .96f, .88f, strength));
    }

    // ---------------------------------------------------------------- strokes and stains

    /// <summary>A soft darkness without an edge, to rest light words on.</summary>
    public void Pool(float x, float y, float wide, float high, float strength) => Hud.Image(new(x - wide, y - high, wide * 2, high * 2), Strokes.Soft, tint: new(.01f, .012f, .02f, strength));

    /// <summary>A stroke of the brush that is as long as what is left. Its end is always dry.</summary>
    public void Stroke(float x, float y, float wide, float high, float full, Vector4 color)
    {
        full = Math.Clamp(full, 0, 1); if (full <= .004f) return;
        const float Wet = .62f; var t = Strokes.Stroke; float tail = MathF.Min(wide * full, wide * .26f), body = wide * full - tail, share = body / (wide - wide * .26f);
        if (body > .5f) Hud.Image(new(x, y, body, high), t, new(0, 0, t.Width * Wet * share, t.Height), color);
        Hud.Image(new(x + body, y, tail, high), t, new(t.Width * (body > .5f ? Wet : 0), 0, t.Width * (body > .5f ? 1 - Wet : 1), t.Height), color);
    }

    public void Edges(Vector4 color) { if (color.W > .004f) Hud.Image(new(0, 0, Wide, High), Strokes.Edge, tint: color); }
    public void FromLeft(float wide, Vector4 color) => Hud.Image(new(0, 0, wide, High), Strokes.Wash, tint: color);
}

/// <summary>The few painted shapes behind the words, made once from numbers. All are white, and only how much they cover differs.</summary>
internal static class Strokes
{
    private static float Noise(float x, float y, uint seed) => SeededNoise.Value(new Vector2(x, y), seed);
    private static float Step(float a, float b, float at) { at = Math.Clamp((at - a) / (b - a), 0, 1); return at * at * (3 - 2 * at); }
    internal static UiTexture Paint(int wide, int high, Func<float, float, float> cover)
    {
        var all = new byte[wide * high * 4];
        for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) { int i = (y * wide + x) * 4; all[i] = all[i + 1] = all[i + 2] = 255; all[i + 3] = (byte)(Math.Clamp(cover((x + .5f) / wide, (y + .5f) / high), 0, 1) * 255 + SeededNoise.Hash(x, y) % 100 / 100f); }
        return new(wide, high, UiTextureFormat.Rgba, all);
    }

    /// <summary>One pull of a flat brush: a round start, bristles, and paper that shows through where it runs dry.</summary>
    public static readonly UiTexture Stroke = Paint(512, 48, (u, v) =>
    {
        float y = v * 2 - 1, wave = .09f * (Noise(u * 5, 0, 3) - .5f), half = .78f * MathF.Sqrt(Step(-.012f, .035f, u)) + .10f * (Noise(u * 9, y > 0 ? 4 : 7, 5) - .5f);
        float body = Step(half + .07f, half - .07f, MathF.Abs(y + wave)), hair = Noise(u * 5, v * 21, 11) * .65f + Noise(u * 14, v * 44, 12) * .35f, dry = Step(.58f, 1.02f, u);
        return body * Step(dry * 1.05f - .16f, dry * 1.05f + .05f, hair) * (.86f + .14f * hair);
    });
    public static readonly UiTexture Stamp = Paint(64, 64, (u, v) =>
    {
        float x = MathF.Abs(u * 2 - 1), y = MathF.Abs(v * 2 - 1), rough = (Noise(u * 11, v * 11, 21) - .5f) * .10f, edge = MathF.Pow(MathF.Pow(x, 7) + MathF.Pow(y, 7), 1 / 7f) + rough;
        return Step(1, .90f, edge) * (1 - .55f * Step(.78f, .95f, Noise(u * 17, v * 17, 22)));
    });
    /// <summary>A circle in one pull. It begins wet, and it does not quite close.</summary>
    public static readonly UiTexture Ring = Paint(192, 192, (u, v) =>
    {
        float x = u * 2 - 1, y = v * 2 - 1, far = MathF.Sqrt(x * x + y * y), turn = (MathF.Atan2(y, x) / MathF.Tau + 1.32f) % 1, wide = .085f * (.55f + .45f * MathF.Sin(turn * 5.2f + .4f)) * Step(1, .90f, turn) * Step(0, .02f, turn) + .012f, at = .82f + .05f * turn + .02f * MathF.Sin(turn * 9);
        return Step(wide + .022f, wide - .022f, MathF.Abs(far - at)) * (1 - .75f * Step(.45f, .7f, Noise(turn * 26, (far - at) * 60, 71)) * Step(.35f, .95f, turn)) * Step(.985f, .94f, turn);
    });
    /// <summary>A patch of ink with a worn edge.</summary>
    public static readonly UiTexture Night = Paint(264, 208, (u, v) =>
    {
        float x = MathF.Abs(u * 2 - 1), y = MathF.Abs(v * 2 - 1), rough = (Noise(u * 9, v * 7, 51) - .5f) * .10f + (Noise(u * 40, v * 30, 52) - .5f) * .05f;
        return Step(.98f, .90f, MathF.Pow(MathF.Pow(x, 9) + MathF.Pow(y, 9), 1 / 9f) + rough);
    });
    public static readonly UiTexture Dot = Paint(32, 32, (u, v) => { float x = u * 2 - 1, y = v * 2 - 1; return Step(.92f, .66f, MathF.Sqrt(x * x + y * y) + .22f * (Noise(u * 4, v * 4, 81) - .5f)); });
    /// <summary>What paper is made of: long fibres in all directions, bright and dark, and here and there a knot. Grey is nothing.</summary>
    public static readonly UiTexture Fibres = Fibre(1024, 512);
    private static UiTexture Fibre(int wide, int high)
    {
        var light = new float[wide * high]; var random = new Mantis.Core.SeededRandom(77);
        for (int k = 0; k < 1500; k++)
        {
            float x = random.Range(0, wide), y = random.Range(0, high), way = random.Range(0, MathF.Tau), bend = random.Range(-.03f, .03f), strong = random.Range(.10f, .5f) * (k % 5 == 0 ? -.8f : 1), l = random.Range(18, 90);
            for (float s = 0; s < l; s += .7f) { way += bend * .7f + random.Range(-.03f, .03f); x += MathF.Cos(way) * .7f; y += MathF.Sin(way) * .7f; int i = (int)x, j = (int)y; if (i < 1 || j < 1 || i >= wide - 1 || j >= high - 1) break; float a = strong * MathF.Sin(MathF.PI * s / l), fx = x - i, fy = y - j; void Add(int q, float v) { if (MathF.Abs(v) > MathF.Abs(light[q])) light[q] = v; } Add(j * wide + i, a * (1 - fx) * (1 - fy)); Add(j * wide + i + 1, a * fx * (1 - fy)); Add((j + 1) * wide + i, a * (1 - fx) * fy); Add((j + 1) * wide + i + 1, a * fx * fy); }
        }
        // Clouds in the pulp, two folds from the pocket, and the ring of a cup.
        var all = new byte[wide * high * 4];
        for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++)
        {
            int i = y * wide + x; float v = light[i] + .16f * (Noise(x / 60f, y / 60f, 91) + .5f * Noise(x / 17f, y / 17f, 92) - .75f); foreach (float fold in (float[])[.335f, .668f]) { float d = x - fold * wide - 3 * Noise(y / 90f, fold, 93); v += (d < 0 ? .10f : -.13f) * MathF.Exp(-MathF.Abs(d) / 2.4f); }
            float cup = MathF.Sqrt((x - 870f) * (x - 870f) + (y - 400f) * (y - 400f)) - 46 - 3 * Noise(x / 20f, y / 20f, 94); v -= .20f * MathF.Exp(-MathF.Abs(cup) / 1.6f) * Step(.25f, .7f, Noise(x / 25f, y / 25f, 95)) + (cup < 0 ? .03f : 0);
            byte tone = (byte)(v > 0 ? 255 : 40); all[i * 4] = tone; all[i * 4 + 1] = (byte)(v > 0 ? 246 : 24); all[i * 4 + 2] = (byte)(v > 0 ? 220 : 8); all[i * 4 + 3] = (byte)(Math.Clamp(MathF.Abs(v), 0, 1) * 255);
        }
        return new(wide, high, UiTextureFormat.Rgba, all);
    }
    public static readonly UiTexture Soft = Paint(96, 48, (u, v) => { float x = u * 2 - 1, y = v * 2 - 1; return Step(1, 0, MathF.Sqrt(x * x + y * y)); });
    /// <summary>What closes in from the edges when one is hurt.</summary>
    public static readonly UiTexture Edge = Paint(256, 144, (u, v) =>
    {
        float x = u * 2 - 1, y = v * 2 - 1, far = MathF.Pow(MathF.Pow(MathF.Abs(x), 2.6f) + MathF.Pow(MathF.Abs(y), 2.6f), 1 / 2.6f), run = Noise(u * 9, v * 7, 31) * .6f + Noise(u * 23, v * 17, 32) * .4f;
        return Step(.62f, 1.18f, far + (run - .5f) * .34f);
    });
    public static readonly UiTexture Wash = Paint(256, 64, (u, v) => Step(1, .15f, u + (Noise(u * 6, v * 3, 41) - .5f) * .12f));
}
