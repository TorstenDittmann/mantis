using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// Below the slope on the inland road: a spring whose bamboo spout somebody has knocked over, and around it everything lies flat, in lanes as wide as a barrel. The old spout knocked on its stone day and night,
/// and as long as it knocked, something lay round the spring and listened. It says so nowhere. One can put the spout together again, and each step of it makes a noise.
/// </summary>
internal static class NozuchiPlace
{
    private static Vector3 Middle => Nozuchi.Middle; private static float Dice(int k, uint salt = 0) => Maker.Dice(k, 7300 + salt);
    private static Vector3 L(float x, float z, float up = 0) => new(x - Middle.X, Ground.Height(x, z) - Middle.Y + up, z - Middle.Z); private static Vector3 L(Vector3 p, float up = 0) => L(p.X, p.Z, up);
    private static readonly Vector3 Spring = Nozuchi.Spring, Rock = Nozuchi.Rock;

    /// <summary>How far a point is from the nearest lane.</summary>
    private static float Off(Vector3 p) { float best = 99; foreach (var lane in Nozuchi.Lanes) for (int i = 0; i + 1 < lane.Length; i++) { Vector3 a = lane[i], d = Exact.Flat(lane[i + 1] - a); float t = Math.Clamp(Exact.Dot(Exact.Flat(p - a), d) / Exact.Dot(d, d), 0, 1); best = Math.Min(best, Exact.Far(p, a + Exact.Scale(d, t))); } return best; }
    private static bool Around(Vector3 p) => p.X is > -745 and < -680 && p.Z is > 522 and < 604;
    /// <summary>Where no tree stands: it has broken them all.</summary>
    public static bool Open(Vector3 p) => Around(p) && (Off(p) < 1.9f || Exact.Far(p, Spring) < 3.6f || Exact.Far(p, Rock) < 2.8f);
    public static bool Bare(Vector3 p) => Around(p) && (Off(p) < .85f || Exact.Far(p, Spring) < 2.0f || Exact.Far(p, Rock) < 1.9f);
    public static void Solids(Plan plan) { plan.Post(Rock, Nozuchi.Broad, 2.3f); plan.Post(Spring + new Vector3(0, 0, -.45f), .30f, .5f); }

