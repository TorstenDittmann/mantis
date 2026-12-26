using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Words over the picture while somebody plays. What a man says stands there in plain letters. A wireless message is typed on a slip, the goal is a
/// line on a torn leaf, and what Dyer writes later is in his hand. Cold, wounds and the dark come in from the edges. All of it goes again.
/// </summary>
internal sealed class Overlay
{
    private static readonly Vector4 Bone = new(.95f, .92f, .85f, 1), Pale = new(.80f, .77f, .69f, 1), Lead = new(.10f, .095f, .10f, 1), Black = new(.012f, .013f, .016f, 1);
    private readonly Hud _hud = new(); private readonly Dictionary<(string, float, int, float), TextLayout> _words = [];
    private readonly UiTexture _slip = Slip(), _shade = Shade(), _arrows = Arrows(), _ring = Ring(); private readonly Dictionary<string, UiTexture> _rounds = [];

    /// <summary>Who speaks, as it stands before what they say. What has stolen a voice stands there with the name of the man, and what no man would know has no name.</summary>
    public static string Name(string who) => who switch { "book" or "diary" => "", "elder" => "", "whistle" => "", "radio" => "", "shoggoth" or "piping" or "echo" => "", _ => string.Join(' ', who.Replace("radio-", "").Replace("shed-", "").TrimEnd('-', '0', '1', '2', '3').Split('-').Select(w => w.Length == 0 ? w : w == "mctighe" ? "McTighe" : char.ToUpperInvariant(w[0]) + w[1..])) };

    private TextLayout Set(string text, float size, Typeface face, float wide, TextAlign align = TextAlign.Left)
    {
        text = text.Replace('\'', '\u2019'); var key = (text, size, face == Pages.Hand ? 1 : face == Pages.Typed ? 2 : face == Pages.Slant ? 3 : face == Pages.Quick ? 4 : 0, wide); if (_words.TryGetValue(key, out var ready)) return ready; if (_words.Count > 200) _words.Clear();
        return _words[key] = TextLayout.Create(text, new(face, size) { Color = Vector4.One, Align = align, LineHeight = 1.22f }, wide);
    }
    // Light letters on any picture: a soft shade around them, not a box.
    private void Bright(TextLayout words, float x, float y, Vector4 colour, int letters = int.MaxValue)
    {
        var under = new Vector4(0, 0, 0, colour.W * .42f); foreach (var (dx, dy) in ((float, float)[])[(-.22f, 0), (.22f, 0), (0, -.22f), (0, .30f), (.3f, .42f)]) _hud.Text(words, x + dx, y + dy, under, letters); _hud.Text(words, x, y, colour, letters);
    }

    /// <summary>Only a veil over the picture.</summary>
    public void Dim(Scene scene, float aspect, float dark) { _hud.Begin(aspect); if (dark > .004f) _hud.Fill(new(0, 0, _hud.Width, _hud.Height), Black with { W = dark }); _hud.AppendTo(scene); }

    /// <summary>Nothing but black, and after a moment what <see cref="Chapter.Meanwhile"/> says.</summary>
    /// <param name="waited">For how many seconds it has been black.</param>
    public void Wait(Scene scene, float aspect, string text, float waited)
    {
        _hud.Begin(aspect); float w = _hud.Width, h = _hud.Height; _hud.Fill(new(0, 0, w, h), Black);
        if (waited > .5f && text.Length > 0) { var words = Set(text, 7.2f, Pages.Slant, 200, TextAlign.Center); _hud.Text(words, (w - words.Width) / 2, h * .46f, Pale with { W = .9f * Math.Clamp((waited - .5f) / 1.2f, 0, 1) }); }
        _hud.AppendTo(scene);
    }

    public void Draw(Scene scene, float aspect, World world, Journey journey, in CameraPose pose, float dark, float blend)
    {
        _hud.Begin(aspect); float w = _hud.Width, h = _hud.Height; var all = new HudRect(0, 0, w, h);
        if (dark > .004f) _hud.Fill(all, Black with { W = dark });
        if (journey.Phase == Phase.Play) { if (dark < .5f) Point(journey, pose, w, h, blend, 1 - 2 * dark); Play(world, journey, w, h, blend); }
        _hud.AppendTo(scene);
    }

