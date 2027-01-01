using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What the street of Momiji shows of the house to let. Three contracts have ended, and now something in the town looks out of paper. Whoever has cloth hangs it behind the bars, the others have pasted new squares over every hole,
/// nobody stands about in the street, and whoever has to pass the way to that house goes over to the other side. When it is over the cloths lie folded on the sills. How much it helped depends on what was done with the six doors:
/// where they were cut there are holes in the paper of the street, and people still hurry past. Where all six were pasted somebody sits before the house in the evening and looks at nothing.
/// </summary>
internal static class Pasted
{
    private static bool Free(ProjectGame w) => Lane.Free(w) && !Tale.Quiet.Here(w);
    /// <summary>Whether the town is afraid of it. The great ape comes first: while his arrow is in the gate nobody thinks of paper.</summary>
    public static bool Fears(ProjectGame w) => Tale.Echo.Ended(w) >= 3 && !Yokai.PaperEyes.Over(w) && !Marked.Fears(w) && w.Fact("parade.end") == "";
    private static int Cuts(ProjectGame w) => w.Fact("let.leaves").Count(c => c == 'c');
    /// <summary>They go past it as fast as before if the eyes were only cut out.</summary>
    private static bool Hurries(ProjectGame w) => Fears(w) || Answers.How(w, "let") != "" && Cuts(w) >= 4;
    private static bool Sits(ProjectGame w) => Answers.How(w, "let") != "" && w.Fact("let.leaves") == "pppppp" && Free(w) && w.Hour is > 16.6f and < 20.6f && !w.Wetted;
    private static float Dice(int k) => Maker.Dice(k, 7340);

    // ---------------------------------------------------------------- what is at the windows

