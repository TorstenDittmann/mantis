using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using MantisProject.Pass;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The house of snow in the field of Yunomori. The children heap it up each winter and hollow it out, with a bench, a lamp and a pan of coals, and whoever comes by may sit down and eat. The hands get warm in it, and the first rice cake heals.
/// Around it stand pines whose branches hang on ropes, so that the snow does not break them, and ways are trodden from door to door. Facts: "snowhouse.ate" is the day on which one has eaten.
/// </summary>
internal static class SnowHouse
{
    private static readonly Vector2 Spot = new(-9, 17.5f);
    /// <summary>The door looks east, to the persimmon tree and the bend of the road. To the north it would catch whoever cuts straight across the field from the bath.</summary>
    private const float Facing = PI / 2 + .34f, InnerR = 1.55f, InnerH = 2.15f, OuterR = 2.15f, OuterH = 2.70f, Half = .62f, Spring = 1.18f;
    private static readonly (float X, float Z, float Size)[] Pines = [(-25.0f, 16.6f, 1.0f), (-23.6f, 1.6f, 1.15f), (8.2f, 29.6f, .9f)];
    /// <summary>Trodden ways of the field: from the road to the house of snow, and on to the two houses in the west. Wide and deep as in <see cref="Field"/>.</summary>
    internal static readonly (Vector2[] Line, float Wide, float Deep)[] Ways =
    [
        ([new(2.6f, 10.2f), new(-.6f, 11.6f), new(-3.9f, 12.9f), new(-5.0f, 14.9f), new(-6.7f, 16.6f)], .95f, .9f), ([new(-4.4f, 13.3f), new(-8.6f, 13.6f), new(-12.2f, 14.6f), new(-16.4f, 14.2f), new(-20.2f, 11.2f), new(-22.3f, 7.6f)], .80f, .8f), ([new(-16.6f, 14.8f), new(-20.0f, 18.4f), new(-23.0f, 21.6f), new(-25.6f, 23.3f)], .75f, .75f)
    ];
    private static float Dice(int i, uint s = 611) => Maker.Dice(i, s);
    private static Matrix4x4 Place => Matrix4x4.CreateRotationY(Facing) * Matrix4x4.CreateTranslation(BathYard.On(Spot.X, Spot.Y));
    private static Vector3 In(float x, float y, float z) => Vector3.Transform(new(x, y, z), Place);
    public static Vector3 Middle => BathYard.On(Spot.X, Spot.Y);

    public static void Solids(Plan plan)
    {
        const float door = .52f; for (int i = 0; i <= 20; i++) { float a = door + (Tau - 2 * door) * i / 20; plan.Post(In(Sin(a) * 1.86f, -.2f, Cos(a) * 1.86f), .28f, OuterH); } foreach (float x in (float[])[-.50f, .50f]) plan.Post(In(x, -.2f, -1.18f), .36f, .68f); plan.Post(In(Coals.X, -.2f, Coals.Z), .24f, .55f);
        foreach (var (x, z, size) in Pines) plan.Post(BathYard.On(x, z, -.2f), .22f * size, 3.2f);
    }

    // ---------------------------------------------------------------- the snow

    private static Vector2 Curve(float v, float r, float h) => new(r * Pow(Max(0, Cos(v * PI / 2)), .72f), h * Sin(v * PI / 2));
    private static float Wide(float y, float r, float h) => r * Pow(Max(0, 1 - y * y / (h * h)), .36f);
    /// <summary>The arch of the door from its left foot over the top to the right one, and how far a point is outside it.</summary>
    private static (Vector2 At, Vector2 Out) Arch(float t)
    {
        const float round = PI * Half, all = 2 * Spring + round; float s = t * all; if (s < Spring) return (new(-Half, s), new(-1, 0)); if (s > Spring + round) return (new(Half, all - s), new(1, 0)); float a = PI - (s - Spring) / Half; var d = new Vector2(Cos(a), Sin(a)); return (new Vector2(0, Spring) + d * Half, d);
    }
    private static float Outside(float x, float y) => new Vector2(x, Max(0, y - Spring)).Length() - Half;