    private void Play(World world, Journey journey, float w, float h, float blend)
    {
        // The goal: a leaf torn from the book, held up for a moment.
        float shown = journey.Hints.Goal(blend); if (world.Goal is { } goal && shown > .01f)
        {
            float t = 1 - shown, slide = t * t * 9; var words = Set(journey.Hints.Clue.Words is { } where ? $"{goal.Text}{(char.IsPunctuation(goal.Text[^1]) ? " It must be" : ":")} {where}" : goal.Text, 6.6f, Pages.Hand, 98); float wide = words.Width + 20, tall = words.Height + 11; var on = new Vector4(1, 1, 1, shown);
            Leaf(new(7 - slide, 7, wide, tall), on); _hud.Text(words, 17 - slide, 12.6f, Lead with { W = shown * .92f }, (int)(journey.Hints.Written(blend) * 34));
        }
        if (world.Talk.Now is { } line && world.Settings.Subtitles) Said(line, (world.Talk.Since - 1 + blend) / 60, w, h);
        // What the hands can do: the key in a ring, as somebody would draw it.
        bool holds = world.Role is Examine or Compare or Kodak; float low = holds ? h * .44f : h * .60f; foreach (var cue in journey.Hints.Prompts.Lines)
        {
            float seen = cue.Was + (cue.On - cue.Was) * blend; if (seen < .01f) continue; var name = Set(Key(cue.Key, journey.Notes.Pad), 5, Pages.Typed, 80); var does = Set(cue.Text, 6.4f, Pages.Print, 150); float ring = Max(9.5f, name.Width + 6), whole = ring + 4 + does.Width, x = holds ? w * .07f : (w - whole) / 2;
            _hud.Image(new(x - 14, low - 5, whole + 28, 19), _shade, tint: new(1, 1, 1, .55f * seen)); _hud.Panel(new(x, low, ring, 9.5f), new(new(0, 0, 0, .28f * seen), Bone with { W = .85f * seen }, .42f, 4.75f)); Bright(name, x + (ring - name.Width) / 2, low + 1.75f, Bone with { W = seen }); Bright(does, x + ring + 4, low + .7f, Bone with { W = seen }); low += 13 * seen;
        }
        // Rounds, one by one, for as long as they matter.
        float arm = journey.Hints.Arm(blend); if (world.Role is Walk and not Elder && world.Arms.Now is { } held && arm > .01f)
        {
            var (inside, spare) = world.Arms.Rounds; float x = w - 9, y = h - 21; if (held.Holds > 0) { if (!_rounds.TryGetValue(held.Id, out var round)) _rounds[held.Id] = round = Round(held.Id); float wide = held.Id is "rifle" or "disturber" ? 3.2f : held.Id == "revolver" ? 3.8f : 6.4f; for (int i = 0; i < held.Holds; i++) _hud.Image(new(x - (wide + .4f) * (i + 1), y, wide, 12), round, tint: i < inside ? new(1, 1, 1, arm) : new(.25f, .25f, .27f, arm * .55f)); var more = Set($"{spare}", 5.4f, Pages.Hand, 40); Bright(more, x - (wide + .4f) * held.Holds - 5 - more.Width, y + 4, Pale with { W = arm }); }
        }
        if (world.Role is Walk) { float aim = .30f; _hud.Panel(new(w / 2 - aim, h / 2 - aim, 2 * aim, 2 * aim), new(Bone with { W = .55f }, new(0, 0, 0, .25f), .14f, aim)); }
    }

