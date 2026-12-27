using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// What stands before the three houses with the large roofs, for everybody to see and for the hands: the drum of the headman, one lantern that is as large as a man, and the tub in which the town is washed.
/// Facts: "drum.struck" how often somebody has struck the drum, "lantern.side" which side of the lantern looks out ("shut", "away", "open"), "lantern.light" what the hunter wants of it ("lit", "out"), "tub.stirred" how often it was stirred, "headman.notches" once they were read.
/// </summary>
internal static class ThreeYards
{
    private sealed class Now { public float Turn, Before, Goal; public int Struck = -9999, Stirred = -9999, Doors = -9999, Answer = -1, Turned = -9999; public bool Set; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static readonly (Townhouse House, Homestead At) Head = Momiji.Lot_(31), Lamps = Momiji.Lot_(Three.Lamps), Washing = Momiji.Lot_(Three.Washing);
    private static float Dice(int k) => Maker.Dice(k, 2450);
    private static readonly Vector3 Wood = new(.60f, .57f, .52f);

    // The places, each measured from the middle of its house.
    private const float Wide = .66f, Long = 1.12f, Stirs = 150, Radius = 1.02f, Rim = 1.06f;
    private static readonly Vector3 Drum = new(-Head.House.X + Townhouse.Ken, 1.28f, Head.House.Z + 1.12f), Post = new(-Head.House.X + 2 * Townhouse.Ken, 0, Head.House.Z + .05f), Lamp = new(Lamps.House.X + 1.50f, 1.72f, Lamps.House.Z + 1.25f), Tub = new(2.15f, 0, Washing.House.Z + 2.25f);
    private static Vector3 On((Townhouse House, Homestead At) at, Vector3 p) => at.At.On(p.X, p.Y, p.Z);
    private static Matrix4x4 Here((Townhouse House, Homestead At) at, Vector3 p) => Matrix4x4.CreateTranslation(p) * at.At.Place;

    // ---------------------------------------------------------------- the drum of the headman