    private static readonly Lazy<Mesh> Dome = new(() =>
    {
        var snow = new Snow(); float Rough(float a, float v, uint s) => .09f * Maker.Wave(Cos(a) * 1.5f + v, Sin(a) * 1.5f + v * 2, s) + .035f * Maker.Wave(Cos(a) * 5, Sin(a) * 5 + v * 6, s + 1);
        bool Door(float u, float v, float r, float h) { var c = Curve(v, r, h); float a = u * Tau; return Cos(a) > 0 && Outside(Sin(a) * c.X, c.Y) < .10f; }
        // Heaped up with shovels, and beaten flat: one still sees each place where the shovel has hit it.
        snow.Sheet(72, 26, (u, v) => { float a = u * Tau; var c = Curve(v, OuterR, OuterH); float r = c.X * (1 + Rough(a, v, 2201) * (1 - v)); return new(Sin(a) * r, c.Y - .06f, Cos(a) * r); }, (u, v) => new(0, .16f + .16f * Maker.Wave(u * 34, v * 9, 2203), 0, 1), (u, v) => Door(u, v, OuterR, OuterH), _ => new(0, .6f, 0));
        snow.Sheet(64, 22, (u, v) => { float a = u * Tau; var c = Curve(v, InnerR, InnerH); float r = c.X * (1 + .25f * Rough(a, v, 2204)); return new(Sin(a) * r, c.Y - .03f, Cos(a) * r); }, (u, v) => new(0, .10f + .10f * Maker.Wave(u * 26, v * 8, 2205), 0, .80f), (u, v) => Door(u, v, InnerR, InnerH), p => p * 2 + new Vector3(0, -.8f, 0));
        // The door is as thick as the wall, and round at both edges from all the shoulders.
        snow.Sheet(44, 12, (u, v) =>
        {
            var (at, out_) = Arch(u); float s = v * 2 - 1, bulge = .34f * Pow(Abs(s), 3.2f); var p = at + out_ * (bulge + .03f * Maker.Wave(u * 9, v * 3, 2206)); float y = Max(-.05f, p.Y); float w(float r, float h) => Sqrt(Max(.01f, Pow(Wide(Min(y, h * .98f), r, h), 2) - p.X * p.X)); float a = w(InnerR, InnerH) - .02f, b = w(OuterR, OuterH) * 1.02f + .05f; return new(p.X, y, float.Lerp(a, b, Snow.Smooth(0, 1, v) * .55f + v * .45f));
        }, (_, v) => new(0, .30f * (1 - Abs(v * 2 - 1)), 0, .9f), null, p => { var q = new Vector3(0, Min(p.Y, Spring), p.Z); var d = p - q; return q + Vector3.Normalize(d + new Vector3(0, 1e-4f, 0)) * (Half + .30f) + new Vector3(0, 0, 1.72f - p.Z); });
        // A bench along the back, and what has slid down from the roof and lies around it.
        snow.Load(-1.05f, 1.05f, -1.50f, -.80f, (x, z) => -.02f, .47f, 2210, null, .16f);
        snow.Sheet(60, 6, (u, v) => { float a = u * Tau, gate = Snow.Smooth(.42f, .75f, Abs(a > PI ? a - Tau : a)), r = OuterR - .12f + v * (.55f + .30f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 2211)); var at = In(Sin(a) * r, 0, Cos(a) * r); float low = Ground.On(at).Y - Middle.Y; return new(Sin(a) * r, low + gate * .34f * Pow(1 - v, 1.6f) + .03f - .12f * Snow.Smooth(.82f, 1, v) - .10f * (1 - gate), Cos(a) * r); });
        // Beside the way small heaps, beaten flat, and on each a lamp of paper.
        for (int k = 0; k < Small!.Length; k++) { snow.Cap(Foot(k) + new Vector3(0, -.05f, 0), .44f, .40f, 50 + k); }
        return snow.Done();
    });
    /// <summary>In the place of the house: X is north, toward the road, and Z is away from the door.</summary>
    private static readonly Vector2[] Small = [new(1.65f, 3.0f), new(-1.60f, 3.3f), new(3.3f, 4.3f), new(5.0f, 5.9f)];
    private static Vector3 Foot(int k) => new(Small[k].X, Ground.On(In(Small[k].X, 0, Small[k].Y)).Y - Middle.Y, Small[k].Y);

    /// <summary>What lies on the pines, in the place of each.</summary>
    private static readonly Lazy<Mesh> Loads = new(() =>
    {
        var snow = new Snow(); for (int k = 0; k < Pines.Length; k++) { var (x, z, size) = Pines[k]; var foot = BathYard.On(x, z) - Middle; foreach (var (at, r, i) in Pads(k)) snow.Cap(foot + (at + new Vector3(0, r.Y * .40f, 0)) * size, r.X * .98f * size, .25f * size, k * 20 + i, r.Z * .98f * size); snow.Cap(foot + new Vector3(0, -.06f, 0), 1.5f * size, .30f, k + 90); }
        return snow.Done();
    });

    // ---------------------------------------------------------------- the pines

    /// <summary>The cushions of a pine that somebody has cut for forty years: a large one below on each side, smaller ones above, and a crown.</summary>
    private static IEnumerable<(Vector3 At, Vector3 R, int I)> Pads(int k)
    {
        for (int i = 0; i < 7; i++) { float up = i / 6f, a = i * 2.4f + k * 1.3f, far = i == 6 ? 0 : 1.02f - .62f * up; yield return (new(Cos(a) * far + .10f * Sin(up * 5), 1.05f + 1.75f * up, Sin(a) * far), new Vector3(.74f - .22f * up, .25f, .66f - .18f * up) * (.90f + .2f * Dice(k * 9 + i)), i); }
    }
    private static readonly House[] Trees = [.. Enumerable.Range(0, Pines.Length).Select(k => new House("snowhouse-pine-" + k, (m, _, _) =>
    {
        Vector3 Trunk(float t) => new(.16f * Sin(t * 5.2f) * t, -.1f + t * 2.95f, .10f * Sin(t * 4 + k)); m.Tube(Looks.Pillar, [.. Enumerable.Range(0, m.Coarse ? 4 : 9).Select(i => Trunk(i / (m.Coarse ? 3f : 8f)))], t => .19f * (1 - .72f * t) * (1 + .5f * Pow(1 - t, 6)), new(.62f, .44f, .36f), m.Coarse ? 5 : 8);
        foreach (var (at, r, i) in Pads(k))
        {
            m.Tube(Looks.Pillar, [Trunk((at.Y - .25f) / 2.95f), at * new Vector3(.55f, 1, .55f) - new Vector3(0, .16f, 0), at - new Vector3(0, .05f, 0)], t => .070f - .035f * t, new(.55f, .40f, .33f), 5); var tone = Vector3.Lerp(new(.40f, .62f, .34f), new(.58f, .80f, .36f), Dice(k * 7 + i, 612));
            m.Stone(Looks.Green, at, r * 2, i, .75f, tone, m.Coarse ? 8 : 14); if (m.Coarse) continue; for (int j = 0; j < 15; j++) { float a = j * Tau / 15 + Dice(j + i * 20, 613) * .3f; var side = new Vector3(Cos(a), 0, Sin(a)); var from = at + side * r * .72f - new Vector3(0, .02f, 0); m.Stone(Looks.Green, from + side * .12f - new Vector3(0, .05f, 0), new Vector3(.24f, .17f, .24f) * (.8f + .5f * Dice(j + i * 20, 614)), a, .9f, tone * (.72f + .4f * Dice(j, 615)), 6); }
        }
        // A pole taller than the tree, and from its head one rope for every branch: a tent of straw that one sees from the road.
        const float top = 4.25f; m.Log(Looks.Bamboo, new(.20f, -.1f, .16f), new(.02f, top + .22f, .02f), .055f, .040f, default, new(1.1f, .95f, .62f), .02f, 7); m.Tube(Looks.Straw, [new(.02f, top - .16f, .02f), new(.02f, top, .02f), new(.02f, top + .30f, .02f)], t => .05f + .09f * Sin(t * PI), new(1.5f, 1.2f, .72f), 8); int ropes = m.Coarse ? 9 : 16;
        for (int i = 0; i < ropes; i++) { float a = i * Tau / ropes; var end = new Vector3(Cos(a) * (1.66f + .1f * Dice(i, 616)), 1.02f + .22f * Dice(i + k * 20, 617), Sin(a) * (1.58f + .1f * Dice(i, 618))); m.Tube(Looks.Rope, [new(.02f, top, .02f), Vector3.Lerp(new(.02f, top, .02f), end, .5f) - new Vector3(0, .05f, 0), end], _ => m.Coarse ? .026f : .020f, new(1.55f, 1.25f, .75f), 4); }
        m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 25).Select(i => { float a = i * Tau / 24; return new Vector3(Cos(a) * 1.70f, 1.12f + .03f * Sin(a * 3), Sin(a) * 1.62f); })], _ => .024f, new(1.1f, .9f, .6f), 5);
    }, 3.2f) { Plain = 28, Casts = 0b0011 })];

    // ---------------------------------------------------------------- what is in it

    private static readonly Vector3 Coals = new(.05f, 0, -.22f);
    private static House Inside(bool lit) => new("snowhouse-in" + (lit ? "-lit" : ""), (m, _, _) =>
    {
        // Straw on the floor, a bowl of stone with coals, a net, and on it the cakes, of which one has just puffed up.
        m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, r = v * 1.42f * (1 + .05f * Sin(a * 9)); return new(Sin(a) * r, .035f + .012f * Sin(a * 17 + v * 20), Cos(a) * r); }, 40, 5, Vector3.UnitY, (u, v) => new(u * 6, v * 1.3f), (u, v) => new(new Vector3(1.25f, 1.0f, .66f) * (.75f + .35f * Dice((int)(u * 40) + (int)(v * 5) * 50)), 1));
        m.Turned(Looks.Jar, Coals, [new(0, 0), new(.17f, 0), new(.27f, .14f), new(.29f, .31f), new(.25f, .33f), new(.22f, .25f), new(0, .23f)], new(.46f, .62f, .82f), 20); for (int i = 0; i < 11; i++) { float a = i * 2.4f, d = .035f + .014f * i; m.Stone(i % 4 == 3 ? Looks.Coal : Looks.Ember, Coals + new Vector3(Cos(a) * d, .255f, Sin(a) * d), new(.075f, .05f, .065f), a, .8f, null, 7); }
        for (int i = -3; i <= 3; i++) { float l = Sqrt(.30f * .30f - i * i * .0064f); m.Log(Looks.Steel, Coals + new Vector3(i * .08f, .345f, -l), Coals + new Vector3(i * .08f, .345f, l), .006f, .006f, default, null, 0, 4); m.Log(Looks.Steel, Coals + new Vector3(-l, .351f, i * .08f), Coals + new Vector3(l, .351f, i * .08f), .006f, .006f, default, null, 0, 4); }
        for (int i = 0; i < 5; i++) { float a = i * 1.26f + .3f, r = i == 2 ? .085f : .062f; m.Turned(Looks.Sheet, Coals + new Vector3(Cos(a) * .14f, .356f, Sin(a) * .14f), [new(0, 0), new(r, .006f), new(r * 1.08f, .028f), new(r * .82f, i == 2 ? .10f : .050f), new(0, i == 2 ? .125f : .055f)], i % 2 == 0 ? new(1.30f, 1.20f, 1.0f) : new(1.12f, .84f, .55f), 9); }
        Put(m, new(-.82f, .05f, .20f), .3f, Seat); Put(m, new(.88f, .05f, .05f), 1.2f, Seat);
        // On the bench the lamp, a tray with bowls, and a jug of sweet rice.
        Put(m, new(.60f, .49f, -1.14f), .2f, q => { q.Box(Looks.Smoked, new(.30f, .04f, .30f), new Vector3(0, .02f, 0), null, .004f); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) q.Timber(Looks.Smoked, new(x * .12f, .03f, z * .12f), new(x * .12f, .44f, z * .12f), .028f, .028f, null, null, .002f); q.Box(lit ? Looks.Lit : Looks.Pane, new(.22f, .35f, .22f), new Vector3(0, .23f, 0), null, .004f); q.Box(Looks.Smoked, new(.30f, .03f, .30f), new Vector3(0, .445f, 0), null, .004f); });
        Put(m, new(-.45f, .505f, -1.10f), -.1f, q => { q.Box(Looks.Smoked, new(.52f, .03f, .32f), new Vector3(0, .016f, 0), null, .006f); foreach (float x in (float[])[-.15f, .02f, .17f]) Put(q, new(x, .03f, .02f * x), 0, b => Bowl(b, Looks.Bowl, .070f, .060f, new(1.1f, .5f, .35f))); }); Put(m, new(.10f, .49f, -1.16f), .4f, q => Jar(q, .30f));
        // Over it hangs the name of whom the house belongs to: the one in the water. It is written by somebody who has just learnt to.
        m.Sheet(Looks.Sheet, (u, v) => new((u - .5f) * .34f - .05f, 1.62f - v * .78f, -1.20f - .11f * v * v + .012f * Sin(v * 6)), 2, 6, Vector3.UnitZ, (u, v) => new(u * .34f, v * .78f), (_, v) => new(new Vector3(1.25f, 1.18f, 1.02f) * (1 - .08f * v), 1)); m.Bamboo(Looks.Bamboo, new(-.25f, 1.63f, -1.20f), new(.15f, 1.63f, -1.20f), .014f, null, 6);
        Brushed.Write(m, "水", new(-.18f, 1.57f, -1.185f), new(.27f, 0, 0), new(0, -.30f, -.012f), .13f); Brushed.Write(m, "神", new(-.19f, 1.22f, -1.205f), new(.27f, 0, 0), new(0, -.30f, -.05f), .11f);
        for (int k = 0; k < Small!.Length; k++) { var on = Foot(k) + new Vector3(0, .31f, 0); m.Turned(Looks.Smoked, on, [new(.15f, 0), new(.16f, .05f), new(0, .05f)], null, 8); m.Turned(lit ? Looks.Lit : Looks.Pane, on + new Vector3(0, .05f, 0), [new(0, 0), new(.12f, 0), new(.155f, .15f), new(.12f, .32f), new(0, .32f)], null, 10); m.Turned(Looks.Smoked, on + new Vector3(0, .36f, 0), [new(.14f, 0), new(.13f, .04f), new(0, .05f)], null, 8); }
        // Outside the shovel that has made all this, a tub for more snow, and the sandals of whoever is at home again.
        Put(m, new(1.22f, .02f, 2.02f), -.5f, Yunomori.Shovel, -.20f, 0, 1.15f); Put(m, new(-1.40f, .02f, 2.28f), .4f, q => Tub(q, .25f, .32f, true)); foreach (int s in (int[])[-1, 1]) { int e = s; Put(m, new(-.86f + .07f * e, .05f, 2.42f), PI / 2 + .15f * e, q => Sandal(q, .17f)); }
    }, 2.4f) { Casts = 0b0001 };
    private static readonly House Dull = Inside(false), Lit = Inside(true);

    // ---------------------------------------------------------------- the game

    public static IEnumerable<Action> Parts() { yield return () => _ = Dome.Value; yield return () => _ = Loads.Value; foreach (var h in (House[])[.. Trees, Dull, Lit]) yield return () => { while (h.Ahead()) { } }; }
    public static bool Warm(ProjectGame w, Vector3 at) => Vector3.Distance(at, Middle) < 1.7f;
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || w.Hunter.Health >= 100 && w.Fact("snowhouse.ate") != "" || Vector3.Distance(w.Hunter.Feet, Middle) > 4) yield break;
        yield return new("snowhouse.cake", In(Coals.X, .42f, Coals.Z), "Eat a rice cake", g => { bool first = g.Fact("snowhouse.ate") == ""; g.Facts["snowhouse.ate"] = "1"; g.Hunter.Health = 100; g.Cue("chew", g.Hunter.Eyes, .7f); g.Tell(first ? "Crisp outside, and inside it pulls long threads. The children who have built this leave five here each day, for whoever comes out of the snow." : "It burns your tongue. Nothing hurts any more.", first ? 420 : 260); }) { Reach = 2.1f };
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var middle = Middle; float far = Vector3.Distance(canvas.Eye, middle); if (far > 190 || !Coming.Ready(far)) return; for (int k = 0; k < Pines.Length; k++) { var (x, z, size) = Pines[k]; var at = BathYard.On(x, z); if (canvas.Sees(at + new Vector3(0, 2, 0), 4, 190)) Trees[k].Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at)); }
        void Add(Mesh mesh, string id, Matrix4x4 at, RenderPass passes) => canvas.Scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { StaticTransforms = true, Id = "snowhouse-" + id, Layers = Shades.Fine, Passes = passes });
        Add(Loads.Value, "loads", Matrix4x4.CreateTranslation(middle), RenderPass.Color); if (!canvas.Sees(middle, 4, 190)) return; Add(Dome.Value, "dome", Place, RenderPass.Both);
        bool lit = w.Hour is > 15.8f or < 7.2f; float glow = Homestead.Glow(canvas); if (far > 70) { if (lit) Lit.Draw(canvas, Place); return; } (lit ? Lit : Dull).Draw(canvas, Place); float t = canvas.Time;
        if (lit) canvas.Lights.Add(LocalLight.Point(In(2.3f, .85f, 3.4f), new Vector3(1, .46f, .15f) * (1.5f * Math.Clamp(glow * 1.4f, .2f, 1)), 7, false));
        canvas.Lights.Add(LocalLight.Point(In(Coals.X, .50f, Coals.Z), new Vector3(1, .38f, .12f) * (.050f * Skies.Candle.Flicker(t * .5f, 61)), 2.6f, false)); if (lit) canvas.Lights.Add(LocalLight.Point(In(.52f, 1.15f, -.85f), new Vector3(1, .46f, .15f) * (1.05f * Math.Clamp(glow * 1.4f, .2f, 1) * (.95f + .05f * Skies.Candle.Flicker(t, 62))), 9, far < 30) with { Scatter = .2f });
    }

    /// <summary>snowhouse:road, snowhouse:door, snowhouse:in and snowhouse:west.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        var (from, to) = (words.Length > 1 ? words[1] : "road") switch { "door" => (In(.5f, 0, 5.2f), Middle), "in" => (In(.15f, 0, 1.15f), In(0, 0, -1)), "out" => (In(-.3f, 0, -.72f), In(.2f, 0, 3)), "west" => (BathYard.On(-14, 12.9f), BathYard.On(-26, 12)), _ => (BathYard.On(1.5f, 4.5f), Middle) }; var d = to - from; return (Ground.On(from), Math.Atan2(-d.X, -d.Z));
    }
}