    // Where to go: a pencilled arrow with a soft light rim, or a ring round the thing itself. The button stands in the line under it.
    private void Point(Journey journey, in CameraPose pose, float w, float h, float blend, float shows)
    {
        float grown = journey.Hints.Marks.Grown(blend);
        foreach (var mark in journey.Hints.Marks.All)
        {
            float on = (mark.Was + (mark.On - mark.Was) * blend) * shows, ring = mark.Rung + (mark.Ring - mark.Rung) * blend; if (on < .01f) continue; var (at, turn) = Pointer.On(pose, w, h, Vector3.Lerp(mark.From, mark.At, blend));
            float size = (mark.Small ? 14 : 20) * grown; int frame = (int)MathF.Round((turn ?? PI / 2) / Tau * Turns) & (Turns - 1); if (turn == null) at.Y -= size * .3f * (1 - ring);
            if (ring < 1) _hud.Image(new(at.X - size / 2, at.Y - size / 2, size, size), _arrows, new HudRect(frame * Cell, 0, Cell, Cell), new(1, 1, 1, on * (1 - ring)));
            if (ring > 0) { float round = 21 * (1 + (grown - 1) * .5f); _hud.Image(new(at.X - round / 2, at.Y - round / 2, round, round), _ring, tint: new(1, 1, 1, on * ring)); }
            if (mark.Far < 15 || mark.Small || ring > .5f) continue; float far = mark.Far < 40 ? mark.Far : mark.Far < 300 ? MathF.Round(mark.Far / 5) * 5 : MathF.Round(mark.Far / 50) * 50; var words = Set(far < 1000 ? $"{far:0} m" : $"{far / 1000:0.0} km", 6.4f, Pages.Hand, 60);
            var under = turn is { } way ? at - new Vector2(Cos(way) * (words.Width / 2 + size * .5f), Sin(way) * size * .62f) : at - new Vector2(0, size * .3f + 5); float x = under.X - words.Width / 2, y = under.Y - words.Height / 2;
            for (int i = 0; i < 8; i++) { var (s, c) = SinCos(i * PI / 4); _hud.Text(words, x + c * .55f, y + s * .55f, new(.05f, .045f, .05f, on * .5f)); } _hud.Text(words, x, y, Bone with { W = on });
        }
    }

    private void Said(Line line, float since, float w, float h)
    {
        float left = line.Seconds - since, on = Math.Clamp(since * 9, 0, 1) * Math.Clamp(left * 6 + .35f, 0, 1); if (on < .01f || line.Text.Length == 0) return;
        if (line.Who.StartsWith("radio"))
        {
            // The operator types what he hears, letter by letter.
            var words = Set(line.Text, 5.3f, Pages.Typed, 150); var from = Set($"RECEIVED FROM  {Name(line.Who).ToUpperInvariant()}", 3.1f, Pages.Typed, 150); float wide = Max(words.Width, 86) + 26, tall = words.Height + 21, x = (w - wide) / 2, y = h - tall - 7 + (1 - Math.Clamp(since * 4, 0, 1)) * 8; int letters = (int)(since * Max(26, line.Text.Length / Max(.5f, line.Seconds * .72f)));
            Leaf(new(x, y, wide, tall), new(.96f, .93f, .84f, on)); _hud.Text(from, x + 13, y + 6.2f, new(.38f, .10f, .07f, on * .85f)); _hud.Fill(new(x + 12, y + 11.2f, wide - 24, .28f), new(.38f, .10f, .07f, on * .55f)); _hud.Text(words, x + 13, y + 13.6f, Lead with { W = on * .95f }, letters); return;
        }
        if (line.Who is "book" or "diary")
        {
            var words = Set(line.Text, 7.4f, line.Who == "book" ? Pages.Hand : Pages.Quick, w * .66f, TextAlign.Center); float y = h - 11 - words.Height, x = (w - w * .66f) / 2; _hud.Image(new((w - words.Width) / 2 - 30, y - 8, words.Width + 60, words.Height + 18), _shade, tint: new(1, 1, 1, on * .8f)); Bright(words, x, y, Bone with { W = on }, (int)(since * 36)); return;
        }
        if (line.Who is "elder")
        {
            // A thought that nobody speaks.
            var words = Set(line.Text, 7.6f, Pages.Slant, w * .6f, TextAlign.Center); float y = h - 13 - words.Height, slow = Math.Clamp(since * 1.6f, 0, 1) * Math.Clamp(left * 1.6f + .2f, 0, 1); _hud.Image(new((w - words.Width) / 2 - 30, y - 8, words.Width + 60, words.Height + 18), _shade, tint: new(1, 1, 1, slow * .6f)); Bright(words, w * .2f, y, new(.74f, .95f, .88f, slow)); return;
        }
        string who = Name(line.Who); var says = Set(line.Text, 6.9f, Pages.Print, w * .58f); var name = Set(who, 5.4f, Pages.Slant, 80); float all = says.Width + (who.Length > 0 ? name.Width + 4.5f : 0), at = (w - all) / 2, top = h - 12 - says.Height;
        _hud.Image(new(at - 26, top - 7, all + 52, says.Height + 15), _shade, tint: new(1, 1, 1, on * .55f)); if (who.Length > 0) { Bright(name, at, top + 1.35f, Pale with { W = on * .85f }); at += name.Width + 4.5f; } Bright(says, at, top, Bone with { W = on });
    }