    private static float Barrel(float t) => Wide * (1 + .24f * (1 - (2 * t - 1) * (2 * t - 1)));
    private static readonly House Body = new("headman-drum", (m, _, _) =>
    {
        // A trunk, hollowed: a belly of eleven broad planes, a rope around it, and nails like a row of teeth.
        m.Sheet(Looks.Pillar, (u, v) => { float a = u * Tau, r = Barrel(v) * (1 + .018f * Sin(a * 11)); return new(Cos(a) * r, Sin(a) * r, (v - .5f) * Long); }, 33, 7, Vector3.UnitY, (u, v) => new(v * Long, u * 4), (u, v) => new(Wood * (1.25f - .35f * Abs(v * 2 - 1)) * (.82f + .36f * Dice((int)(u * 11))), 1), (u, _, n) => { var o = new Vector3(Cos(u * Tau), Sin(u * Tau), 0); return Vector3.Dot(n, o) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 17; i++) { float a = i * Tau / 17 + .05f * Dice(i + s), r = Barrel(.09f) + .012f; m.Stone(Looks.Iron, new(Cos(a) * r, Sin(a) * r, s * Long * .41f), new(.085f, .085f, .07f), i, .2f, new(.9f, .8f, .7f), 6); }
        m.Cord(Looks.Rope, .042f, [.. Enumerable.Range(0, 21).Select(i => new Vector3(Cos(i * Tau / 20) * (Barrel(.5f) + .03f), Sin(i * Tau / 20) * (Barrel(.5f) + .03f), .05f * Sin(i * 1.9f)))]);
        // It lies in two forks, and they stand on stones.
        foreach (int z in (int[])[-1, 1]) foreach (int s in (int[])[-1, 1]) { m.Log(Looks.Pillar, new(s * .78f, -Drum.Y + .22f, z * .34f), new(-s * .30f, -.62f, z * .30f), .12f, .085f, new(s * .05f, .05f, 0), Wood * .8f, .1f, 7); m.Stone(Looks.Field, new(s * .84f, -Drum.Y + .08f, z * .36f), new(.52f, .32f, .46f), s + z * 2, .8f, null, 9); }
        m.Log(Looks.Pillar, new(-.86f, -Drum.Y + .52f, 0), new(.90f, -Drum.Y + .50f, 0), .09f, .075f, default, Wood * .8f, .1f, 7);
    }, 1.6f) { Plain = 14, Casts = 1 };
    /// <summary>The skin toward the street, with three drops that chase each other. It is drawn by itself, because it shakes.</summary>
    private static readonly House Skin = new("headman-skin", (m, _, _) =>
    {
        float edge = Barrel(0) - .01f; Vector3 On(float x, float y, float up) { float r = Sqrt(x * x + y * y); return new(x * edge, y * edge, .06f * (1 - r * r) + up); }
        m.Sheet(Looks.Lime, (u, v) => On(Cos(u * Tau) * v, Sin(u * Tau) * v, 0), 28, 7, Vector3.UnitZ, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v, (_, v) => new(new Vector3(1.05f, .90f, .66f) * (1 - .28f * Exp(-v * v * 9)) * (1 - .3f * v * v), 1));
        m.Tube(Looks.Lime, [.. Enumerable.Range(0, 29).Select(i => new Vector3(Cos(i * Tau / 28), Sin(i * Tau / 28), 0) * (edge + .015f))], _ => .042f, new(.80f, .66f, .48f), 6);
        m.Sheet(Looks.Brush, (u, v) => { float a = u * Tau, r = .83f + .075f * v; return On(Cos(a) * r, Sin(a) * r, .006f); }, 40, 1, Vector3.UnitZ, (u, v) => new(u, v));
        // Each drop is one stroke: a round head, and a tail that runs after the next.
        for (int i = 0; i < 3; i++) { float first = i * Tau / 3 + .1f; m.Sheet(Looks.Brush, (u, v) => { float a = first + u * 2.25f, wide = .235f * Sqrt(Min(1, u / .13f * (2 - Min(1, u / .13f)))) * (u < .20f ? 1 : Pow((1 - u) / .80f, 1.25f)), r = .40f + .33f * u * Sqrt(u) + (v * 2 - 1) * wide; return On(Cos(a) * r, Sin(a) * r, .008f); }, 22, 4, Vector3.UnitZ, (u, v) => new(u, v)); }
        m.Flat(Looks.Dark, new(-edge * .7f, -edge * .7f, -Long + .03f), new(edge * 1.4f, 0, 0), new(0, edge * 1.4f, 0), -Vector3.UnitZ);
    }, 1);
    private static readonly House Mallet = new("headman-mallet", (m, _, _) => { m.Log(Looks.Clean, new(0, -.62f, 0), new(0, .02f, 0), .030f, .036f, default, new(.9f, .74f, .56f), .05f, 7); m.Tube(Looks.Hemp, [new(0, -.03f, -.17f), new(0, -.01f, -.10f), new(0, 0, .02f), new(0, -.01f, .12f), new(0, -.03f, .18f)], t => .035f + .085f * Sin(PI * t), new(.9f, .76f, .60f), 9, null, 0, true); m.Lash(Looks.Rope, new(0, -.10f, 0), Vector3.UnitY, .045f, .012f, 3); }, .8f) { Casts = 1 };
    /// <summary>Notches in the post beside the door: how tall the children were, each year one. Six rows stop. The seventh does not.</summary>
    private static readonly House Notches = new("headman-notches", (m, _, _) =>
    {
        for (int child = 0; child < 7; child++) { int years = child == 6 ? 17 : 3 + (int)(5 * Dice(child + 40)); for (int i = 0; i < years; i++) { float y = .74f + i * .098f + .025f * Dice(child * 20 + i), x = -.115f + child * .038f, z = .205f - x * x * 3.2f - .022f * (y - .3f); m.Timber(Looks.Clean, new(x - .016f, y, z), new(x + .016f, y + .006f, z), .020f, .014f, Vector3.UnitY, new(1.35f, 1.10f, .80f), .0002f); } }
    }, 2);

    // ---------------------------------------------------------------- the lantern

    private const float Girth = .66f, Tall = 1.66f;
    private static Vector3 Paper(float u, float v) { float a = u * Tau, y = v * 2 - 1, r = Girth * Pow(1 - .80f * Pow(Abs(y), 3.4f), .5f) + .020f * Abs(Sin(v * 9 * PI)); return new(Sin(a) * r, y * Tall / 2, Cos(a) * r); }
    /// <summary>What was drawn flat, laid on the paper: X becomes the way around it, and Z the way out of it.</summary>
    private static Vector3 Laid(Vector3 p) { var o = Paper(p.X / (Girth * Tau) + 1, Math.Clamp(p.Y / Tall + .5f, 0, 1)); return o + Vector3.Normalize(o with { Y = 0 }) * p.Z; }
    private static House Lantern(string id, Look paper, bool open, bool lit) => new("lantern-" + id, (m, _, _) =>
    {
        m.Sheet(paper, Paper, 40, 36, Vector3.UnitY, (u, v) => new(u * 4, v * Tall), (u, v) => new(new Vector3(1.02f, .92f, .76f) * (lit ? .34f + .95f * Exp(-Pow((v - .36f) * 2.6f, 2)) : .84f + .10f * Maker.Wave(u * 9, v * 6, 2451)), 1), (u, v, n) => { var o = Paper(u, v) with { Y = 0 }; return Vector3.Dot(n, o) < 0 ? -n : n; });
        // In front the sign for fire, as thick as an arm, and a black band above and below.
        var front = new Maker(); Brushed.Write(front, "火", new(-.50f, .52f, .020f), new(1.0f, 0, 0), new(0, -1.0f, 0), .21f); front.Bend(Laid); m.Take(front);
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Pillar, (u, v) => { var o = Paper(u, .5f + s * (.405f + .095f * v)); return o + Vector3.Normalize(o with { Y = 0 }) * .008f; }, 28, 4, Vector3.UnitY, (u, v) => new(u * 4, v * .2f), (_, _) => new(Wood * .34f, 1), (u, v, n) => { var o = Paper(u, .5f) with { Y = 0 }; return Vector3.Dot(n, o) < 0 ? -n : n; });
        // On the back an eye, of a few large strokes. Shut it is one heavy line with lashes. Open it looks.
        var eye = new Maker(); var white = lit ? Looks.White : Looks.Sheet; void Stroke(float wide, float z, Func<float, Vector2> way) => eye.Sheet(Looks.Brush, (u, v) => { var p = way(u); var d = way(Min(1, u + .02f)) - way(Max(0, u - .02f)); var side = Vector2.Normalize(new(-d.Y, d.X)) * (v - .5f) * wide * (.22f + .78f * Pow(Sin(PI * Math.Clamp(.10f + u * .84f, 0, 1)), .7f)); return new(p.X + side.X, p.Y + side.Y, z); }, 18, 2, Vector3.UnitZ, (u, v) => new(u, v));
        void Disc(Look look, float r, float z, Vector3 tone) => eye.Sheet(look, (u, v) => new(Cos(u * Tau) * v * r, Sin(u * Tau) * v * r, z), 24, 4, Vector3.UnitZ, (u, v) => new(u, v), (_, v) => new(tone * (.75f + .5f * v), 1));
        float Upper(float x) => .23f - 1.15f * x * x; float Under(float x) => -.19f + .78f * x * x;
        Stroke(.075f, .014f, u => new(-.42f + u * .84f, .40f - 1.0f * Pow(u - .55f, 2) * .7f));
        if (open)
        {
            eye.Sheet(white, (u, v) => { float x = (u * 2 - 1) * .465f; return new(x, float.Lerp(Under(x), Upper(x), v), .014f); }, 24, 6, Vector3.UnitZ, (u, v) => new(u, v), (_, v) => new(new Vector3(1.15f, 1.08f, .95f) * (1 - .35f * v * v), 1)); Disc(Looks.Brush, .192f, .022f, Vector3.One); Disc(white, .165f, .030f, lit ? new(1.15f, .42f, .05f) : new(.95f, .42f, .07f)); Disc(Looks.Brush, .074f, .038f, Vector3.One);
            Stroke(.125f, .046f, u => { float x = -.55f + 1.10f * u; return new(x, Upper(x) + .02f); }); Stroke(.055f, .042f, u => { float x = -.44f + .90f * u; return new(x, Under(x)); });
        }
        else { Stroke(.13f, .014f, u => { float x = -.50f + 1.0f * u; return new(x, -.13f + .42f * x * x); }); for (int i = -2; i <= 2; i++) { float x = i * .175f; Stroke(.060f, .012f, u => new(x + x * .45f * u, -.13f + .42f * x * x - u * (.17f - .02f * Abs(i)))); } }
        eye.Bend(Laid); m.Join(eye, Matrix4x4.CreateRotationY(PI));
        if (!lit) foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Pillar, new(0, s * Tall * .5f - .06f, 0), [new(0, 0), new(.36f, 0), new(.39f, .03f), new(.38f, .11f), new(.30f, .13f), new(0, .13f)], Wood * .6f, 14);
    }, 1.2f) { Casts = 1 };
    private static readonly House[] Papers = [Lantern("shut", Looks.Pane, false, false), Lantern("open", Looks.Pane, true, false)], Lit = [Lantern("shut-lit", Looks.Lit, false, true), Lantern("open-lit", Looks.Lit, true, true)], Caps = [new("lantern-caps", (m, _, _) => { foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Pillar, new(0, s * Tall * .5f - .06f, 0), [new(0, 0), new(.36f, 0), new(.39f, .03f), new(.38f, .11f), new(.30f, .13f), new(0, .13f)], Wood * .6f, 14); }, 1.2f)];
    /// <summary>The trunk it hangs from. It has given way to the weight for years, and wears a small roof of three boards.</summary>
    private static readonly House Gallows = new("lantern-post", (m, _, _) =>
    {
        float y = -Lamp.Y; m.Tube(Looks.Pillar, [new(1.30f, y - .1f, -.05f), new(1.22f, y + .9f, -.02f), new(1.34f, y + 1.9f, .03f), new(1.12f, y + 2.9f, 0), new(.66f, y + 3.55f, -.02f), new(-.02f, y + 3.62f, 0), new(-.62f, y + 3.46f, .02f)], t => .185f - .10f * t, Wood, 9, (t, turn) => 1 + .10f * Maker.Wave(t * 6 + Cos(turn), Sin(turn), 2452), 77, true);
        m.Log(Looks.Pillar, new(1.24f, y + 2.05f, 0), new(.40f, y + 3.52f, 0), .075f, .065f, new(.12f, -.12f, 0), Wood * .8f, .08f, 7); m.Lash(Looks.Rope, new(0, y + 3.60f, 0), Vector3.UnitX, .125f, .024f, 4); m.Tube(Looks.Rope, [new(0, y + 3.50f, 0), new(0, Tall / 2 + .04f, 0)], _ => .024f, null, 6);
        for (int i = 0; i < 3; i++) foreach (int s in (int[])[-1, 1]) { float q = -.42f + i * .50f; m.Timber(Looks.Cedar, new(q, y + 4.02f + .03f * i, 0), new(q + .05f * (Dice(i) - .5f), y + 3.72f - .08f * Dice(i + s + 5), s * .66f), .46f + .07f * Dice(i + 9), .06f, Vector3.UnitX, new Vector3(.85f, .75f, .68f) * (.65f + .5f * Dice(i * 2 + s + 20)), .0039f); } m.Log(Looks.Pillar, new(-.78f, y + 4.06f, 0), new(.86f, y + 4.12f, 0), .075f, .06f, new(0, -.04f, 0), Wood * .8f, .08f, 7);
        for (int i = 0; i < 4; i++) { float a = i * 1.6f + .3f; m.Stone(Looks.Field, new(1.30f + Cos(a) * .32f, y + .10f, Sin(a) * .32f - .05f), new Vector3(.62f, .46f, .52f) * (.7f + .5f * Dice(i + 30)), a, .85f, null, 9); }
    }, 3.2f) { Plain = 26, Casts = 1 };

    // ---------------------------------------------------------------- the tub

    private static readonly House Vat = new("washing-tub", (m, _, _) =>
    {
        // Fourteen staves, and none as high as the next.
        for (int i = 0; i < 14; i++) { float a = i * Tau / 14, w = (Radius + .07f) * Tau / 14 * (.97f + .07f * Dice(i + 60)); Vector3 o = new(Cos(a), 0, Sin(a)), t = new(-o.Z, 0, o.X); m.Timber(Looks.Cedar, o * (Radius - .10f) + new Vector3(0, .30f, 0), o * (Radius + .05f) + new Vector3(0, Rim + .10f * (Dice(i + 80) - .4f), 0), w, .095f, t, new Vector3(1.02f, .80f, .62f) * (.62f + .5f * Dice(i + 100)), .0039f); }
        foreach (var (y, r) in ((float, float)[])[(.48f, 1.010f), (.88f, 1.090f)]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 25).Select(i => new Vector3(Cos(i * Tau / 24) * r, y + .015f * Sin(i * 1.7f), Sin(i * Tau / 24) * r))], _ => .050f, null, 6);
        m.Turned(Looks.Dark, new(0, .34f, 0), [new(0, .02f), new(Radius - .14f, 0)], null, 14);
        // It stands on five stones, and ash lies between them.
        for (int i = 0; i < 5; i++) { float a = i * Tau / 5 + .3f; m.Stone(Looks.Field, new(Cos(a) * .80f, .12f, Sin(a) * .80f), new Vector3(.58f, .50f, .50f) * (.85f + .3f * Dice(i + 120)), a, .85f, null, 9); } m.Turned(Looks.Ash, default, [new(0, .10f), new(.55f, .06f), new(.85f, 0)], null, 14);
        m.Log(Looks.Pillar, new(-.35f, .10f, -.2f), new(1.25f, .14f, .35f), .075f, .06f, default, new(.32f, .24f, .20f), .1f, 7); m.Log(Looks.Pillar, new(.2f, .12f, .2f), new(-.75f, .12f, 1.15f), .07f, .06f, default, new(.32f, .24f, .20f), .1f, 7);
    }, 1.5f) { Plain = 16, Casts = 1 };
    /// <summary>The water, and what swims in it. It turns with the pole and goes on a little by itself.</summary>
    private static readonly House Suds = new("washing-water", (m, _, _) =>
    {
        m.Turned(new Look("ash", default) { Plain = new(new(.018f, .030f, .060f, 1), 0, .08f) }, default, [new(0, .012f), new(Radius - .04f, 0)], null, 20); for (int i = 0; i < 6; i++) { float a = i * 1.05f, r = .44f + .22f * Dice(i + 140), s = .20f + .13f * Dice(i + 150); int k = i; var tone = i % 3 == 0 ? new Vector3(.95f, .92f, .86f) : i % 3 == 1 ? new(.16f, .24f, .46f) : new(.60f, .66f, .74f); m.Sheet(Looks.Linen, (u, v) => { float b = u * Tau, w = v * s * (1 + .25f * Sin(b * 3 + k)); return new(Cos(a) * r + Cos(b) * w * 1.5f, .012f + .075f * (1 - v * v) + .02f * Sin(b * 4 + k) * v * (1 - v), Sin(a) * r + Sin(b) * w); }, 14, 4, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(tone * (1.05f - .4f * v), 1)); }
        for (int i = 0; i < 22; i++) { float a = Dice(i + 160) * Tau, r = (Radius - .12f) * Sqrt(Dice(i + 190)), s = .05f + .06f * Dice(i + 220); m.Stone(Looks.Lime, new(Cos(a) * r, .01f, Sin(a) * r), new(s * 1.6f, s, s * 1.3f), a, .1f, new(1.15f, 1.18f, 1.2f), 6); }
    }, 1.2f);
    private static readonly House Pole = new("washing-pole", (m, _, _) => { m.Log(Looks.Clean, new(0, -.62f, 0), new(.10f, 1.35f, 0), .040f, .030f, new(.03f, 0, .02f), new(.92f, .76f, .58f), .06f, 7); m.Timber(Looks.Clean, new(-.24f, -.10f, 0), new(.24f, -.08f, 0), .10f, .05f, Vector3.UnitY, new(.9f, .74f, .56f), .003f); }, 1.4f) { Casts = 1 };
    /// <summary>A white sleeve that lies around the pole. In front it is empty.</summary>
    private static readonly House Sleeve = new("washing-sleeve", (m, _, _) =>
    {
        m.Sheet(Looks.Linen, (u, v) => { float turn = v * Tau * 1.7f, r = .085f + .10f * (1 - v), high = -.34f + v * 1.02f; var middle = new Vector3(Cos(turn) * r, high, Sin(turn) * r); float a = u * Tau, w = .110f + .100f * v * v + .012f * Sin(a * 3 + v * 9); return middle + new Vector3(Cos(turn) * Cos(a) * w * .5f, Sin(a) * w, Sin(turn) * Cos(a) * w * .5f); }, 14, 26, Vector3.UnitY, (u, v) => new(u * .8f, v * 1.4f), (u, v) => new(new Vector3(1.12f, 1.08f, 1.0f) * (.80f + .2f * v), 1));
    }, 1.2f) { Casts = 1 };

    // ---------------------------------------------------------------- what the hands do

    public static void Solids(Plan plan)
    {
        Head.At.Solid(plan, Drum.X, Drum.Z, 1.7f, 1.15f, -.2f, 2.05f); Lamps.At.Solid(plan, Lamp.X + 1.28f, Lamp.Z, .55f, .55f, -.2f, 3.2f); Lamps.At.Solid(plan, Lamp.X, Lamp.Z, .95f, .95f, .85f, 2.6f); foreach (float a in (float[])[0, PI / 4]) { float r = Radius * 1.62f; Washing.At.Solid(plan, Tub.X, Tub.Z, a == 0 ? r : r * 1.16f, a == 0 ? r * 1.16f : r, -.2f, Rim); }
        Vector3 skin = On(Head, Drum + new Vector3(0, 0, Long / 2)), lamp = On(Lamps, Lamp), wick = On(Lamps, Lamp + new Vector3(0, -Tall / 2 - .02f, 0)), rim = On(Washing, new(Tub.X, Rim, Tub.Z + Radius * .8f)), post = On(Head, Post + new Vector3(0, 1.45f, .22f));
        bool Free(ProjectGame w) => w.Running is not Tale.Parade; int Count(ProjectGame w, string fact) => int.TryParse(w.Fact(fact), out int n) ? n : 0;
        plan.Handles.Add(new("headman.drum", skin, "Strike the drum", w =>
        {
            var n = Of(w); int times = Math.Min(3, Count(w, "drum.struck") + 1); w.Facts["drum.struck"] = times.ToString(); n.Struck = w.Tick; bool night = w.Hour is > 20.5f or < 5.8f; if (times == 1 && !night) n.Doors = w.Tick + 40; if (times == 3) n.Answer = w.Tick + 190;
            if (night) w.Tell("Behind the paper the lamps go lower. At this hour nobody opens to a drum.", 300); else if (times == 1) w.Tell("Down the street four doors open by a hand's breadth. Nobody asks what it is.", 320); else if (times == 2) w.Tell("This time the doors stay shut. They have seen that it is only you.", 300);
        }) { Reach = 2.5f, When = w => Free(w) && w.Tick - Of(w).Struck > 34 });
        plan.Handles.Add(new("headman.notches", post, "Feel the notches in the post", w => { w.Facts["headman.notches"] = "1"; w.Cue("rub", post, .4f); w.Tell("Seven children, a notch for each year. Six rows stop. The seventh goes on past the lintel.", 380); }) { Reach = 1.8f, When = w => Free(w) && w.Fact("headman.notches") == "" });
        plan.Handles.Add(new("lantern.turn", lamp, "Turn the lantern", w =>
        {
            var n = Of(w); string was = w.Fact("lantern.side"); n.Turned = w.Tick; w.Cue("rope-creak", lamp + new Vector3(0, 1.4f, 0), .8f); w.Cue("paper", lamp, .5f);
            if (was == "") { w.Facts["lantern.side"] = "shut"; n.Goal += PI; w.Tell("On its back somebody has painted an eye. It is shut.", 280); } else if (was == "shut") { w.Facts["lantern.side"] = "away"; n.Goal += PI; } else if (was == "away") { w.Facts["lantern.side"] = "open"; n.Goal += PI; w.Tell("The paint is dry. The eye was shut before.", 280); } else { n.Goal += PI; w.Tell("It lets you turn it away. As long as you look.", 280); }
        }) { Reach = 2.2f, When = w => Free(w) && w.Tick - Of(w).Turned > 80 });
        plan.Handles.Add(new("lantern.light", wick, "Light the lantern", w => { w.Facts["lantern.light"] = "lit"; w.Cue("kindle", wick, .7f); }) { Reach = 2.0f, When = w => Free(w) && !Burns(w) });
        plan.Handles.Add(new("lantern.out", wick, "Put the lantern out", w => { w.Facts["lantern.light"] = "out"; w.Cue("lamp-out", wick, .8f); }) { Reach = 2.0f, When = w => Free(w) && Burns(w) });
        plan.Handles.Add(new("washing.stir", rim, "Stir the tub", w => { var n = Of(w); int times = Math.Min(4, Count(w, "tub.stirred") + 1); w.Facts["tub.stirred"] = times.ToString(); n.Stirred = w.Tick; w.Cue("splash", rim, .5f); if (times == 1) w.Tell("Lye, and the blue of eleven houses. Something heavy lies at the bottom.", 300); else if (times == 4) w.Tell("The pole goes round easily. Nothing holds it any more.", 280); }) { Reach = 2.4f, When = w => Free(w) && w.Tick - Of(w).Stirred > Stirs });
    }
    private static bool Burns(ProjectGame w) => w.Fact("lantern.light") switch { "lit" => true, "out" => false, _ => (w.Hour is > 16.6f or < 7) && !Tale.Doors.Lost(w, Three.Lamps) };
    /// <summary>How far a door of the street stands open because of the drum.</summary>
    internal static float Width(ProjectGame w, int house) { float t = w.Tick - Of(w).Doors - house % 5 * 11; return house is 22 or 23 or 24 or 14 && t is > 0 and < 430 ? .13f : 0; }

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); if (!n.Set) { n.Set = true; n.Turn = n.Before = n.Goal = w.Fact("lantern.side") is "shut" or "open" ? PI : 0; } int now = w.Tick;
        if (now - n.Struck == 7) { var skin = On(Head, Drum); w.Cue("marsh-drum", skin, 1); w.Cue("thud", skin, .8f); } if (now == n.Answer) { var far = w.Hunter.Eyes + new Vector3(-60, 40, 90); w.Cue("marsh-drum", far, .9f); w.Tell("From the mountain something answers. Its drum is larger.", 320); } if (now == n.Answer + 95) w.Cue("marsh-drum", w.Hunter.Eyes + new Vector3(-60, 40, 90), .7f);
        int stirs = now - n.Stirred; if (stirs is 30 or 62 or 104) w.Cue(stirs == 62 ? "wade" : "splash", On(Washing, Tub with { Y = Rim }), .4f); if (stirs == 84 && w.Fact("tub.stirred") == "3") { w.Cue("cloth", On(Washing, Tub with { Y = Rim }), .9f); w.Tell("A sleeve lays itself around the pole, holds it, and lets go.", 320); }
        // Once the eye is open it looks after whoever goes by, but only while he looks somewhere else.
        n.Before = n.Turn; if (w.Fact("lantern.side") == "open" && now - n.Turned > 150) { var o = On(Lamps, Lamp); var to = w.Hunter.Eyes - o; float far = Exact.Far(w.Hunter.Feet, o); if (far is > .6f and < 30 && Exact.Dot(w.Hunter.Sight, Exact.Unit(-to)) < .72f) { float wish = (float)Math.Atan2(to.X, to.Z) - Lamps.At.Turn - PI; n.Goal = n.Turn + (float)Math.IEEERemainder(wish - n.Turn, Math.Tau); } }
        float left = n.Goal - n.Turn; n.Turn += Math.Clamp(left * .055f, -.075f, .075f); if (Math.Abs(left) < .002f) n.Turn = n.Goal;
        if (w.Fact("lantern.light") != "" && Exact.Far(w.Hunter.Feet, On(Lamps, Lamp)) > 130) w.Facts.Remove("lantern.light");
    }

    // ---------------------------------------------------------------- the picture

    private static ParticleEmitter[]? _steam;
    public static void Draw(Canvas canvas, ProjectGame w, float glow)
    {
        float away = Vector3.Distance(canvas.Eye, Momiji.On(-14, 1)); if (away > 190) return; var n = Of(w); float now = w.Tick - 1 + canvas.Blend, t = canvas.Time;
        // The drum: the mallet leans at it, and swings when it is used.
        float hit = now - n.Struck; Body.Draw(canvas, Here(Head, Drum)); float shake = hit is > 7 and < 70 ? 1 + 1.6f * Exp(-(hit - 7) * .07f) * Sin((hit - 7) * 1.7f) : 1; Skin.Draw(canvas, Matrix4x4.CreateScale(1, 1, shake) * Here(Head, Drum + new Vector3(0, 0, Long / 2 - .005f)), RenderPass.Color, true);
        if (away < 70) { Notches.Draw(canvas, Here(Head, Post), RenderPass.Color); float swing = hit is >= 0 and < 34 ? hit < 7 ? hit / 7 : 1 - (hit - 7) / 27 : 0; swing = swing * swing * (3 - 2 * swing); Mallet.Draw(canvas, Matrix4x4.CreateRotationX(float.Lerp(-.16f, -1.15f, swing)) * Matrix4x4.CreateTranslation(Vector3.Lerp(new(.92f, -.52f, .52f), new(.12f, .02f, Long / 2 + .20f), swing)) * Here(Head, Drum), moves: true); }
        // The lantern sways as a thing sways that weighs as much as a child.
        bool open = w.Fact("lantern.side") is "open" or "away", lit = Burns(w); int side = open ? 1 : 0; float turn = float.Lerp(n.Before, n.Turn, canvas.Blend); var hang = Matrix4x4.CreateRotationY(turn + .05f * Sin(t * .31f)) * Matrix4x4.CreateTranslation(0, -1.85f, 0) * Matrix4x4.CreateRotationZ(.022f * Sin(t * .9f)) * Matrix4x4.CreateRotationX(.015f * Sin(t * .7f + 1)) * Matrix4x4.CreateTranslation(0, 1.85f, 0) * Here(Lamps, Lamp);
        Gallows.Draw(canvas, Here(Lamps, Lamp)); if (lit) { float flicker = 1 + .05f * Sin(t * 7.3f) + .04f * Sin(t * 17.1f); Lit[side].Draw(canvas, hang, RenderPass.Color, true, light: Max(.24f, glow * .42f) * flicker); Caps[0].Draw(canvas, hang, RenderPass.Color, true); canvas.Lights.Add(LocalLight.Point(On(Lamps, Lamp + new Vector3(0, -.1f, .1f)), new Vector3(1, .56f, .24f) * .62f * Math.Clamp(glow * 1.6f, .10f, 1) * flicker, 13, away < 40) with { Scatter = .35f, Falloff = 1.3f, Layers = LocalLight.AllLayers }); } else Papers[side].Draw(canvas, hang, RenderPass.Color, true);
        // The tub: the pole goes round twice and comes to rest where it was.
        float stir = Math.Clamp((now - n.Stirred) / (Stirs - 20), 0, 1); stir = stir * stir * (3 - 2 * stir); float round = stir * 2 * Tau + .7f; Vat.Draw(canvas, Here(Washing, Tub)); if (away > 90) return; var water = Here(Washing, Tub with { Y = Rim - .20f + .008f * Sin(t * 1.3f) }); Suds.Draw(canvas, Matrix4x4.CreateRotationY(-round * .8f - .05f * Sin(t * .2f)) * water, RenderPass.Color, true); var pole = Matrix4x4.CreateRotationZ(.32f) * Matrix4x4.CreateTranslation(-.42f, 0, 0) * Matrix4x4.CreateRotationY(-round) * water; Pole.Draw(canvas, pole, moves: true);
        float since = now - n.Stirred; if (w.Fact("tub.stirred") == "3" && since is > 46 and < 170) { float up = Math.Clamp((since - 46) / 36, 0, 1) * Math.Clamp((170 - since) / 30, 0, 1); up = up * up * (3 - 2 * up); Sleeve.Draw(canvas, Matrix4x4.CreateTranslation(0, -.62f * (1 - up), 0) * pole, moves: true); }
        if (away > 80 || w.Hour is < 5.5f or > 20) return; foreach (var one in _steam ??= [new(EffectLibrary.Smoke(.16f, .52f).Layers[0].Effect, 51, On(Washing, Tub with { Y = Rim }), 0), new(EffectLibrary.Smoke(.34f, .46f).Layers[0].Effect, 52, Washing.At.On(Washing.House.Hood.X, Washing.House.Hood.Y, Washing.House.Hood.Z), 0)]) { one.Advance(canvas.Time); one.Draw(canvas.Scene); }
    }
}