    // ---------------------------------------------------------------- what the hands do

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Nozuchi.Of(w); string spout = w.Fact("nozuchi.spout"), end = w.Fact("nozuchi"); var me = w.Hunter.Feet; if (Exact.Far(me, Middle) > 60) yield break; var brow = n.Spine[0];
        if (n.Brow && end == "" && w.Charms > 0) yield return new("nozuchi.paper", brow, "Lay the paper on its brow", g => { g.Charms--; g.Cue("paper", brow, .3f); Nozuchi.Of(g).Bind(); }) { Reach = 2.1f, Fights = true };
        if (spout == "") yield return new("nozuchi.tube", Nozuchi.Tube + new Vector3(0, .1f, 0), "Pick up the bamboo", g => { g.Facts["nozuchi.spout"] = "held"; g.Cue("wood", Nozuchi.Tube, .7f); }) { Reach = 2.4f, Fights = true };
        var axle = Spring + new Vector3(0, .55f, 0);
        if (spout == "held") yield return new("nozuchi.set", axle, "Set the bamboo on its pin", g => { g.Facts["nozuchi.spout"] = "set"; Nozuchi.Of(g).Lifted = g.Tick; g.Cue("wood", axle, .9f); }) { Reach = 2.4f, Fights = true };
        // Three stones lie in the gutter's bed, and each one is heard.
        if (spout is ("set" or "two" or "one") && w.Tick - n.Lifted is > 80 or < 0) yield return new("nozuchi." + spout, axle + new Vector3(-.2f, .35f, -.8f), "Lift a stone out of the water", g => { Nozuchi.Of(g).Lifted = g.Tick; g.Facts["nozuchi.spout"] = spout switch { "set" => "two", "two" => "one", _ => "runs" }; g.Cue("stone", axle, 1); g.Cue("splash", axle, .6f); }) { Reach = 2.9f, Fights = true };
        if (spout == "" && w.Fact("nozuchi.seen") == "") yield return new("nozuchi.look", axle, "Look at the spring", g => { g.Facts["nozuchi.seen"] = "1"; g.Tell("Two posts and a pin, worn round. The stone under it has a dent as deep as a thumb.", 330); }) { Reach = 2.3f };
        if (end is "heard" or "killed" && w.Fact("nozuchi.bell") == "") yield return new("nozuchi.bell", Bell(w), "Pick up what fell out of its mouth", g => { g.Facts["nozuchi.bell"] = "1"; g.Charms++; g.Cue("cup", Bell(g), .6f); g.Tell("A monk's hand bell, worn away on one side. The prayer around its handle is much too long.", 380); }) { Reach = 2.8f };
    }
    private static Vector3 Bell(ProjectGame w) { var n = Nozuchi.Of(w); var head = n.Spine[0]; var off = Exact.Unit(Exact.Flat(head - n.Spine[2])); return Ground.On(head + Exact.Scale(off, .55f), .05f); }

    /// <summary>nozuchi:road before all of it, :near while it stands before you, :roll with it on its way, :spout with the bamboo mended, :heard, :bound and :killed afterwards.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string word = words.Length > 1 ? words[1] : "road"; if (word is "heard" or "bound" or "killed") w.Facts["nozuchi"] = word; if (word is "heard" or "spout") w.Facts["nozuchi.spout"] = "runs"; var at = Ground.On(word switch { "road" => new(-689, 0, 583), "heard" or "spout" => new(-703.5f, 0, 570), "killed" or "bound" => new(-697.5f, 0, 579), _ => new(-698.5f, 0, 580.5f) });
        var to = word is "heard" or "spout" ? Spring : word is "killed" or "bound" ? Rock : new Vector3(-714, 0, 553); if (word is "near" or "roll" or "stunned") Nozuchi.Of(w).Shown = word; return (at, Atan2(-(to.X - at.X), -(to.Z - at.Z)));
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Mud = new("loam", new Wear(.6f, 0) { Uneven = 1, Relief = 1.5f, Wet = .30f, Tint = new(.80f, .66f, .46f, .7f) }), Wetstone = new("granite", new Wear(.55f, .3f, .85f) { Uneven = 1, Relief = 2.4f, Tint = new(.40f, .42f, .38f, .75f) }, .8f, true), Bark = new("cedar", new Wear(.6f, .2f, .5f) { Uneven = 1, Relief = 1.3f, Wet = .5f, Tint = new(.55f, .42f, .33f, .7f) });

    private static void Build(Maker m, Maker fine)
    {
        int id = 0; foreach (var lane in Nozuchi.Lanes) Lane(m, fine, lane, id++);
        // The rock at the end of all lanes, with hair and scars on the side that faces the slope.
        m.Stone(Wetstone, L(Rock, .72f), new(3.0f, 2.9f, 2.6f), .5f, .45f, new(.9f), 44); m.Stone(Wetstone, L(Rock.X + 1.7f, Rock.Z + .5f, .12f), new(1.1f, .8f, .9f), 1.2f, .5f, new(.8f), 24); m.Stone(Wetstone, L(Rock.X - 1.2f, Rock.Z + 1.3f, .06f), new(.8f, .5f, .7f), 2.2f, .5f, new(.8f), 20);
        for (int k = 0; k < 60; k++) { float a = -2.4f + 1.7f * Dice(k, 1), y = .35f + 1.1f * Dice(k, 2); var at = L(Rock, y) + new Vector3(Cos(a) * 1.42f, 0, Sin(a) * 1.24f); fine.Stalk(Looks.Straw, at, at + new Vector3(.12f * (Dice(k, 3) - .5f), -.16f - .12f * Dice(k, 4), -.05f), .007f, new Vector3(.20f, .15f, .10f)); }
        // The spring: stones, a basin that runs over, two posts with a pin, and the gutter.
        for (int k = 0; k < 11; k++) { float a = k / 11f * Tau, r = .60f + .12f * Dice(k, 5); m.Stone(Wetstone, L(Spring.X + Cos(a) * r, Spring.Z - .05f + Sin(a) * r, .04f), new(.34f + .16f * Dice(k, 6), .24f + .12f * Dice(k, 7), .30f), a, .5f, new(.7f + .25f * Dice(k, 8)), 14); }
        m.Turned(Looks.Water, L(Spring, .10f), [new(0, 0), new(.52f, 0), new(.52f, .002f), new(0, .002f)], null, 26); m.Stone(Wetstone, L(Spring.X, Spring.Z + .33f, .13f), new(.30f, .20f, .26f), .3f, .3f, new(1.0f), 20);
        foreach (int s in (int[])[-1, 1]) m.Log(Bark, L(Spring.X + s * .17f, Spring.Z - .12f, -.1f), L(Spring.X + s * .17f, Spring.Z - .12f, .70f), .042f, .038f, default, null, .04f, 10); m.Tube(Looks.Bamboo, [L(Spring.X - .24f, Spring.Z - .12f, .56f), L(Spring.X + .24f, Spring.Z - .12f, .56f)], _ => .012f, new(.6f), 8, null, 0, true);
        foreach (float z in (float[])[-1.35f, -2.6f]) foreach (int s in (int[])[-1, 1]) m.Log(Bark, L(Spring.X + s * .16f, Spring.Z + z, -.1f), L(Spring.X - s * .07f, Spring.Z + z, .95f - z * .02f), .026f, .022f, default, null, .05f, 8);
        ReadOnlySpan<(float X, float Z, float Up, float Wide, float High, float Deep, float Turn)> bank = [(-.62f, -3.55f, .10f, 1.5f, .8f, 1.0f, .5f), (.70f, -3.85f, .16f, 1.7f, 1.15f, 1.2f, -.4f), (.05f, -4.45f, .42f, 1.9f, 1.0f, 1.1f, .2f), (-1.55f, -4.15f, .02f, .8f, .5f, .7f, 1.1f), (1.75f, -3.35f, .02f, .7f, .42f, .6f, 2.0f), (.12f, -3.22f, .01f, .5f, .32f, .4f, .9f), (-1.1f, -2.95f, 0, .36f, .24f, .3f, 0)];
        int stone = 0; foreach (var b in bank) { m.Stone(Wetstone, L(Spring.X + b.X, Spring.Z + b.Z, b.Up), new(b.Wide, b.High, b.Deep), b.Turn, .34f, new(.62f + .22f * Dice(stone, 14)), 34); stone++; }
        for (int k = 0; k < 90; k++) { float a = Dice(k, 60) * Tau; var at = L(Spring.X + (Dice(k, 61) - .5f) * 3.4f, Spring.Z - 3.0f - 1.1f * Dice(k, 62), .02f); fine.Stalk(Looks.Leafy, at, at + new Vector3(Cos(a) * .16f, .20f + .26f * Dice(k, 63), Sin(a) * .16f), .013f, new Vector3(.75f, 1.1f, .5f) * (.7f + .5f * Dice(k, 64))); }
        // Three young cedars that it broke. They all point down the slope.
        Felled(m, fine, new(-711.6f, 0, 551.6f), new(-707.4f, 0, 556.8f), 1); Felled(m, fine, new(-700.4f, 0, 556.5f), new(-699.2f, 0, 563.6f), 2); Felled(m, fine, new(-718.6f, 0, 563.4f), new(-713.6f, 0, 567.8f), 3);
        // Somebody's sandal, and somebody's hat, as flat as paper.
        Put(fine, L(-696.2f, 580.6f, .035f), .8f, q => { q.Sheet(Looks.Straw, (u, v) => { float a = u * Tau; return new(Cos(a) * .052f * v * (1 + .25f * Sin(a)), .012f + .004f * Sin(v * 60), Sin(a) * .13f * v); }, 26, 10, Vector3.UnitY, (u, v) => new(u * 2, v), (_, _) => new(.78f, .66f, .46f, 1)); foreach (int s in (int[])[-1, 1]) q.Tube(Looks.Straw, [new(0, .016f, -.085f), new(s * .038f, .040f, -.02f), new(s * .050f, .014f, .05f)], _ => .006f, new(.8f, .7f, .5f), 6); });
        Put(fine, L(-709.0f, 562.9f, .05f), .3f, q => { q.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, r = .27f * v; return new(Cos(a) * r, .035f * (1 - v) + .016f * Sin(a * 5 + v * 4) * v, Sin(a) * r * .82f); }, 40, 10, Vector3.UnitY, (u, v) => new(u * 6, v), (u, v) => new(new Vector3(.72f, .60f, .40f) * (.75f + .3f * Sin(v * 50)), 1)); });
    }
    private static void Lane(Maker m, Maker fine, Vector3[] lane, int id)
    {
        // Bends run softly into each other.
        Vector3 On(float t) { t *= lane.Length - 1; int i = Math.Min((int)t, lane.Length - 2); t -= i; Vector3 a = lane[Math.Max(0, i - 1)], b = lane[i], c = lane[i + 1], d = lane[Math.Min(lane.Length - 1, i + 2)]; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); }
        Vector3 Way(float t) { var w = On(Min(1, t + .01f)) - On(Max(0, t - .01f)); w.Y = 0; return Vector3.Normalize(w); }
        Vector3 At(float u, float v) { var p = On(v); var w = Way(v); float x = u * 2 - 1, wide = .56f * (1 + .55f * Maker.Wave(v * 24, u > .5f ? 2 : 7, 7340 + (uint)id) + .2f * Maker.Wave(v * 80, u > .5f ? 3 : 9, 7345)); p += new Vector3(-w.Z, 0, w.X) * x * wide; float edge = Max(Pow(Abs(x), 5), Max(Easing.Smooth(1 - v / .04f), Easing.Smooth((v - .96f) / .04f))); return L(p.X, p.Z, .050f - .055f * (1 - x * x) * .35f - .13f * edge + .020f * Maker.Wave(p.X * 3.1f, p.Z * 3.1f, 7350) + .022f * Maker.Wave(p.X * 8.3f, p.Z * 8.3f, 7351)); }
        m.Sheet(Mud, At, 14, 300, Vector3.UnitY, (u, v) => { var p = At(u, v); return new(p.X * .8f, p.Z * .8f); }, (u, v) => new(Vector3.One * (.70f + .35f * Maker.Wave(v * 50, u * 4, 7360)), 1));
        // Reeds and grass that lie in the direction in which it came.
        for (int k = 0; k < 760; k++) { float t = Dice(k, 20 + (uint)id), x = (Dice(k, 30 + (uint)id) + Dice(k, 34 + (uint)id) - 1) * 1.05f; var p = On(t); var w = Way(t); var side = new Vector3(-w.Z, 0, w.X); p += side * x; float tall = .22f + .34f * Dice(k, 40), lean = (Dice(k, 41) - .5f) * .9f + x * .5f; var tip = p + (w + side * lean) * tall; float up = Abs(x) > .7f ? .16f : .02f; (Abs(x) > .7f ? m : fine).Stalk(Looks.Leafy, L(p.X, p.Z, .035f), L(tip.X, tip.Z, .050f + up * Dice(k, 42)), .011f, Vector3.Lerp(new(1.05f, 1.25f, .55f), new(1.7f, 1.35f, .75f), Dice(k, 43)) * (.65f + .5f * Dice(k, 44)), new(0, .02f, 0)); }
        for (int k = 0; k < 900; k++) { float t = Dice(k, 70 + (uint)id), s = k % 2 * 2 - 1, x = s * (.36f + .40f * Dice(k, 74)); var p = On(t); var w = Way(t); var side = new Vector3(-w.Z, 0, w.X); p += side * x; var tip = p + side * (s * (.10f + .16f * Dice(k, 75))) + w * (.22f * Dice(k, 76)); m.Stalk(Looks.Leafy, L(p.X, p.Z, .01f), L(tip.X, tip.Z, .10f + .26f * Dice(k, 77)), .013f, Vector3.Lerp(new(.70f, 1.05f, .42f), new(1.35f, 1.25f, .60f), Dice(k, 78)) * (.6f + .5f * Dice(k, 79))); }
    }
    private static void Felled(Maker m, Maker fine, Vector3 root, Vector3 top, int id)
    {
        var a = L(root, .16f); var b = L(top, .10f); var way = Vector3.Normalize(b - a); m.Log(Bark, a, b, .085f, .022f, new(0, .05f, 0), null, .06f, 10); m.Log(Bark, L(root + (root - top) * .05f, -.1f), L(root + (root - top) * .02f, .34f), .095f, .080f, default, null, .06f, 10);
        for (int k = 0; k < 9; k++) { float ang = Dice(k + id * 20, 50) * Tau; fine.Timber(Looks.Hinoki, a - way * .02f, a - way * (.10f + .16f * Dice(k, 51)) + new Vector3(Cos(ang), Sin(ang), Sin(ang * 2)) * .055f, .022f, .010f, Vector3.UnitX, new(1.1f, .95f, .7f), .001f); }
        for (int k = 0; k < 34; k++) { float t = .25f + .73f * k / 34f; var p = Vector3.Lerp(a, b, t); int s = k % 2 * 2 - 1; var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)) * s; var tip = p + (side * (.9f - .7f * t) + way * .5f) * (.6f + .5f * Dice(k + id * 40, 52)); tip.Y = Min(tip.Y, p.Y) - .02f; fine.Tube(Bark, [p, Vector3.Lerp(p, tip, .5f) + new Vector3(0, .04f, 0), tip], q => .010f * (1 - .7f * q), new(.7f), 5); for (int j = 0; j < 12; j++) { float q = .15f + .85f * j / 12; var at = Vector3.Lerp(p, tip, q); int z = j % 2 * 2 - 1; fine.Stalk(Looks.Leafy, at, at + (way * z * .7f + side * .6f) * .15f * (1.1f - .5f * q) + new Vector3(0, -.01f, 0), .020f, new Vector3(.62f, .55f, .30f) * (.7f + .5f * Dice(j + k * 12, 53))); } }
    }
    private static void Put(Maker m, Vector3 at, float turn, Action<Maker> make) { var was = m.At; m.At = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at) * was; make(m); m.At = was; }

    /// <summary>The bamboo that fills and tips over, round its pin. Its closed end lies on the stone, which is toward the road.</summary>
    private static void Spout(Maker m) { m.Tube(Looks.Bamboo, [new(0, 0, .46f), new(0, 0, .2f), new(0, 0, -.1f), new(0, .0f, -.42f)], _ => .042f, new(.95f, .98f, .78f), 14, null, 0, false); m.Tube(Looks.Black, [new(0, 0, -.41f), new(0, 0, -.10f)], _ => .035f, new(.4f), 10, null, 0, true); foreach (float z in (float[])[-.18f, .18f, .44f]) m.Tube(Looks.Bamboo, [new(0, 0, z - .008f), new(0, 0, z + .008f)], _ => .0455f, new(.7f, .7f, .5f), 14); foreach (float z in (float[])[-.03f, .03f]) m.Lash(Looks.Hemp, new(0, 0, z), Vector3.UnitZ, .044f, .005f, 3); }
    /// <summary>Half a bamboo, open above. It brings the water from the stones.</summary>
    private static void Gutter(Maker m) => m.Sheet(Looks.Bamboo, (u, v) => { float a = PI * u; return new(Cos(a) * .040f, -Sin(a) * .036f, -3.0f * v); }, 9, 24, Vector3.UnitY, (u, v) => new(v * 3, u * .12f), (_, v) => new(new Vector3(.66f, .70f, .48f) * (.8f + .2f * Sin(v * 60)), 1));
    private static void Runs(Maker m) => m.Tube(Looks.Water, [.. Enumerable.Range(0, 9).Select(i => { float t = i / 8f; return new Vector3(0, -.30f * t * t, .16f * t); })], t => .010f + .004f * Sin(t * 9), null, 7);

    private sealed record Things(House All, House Spout, House Gutter, House Water, House Bell, Mesh[] Clod);
    private static readonly Lazy<Things> Made = new(() => new(new("nozuchi-place", (m, fine, _) => Build(m, fine), 34) { Plain = 60, FineLayer = Shades.Fine }, new("nozuchi-spout", (m, _, _) => Spout(m), 1), new("nozuchi-gutter", (m, _, _) => Gutter(m), 3.2f), new("nozuchi-water", (m, _, _) => Runs(m), .6f), new("nozuchi-bell", (m, _, _) => { m.Turned(Looks.Iron, default, [new(0, .052f), new(.020f, .050f), new(.030f, .030f), new(.040f, 0), new(.036f, 0), new(.026f, .028f), new(0, .044f)], new(1.4f, 1.15f, .7f), 22); m.Tube(Looks.Paper, [new(0, .05f, 0), new(0, .11f, 0)], _ => .011f, new(.8f, .74f, .6f), 10, null, 0, true); }, .3f), Clods().Done()));
    private static Task? _coming; private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectGame, NozuchiBody.Sight> Sights = [];

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Middle) > 260) return; _coming ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Backstage.Run(() => { var t = Made.Value; foreach (var h in (House[])[t.All, t.Spout, t.Gutter, t.Water, t.Bell]) while (h.Ahead()) { } }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait();
        bool body = NozuchiBody.Ready(); if (!_coming.IsCompleted) return; var made = Made.Value; made.All.Draw(canvas, Matrix4x4.CreateTranslation(Middle)); string spout = w.Fact("nozuchi.spout");
        if (canvas.Sees(Spring, 4, 70))
        {
            // Without the bamboo the water runs past, down one side.
            bool runs = spout == "runs"; var from = Spring + new Vector3(0, .86f, -.44f); made.Gutter.Draw(canvas, Matrix4x4.CreateRotationX(-.05f) * Matrix4x4.CreateRotationY(runs ? 0 : .42f) * Matrix4x4.CreateTranslation(from + (runs ? default : new Vector3(-.62f, -.05f, -.22f)))); var falls = from + (runs ? default : new Vector3(-.62f, -.05f, -.22f)); made.Water.Draw(canvas, Matrix4x4.CreateScale(1, runs ? .95f : 2.3f, 1) * Matrix4x4.CreateRotationY(runs ? 0 : .42f) * Matrix4x4.CreateTranslation(falls + new Vector3(0, -.028f, 0)), moves: true);
            if (spout is "set" or "two" or "one" or "runs") made.Spout.Draw(canvas, Matrix4x4.CreateRotationX(runs ? Tips(w.Tick % Nozuchi.Beat + canvas.Blend) : .30f) * Matrix4x4.CreateTranslation(Spring + new Vector3(0, .56f, -.12f)), moves: true);
        }
        if (spout == "" && canvas.Sees(Nozuchi.Tube, 1, 60)) made.Spout.Draw(canvas, Matrix4x4.CreateRotationY(.9f) * Matrix4x4.CreateRotationZ(.1f) * Matrix4x4.CreateTranslation(Nozuchi.Tube + new Vector3(0, .07f, 0)));
        if (w.Fact("nozuchi") is "heard" or "killed" && w.Fact("nozuchi.bell") == "") made.Bell.Draw(canvas, Matrix4x4.CreateRotationX(1.3f) * Matrix4x4.CreateRotationY(.6f) * Matrix4x4.CreateTranslation(Bell(w)));
        Mudfly(canvas, w, made.Clod); var n = Nozuchi.Of(w); if (!body || !canvas.Sees(n.Spine[6], 4, 220)) return; Span<float> turned = stackalloc float[Nozuchi.Joints]; for (int i = 0; i < turned.Length; i++) turned[i] = n.Turned(i, canvas.Blend); Span<Vector3> spine = stackalloc Vector3[Nozuchi.Joints]; for (int i = 0; i < spine.Length; i++) spine[i] = Vector3.Lerp(n.SpineBefore[i], n.Spine[i], canvas.Blend);
        foreach (var (at, age, wide, which) in n.Struck(canvas.Blend)) Blade.Paint.Fling(canvas, at, age, wide, Skies.Air.Over(w, at).Rain > .1f, which);
        int first = canvas.Scene.Batches.Count; Sights.GetOrCreateValue(w).Draw(canvas.Scene, canvas.Eye, spine, Vector3.Normalize(Vector3.Lerp(n.SideBefore, n.Side, canvas.Blend)), turned, float.Lerp(n.GapeBefore, n.Gape, canvas.Blend), canvas.Time, float.Lerp(.75f, 1, n.Curl), Math.Clamp((100 - n.Health) / 130, 0, 1), "nozuchi"); Blade.Give.Sway(canvas, w, n, first); Blade.Paint.Outline(canvas, w, n, first);
    }
    /// <summary>Three torn lumps that belong together, with roots hanging out of them.</summary>
    private static Maker Clods()
    {
        var m = new Maker(); for (int k = 0; k < 3; k++) m.Stone(Mud, new Vector3(Dice(k, 90) - .5f, Dice(k, 91) - .5f, Dice(k, 92) - .5f) * .8f, new Vector3(.55f + .7f * Dice(k, 93), .30f + .25f * Dice(k, 94), .5f + .5f * Dice(k, 95)), Dice(k, 96) * 6, 1, new(.42f), 6);
        for (int k = 0; k < 5; k++) { float a = Dice(k, 97) * Tau; var at = new Vector3(Cos(a), Dice(k, 98) - .5f, Sin(a)) * .3f; m.Stalk(Looks.Straw, at, at * 4 + new Vector3(0, .3f, 0), .07f, new(.35f, .27f, .16f)); } return m;
    }
    /// <summary>What the wheel throws up behind it. Where each piece is follows from when and where it came loose.</summary>
    private static void Mudfly(Canvas canvas, ProjectGame w, Mesh[] clod)
    {
        var n = Nozuchi.Of(w); List<Instance>? all = null;
        for (int age = 0; age < Nozuchi.Flies - 1; age++)
        {
            long born = w.Tick - age; if (born < 0) break; var (at, way, speed) = n.Rolled[(int)(born % Nozuchi.Flies)]; if (speed < 2) continue; float t = (age + canvas.Blend) / 60, hard = speed / 9; var side = new Vector3(-way.Z, 0, way.X);
            for (int k = 0; k < 8; k++)
            {
                int id = (int)(born % 100000) * 8 + k; float u = Dice(id, 80), s = (Dice(id, 81) - .5f) * 2; var go = (new Vector3(0, 1.8f + 4.2f * u, 0) + way * (-2.4f + 3.6f * Dice(id, 82)) + side * s * 1.5f) * hard; var p = at - way * .25f + side * s * .30f + go * t + new Vector3(0, .05f - 4.9f * t * t, 0); if (p.Y < Ground.Height(p.X, p.Z) - .02f) continue;
                float size = (.028f + .115f * Dice(id, 83) * Dice(id, 84)) * (1 + .3f * hard), spin = t * (6 + 14 * Dice(id, 85)); (all ??= []).Add(new(Matrix4x4.CreateScale(size, size * (.6f + .5f * Dice(id, 86)), size * (.8f + 1.1f * Dice(id, 87))) * Matrix4x4.CreateFromYawPitchRoll(u * 6, spin, spin * .6f) * Matrix4x4.CreateTranslation(p), Vector4.One));
            }
        }
        if (all != null) foreach (var mesh in clod) canvas.Scene.Batches.Add(new(mesh, [.. all]) { Id = "nozuchi-mud" });
    }
    /// <summary>How the bamboo stands at a tick of its beat: it fills, tips over, runs empty and falls back.</summary>
    private static float Tips(float t) { const float rests = .30f, pours = -.52f; float down = Easing.Smooth(Math.Clamp((t - (Nozuchi.Knocks - 62)) / 22, 0, 1)), back = Math.Clamp((t - (Nozuchi.Knocks - 12)) / 12, 0, 1); float after = t - Nozuchi.Knocks; return rests + (pours - rests) * down * (1 - back * back) - (after is > 0 and < 30 ? .05f * Sin(after * .5f) * Exp(-after * .15f) : 0); }
}