    /// <summary>What a button is called on the device in use.</summary>
    public static string Key(string action, bool pad) => (action, pad) switch
    {
        ("interact", false) => "F", ("interact", true) => "Y", ("move", false) => "W A S D", ("move", true) => "left stick", ("look", false) => "mouse", ("look", true) => "right stick", ("fire", false) => "left button", ("fire", true) => "RT", ("aim", false) => "right button", ("aim", true) => "LT",
        ("jump", false) => "Space", ("jump", true) => "A", ("sprint", false) => "Shift", ("sprint", true) => "L3", ("crouch", false) => "C", ("crouch", true) => "B", ("more", false) => "Shift", ("more", true) => "RT", ("less", false) => "C", ("less", true) => "LT", ("back", false) => "S", ("back", true) => "stick back", ("forward", false) => "W", ("forward", true) => "stick forward", ("lean", false) => "A D", ("lean", true) => "left stick", ("reload", false) => "R", ("reload", true) => "X", ("use", false) => "X", ("use", true) => "down", ("vault", false) => "V", ("vault", true) => "up", ("prone", false) => "Z", ("prone", true) => "R3", _ => action,
    };

    // A torn leaf of any size: its corners stay as they are and the middle stretches.
    private void Leaf(HudRect at, Vector4 tint)
    {
        const float corner = 9, texel = 64; float[] xs = [at.X - 3, at.X - 3 + corner, at.X + at.Width + 3 - corner, at.X + at.Width + 3], ys = [at.Y - 3, at.Y - 3 + corner, at.Y + at.Height + 3 - corner, at.Y + at.Height + 3], us = [0, texel, _slip.Width - texel, _slip.Width], vs = [0, texel, _slip.Height - texel, _slip.Height];
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) _hud.Image(new(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]), _slip, new HudRect(us[i], vs[j], us[i + 1] - us[i], vs[j + 1] - vs[j]), tint);
    }

    // ---- Pictures that are made once

    private static UiTexture Make(int wide, int tall, Func<int, int, Vector4> colour) { var p = new byte[wide * tall * 4]; Parallel.For(0, tall, y => { for (int x = 0; x < wide; x++) { var c = Vector4.Clamp(colour(x, y), Vector4.Zero, Vector4.One) * 255; int i = (y * wide + x) * 4; (p[i], p[i + 1], p[i + 2], p[i + 3]) = ((byte)c.X, (byte)c.Y, (byte)c.Z, (byte)c.W); } }); return new(wide, tall, UiTextureFormat.Rgba, p); }
    private static float N(float x, float y) => Sheet.Noise(x, y);
    // Chalk and ink on any ground: a pale stroke that one sees in the dark, in a wide rim of ink that one sees on snow.
    private static Vector4 Drawn(float off, float half, float grain) { float line = Math.Clamp(half - off + .6f, 0, 1) * (.86f + .14f * grain), wet = Max(0, off - half - 5.5f), rim = Exp(-wet * wet / 14) * .9f, whole = line + rim * (1 - line); return whole < .004f ? default : new(Vector3.Lerp(new(.05f, .045f, .05f), new(.97f, .93f, .83f), line / whole), whole); }
    private const int Turns = 32, Cell = 128;
    private static float Off(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; return Vector2.Distance(p, a + ab * Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1)); }
    private static UiTexture Arrows() => Make(Turns * Cell, Cell, (x, y) =>
    {
        // The two strokes of a hand that points somewhere, with a second line where it went over them again.
        var (s, c) = SinCos(x / Cell * Tau / Turns); var q = new Vector2(x % Cell - Cell / 2 + .5f, y - Cell / 2 + .5f); var p = new Vector2(q.X * c + q.Y * s, -q.X * s + q.Y * c); p += new Vector2(N(p.X * .11f + 40, p.Y * .11f + 40) - .5f, N(p.X * .11f + 90, p.Y * .11f + 70) - .5f) * 3.4f;
        float off = Min(Min(Off(p, new(-12, -21), new(17, 1)), Off(p, new(18, -1), new(-11, 22))), Off(p, new(-6, -17), new(15, 3)) + .8f); return Drawn(off * 1.2f, 6, N(q.X * .5f + 50, q.Y * .5f + 50));
    });
    private static UiTexture Ring() => Make(128, 128, (x, y) =>
    {
        // A ring drawn in one go that does not quite meet its beginning.
        var p = new Vector2(x - 63.5f, y - 63.5f); float way = Atan2(p.Y, p.X), far = p.Length(), t = (way + PI) / Tau; float Turn(float k) => 44 + 5 * (t + k - .5f) + 2.2f * N(t * 5 + k * 9, 3 + k) + 1.5f * Sin(way * 2 + k);
        float off = Min(Abs(far - Turn(0)), t < .22f ? Abs(far - Turn(1)) : t > .9f ? Abs(far - Turn(-1)) + (1 - t) * 20 : 99); return Drawn(off, 3.6f, N(x * .4f, y * .4f));
    });
    private static UiTexture Slip() => Make(1024, 512, (x, y) =>
    {
        float In(float sx, float sy) { float tear = 24 + 5 * N(x * .018f, y * .018f) + 4 * N(x * .09f, y * .09f + 5) + 2.5f * N(x * .4f, y * .4f); return Min(Min(sx, 1024 - sx), Min(sy, 512 - sy)) - tear; }
        float edge = In(x, y), alpha = Math.Clamp(edge / 1.6f, 0, 1), under = Math.Clamp((In(x - 5, y - 8) + 15) / 22, 0, 1) * .42f; float grain = N(x * .5f, y * .09f) * .5f + N(x * .13f, y * .6f) * .5f, age = N(x * .008f, y * .01f), fold = Math.Clamp(1 - Abs(x - 512 - 6 * N(y * .02f, 1)) / 3, 0, 1); var paper = Vector3.Lerp(new(.80f, .74f, .61f), new(.91f, .86f, .75f), grain * .4f + age * .6f);
        paper *= .80f + .20f * Math.Clamp(edge / 16, 0, 1) - .10f * fold; paper = Vector3.Lerp(paper, new(.96f, .94f, .88f), Math.Clamp(1 - edge / 3.5f, 0, 1) * .7f); float whole = alpha + under * (1 - alpha); return whole < .003f ? default : new(paper * alpha / whole, whole);
    });
    private static UiTexture Shade() => Make(128, 64, (x, y) => { float u = Abs(x / 63.5f - 1), v = Abs(y / 31.5f - 1), a = 1 - Math.Clamp((u - .45f) / .55f, 0, 1), b = 1 - Math.Clamp((v - .15f) / .85f, 0, 1); a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); return new(0, 0, 0, a * b * .62f); });
    private static UiTexture Edge(Vector3 tone, float from, float to, float seed) => Make(320, 180, (x, y) => { float u = (x + .5f) / 160 - 1, v = (y + .5f) / 90 - 1, r = Sqrt(u * u * .8f + v * v * .9f) + (N(x * .035f, y * .035f + seed) - .5f) * .22f, a = Math.Clamp((r - from) / (to - from), 0, 1); return new(tone, a * a * (3 - 2 * a)); });
    private static UiTexture Frost()
    {
        // Needles of ice that grow inward from the rim and send out branches at sixty degrees.
        const int w = 960, h = 540; var ice = new float[w * h]; var random = new Random(11);
        void Grow(Vector2 at, float way, float length, float thick, int level)
        {
            for (float s = 0; s < length; s += 1.2f)
            {
                way += (random.NextSingle() - .5f) * .05f; at += new Vector2(Cos(way), Sin(way)) * 1.2f; float wide = thick * (1 - s / length) + .5f; int r = (int)wide + 1;
                for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) { int x = (int)at.X + i, y = (int)at.Y + j; if ((uint)x < w && (uint)y < h) { float c = Math.Clamp(wide + .4f - Sqrt(i * i + j * j), 0, 1) * (level == 0 ? .95f : level == 1 ? .75f : .5f); ref float p = ref ice[y * w + x]; p = Max(p, c); } }
                if (level < 3 && random.NextSingle() < .13f) Grow(at, way + (random.Next(2) == 0 ? 1 : -1) * PI / 3, (length - s) * (.22f + .30f * random.NextSingle()), thick * .62f, level + 1);
            }
        }
        for (int k = 0; k < 260; k++) { float t = random.NextSingle() * 2 * (w + h); var (at, way) = t < w ? (new Vector2(t, 0), PI / 2) : t < 2 * w ? (new(t - w, h), -PI / 2) : t < 2 * w + h ? (new(0, t - 2 * w), 0f) : (new Vector2(w, t - 2 * w - h), PI); float corner = Abs(at.X / w - .5f) + Abs(at.Y / h - .5f); Grow(at, way + (random.NextSingle() - .5f) * 1.5f, 40 + 150 * random.NextSingle() * corner, 1.7f, 0); }
        return Make(w, h, (x, y) => { float rim = Min(Min(x, w - x) * 1.1f, Min(y, h - y)) / h, haze = Math.Clamp(1 - rim / (.10f + .12f * N(x * .02f, y * .02f)), 0, 1); haze *= haze * (.55f + .35f * N(x * .3f, y * .3f)); return new(.86f, .93f, 1, Math.Clamp(ice[y * w + x] * .62f + haze * .75f, 0, .93f)); });
    }
    // What is in the weapon, 120 pixels high: a cartridge for a gun, a paper shell for the flares, and the thing itself when it is thrown.
    private static UiTexture Round(string kind)
    {
        int wide = kind switch { "rifle" or "disturber" => 32, "revolver" => 38, _ => 64 }; float mid = (wide - 1) / 2f; Vector3 brass = new(.86f, .66f, .30f), copper = new(.78f, .42f, .26f), lead = new(.46f, .47f, .50f), red = new(.62f, .13f, .09f), paper = new(.72f, .56f, .38f), glass = new(.20f, .34f, .24f), tin = new(.50f, .47f, .40f);
        float Dome(float y, float top, float high, float half) => half * Sqrt(Math.Clamp(1 - (top + high - y) * (top + high - y) / (high * high), 0, 1));
        (float Half, Vector3 Tone) Shape(int x, float y) => kind switch
        {
            "revolver" => y < 38 ? (0, lead) : y < 60 ? (Dome(y, 38, 22, 13), lead) : y < 110 ? (14.5f, brass) : y < 113 ? (12.5f, brass) : (16.5f, brass),
            "flare" => y < 22 ? (0, red) : y < 26 ? (20 + (y - 22), paper) : y < 88 ? (24, y is > 40 and < 44 ? paper : red) : y < 112 ? (25, brass) : (29, brass),
            "dynamite" => y < 26 ? (Abs(x - mid - 5 * Sin(y * .16f)) < 2 ? 32 : 0, tin * .5f) : (15, y is > 60 and < 74 ? paper : red),
            "bottle" => y < 22 ? (7 + 3 * Sin(y * .5f), paper) : y < 48 ? (8, glass) : y < 64 ? (8 + (y - 48) * .95f, glass) : (23, y is > 78 and < 102 ? paper : glass),
            "lamp" => y < 18 ? (Abs(Abs(x - mid) - 16 * Sqrt(Math.Clamp(1 - (18 - y) * (18 - y) / 324, 0, 1))) < 2 ? 32 : 0, tin) : y < 34 ? (10 + (y - 18) * .6f, tin) : y < 78 ? (17 + 5 * Sin((y - 34) / 44 * PI), new(1, .72f, .36f)) : y < 84 ? (18, tin) : (25, tin),
            // A copper nose, a brass case with a neck, a rim.
            _ => y < 34 ? (6.5f * Sqrt(Math.Clamp(1 - (34 - y) * (34 - y) / 1160f, 0, 1)), copper) : y < 42 ? (6.6f, y < 40 ? copper : brass) : y < 50 ? (6.6f + (y - 42) * .55f, brass) : y < 110 ? (11, brass) : y < 113 ? (9, brass) : (11.5f, brass),
        };
        return Make(wide, 120, (x, y) =>
        {
            var (half, tone) = Shape(x, y); if (half <= 0 || y > 118) return default; float u = (x - mid) / Max(half, .1f), a = Math.Clamp(half + .5f - Abs(x - mid), 0, 1); float light = .30f + .75f * Exp(-(u + .35f) * (u + .35f) * 7) + .18f * Exp(-(u - .7f) * (u - .7f) * 18); return new(tone * light, a);
        });
    }
}
