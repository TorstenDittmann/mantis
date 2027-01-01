using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The rope with a hundred knots. A wife tied it from stake to stake through the fog, so that her blind husband found the water by himself. Sixty knots are as hard as wood. At the sixtieth the rope has been cut and goes on with new hemp, tied with
/// the left hand, straight over a cleft with fir twigs laid across it. The old one goes on too, eight metres further to the left, behind the fog. Nothing says so. The hand finds it at the knot, the feet find it, because a path is trodden below the old rope and grass stands
/// below the new one, and the dog stops.
/// Facts: "astray.knots" how it ended: water; "knots.new" is "cut" once the wrong rope is gone, "knots.fell" is set for whoever went over the twigs.
/// </summary>
internal static class Knots
{
    private sealed class Night { public int Knot = -1, Fell = -1, Away = 9999, Pulled = -9999, Rings = -1; public float Fog, FogBefore; public bool Growled, Broken; }
    private static readonly ConditionalWeakTable<ProjectGame, Night> Games = []; private static Night Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);

    // ---------------------------------------------------------------- where it goes

    private static (float X, float Z)[] Smooth_((float X, float Z)[] p)
    {
        var all = new List<(float X, float Z)> { p[0] }; float left = Step;
        for (int i = 0; i + 1 < p.Length; i++)
        {
            var (a, b, c, d) = (p[Math.Max(0, i - 1)], p[i], p[i + 1], p[Math.Min(p.Length - 1, i + 2)]); static float C(float a, float b, float c, float d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            for (int k = 1; k <= 400; k++) { float x = C(a.X, b.X, c.X, d.X, k / 400f), z = C(a.Z, b.Z, c.Z, d.Z, k / 400f); var (lx, lz) = all[^1]; if ((x - lx) * (x - lx) + (z - lz) * (z - lz) >= left * left) all.Add((x, z)); }
        }
        return [.. all];
    }
    /// <summary>One knot stands at every fourth point, a stake at every twentieth.</summary>
    private const float Step = .2f; private const int Gap = 4, Post = 20, Join = 60 * Gap;
    private static readonly (float X, float Z)[] Old = [.. Smooth_([(-957, 547), (-946, 555), (-932, 552), (-918, 558), (-908, 552.5f), (-897, 549.5f), (-885, 552), (-878, 557)]).Take(100 * Gap + 1)];
    private static readonly (float X, float Z) From = Old[Join], On = (.86f, .51f); private static readonly (float X, float Z)[] New = [.. Enumerable.Range(0, 17 * 5).Select(i => (From.X + On.X * i * Step, From.Z + On.Z * i * Step))];
    /// <summary>The middle of the cleft, where the new rope hangs over it.</summary>
    private static readonly (float X, float Z) Cleft = (From.X + On.X * 7.6f, From.Z + On.Z * 7.6f); private const float Wide = 1.9f, Deep = 3.3f;
    private static (float U, float V) Local(float x, float z) { float dx = x - Cleft.X, dz = z - Cleft.Z; return (dx * On.X + dz * On.Z, -dx * On.Z + dz * On.X); }
    /// <summary>Straight walls along the way, and a slope at the right end where one walks out again.</summary>
    public static float Dig(float x, float z, float land)
    {
        var (u, v) = Local(x, z); if (u is > -3 and < 3 && v is > -4 and < 10) { float wide = Wide + .25f * SinCos(v * 1.7f).Sin, across = Math.Clamp((wide - MathF.Abs(u)) / .22f, 0, 1), end = v < 0 ? Math.Clamp((v + 3.6f) / .5f, 0, 1) : Math.Clamp((9.2f - v) / 6.4f, 0, 1); return land - Deep * across * end; }
        float sx = x - Spring.X, sz = z - Spring.Z, d = sx * sx + sz * sz; return d < 1.2f ? land - .30f * (1 - d / 1.2f) : land;
    }
    private static (float X, float Z) Spring => (Old[^1].X + 1.6f, Old[^1].Z + 1.5f);
    private static (int K, float Off) Nearest((float X, float Z)[] way, Vector3 p) { int best = 0; float off = 1e9f; for (int i = 0; i < way.Length; i++) { float dx = p.X - way[i].X, dz = p.Z - way[i].Z, d = dx * dx + dz * dz; if (d < off) (best, off) = (i, d); } return (best, MathF.Sqrt(off)); }
    private static float Coarse(Vector3 p) { float off = 1e9f; for (int i = 0; i < Old.Length; i += 10) { float dx = p.X - Old[i].X, dz = p.Z - Old[i].Z; off = MathF.Min(off, dx * dx + dz * dz); } return off; }
    private static bool Around(Vector3 p) => p.X is > -966 and < -866 && p.Z is > 538 and < 580;
    public static bool Open(Vector3 p) { if (!Around(p)) return false; if (Coarse(p) < 2.4f * 2.4f) return true; var (u, v) = Local(p.X, p.Z); return u is > -9 and < 5 && MathF.Abs(v) < 2 || MathF.Abs(u) < 3.4f && v is > -5 and < 11; }
    public static bool Bare(Vector3 p) { if (!Around(p)) return false; var (u, v) = Local(p.X, p.Z); return MathF.Abs(u) < 2.3f && v is > -3.8f and < 8 || Coarse(p) < 2.3f && Nearest(Old, p).Off < .55f; }
    public static IEnumerable<Pillar> Solids() { for (int i = 0; i < Old.Length; i += Post) yield return new(Ground.On(Stake(i)), .09f, 1.1f, Pillar.Post); yield return new(Ground.On(new(Old[^1].X - .2f, 0, Old[^1].Z + 1.7f)), .42f, .5f, Pillar.Post); }
    private static Vector3 Stake(int i) => new(Old[i].X, 0, Old[i].Z);
    private static float Hangs(int i) { float t = i % Post / (float)Post; return .96f - .15f * 4 * t * (1 - t); }
    /// <summary>Where the old rope goes on from here, a few stakes further.</summary>
    internal static Vector3 On_(Vector3 feet, int more)
    {
        // A little to the left of the rope, where one walks. On the rope itself the next stake would stand exactly in the way.
        int k = Math.Min(Nearest(Old, feet).K + more, Old.Length - 1); var (a, b) = (Old[Math.Max(0, k - 3)], Old[Math.Min(Old.Length - 1, k + 3)]); float x = b.X - a.X, z = b.Z - a.Z, l = MathF.Max(.01f, MathF.Sqrt(x * x + z * z)); return Rope(k) + new Vector3(z / l, 0, -x / l) * .7f;
    }
    internal static float Off(Vector3 feet) => Nearest(Old, feet).Off;
    private static Vector3 Rope(int i) => Ground.On(Stake(i)) + new Vector3(0, Hangs(i), 0);
    private static Vector3 Fresh(int i) { float t = Math.Clamp(i / 70f, 0, 1), y0 = Rope(Join).Y, y1 = Ground.Height(New[70].X, New[70].Z) + 1.0f; return new(New[i].X, Mix(y0, y1, t) - .34f * 4 * t * (1 - t), New[i].Z); }

    // ---------------------------------------------------------------- what happens

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var h = w.Hunter; if (!Around(h.Feet) && Far(h.Feet, Astray.Knots.To) > 30) { if (Games.TryGetValue(w, out _)) Games.Remove(w); return; }
        var n = Of(w); n.FogBefore = n.Fog; bool ended = w.Fact("astray.knots") != "", cut = w.Fact("knots.new") == "cut"; var (at, off) = Nearest(Old, h.Feet); float near = Math.Clamp((19 - off) / 13, 0, 1); n.Fog += ((ended ? .22f : 1) * near * near * (3 - 2 * near) - n.Fog) * .012f; n.Away++; if (n.Rings >= 0) n.Rings++; bool quiet = Tale.Quiet.Here(w);
        bool holds = off < 1.05f && h.Feet.Y > Ground.Height(Old[at].X, Old[at].Z) - 1; int knot = holds && !(at > Join && at < Join + 2 * Post) ? at / Gap : -1; if (knot >= 0 && n.Knot >= 0 && knot != n.Knot) w.Cue("rope", Rope(at), knot % 10 == 0 ? .30f : .14f); n.Knot = knot; if (w.Rival != null) return;
        var (u, v) = Local(h.Feet.X, h.Feet.Z); float along = u + 7.6f;
        // He has been behind you since the sixtieth knot and does not come one step further.
        if (!n.Growled && !cut && !ended && Far(h.Feet, new(From.X, 0, From.Z)) < 2.6f) { n.Growled = true; w.Cue("growl", w.Dog.Feet, .9f); }
        if (!cut && !ended && !quiet && !n.Broken && along is > 1.4f and < 5 && MathF.Abs(v) < 1.6f && w.Tick - n.Pulled > 60 * 40) { n.Pulled = (int)w.Tick; w.Cue("rope", h.Eyes, .9f); h.Shake = MathF.Max(h.Shake, .08f); w.Cue("bark", w.Dog.Feet, .8f); w.Tell("The rope pulls. Twice, as one pulls a child by the sleeve.", 260); }
        bool below = MathF.Abs(u) < 2.3f && v is > -3.8f and < 4 && Ground.Height(Old[Join].X, Old[Join].Z) - h.Feet.Y > 1.5f;
        if (!n.Broken && MathF.Abs(u) < Wide + .1f && v is > -3.4f and < 3.4f && (below || h.Leaping && MathF.Abs(u) < 1.2f)) { n.Broken = true; w.Cue("twig", h.Feet, 1); w.Cue("straw", h.Feet, 1); w.Cue("thud", h.Feet, .7f); w.Facts["knots.fell"] = "1"; }
        if (below) { if (n.Fell < 0) { h.Health = MathF.Max(1, h.Health - 24); h.Shake = .5f; w.Cue("gasp", h.Eyes, .8f); } n.Fell++; if (n.Fell == 150) w.Tell("Three hats lie here, one in the other.", 230); if (n.Fell == 430 && !cut && !ended) { w.Cue("rope", Fresh(38), 1); w.Tell("Above you a knot is tied.", 230); } } else if (n.Fell > 430 && Far(h.Feet, new(Cleft.X, 0, Cleft.Z)) > 45) (n.Fell, n.Broken, n.Growled) = (-1, false, false);
        if (n.Rings is 40 or 260) w.Cue(n.Rings == 40 ? "runner-bell" : "lone-bell", n.Rings == 40 ? Rope(Old.Length - 1) : new(Cleft.X, Ground.Height(From.X, From.Z) + 1, Cleft.Z), n.Rings == 40 ? .8f : .35f); if (n.Rings == 262 && !cut && !quiet) { w.Cue("whine", w.Dog.Feet, .6f); w.Tell("Far back in the fog a second bell answers. There is only one on the rope.", 300); }
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || !Around(w.Hunter.Feet)) yield break; var h = w.Hunter; bool cut = w.Fact("knots.new") == "cut", ended = w.Fact("astray.knots") != ""; var (at, off) = Nearest(Old, h.Feet); var (n, side) = Nearest(New, h.Feet); int end = Old.Length - 1;
        if (off < 1.6f && at < end - 8 && !(at > Join - 4 && at < Join + 2 * Post) && !ended) { int k = (at + Gap / 2) / Gap * Gap; yield return new("knots.old", Rope(k), "Feel the knot", g => { g.Cue("rope", Rope(k), .5f); g.Tell(k / Gap % 10 == 0 ? "Hard as wood, with a strip of paper in it. The tenth again." : k > Join ? "Hard as wood, and worn round by one hand." : "Hard as wood. The loop lies to the right.", 200); }) { Reach = 1.8f }; }
        if (!cut && side < 1.7f && h.Feet.Y > Ground.Height(From.X, From.Z) - 1)
        {
            int k = Math.Min(n + 3, 26); yield return new("knots.feel", Fresh(k), "Feel the knot", g => { g.Cue("rope", Fresh(k), .5f); g.Facts["knots.felt"] = "1"; g.Tell("Soft. It smells of hemp, and the loop lies to the left.", 260); }) { Reach = 1.8f };
            if (w.Fact("knots.felt") == "1") yield return new("knots.cut", Rope(Join) + new Vector3(0, .12f, 0), "Cut the new rope", g => { var t = Of(g); t.Away = 0; g.Facts["knots.new"] = "cut"; g.Cue("cut", Rope(Join), 1); g.Cue("whoosh", Fresh(20), .8f); g.Hunter.Shake = .1f; g.Cue("bark", g.Dog.Feet, .8f); g.Tell("It runs off into the fog, faster than a rope falls.", 260); }) { Reach = 2.4f };
        }
        if (!ended && at > end - 14) yield return new("knots.last", Rope(end), "Untie the last knot", g => { Of(g).Rings = 0; g.Facts["astray.knots"] = "water"; g.Charms++; g.Cue("rope", Rope(end), .6f); g.Cue("paper", Rope(end), .5f); g.Tell("“A hundred to the water, a hundred home. I have counted them for you.”\nA charm lies in the paper.", 460); }) { Reach = 2.2f };
        var spring = Ground.On(new(Spring.X, 0, Spring.Z)); if (Far(h.Feet, spring) < 2.6f) yield return new("knots.drink", spring + new Vector3(0, .25f, 0), "Drink", g => { g.Cue("water", spring, .7f); g.Hunter.Health = MathF.Min(100, g.Hunter.Health + 30); g.Once("So cold that the teeth hurt.", 180); }) { Reach = 2.4f };
    }

    // ---------------------------------------------------------------- for the eye

    private static readonly Look Grey = new("canvas", new Wear(.3f, 0) { Uneven = .9f, Both = true, Tint = new(.27f, .29f, .31f, .95f) }), Hemp = new("straw", new Wear(.1f, 0) { Uneven = .4f, Both = true, Tint = new(.88f, .76f, .46f, .92f) }), Wood = new("cedar", new Wear(.9f, .6f, .30f) { Uneven = 1, Tint = new(.40f, .38f, .42f, 1) }), Earth = new("loam", new Wear(.2f, 0) { Uneven = .8f, Tint = new(.50f, .42f, .46f, 1) }),
        Twig = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.055f, .125f, .075f, .92f) }), Stone = new("fieldstone", new Wear(.3f, .5f, .10f) { Uneven = 1, Tint = new(.70f, .72f, .82f, .8f) }, .9f, true), Moss = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.15f, .27f, .07f, .8f) }), Water_ = new("ash", default) { Plain = new(new(.03f, .06f, .08f, 1), 0, .28f) };
    private static float Dice(int k, uint row) => Maker.Dice(k, 7900 + row); private static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>Each shape has its own middle, or it is left out of the picture too early.</summary>
    private static Vector3 Part(int i) { var (x, z) = Old[(2 * i + 1) * Old.Length / 10]; return Ground.On(new(x, 0, z)); }
    private static readonly Lazy<Vector3> Over = new(() => new(Cleft.X, Ground.Height(From.X, From.Z), Cleft.Z)), Wet = new(() => Ground.On(new(Spring.X, 0, Spring.Z)));
    /// <summary>A thick round turn and a second one across it. The last end stands out, to the right on the old rope and to the left on the new one.</summary>
    private static void Knot(Maker m, Look look, Vector3 at, Vector3 on, int side, int k, Vector3 tone)
    {
        var right = Vector3.Normalize(Vector3.Cross(on, Vector3.UnitY)) * side; m.Stone(look, at, V(.085f, .105f, .085f), k, .25f, tone, 9); m.Tube(look, [at + right * .045f + V(0, .045f, 0) - on * .03f, at + right * .060f - on * .005f, at + right * .03f - V(0, .055f, 0) + on * .03f, at - right * .04f - V(0, .035f, 0) + on * .035f], _ => .020f, tone * 1.18f, 6, null, k, true);
        m.Tube(look, [at + right * .03f, at + right * .085f - V(0, .03f, 0), at + right * (.10f + .03f * Dice(k, 1)) - V(0, .11f, 0)], t => .015f * (1 + .3f * t), tone * .9f, 5, null, k + 3, true);
    }
    private static readonly House[] Olds = [.. Enumerable.Range(0, 5).Select(part => new House("knots-old" + part, (m, fine, _) =>
    {
        Few.Steps(m, fine);
        // From the cut to two stakes further it lies in the needles, and only its ends show.
        int from = part * Old.Length / 5 / Gap * Gap, to = part == 4 ? Old.Length - 1 : (part + 1) * Old.Length / 5 / Gap * Gap; var o = Part(part);
        for (int i = from; i < to; i += 2) { if (i >= Join + 2 && i < Join + 2 * Post) continue; m.Tube(Grey, [Rope(i) - o, Rope(Math.Min(to, i + 2)) - o], _ => .021f, Vector3.One * (.86f + .28f * Dice(i, 2)), 6, null, i); }
        for (int i = from; i < to; i += Gap) if (!(i > Join && i < Join + 2 * Post)) { var on = Vector3.Normalize(Rope(Math.Min(Old.Length - 1, i + 1)) - Rope(Math.Max(0, i - 1))); Knot(m, Grey, Rope(i) - o, on, 1, i, Vector3.One * (.95f + .3f * Dice(i, 3))); if (i / Gap % 10 == 0) for (int s = 0; s < 2; s++) { int q = i + s; var a = Rope(i) - o + on * (.05f + .05f * s); fine.Sheet(Looks.Paper, (u, v) => a + on * ((u - .5f) * .055f) + V(.03f * MathF.Sin(v * 5 + q), -.05f - .27f * v, .03f * MathF.Sin(v * 4 + q * 2)), 2, 6, on, (u, v) => new(u, v), (_, v) => new(V(.92f, .90f, .84f) * (1 - .25f * v), 1)); } }
        for (int i = from; i < to || i == Old.Length - 1; i += Post)
        {
            var foot = Ground.On(Stake(i)) - o; bool gone = i == Join + Post; var lean = V(.10f * (Dice(i, 4) - .5f), 0, .10f * (Dice(i, 5) - .5f)); if (gone) { m.Timber(Wood, foot + V(-.5f, .06f, .3f), foot + V(.6f, .08f, -.2f), .10f, .09f, Vector3.UnitY, null, .02f); continue; }
            m.Timber(Wood, foot - V(0, .4f, 0) - lean, foot + V(0, 1.12f + .12f * Dice(i, 6), 0) + lean, .125f, .11f, Vector3.UnitX, Vector3.One * (.9f + .3f * Dice(i, 7)), .025f); m.Lash(Grey, foot + V(0, .96f, 0) + lean * .8f, V(0, 1, 0), .082f, .020f, 3); m.Stone(Moss, foot + V(.02f, .02f, 0), V(.34f, .13f, .30f), i, .6f, V(.9f, 1, .8f), 9); if (Dice(i, 8) > .4f) m.Stone(Moss, foot + V(0, 1.13f + .12f * Dice(i, 6), 0) + lean, V(.16f, .07f, .15f), i, .5f, V(1.1f, 1.1f, .9f), 8);
        }
    }, 14) { Casts = 0b0011, Joined = 0 })];
    /// <summary>The new one, with its yellow ends, from the cut into nothing.</summary>
    private static readonly House Newer = new("knots-new", (m, _, _) => { var o = Over.Value; for (int i = 0; i < 70; i += 2) m.Tube(Hemp, [Fresh(i) - o, Fresh(i + 2) - o], _ => .021f, Vector3.One * (.92f + .16f * Dice(i, 9)), 6, null, i); for (int i = 0; i < 70; i += Gap) { var on = Vector3.Normalize(Fresh(i + 1) - Fresh(Math.Max(0, i - 1))); Knot(m, Hemp, Fresh(i) - o, on, -1, i + 500, Vector3.One * (.95f + .15f * Dice(i, 10))); } var end = Ground.On(new(New[70].X, 0, New[70].Z)) - o; m.Timber(Wood, end - V(0, .3f, 0), end + V(.04f, 1.12f, 0), .11f, .10f, Vector3.UnitX, V(1.6f, 1.3f, 1.0f), .015f); }, 16) { Casts = 0b0011, Joined = 0 };
    private static Vector3 In(float u, float v, float y) { float x = Cleft.X + On.X * u - On.Z * v, z = Cleft.Z + On.Z * u + On.X * v; return new Vector3(x, Mix(Ground.Height(Cleft.X - On.X * 2.8f, Cleft.Z - On.Z * 2.8f), Ground.Height(Cleft.X + On.X * 2.8f, Cleft.Z + On.Z * 2.8f), (u + 2.8f) / 5.6f) + y, z) - Over.Value; }
    /// <summary>The walls of the cleft: broad faces of earth and rock with roots over the edge, and what lies at the bottom.</summary>
    private static readonly House Walls = new("knots-cleft", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) m.Sheet(Earth, (u, v) => { float along = -3.7f + 10 * u, wide = Wide + .25f * MathF.Sin(along * 1.7f), low = along < 0 ? 1 : Math.Clamp((9.2f - along) / 6.4f, .02f, 1); return In(s * (wide + .10f - .34f * v + .20f * MathF.Sin(along * 2.3f + v * 5) * MathF.Sin(v * 3)), along, .06f - (Deep * low + .3f) * v); }, 18, 6, V(-s * On.X, 0, -s * On.Z), (u, v) => new(u * 10, v * 3), (u, v) => new(Vector3.Lerp(V(1.1f, .95f, .85f), V(.42f, .42f, .72f), v), 1));
        m.Sheet(Earth, (u, v) => In((u - .5f) * 4.2f, -3.65f + .3f * v, .05f - (Deep + .3f) * v), 6, 5, V(-On.Z, 0, On.X), (u, v) => new(u * 4, v * 3), (_, v) => new(Vector3.Lerp(V(1, .9f, .85f), V(.42f, .42f, .72f), v), 1));
        for (int i = 0; i < 9; i++) { int s = i % 2 * 2 - 1; float v = -3 + i * .95f; m.Stone(Stone, In(s * (Wide + .02f), v, -.55f - 1.6f * Dice(i, 11) * MathF.Min(1, (8 - v) / 6)), V(.7f + .5f * Dice(i, 12), .45f + .3f * Dice(i, 13), .5f), i, .6f, Vector3.Lerp(V(1, 1, 1), V(.6f, .65f, .95f), Dice(i, 14)), 11); m.Tube(Wood, [In(s * (Wide + .5f), v + .3f, .02f), In(s * (Wide - .05f), v + .2f, -.06f), In(s * (Wide - .32f), v, -.5f - .4f * Dice(i, 15)), In(s * (Wide - .20f), v - .2f, -1.0f - .5f * Dice(i, 16))], t => .05f * (1 - .75f * t), V(1.1f, .95f, .95f), 7, null, i, true); }
        for (int i = 0; i < 3; i++) { var at = In(-.4f, -1.3f, -Deep + .02f + .075f * i); m.Turned(Looks.Straw, at, [new(0, .17f), new(.06f, .155f), new(.30f - .01f * i, .02f), new(.30f - .01f * i, .012f), new(0, .13f)], Vector3.One * (.9f + .25f * i), 14); }
    }, 10) { Casts = 0b0011, Joined = 0 };
    /// <summary>Fir twigs laid from side to side, their cut ends white. One has to know what one looks at.</summary>
    private static readonly House Lid = new("knots-lid", (m, _, _) => Twigs(m, 0), 5) { Casts = 0b0011, Joined = 0 }, Broken = new("knots-lid-broken", (m, _, _) => Twigs(m, 1), 5) { Casts = 0b0011, Joined = 0 };
    private static void Twigs(Maker m, int broken)
    {
        for (int k = 0; k < 30; k++)
        {
            float v = -3.7f + 7.6f * ((k * 7) % 30) / 29f, turn = .5f * (Dice(k, 17) - .5f); bool hole = broken == 1 && MathF.Abs(v) < 1.7f; if (hole && k % 3 != 0) continue; int s = k % 2 * 2 - 1; float l = 2.7f + .5f * Dice(k, 18), sink = hole ? 2.6f : 0, lift = .05f + .012f * k % .10f;
            Vector3 At(float t) => In(s * (Wide + .55f - l * t), v + turn * l * t, lift + .06f * MathF.Sin(MathF.PI * t) - sink * t - .12f * t * t); m.Tube(Wood, [At(0), At(.5f), At(1)], t => .026f * (1 - .7f * t), V(1.1f, .9f, .85f), 5, null, k, true); m.Stone(Looks.Clean, At(0), V(.05f, .05f, .05f), k, .1f, V(1.5f, 1.35f, 1.1f), 6);
            foreach (int e in (int[])[-1, 1]) { var tone = Vector3.Lerp(V(1.5f, 1.35f, .9f), V(.8f, .95f, 1.4f), Dice(k * 2 + e, 19)); m.Sheet(Twig, (u, w) => { float t = .10f + .9f * u, tooth = u * 7.4f % 1, wide = .46f * MathF.Pow(1 - t, .55f) * (1 - .82f * tooth); var a = At(t); var b = In(s * (Wide + .55f - l * t - (.10f + .16f * (1 - tooth)) * w), v + turn * l * t + e * wide * w, lift + .06f * MathF.Sin(MathF.PI * t) - sink * t - .12f * t * t - .05f * w); return Vector3.Lerp(a, b, MathF.Min(1, w * 4)); }, 22, 2, Vector3.UnitY, (u, w) => new(u * 2, w * .4f), (u, w) => new(tone * (.8f + .45f * w), 1)); }
        }
    }
    /// <summary>The water: a round basin with flat stones, a ladle, and a seat for one with a hollow in it.</summary>
    private static readonly House Seat = new("knots-water", (m, fine, _) =>
    {
        var o = Wet.Value; var at = Ground.On(new(Spring.X, 0, Spring.Z)) - o; for (int i = 0; i < 9; i++) { float a = i * MathF.Tau / 9; var p = Ground.On(new(Spring.X + 1.02f * MathF.Sin(a), 0, Spring.Z + 1.02f * MathF.Cos(a))) - o; m.Stone(Stone, p + V(0, .05f, 0), V(.66f, .26f + .10f * Dice(i, 20), .46f), a, .5f, Vector3.Lerp(V(1.1f, 1.1f, 1.05f), V(.65f, 1.0f, .5f), Dice(i, 21)), 12); }
        m.Turned(Water_, at + V(0, .20f, 0), [new(0, 0), new(1.0f, 0), new(1.0f, .001f), new(0, .001f)], null, 24);
        var seat = Ground.On(new(Old[^1].X - .2f, 0, Old[^1].Z + 1.7f)) - o; m.Stone(Stone, seat + V(0, .16f, 0), V(1.0f, .56f, .74f), .4f, .35f, V(1.15f, 1.1f, 1.1f), 14); m.Stone(Moss, seat + V(-.36f, .30f, -.14f), V(.42f, .16f, .40f), 1, .6f, V(1, 1.05f, .85f), 10);
        Things.Put(m, at + V(-.55f, .30f, -.72f), .6f, Things.Ladle, 0); var bell = Rope(Old.Length - 1) - o; m.Turned(Looks.Iron, bell - V(0, .26f, 0), [new(0, .16f), new(.045f, .155f), new(.075f, .10f), new(.085f, .02f), new(.095f, 0), new(.080f, .005f), new(0, .08f)], V(1.6f, 1.35f, .9f), 14); m.Cord(Grey, .012f, bell, bell - V(0, .11f, 0));
    }, 4f) { Casts = 0b0011, Joined = 0 };

    public static IEnumerable<Action> Parts() { yield return () => { _ = (Over.Value, Wet.Value); foreach (var h in Olds.Take(3)) while (h.Ahead()) { } }; yield return () => { foreach (var h in (House[])[.. Olds.Skip(3), Newer, Seat]) while (h.Ahead()) { } }; yield return () => { foreach (var h in (House[])[Walls, Lid, Broken]) while (h.Ahead()) { } }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Far(canvas.Eye, Astray.Knots.To) > 130) return; Games.TryGetValue(w, out var n); bool cut = w.Fact("knots.new") == "cut"; float fog = n == null ? 0 : float.Lerp(n.FogBefore, n.Fog, canvas.Blend); var place = Matrix4x4.CreateTranslation(Over.Value);
        for (int i = 0; i < 5; i++) if (canvas.Sees(Part(i), 10, 48)) Olds[i].Draw(canvas, Matrix4x4.CreateTranslation(Part(i))); var cleft = Ground.On(new(From.X, 0, From.Z)); bool near = canvas.Sees(cleft + new Vector3(On.X, 0, On.Z) * 7, 11, 44); if (near) Walls.Draw(canvas, place); if (near) (n?.Broken == true || w.Fact("astray.knots") != "" && w.Fact("knots.fell") != "" ? Broken : Lid).Draw(canvas, place);
        // Cut, it is drawn away over the cleft, and gone within a second.
        float away = n == null ? 9 : (n.Away + canvas.Blend) / 60; if (near && (!cut || away < 1.1f)) Newer.Draw(canvas, cut ? Matrix4x4.CreateTranslation(new Vector3(On.X, 0, On.Z) * (away * away * 26) + new Vector3(0, -.5f * away, 0)) * place : place, moves: cut); if (canvas.Sees(Ground.On(new(Spring.X, 0, Spring.Z)), 3, 48)) Seat.Draw(canvas, Matrix4x4.CreateTranslation(Wet.Value));
        if (fog < .01f || canvas.Scene.Atmosphere is not { } air) return; float low = MathF.Max(Easing.Smooth((w.Hour - 4.9f) / .9f) * Easing.Smooth((9 - w.Hour) / 1.8f), Easing.Smooth((w.Hour - 15.8f) / 1.2f) * Easing.Smooth((19.2f - w.Hour) / .9f)); // While the sun is low the fog has its colour: rose and violet instead of the blue of the day.
        canvas.Scene.Atmosphere = air with { Density = float.Lerp(air.Density, .19f, fog), Height = float.Lerp(air.Height, canvas.Eye.Y + 1.5f, fog), Falloff = float.Lerp(air.Falloff, .16f, fog), Distance = float.Lerp(air.Distance, 70, fog), Albedo = Vector3.Lerp(air.Albedo, Vector3.Lerp(V(.44f, .66f, .92f), V(.72f, .69f, .84f), low), fog), Ambient = Vector3.Lerp(air.Ambient, air.Ambient * Vector3.Lerp(V(1.0f, 1.35f, 1.9f), V(1.25f, 1.2f, 1.5f), low), fog), SunIntensity = air.SunIntensity * (1 - .86f * fog), Clouds = fog > .8f ? null : air.Clouds };
    }

    /// <summary>For looks: "begin" at the first stake, "join" before the sixtieth knot, "over" two steps from the twigs, "cleft" in it, "end" at the water. With "free" the fog has gone.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Astray.Eager = true; string? where = words.FirstOrDefault(x => x is "begin" or "join" or "over" or "cleft" or "end"); if (where == null) return Astray.Stage(w, Astray.Knots, words); if (words.Contains("free")) w.Facts["astray.knots"] = "water"; else Of(w).Fog = Of(w).FogBefore = 1; if (where == "cleft") Of(w).Broken = true;
        var (a, b) = where switch { "begin" => (Old[2], Old[20]), "join" => (Old[Join - 13], Old[Join + 6]), "over" => (New[22], New[40]), "cleft" => (Flat2(0, 2.4f), Flat2(0, -1)), _ => (Old[^12], Old[^1]) }; var at = Ground.On(new Vector3(a.X, 0, a.Z)); if (where != "cleft") at = Ground.On(at + new Vector3(-(b.Z - a.Z), 0, b.X - a.X) * (.55f / MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z)))); return (at, Math.Atan2(-(b.X - at.X), -(b.Z - at.Z)));
    }
    private static (float X, float Z) Flat2(float u, float v) => (Cleft.X + On.X * u - On.Z * v, Cleft.Z + On.Z * u + On.X * v);
}