    private const float Ken = Townhouse.Ken, Low = .70f, High = 2.13f;
    /// <summary>A cloth behind the bars, on two nails. It is never as wide as the window, and one corner has come down.</summary>
    private static House Cloth(string id, Look look, Vector3 tint, int seed) => new("pasted-cloth-" + id, (m, _, _) =>
    {
        float a = .10f + .08f * Dice(seed), b = Ken - .10f - .10f * Dice(seed + 1), drop = .10f + .16f * Dice(seed + 2); bool left = Dice(seed + 3) > .5f;
        m.Sheet(look, (u, v) => { float side = left ? 1 - u : u, top = High - .02f - drop * Pow(side, 3) - .05f * Sin(u * PI); return new(float.Lerp(a, b, u) + .012f * Sin(v * 7 + seed), float.Lerp(top, Low + .03f + .10f * Dice(seed + 4) * (1 - u), v), .062f + .022f * Sin(u * (17 + 3 * seed) + v * 1.5f) * (.3f + .7f * v)); }, m.Coarse ? 9 : 26, m.Coarse ? 4 : 10, Vector3.UnitZ, (u, v) => new(u * 1.6f, v * 1.4f), (u, v) => new(tint * (1 - .28f * Exp(-Pow((v - .5f) * 30, 2))), 1));
        // A patch, because nobody gives away a good one.
        if (seed % 2 == 0) m.Flat(Looks.Hemp, new(.62f + .3f * Dice(seed + 5), 1.05f + .3f * Dice(seed + 6), .094f), new(.30f, .02f, 0), new(-.02f, .27f, 0), Vector3.UnitZ, tint * 1.7f);
    }, 1.2f) { Plain = 22, Throws = false };
    private static readonly House[] Cloths = [Cloth("blue", Looks.Indigo, new(1.5f), 2), Cloth("sack", Looks.Hemp, new(.60f, .46f, .31f), 5), Cloth("dark", Looks.Hemp, new(.27f, .25f, .31f), 8)];
    /// <summary>New paper on old: whiter than what it covers, and the paste has pulled it crooked.</summary>
    private static void Patch(Maker m, float x, float y, float size, float turn) { var (s, c) = SinCos(turn); m.Flat(Looks.Sheet, new(x - size / 2, y - size / 2, .040f), new Vector3(c, s, 0) * size, new Vector3(-s, c, 0) * size * 1.08f, Vector3.UnitZ, new(1.75f, 1.72f, 1.62f)); }
    private static readonly House[] Squares = [.. Enumerable.Range(0, 2).Select(k => new House("pasted-squares-" + k, (m, _, _) => { for (int i = 0; i < 7; i++) Patch(m, .24f + (i * .618f + k * .3f) % 1 * (Ken - .48f), .90f + Dice(i + 20 + k * 9) * 1.05f, .17f + .10f * Dice(i + 40 + k), .5f * (Dice(i + 60 + k) - .5f)); }, 1.2f) { Plain = 22, Throws = false })];
    /// <summary>A hole as a finger makes it, and then a fist: dark, with what is left of the paper hanging from its lower edge.</summary>
    private static readonly House[] Holes = [.. Enumerable.Range(0, 2).Select(k => new House("pasted-holes-" + k, (m, _, _) =>
    {
        for (int i = 0; i < 3; i++)
        {
            float x = .34f + (i * .41f + k * .27f) % 1 * (Ken - .68f), y = 1.05f + Dice(i + 80 + k * 5) * .8f, r = .075f + .055f * Dice(i + 90 + k); int own = i + k * 3; float Edge(float a) => r * (1 + .28f * Sin(a * 3 + own) + .16f * Sin(a * 7 + own * 2));
            m.Sheet(Looks.Black, (u, v) => new(x + Cos(u * Tau) * Edge(u * Tau) * v, y + Sin(u * Tau) * Edge(u * Tau) * 1.25f * v, .039f), 16, 2, Vector3.UnitZ, (u, v) => new(u, v)); m.Sheet(Looks.Sheet, (u, v) => new(x + (u - .5f) * r * 1.5f * (1 - .7f * v), y - r * .8f - v * r * 1.3f, .044f + .035f * Sin(v * PI)), 4, 4, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(1.25f, 1.2f, 1.08f, 1));
        }
    }, 1.2f) { Plain = 22, Throws = false })];
    /// <summary>What has come down lies on the sill, folded three times.</summary>
    private static readonly House Folded = new("pasted-folded", (m, _, _) => { for (int i = 0; i < 3; i++) m.Box(i == 1 ? Looks.Hemp : Looks.Indigo, new(.44f - .02f * i, .038f, .15f), Matrix4x4.CreateRotationY(.10f * (i - 1)) * Matrix4x4.CreateTranslation(.42f, .765f + i * .040f, .225f), i == 1 ? new(.60f, .46f, .31f) : new(1.5f), .012f); }, 1) { Plain = 16 };
    private static readonly House Bench = new("pasted-bench", (m, _, _) => { m.Timber(Looks.Cedar, new(-.75f, .41f, 0), new(.75f, .41f, 0), .34f, .05f, Vector3.UnitY, new(.95f, .80f, .64f), .005f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .55f, -.05f, 0), new(s * .55f, .39f, 0), .28f, .05f, Vector3.UnitX, new(.8f, .66f, .52f), .005f); }, 1) { Plain = 20 };
    private static readonly House Lamp = new("pasted-lamp", (m, _, _) => Dress.Lantern(m, default, .13f, Looks.Lit), .6f);

    private static readonly Lazy<(int House, int Number, Vector3 Middle, Matrix4x4 At)[]> Windows = new(() => [.. Momiji.Windows.Select((b, i) => (b.House, i, Vector3.Transform(new(Ken / 2, 1.4f, .1f), b.At), b.At))]);
    private static void Fronts(Canvas canvas, ProjectGame w)
    {
        bool fears = Fears(w); int cuts = Cuts(w); string how = Answers.How(w, "let"); if (!fears && how == "") return;
        List<Instance>[] cloths = [[], [], []], squares = [[], []], holes = [[], []]; List<Instance> folded = [];
        foreach (var (_, i, middle, at) in Windows.Value)
        {
            if (!canvas.Sees(middle, 2, 130)) continue; var here = new Instance(at, Vector4.One);
            if (fears) { if (i % 3 != 2) cloths[i * 7 % 3].Add(here); else squares[i / 3 % 2].Add(here); continue; }
            if (i % 3 == 2) squares[i / 3 % 2].Add(here); else if (i % 2 == 0) folded.Add(here); if (i % 3 != 2 && Dice(i + 120) * 6 < cuts) holes[i % 2].Add(here);
        }
        for (int k = 0; k < 3; k++) Cloths[k].Many(canvas, [.. cloths[k]], "hang"); for (int k = 0; k < 2; k++) { Squares[k].Many(canvas, [.. squares[k]], "stick"); Holes[k].Many(canvas, [.. holes[k]], "gape"); } Folded.Many(canvas, [.. folded], "lie");
    }

    // ---------------------------------------------------------------- who has to go past

    /// <summary>Two from the northern side, whose straight way leads over the mouth of that path. They cross the street before it, and cross back behind it.</summary>
    private readonly record struct Goer(string Who, int From, int To, float Pace, float Round, float Since);
    private static readonly Goer[] Goers = [new("aunt/hurries", 14, 13, 1.55f, 118, 0), new("carter/hurries", 15, 11, 1.7f, 164, 55)];
    private static readonly Dictionary<Goer, (Vector3[] Way, float Long)> Ways = [];
    private static (Vector3[] Way, float Long) Way(Goer g)
    {
        lock (Ways)
        {
            if (Ways.TryGetValue(g, out var was)) return was; (Vector3 In, Vector3 At, Vector3 Out, float S) Door(int house) { var (_, at, out_) = Momiji.Doors.First(d => d.House == house); return (at - out_ * 1.1f, at, at + out_ * 1.25f, Momiji.Numbers(at).X); }
            var a = Door(g.From); var b = Door(g.To); float side = g.From == 14 ? 1.25f : .95f; Vector3[] way = [a.In, a.At, a.Out, Momiji.On(MathF.Max(a.S + .8f, 28.2f), -.9f), Momiji.On(30.3f, side), Momiji.On(35.2f, side), Momiji.On(MathF.Min(b.S - .6f, 37.4f), -.9f), b.Out, b.At, b.In]; if (a.S < 25) way = [.. way[..3], Momiji.On(a.S + 3, -.9f), .. way[3..]];
            float all = 0; for (int i = 1; i < way.Length; i++) all += Exact.Far(way[i], way[i - 1]); return Ways[g] = (way, all);
        }
    }
    /// <summary>How many metres of the way lie behind somebody, and whether it is the way back. Nothing while they are in a house.</summary>
    private static (float Gone, bool Back)? Gone(ProjectGame w, Goer g, float blend = 0)
    {
        if (!Hurries(w) || !Free(w) || w.Hour is < 7.4f or > 17.3f) return null; float all = Way(g).Long, t = ((w.Hour - 7.4f) * 150 + blend / 60 + g.Since) % g.Round, goes = all / g.Pace; if (t < goes) return (t * g.Pace, false); t -= g.Round / 2; return t >= 0 && t < goes ? (all - t * g.Pace, true) : null;
    }
    private static Vector3 Place(Goer g, float gone) { var (way, all) = Way(g); gone = Math.Clamp(gone, 0, all); for (int i = 1; i < way.Length; i++) { float l = Exact.Far(way[i], way[i - 1]); if (gone <= l || i == way.Length - 1) return Ground.On(Vector3.Lerp(way[i - 1], way[i], Math.Clamp(gone / l, 0, 1))); gone -= l; } return way[^1]; }
    /// <summary>How far a door stands open because one of them goes through it.</summary>
    public static float Width(ProjectGame w, int house) { foreach (var g in Goers) if ((g.From == house || g.To == house) && Gone(w, g) is var (gone, _) && (g.From == house ? gone : Way(g).Long - gone) < 2.6f) return .62f; return 0; }

    private static void Passes(Canvas canvas, ProjectGame w)
    {
        foreach (var g in Goers)
        {
            if (Gone(w, g, canvas.Blend) is not var (gone, back)) continue; var feet = Place(g, gone); if (!canvas.Sees(feet, 3, 120)) continue; float s = back ? -1 : 1; var to = (Place(g, gone + .6f * s) - Place(g, gone - .6f * s)) with { Y = 0 }; if (to.Length() < .01f) continue; var ahead = Vector3.Normalize(to);
            var off = (feet - w.Hunter.Feet) with { Y = 0 }; float near = off.Length(), ends = MathF.Min(gone, Way(g).Long - gone); if (near is < 1.5f and > .01f && ends > 3) { var side = Exact.Right(ahead) * (Vector3.Dot(off, Exact.Right(ahead)) >= 0 ? 1 : -1); feet = Ground.On(feet + side * Sqrt(Max(0, 1.5f * 1.5f - near * near)) * .8f); }
            // At the mouth of the path a sleeve goes up beside the face, on the side where that house is.
            float beside = Momiji.Numbers(feet).X, hides = Math.Clamp((3.6f - Abs(beside - 32.8f)) / .8f, 0, 1); hides = hides * hides * (3 - 2 * hides); bool left = Vector3.Dot(Exact.Right(ahead), Momiji.On(33, -5) - Momiji.On(33, 0)) < 0; float m = left ? 1 : -1;
            People.Draw(canvas, new(g.Who, feet, ahead, near < 4 && hides < .1f ? canvas.Eye : feet + ahead * 3 + new Vector3(0, .5f, 0), Speed: g.Pace, Lean: .15f, Bow: .06f + .10f * hides, Idles: false, Stance: hides < .01f ? null : q => q.Part(hides, b => b.Arm(left, new(m * .165f, 1.385f, .115f), new(-m * .25f, .95f, .12f), new(-m * .95f, -.2f, -.1f), .05f, new(m, -.3f, .2f)))));
        }
    }

    private static void Before(Canvas canvas, ProjectGame w)
    {
        if (Answers.How(w, "let") == "" || w.Fact("let.leaves") != "pppppp") return; var home = Yokai.PaperHouse.Home; var at = Ground.On(home.On(-2.1f, 0, 4.25f)); if (!canvas.Sees(at, 3, 120)) return; var turn = Matrix4x4.CreateRotationY(home.Turn); var place = turn * Matrix4x4.CreateTranslation(at); Bench.Draw(canvas, place); if (!Sits(w)) return;
        var out_ = Vector3.TransformNormal(Vector3.UnitZ, turn); float near = Vector3.Distance(canvas.Eye, at); People.Draw(canvas, new("gonta/sits", at + new Vector3(0, .435f, 0), out_, near < 3.4f ? canvas.Eye : at + out_ * 6 + new Vector3(2 * Sin(canvas.Time * .17f), 1.6f + .5f * Sin(canvas.Time * .11f), 0), true, Does: Work.Edge, Idles: false));
        float glow = Homestead.Glow(canvas); var lamp = Vector3.Transform(new(.58f, .45f, .02f), place); Lamp.Draw(canvas, Matrix4x4.CreateTranslation(lamp + new Vector3(0, .02f, 0)), RenderPass.Color, light: glow * .8f); if (w.Hour > 17) canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .22f, 0) + out_ * .12f, new Vector3(1, .56f, .24f) * .34f * Math.Clamp(glow * 1.6f, .3f, 1), 7, near < 10) with { Scatter = .2f, Falloff = 1.3f });
    }

    public static IEnumerable<Action> Parts()
    {
        foreach (var thing in (House[])[.. Cloths, .. Squares, .. Holes, Folded, Bench, Lamp]) yield return () => { while (thing.Ahead()) { } }; yield return () => _ = Windows.Value;
        foreach (var part in People.Ahead(("aunt", default, false), ("carter", default, false), ("gonta", default, true))) yield return part;
    }
    public static void Draw(Canvas canvas, ProjectGame w) { if (w.Fact("parade.end") != "") return; Fronts(canvas, w); Passes(canvas, w); Before(canvas, w); }

    /// <summary>pasted, pasted:cut, pasted:shut and pasted:played: in the street with the mouth of the path before one. With :house one stands before the house to let.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        (w.Facts["hunt.ape"], w.Facts["hunt.wake"], w.Facts["hunt.home"], w.Facts["hunt.mill"], w.Facts["mill.night"], w.Facts["hunt.lantern"], w.Facts["walker"]) = ("killed", "none", "none", "killed", "over", "killed", "passed");
        if (words.Contains("cut")) (w.Facts["hunt.let"], w.Facts["let.leaves"]) = ("killed", "cccccc"); else if (words.Contains("shut")) (w.Facts["hunt.let"], w.Facts["let.leaves"]) = ("bound", "pppppp"); else if (words.Contains("played")) w.Facts["hunt.let"] = "settled";
        bool house = words.Contains("house"); var at = house ? Ground.On(Yokai.PaperHouse.On(-1.2f, 0, 11)) : Momiji.On(words.Contains("near") ? 41.5f : 48, .4f); var to = (house ? Yokai.PaperHouse.On(-1.2f, 0, 0) : Momiji.On(30, -.9f)) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
