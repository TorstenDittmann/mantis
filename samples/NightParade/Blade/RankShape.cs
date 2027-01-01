using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;

namespace MantisProject.Blade;

/// <summary>How one of the soldiers stands at a moment: what the rules know, and the picture between two of them.</summary>
internal readonly record struct RankPose(Vector3 Feet, Vector3 Ahead, float Up, float Level, float Reach, float Lean, float Sway, float Step, Vector3 Aim)
{
    public static RankPose Between(in RankPose a, in RankPose b, float t) => new(Vector3.Lerp(a.Feet, b.Feet, t), Turn(a.Ahead, b.Ahead, t), float.Lerp(a.Up, b.Up, t), float.Lerp(a.Level, b.Level, t), float.Lerp(a.Reach, b.Reach, t), float.Lerp(a.Lean, b.Lean, t), float.Lerp(a.Sway, b.Sway, t), float.Lerp(a.Step, b.Step, t), Turn(a.Aim, b.Aim, t));
    /// <summary>Hit, it bends to where the steel went, see <see cref="Give"/>.</summary>
    public RankPose Gives(Vector3 push) => push == default ? this : this with { Lean = Lean + .34f * Vector3.Dot(push, Ahead), Sway = Sway + .34f * Vector3.Dot(push, new(-Ahead.Z, 0, Ahead.X)), Feet = Feet + push * .06f };
    private static Vector3 Turn(Vector3 a, Vector3 b, float t) { var m = Vector3.Lerp(a, b, t); return m.LengthSquared() > 1e-6f ? Vector3.Normalize(m) : b; }
}

internal enum Bears { Spear, Stump, Fan }

/// <summary>
/// A foot soldier of whom only the armour is left: hat, breast, skirts, sleeves, shins, and a spear longer than two men. Nobody is in it. What holds it upright are fireflies, and one sees them
/// through every gap. The same pieces lie in the mud by day, so it falls into them and rises out of them on the same way. Lengths are metres, he looks along Z.
/// </summary>
internal sealed class RankShape
{
    /// <summary>The shaft before and behind the right hand, and what is left of it when it is cut.</summary>
    public const float Fore = 2.45f, Aft = .62f, Short = .85f;
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 2100 + s);
    private static float Wave(float x, float y, uint s = 0) => Maker.Wave(x, y, 2150 + s);

    private static readonly Look Rust = new("castiron", new Wear(.75f, .35f, .05f, .2f) { Uneven = 1, Relief = 1.3f, Both = true, Tint = new(.62f, .34f, .20f, .75f) }), Pole = new("floor", new Wear(1, .12f, .06f, 0) { Uneven = .9f, Relief = .7f, Tint = new(.40f, .32f, .22f, 1) }), /* Whetted bone white and not a mirror: steel shows the black water, and then nobody sees the point come. */ Edge = new("steel", new Wear(.45f, .4f)) { Plain = new(new(.50f, .52f, .52f, 1), 0, .5f, new(.0050f, .0060f, .0056f)) }, Gold = new("lacquer", new Wear(.7f, .5f) { Uneven = 1, Tint = new(.62f, .43f, .15f, .9f) }),
        Rag = new("canvas", new Wear(.75f, .1f) { Uneven = 1, Both = true, Tint = new(.085f, .085f, .095f, .6f), Thin = new(.05f, .06f, .04f) }), Weed = new("washi", new Wear(.4f, 0) { Uneven = .6f, Both = true, Tint = new(.055f, .075f, .022f, .3f) });
    /// <summary>The north wears blue black, the south old red, so that one knows from far away whom one has before one.</summary>
    private static readonly Look[] Lacquers = [new("lacquer", new Wear(.45f, .5f) { Uneven = .6f, Both = true, Tint = new(.055f, .085f, .165f, .95f) }), new("lacquer", new Wear(.45f, .5f) { Uneven = .6f, Both = true, Tint = new(.205f, .036f, .027f, .93f) })];
    private static Look Lacquer(int side) => Lacquers[side < 0 ? 0 : 1];
    private static readonly Look[] Cords = [new("rope", new Wear(.55f, 0) { Tint = new(.60f, .56f, .44f, .7f) }), new("rope", new Wear(.55f, 0) { Tint = new(.62f, .42f, .16f, .7f) })];
    /// <summary>Where the lacquer has come off, the iron under it is red. How far that has gone at a point.</summary>
    private static Vector4 Worn(float x, float y, float light) { float r = Math.Clamp((Wave(x * 2.2f, y * 2.2f, 60) - .22f) * 2.4f, 0, 1); return new(Vector3.Lerp(Vector3.One, new(1.9f, 1.25f, .90f), r) * (.55f + .6f * light), 1); }
    private static Look Cord(int side) => Cords[side < 0 ? 0 : 1];
    private const float Tau = MathF.Tau, Pi = MathF.PI;
    private static (float S, float C) At(float a) => MathF.SinCos(a);

    /// <summary>How finely the piece that is being made is cut: 0 beside you, 1 from a few steps, 2 from across the marsh.</summary>
    [ThreadStatic] private static int Step;
    private static int Parts(int n, int least) => Math.Max(least, (int)MathF.Round(n * (Step == 0 ? .72f : Step == 1 ? .36f : .2f)));
    private static void Sheet(Maker m, Look look, Func<float, float, Vector3> at, int columns, int rows, Vector3 toward, Func<float, float, Vector2> uv, Func<float, float, Vector4>? color = null, Func<float, float, Vector3, Vector3>? normal = null, Func<float, float, bool>? gone = null) => m.Sheet(look, at, columns < 4 ? Step == 0 ? columns : 1 : Parts(columns, columns > 20 ? 8 : 3), rows < 4 ? Step == 0 ? Math.Min(rows, 2) : 1 : Parts(rows, 2), toward, uv, color, normal, gone);
    /// <summary>Thin things have fewer sides from the start, and from afar only those stay that one can see there.</summary>
    private static void String(Maker m, Look look, float r, params Vector3[] points) { if (Step == 2) return; if (Step == 0) points = [points[0], .. Enumerable.Range(0, points.Length - 1).SelectMany(i => (Vector3[])[Vector3.Lerp(points[i], points[i + 1], .25f), Vector3.Lerp(points[i], points[i + 1], .75f)]), points[^1]]; m.Tube(look, points, _ => r, null, Step == 0 ? 4 : 3); }
    private static void Rod(Maker m, Look look, Vector3[] points, Func<float, float> r, Vector3? tint, int sides, float[]? _ = null, int spin = 0, bool ends = false) { if (Step > 0 && points.Length > 12) points = [.. points.Where((_, i) => i % (Step == 1 ? 3 : 6) == 0 || i == points.Length - 1)]; if (Step == 2 && points.Length < 5 && r(0) < .011f) return; m.Tube(look, points, r, tint, Step == 0 ? Math.Min(sides, 7) : sides < 4 ? sides : Step == 1 ? 5 : 3, null, spin, ends); }
    private static void Bound(Maker m, Look look, Vector3 at, Vector3 axis, float radius, float cord, int turns) { if (Step == 0) m.Lash(look, at, axis, radius, cord, Math.Min(turns, 4), false); else m.Tube(look, [at - axis * (cord * turns * .8f), at + axis * (cord * turns * .8f)], _ => radius + cord, new(.8f, .8f, .8f), Step == 1 ? 6 : 4); }
    private static void Rivet(Maker m, Look look, Vector3 at, Vector3 size, float a, float b, Vector3? tint, int sides) { if (Step == 0) { var o = Vector3.Normalize(at with { Y = 0 }); m.Tube(look, [at, at + o * (size.X * .45f)], t => size.X * (.5f - .35f * t), tint, 5, null, 0, true); } }
    private static void Blade(Maker m, Look look, Vector3 a, Vector3 b, float wide, Vector3 tint, Vector3 sag = default) { if (Step < 2) m.Stalk(look, a, b, wide, tint, sag); }

    /// <summary>What hung in the water for so long: a few strands of weed from an edge.</summary>
    private static void Weeds(Maker m, Vector3 from, int seed, int many, float long_) { for (int k = 0; k < many; k++) { var a = from + new Vector3((Dice(seed + k) - .5f) * .10f, 0, (Dice(seed + k, 1) - .5f) * .05f); Blade(m, Weed, a, a - new Vector3((Dice(seed + k, 2) - .5f) * .05f, long_ * (.5f + .7f * Dice(seed + k, 3)), 0), .020f, new(1, 1, 1), new((Dice(seed + k, 4) - .5f) * .03f, 0, .015f)); } }
    /// <summary>The sign of an army: the north has a moon that is nearly gone, the south three drops.</summary>
    private static void Crest(Maker m, int side, float size, Func<float, float, Vector3> on)
    {
        if (side < 0) Sheet(m, Gold, (u, v) => { float a = .55f + u * (Tau - 1.1f), thick = .30f * MathF.Pow(MathF.Max(0, MathF.Sin(u * Pi)), .7f), r = 1 - thick * v; var (s, c) = At(a + Pi / 2); return on(s * r * size, c * r * size); }, 30, 2, Vector3.UnitZ, (u, v) => new(u * .2f, v * .03f));
        else for (int k = 0; k < 3; k++) { int j = k; Sheet(m, Gold, (u, v) => { var (s, c) = At(u * Tau); var (os, oc) = At(j * Tau / 3); float r = .40f * v; return on((os * .52f + s * r) * size, (oc * .52f + c * r) * size); }, 18, 2, Vector3.UnitZ, (u, v) => new(u * .1f, v * .04f)); }
    }

    // ---------------------------------------------------------------- the pieces

    /// <summary>A hat of iron, as a whole village got them on one day. An arrow has gone through it.</summary>
    private static void Hat(Maker m, int side, bool officer)
    {
        Vector3 On(float u, float v) { var (s, c) = At(u * Tau); float r = .335f * v * (1 + .020f * Wave(u * 9, 3)), dent = .034f * MathF.Exp(-(MathF.Pow(MathF.Sin((u - .62f) * Pi) * 5, 2) + MathF.Pow((v - .55f) * 5, 2))); return new(s * r, .235f * (1 - MathF.Pow(v, .92f)) - dent - (v > .93f ? .006f * (v - .93f) / .07f : 0), c * r); }
        Sheet(m, Lacquer(side), On, 56, 14, Vector3.UnitY, (u, v) => new(u * 1.3f, v * .24f), (u, v) => Worn(MathF.Sin(u * Tau) * .65f, MathF.Cos(u * Tau) * .65f + v * 1.4f, .7f + .5f * Dice((int)(u * 30))), (u, v, n) => n.Y < 0 ? -n : n, (u, v) => MathF.Abs(u - .13f) < .012f && MathF.Abs(v - .52f) < .06f || Wave(u * 13, v * 5, 7) > .62f && v > .72f);
        Sheet(m, Rust, (u, v) => On(u, v) - new Vector3(0, .005f, 0), 34, 6, -Vector3.UnitY, (u, v) => new(u * 1.3f, v * .24f), (_, _) => new(.55f, .5f, .5f, 1), (u, v, n) => n.Y > 0 ? -n : n);
        var rim = new Vector3[41]; for (int i = 0; i <= 40; i++) rim[i] = On(i / 40f, 1); Rod(m, Rust, rim, _ => .0085f, null, 6);
        Crest(m, side, .082f, (x, y) => { float v = .60f - y * 2.6f, u = x / (Tau * .335f * MathF.Max(.2f, v)); return On(u < 0 ? u + 1 : u, v) + new Vector3(0, .0050f, .0050f); });
        if (officer) { foreach (int s in (int[])[-1, 1]) Rod(m, Gold, [new(s * .03f, .13f, .13f), new(s * .12f, .24f, .15f), new(s * .21f, .38f, .12f), new(s * .20f, .56f, .06f)], t => .0200f - .0165f * t, null, 7); }
        foreach (int s in (int[])[-1, 1]) String(m, Cord(side), .0085f, new Vector3(s * .13f, .055f, .01f), new Vector3(s * .085f, -.05f, .045f), new Vector3(s * .012f, -.145f, .085f)); Weeds(m, new(-.18f, .01f, -.22f), 5, 3, .30f);
    }

    /// <summary>The breast: as broad as a barrel, three plates one over the other, and skirts that hang from it on cords. One can look down into it, and it is empty.</summary>
    private static void Chest(Maker m, int side, bool officer)
    {
        // The origin is the hip. The neck is at .50, the skirts end at -.30.
        Vector3 On(float u, float y) { var (s, c) = At(u * Tau); float t = Math.Clamp((y - .02f) / .46f, 0, 1), w = float.Lerp(.160f, .262f, MathF.Sin(t * 1.9f)), d = float.Lerp(.130f, .212f, MathF.Sin(t * 1.9f)); return new(s * w, y, c * d + .012f * t); }
        for (int row = 0; row < 3; row++)
        {
            float low = .02f + row * .130f; int k = row;
            Sheet(m, Lacquer(side), (u, v) => { var p = On(u, low + v * .146f); var o = Vector3.Normalize(new(p.X, 0, p.Z)); return p + o * (.0070f * (2 - k) + .016f * (1 - v) * (1 - v) + .0025f * Wave(MathF.Sin(u * Tau) * 1.75f, k * 3 + v + MathF.Cos(u * Tau) * 1.75f)); }, 60, 3, Vector3.UnitZ, (u, v) => new(u * 1.05f, low + v * .146f), (u, v) => Worn(MathF.Sin(u * Tau) * .64f, MathF.Cos(u * Tau) * .64f + k * .5f + v * .4f + side * 3, .75f + .5f * Wave(MathF.Sin(u * Tau), k * 2 + MathF.Cos(u * Tau), 9)), (u, v, n) => { var p = On(u, 0); return n.X * p.X + n.Z * p.Z < 0 ? -n : n; }, (u, v) => low + v * .146f > .30f + .16f * MathF.Pow(MathF.Abs(MathF.Cos(u * Tau)), .7f) || side * (u - .5f) > .30f && side * (u - .5f) < .335f && k is 1 or 2 && v is > .2f and < .8f);
        }
        // Inside it is black.
        Sheet(m, Rag, (u, v) => { var p = On(u, .03f + v * .40f); return new(p.X * .93f, p.Y, p.Z * .93f); }, 30, 5, Vector3.UnitZ, (u, v) => new(u * 1.1f, v * .4f), (_, _) => new(.35f, .35f, .35f, 1), null, (u, v) => .03f + v * .40f > .30f + .13f * MathF.Pow(MathF.Abs(MathF.Cos(u * Tau)), .7f));
        foreach (int s in (int[])[-1, 1]) { Sheet(m, Rust, (u, v) => { float a = -.95f + v * 1.95f; return new(s * (.105f + (u - .5f) * .085f), .425f + .085f * MathF.Cos(a), -.190f * MathF.Sin(-a)); }, 3, 12, Vector3.UnitY, (u, v) => new(u * .05f, v * .3f), null, (u, v, n) => n.Y < 0 ? -n : n); String(m, Cord(side), .010f, new Vector3(s * .105f, .44f, .165f), new Vector3(s * .090f, .39f, .215f), new Vector3(s * .115f, .345f, .222f)); }
        Crest(m, side, .098f, (x, y) => { float u = x / 1.05f, h = .25f + y; var p = On(u < 0 ? u + 1 : u, h); var o = Vector3.Normalize(new(p.X, 0, p.Z)); return p + o * .036f; });
        if (officer) { Rod(m, Cord(side), [new(-.19f, .08f, .02f), new(-.11f, .065f, .17f), new(.11f, .065f, .17f), new(.19f, .08f, .02f), new(.11f, .08f, -.16f), new(-.11f, .08f, -.16f), new(-.19f, .08f, .02f)], _ => .030f, null, 8); }
        // Five broad skirts of three plates that stand away from the hips. Some have lost one.
        for (int k = 0; k < 5; k++)
        {
            float a = k / 5f * Tau; int plates = Dice(k, 20) < .3f ? 2 : 3; var (s, c) = At(a); var out_ = new Vector3(s, 0, c); var along = new Vector3(c, 0, -s);
            var waist = On(a / Tau, .02f); float swing = .42f + .16f * Dice(k, 21); Vector3 P(float x, float down) => waist + along * (x * (1 + down * .8f)) + out_ * (.010f + swing * down + -.45f * x * x) - new Vector3(0, .035f + down, 0);
            foreach (float x in (float[])[-.062f, .062f]) String(m, Cord(side), .0085f, waist + along * x + out_ * .006f + new Vector3(0, .012f, 0), P(x, .02f) + out_ * .008f, P(x, .104f * plates - .03f) + out_ * .012f);
            for (int r = 0; r < plates; r++) { int j = r; Sheet(m, Lacquer(side), (u, v) => P((u - .5f) * .225f, j * .100f + v * .116f) + out_ * (.006f * j + .016f * v), 8, 2, out_, (u, v) => new(u * .165f + k * .3f, v * .074f + j * .1f), (u, v) => Worn(k + u * .6f, j * .4f + v * .4f + side * 7, .65f + .6f * Dice(k * 5 + j, 22)), (u, v, n) => Vector3.Normalize((Vector3.Dot(n, out_) < 0 ? -n : n) + along * ((u - .5f) * 1.1f) + new Vector3(0, .5f * (v - .5f) - .15f * j + .1f * Dice(k * 5 + j, 24), 0)), (u, v) => Dice(k * 5 + j, 23) > .8f && u + v > 1.45f); }
        }
        Weeds(m, new(.17f, .04f, .12f), 31, 3, .46f);
    }

    /// <summary>The arm from the shoulder to the elbow, or from there to the knuckles: rotten cloth with rods of iron sewn on it. It hangs along -Y from the origin.</summary>
    private static void Sleeve(Maker m, int side, bool lower)
    {
        float long_ = lower ? .27f : .28f; float R(float t) => lower ? .078f - .034f * t : .074f + .008f * t;
        Sheet(m, Rag, (u, v) => { var (s, c) = At(u * Tau); float r = R(v) * (1 + .10f * Wave(u * 5, v * 4, lower ? 31u : 32u)); return new(s * r, -v * long_, c * r); }, 20, 9, Vector3.UnitZ, (u, v) => new(u * .4f, v * long_), (_, v) => new(Vector3.One * (.9f - .25f * v), 1), (u, v, n) => { var (s, c) = At(u * Tau); return n.X * s + n.Z * c < 0 ? -n : n; }, (u, v) => Wave(u * 6, v * 5, lower ? 33u : 34u) > (lower ? .42f : .46f));
        for (int k = 0; k < (lower ? 3 : 0); k++) { float a = (k - 1) * .74f; Sheet(m, Rust, (u, v) => { var (s, c) = At(a + (u - .5f) * .56f); float r = R(.1f + .8f * v) + .013f; return new(s * r, -(.1f + .8f * v) * long_, c * r); }, 2, 5, Vector3.UnitZ, (u, v) => new(u * .02f + k * .1f, v * long_), null, (u, v, n) => { var (s, c) = At(a); return n.X * s + n.Z * c < 0 ? -n : n; }); }
        // The shoulder plate is the largest thing on him: three broad steps that stand away from the arm.
        if (!lower) for (int row = 0; row < 3; row++) { int j = row; Sheet(m, Lacquer(side), (u, v) => { var (s, c) = At((u - .5f) * (2.0f - .12f * j)); float down = j * .098f + v * .118f, r = .096f + .27f * down + .014f * v * v + .004f * (2 - j); return new(s * r * 1.12f, .075f - down, c * r); }, 8, 2, Vector3.UnitZ, (u, v) => new(u * .3f, j * .1f + v * .12f), (u, v) => Worn(u * .8f + j, v * .6f + side, .7f + .5f * v), (u, v, n) => { var (s, c) = At((u - .5f) * 2.0f); return n.X * s + n.Z * c < 0 ? -n : n; }, (u, v) => j == 2 && side * (u - .5f) > .18f && v > .45f); }
        if (!lower) foreach (int s in (int[])[-1, 1]) String(m, Cord(side), .0080f, new Vector3(s * .050f, .085f, .080f), new Vector3(s * .062f, .0f, .128f), new Vector3(s * .072f, -.150f, .172f));
        // The plate over the back of a hand, bent as if one still held something.
        else { Sheet(m, Rust, (u, v) => { var (s, c) = At((u - .5f) * 2.0f); float r = .054f; return new(s * r, -.255f - .100f * v, c * r * (1 - .55f * v * v) + .006f); }, 8, 6, Vector3.UnitZ, (u, v) => new(u * .08f, v * .1f), null, (u, v, n) => n.Z < 0 ? -n : n); for (int f = 0; f < 4; f++) { float x = (f - 1.5f) * .024f; Rod(m, Rag, [new(x, -.335f, .026f), new(x, -.365f, .008f), new(x * .95f, -.362f, -.020f), new(x * .9f, -.335f, -.030f)], t => .0135f - .003f * t, new(.8f, .75f, .7f), 5); } }
    }

    /// <summary>A shin: three plates round nothing, tied twice, and a straw shoe. The origin is the sole.</summary>
    private static void Shin(Maker m, int side)
    {
        for (int k = 0; k < 3; k++) { float a = (k - 1) * .82f; Sheet(m, k == 1 ? Lacquer(side) : Rust, (u, v) => { var (s, c) = At(a + (u - .5f) * .70f); float r = .058f + .038f * MathF.Sin(v * 2.2f); return new(s * r, .075f + .32f * v, c * r); }, 2, 6, Vector3.UnitZ, (u, v) => new(u * .03f + k * .1f, v * .32f), (_, _) => new(Vector3.One * (.7f + .5f * Dice(k, 40)), 1), (u, v, n) => { var (s, c) = At(a); return n.X * s + n.Z * c < 0 ? -n : n; }, (u, v) => k == 2 && v > .7f); }
        foreach (float y in (float[])[.14f, .32f]) Bound(m, Cord(side), new(0, y, 0), Vector3.UnitY, .082f, .0080f, 2); m.Slab(Looks.Straw, new(0, .018f, .045f), new(.125f, .040f, .285f), 0, new(.42f, .36f, .27f), 4, null, Step == 0 ? 20 : Step == 1 ? 10 : 6); foreach (int s in (int[])[-1, 1]) String(m, Looks.Rope, .0045f, new Vector3(s * .036f, .025f, .02f), new Vector3(0, .062f, .075f), new Vector3(-s * .012f, .028f, .135f)); Weeds(m, new(0, .12f, -.05f), 61 + side, 3, .12f);
    }

    /// <summary>The spear along Z. The right hand is at the origin.</summary>
    private static void Spear(Maker m, int side, bool whole)
    {
        float end = whole ? Fore - .46f : Short; Rod(m, Pole, [.. Enumerable.Range(0, 24).Select(i => { float t = i / 23f, z = float.Lerp(-Aft, end, t); return new Vector3(.004f * MathF.Sin(z * 2.3f), .006f * MathF.Sin(z * 1.4f + 1), z); })], t => .0215f - .0040f * t, null, 10, null, 0, true);
        if (!whole) { for (int k = 0; k < 9; k++) { var a = new Vector3((Dice(k, 50) - .5f) * .020f, (Dice(k, 51) - .5f) * .020f, end - .05f); Rod(m, Pole, [a, a + new Vector3((Dice(k, 52) - .5f) * .02f, (Dice(k, 53) - .5f) * .02f, .06f + .13f * Dice(k, 54))], t => .0048f * (1 - t) + .0006f, new(1.9f, 1.7f, 1.4f), 5); } return; }
        Rod(m, Rust, [new(0, 0, end - .06f), new(0, 0, end + .06f)], t => .0260f - .003f * t, null, 10, null, 0, true); Bound(m, Cord(side), new(0, 0, end - .13f), Vector3.UnitZ, .021f, .0060f, 6);
        // A straight blade with three faces, and a tassel that keeps the water from the hands.
        Rod(m, Edge, [new(0, 0, end + .05f), new(0, 0, end + .11f), new(0, 0, end + .22f), new(0, 0, Fore - .09f), new(0, 0, Fore)], t => t < .2f ? .016f : t < .8f ? .036f : .0015f, null, 3, null, 0, true); for (int k = 0; k < 9; k++) { var (s, c) = At(k * .7f); Blade(m, Cord(side), new(s * .017f, c * .017f, end - .16f), new(s * .030f, c * .030f - .09f - .08f * Dice(k, 55), end - .22f - .07f * Dice(k, 56)), .013f, new(1, 1, 1), new(0, -.01f, 0)); }
    }

    /// <summary>What an order is given with: a fan of iron on a stick. It lies along Z, the hand is at the origin.</summary>
    private static void Fan(Maker m, int side)
    {
        Rod(m, Lacquer(side), [new(0, 0, -.10f), new(0, 0, .16f), new(0, 0, .44f)], t => .0105f - .003f * t, null, 8, null, 0, true); Bound(m, Cord(side), new(0, 0, -.06f), Vector3.UnitZ, .0110f, .0030f, 10); String(m, Cord(side), .0042f, new Vector3(0, 0, -.10f), new Vector3(.02f, -.07f, -.13f), new Vector3(.01f, -.17f, -.12f));
        foreach (int s in (int[])[-1, 1]) Sheet(m, Lacquer(side), (u, v) => { var (sa, ca) = At(u * Tau); float r = v * (1 - .20f * MathF.Pow(MathF.Abs(MathF.Cos(u * Tau)), 9)); return new(sa * r * .160f, s * .0035f, .30f + ca * r * .185f); }, 34, 4, new(0, s, 0), (u, v) => new(u * .5f, v * .12f), null, (u, v, n) => n.Y * s < 0 ? -n : n); foreach (int s in (int[])[-1, 1]) Crest(m, side, .095f, (x, y) => new(x, s * .0070f, .30f + y));
        var rim = new Vector3[37]; for (int i = 0; i <= 36; i++) { var (sa, ca) = At(i / 36f * Tau); float r = 1 - .20f * MathF.Pow(MathF.Abs(ca), 9); rim[i] = new(sa * r * .160f, 0, .30f + ca * r * .185f); } Rod(m, Gold, rim, _ => .0100f, null, 6);
    }

    // ---------------------------------------------------------------- all of them together

    /// <summary>The layer of their spears. The flash of a blow stands just before the eyes, where the points are, and would burn them white.</summary>
    public const int Points = 1 << 5;
    private const int Hat_ = 0, Chief = 1, Chest_ = 2, Chiefs = 3, Upper = 4, Fore_ = 5, Shin_ = 6, Spear_ = 7, Stump = 8, Fan_ = 9, Kinds = 10;
    private static Maker Piece(int kind, int side) { var m = new Maker(); switch (kind) { case Hat_: Hat(m, side, false); break; case Chief: Hat(m, side, true); break; case Chest_: Chest(m, side, false); break; case Chiefs: Chest(m, side, true); break; case Upper: Sleeve(m, side, false); break; case Fore_: Sleeve(m, side, true); break; case Shin_: Shin(m, side); break; case Spear_: Spear(m, side, true); break; case Stump: Spear(m, side, false); break; default: Fan(m, side); break; } return m; }
    private static Maker Cut(int k, int side, int step) { Step = step; try { return Piece(k, side); } finally { Step = 0; } }
    private static Maker Close(int k, int side) => Cut(k, side, 0); private static Maker Further(int k, int side) => Cut(k, side, 1); private static Maker Away(int k, int side) => Cut(k, side, 2);
    // From close by with every look of its own, and from some steps away in one mesh.
    private static readonly Lazy<Mesh[]>[][] Made = [.. Enumerable.Range(0, 3).Select(step => Enumerable.Range(0, Kinds * 2).Select(i => new Lazy<Mesh[]>(() => Cut(i / 2, i % 2 * 2 - 1, step).Done(step > 0))).ToArray())];
    public static void Make() { foreach (var all in Made) foreach (var one in all) _ = one.Value; }
    public static IEnumerable<Mesh> Meshes => Made.SelectMany(a => a).SelectMany(l => l.Value);
    /// <summary>Which of the three is right from so far away.</summary>
    public static int Seen(float away) => away < 6.5f ? 0 : away < 17 ? 1 : 2;
    /// <summary>What one with a spear costs from close by, from some steps away, and from across the marsh.</summary>
    public static int[] Triangles => [.. ((Func<int, int>[])[k => Close(k, 1).Triangles, k => Further(k, 1).Triangles, k => Away(k, 1).Triangles]).Select(of => new[] { Hat_, Chest_, Upper, Upper, Fore_, Fore_, Shin_, Shin_, Spear_ }.Sum(of))];
    public static string Pieces => string.Join(", ", Enumerable.Range(0, Kinds).Select(k => $"{k}: {Close(k, 1).Triangles}/{Further(k, 1).Triangles}/{Away(k, 1).Triangles}"));

    private readonly List<Instance>[][] _all = [.. Enumerable.Range(0, 3).Select(_ => Enumerable.Range(0, Kinds * 2).Select(_ => new List<Instance>()).ToArray())];
    /// <summary>Where the light of one of them is now, for the fireflies: the hat, the breast, the hands and the point of the spear.</summary>
    public readonly record struct Held(Vector3 Head, Vector3 Heart, Vector3 Hand, Vector3 Tip);

    private static Matrix4x4 Frame(Vector3 at, Vector3 z, Vector3 up) { z = Vector3.Normalize(z); var x = Vector3.Normalize(Vector3.Cross(up, z)); var y = Vector3.Cross(z, x); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1); }
    /// <summary>A part that hangs along -Y between two points.</summary>
    private static Matrix4x4 Hang(Vector3 a, Vector3 b, Vector3 front) { var y = Vector3.Normalize(a - b); var x = Vector3.Normalize(Vector3.Cross(y, front)); var z = Vector3.Cross(x, y); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, a.X, a.Y, a.Z, 1); }
    private static Matrix4x4 Mixed(in Matrix4x4 lies, in Matrix4x4 stands, float t)
    {
        if (t >= 1) return stands; if (t <= 0) return lies; var a = Quaternion.CreateFromRotationMatrix(lies); var b = Quaternion.CreateFromRotationMatrix(stands); return Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(a, b, t)) * Matrix4x4.CreateTranslation(Vector3.Lerp(lies.Translation, stands.Translation, t));
    }

    // How an armour ends that nobody is in: it stands to attention once more, and then every piece falls for itself.
    private const float Gone = 46;
    /// <summary>One piece on its way down: it waits, falls, and knocks on the ground once.</summary>
    private static Matrix4x4 Drops(in Matrix4x4 from, Matrix4x4 to, float t, float start, float takes)
    {
        if (t <= start) return from; float q = MathF.Min(1, (t - start) / takes), b = (t - start - takes) / 9, y = float.Lerp(from.M42, to.M42, q * q) + (b is > 0 and < 1 ? .045f * MathF.Sin(b * Pi) : 0); var a = Mixed(to, from, 1 - q); a.M42 = y; return a;
    }
    /// <summary>The hat comes down on its rim, rolls away from the hunter in a bow, and lies down turning.</summary>
    private static Matrix4x4 Rolls(in Matrix4x4 from, Vector3 at, Vector3 way, Vector3 side, float t)
    {
        const float R = .335f, Down = Gone + 10, Lands = Down + 30; float u = Math.Clamp((t - Lands) / 84, 0, 1), gone = 2.1f * (1 - (1 - u) * (1 - u)), v = Easing.Smooth(Math.Clamp((t - Lands - 56) / 44, 0, 1)); var spot = at + way * (.25f + gone) + side * (.75f * u * u);
        var axle = Vector3.Normalize(Vector3.Lerp(side - way * (.5f * u), Vector3.UnitY, v) + way * (.30f * MathF.Sin(v * 17) * v * (1 - v) * 3)); var spin = Vector3.Cross(axle, way); spin = spin.LengthSquared() > .001f ? Vector3.Normalize(spin) : Vector3.UnitZ; var on = Vector3.Cross(spin, axle); var (s, c) = At(gone / R); var z = on * c + spin * s; var x = Vector3.Cross(axle, z);
        spot.Y = Ground.Height(spot.X, spot.Z) + .012f + R * MathF.Sqrt(MathF.Max(0, 1 - axle.Y * axle.Y)); return Drops(from, new(x.X, x.Y, x.Z, 0, axle.X, axle.Y, axle.Z, 0, z.X, z.Y, z.Z, 0, spot.X, spot.Y, spot.Z, 1), t, Down, Lands - Down);
    }
    /// <summary>In the marsh the last cut sends the hat up. It comes down on the water behind him and stays there.</summary>
    private static Matrix4x4 Floats(Vector3 feet, Vector3 way, Vector3 side, float water, int seed, float t)
    {
        const float Up = 3.1f, High = 1.62f; float lands = (Up + MathF.Sqrt(Up * Up + 19.6f * High)) / 9.8f, s = MathF.Min(t / 60, lands), since = MathF.Max(0, t / 60 - lands), rocks = .16f * MathF.Exp(-since * .5f) + .035f, on = since > 0 ? 1 : 0; float turn = Dice(seed, 90) * 2 - 1;
        var at = feet + way * ((1.0f + .7f * Dice(seed, 91)) * s / lands) + side * (turn * .8f * s / lands); at.Y = MathF.Max(water + .02f, feet.Y + High + Up * s - 4.9f * s * s) + on * .012f * MathF.Sin(since * 2.2f + seed); float flight = s / lands;
        return Matrix4x4.CreateRotationX(on > 0 ? rocks * MathF.Sin(since * 3.1f) : MathF.Tau * flight * (1 - .02f)) * Matrix4x4.CreateRotationZ(on * rocks * MathF.Cos(since * 2.6f + seed) * .7f) * Matrix4x4.CreateRotationY(turn * (4 * flight + .10f * MathF.Min(since, 40))) * Matrix4x4.CreateTranslation(at);
    }

    /// <summary>Lays all pieces of one soldier where they belong. The seed gives each his own place in the mud.</summary>
    public Held Add(RankPose p, int side, int seed, Bears bears, bool officer, float ground, int step, float light = 1, float falls = -1, float hatOff = -1)
    {
        var up = Vector3.UnitY; var ahead = p.Ahead; var right = new Vector3(-ahead.Z, 0, ahead.X); int k = side < 0 ? 0 : 1; var all = _all[step]; float brace = p.Level, tall = 1.0f + .05f * (Dice(seed, 70) - .5f); var tint = new Vector4(light, light, light, 1);
        // First the hat comes out of the water, then the breast, then the rest.
        bool dry = falls >= 0; var back = -ahead; Vector3 Land(int part, float far) { var spot = Mud(part, far) + back * .3f; if (dry) spot.Y = Ground.Height(spot.X, spot.Z) + .03f; return spot; }
        float T(float from, float to) => Easing.Smooth(Math.Clamp((p.Up - from) / (to - from), 0, 1)); float hatUp = T(0, .72f), chestUp = T(.12f, .85f), armUp = T(.35f, 1), legUp = T(.05f, .55f);
        Vector3 L(float x, float y, float z) => p.Feet + right * x + up * y + ahead * z;
        Vector3 Mud(int part, float far) { float a = Dice(seed * 7 + part, 71) * Tau, r = far * (.4f + .6f * Dice(seed * 7 + part, 72)); return new(p.Feet.X + MathF.Sin(a) * r, ground + .02f, p.Feet.Z + MathF.Cos(a) * r); }
        void Put(int kind, in Matrix4x4 at) => all[kind * 2 + k].Add(new(at, tint));

        // The body stands sideways behind its spear.
        float hip = (.84f - .10f * brace) * tall, turn = .55f * brace * (bears == Bears.Fan ? .3f : 1); var front = Vector3.TransformNormal(ahead, Matrix4x4.CreateRotationY(-turn)); var lean = Vector3.Normalize(up + ahead * (p.Lean + .12f * brace) + right * p.Sway); float bob = .018f * MathF.Abs(MathF.Sin(p.Step));
        var hips = L(0, hip - bob, 0); var chest = Frame(hips, front - lean * Vector3.Dot(front, lean), lean); var chestLies = Matrix4x4.CreateRotationX(-1.35f + .5f * Dice(seed, 73)) * Matrix4x4.CreateRotationY(Dice(seed, 74) * Tau) * Matrix4x4.CreateTranslation(Mud(1, .45f) + new Vector3(0, .035f, 0)); chest = dry ? Drops(chest, chestLies with { Translation = Land(1, .45f) + new Vector3(0, .02f, 0) }, falls, Gone + 5, 23) : Mixed(chestLies, chest, chestUp); Put(officer ? Chiefs : Chest_, chest);
        var look = Vector3.Normalize(Vector3.Lerp(front, p.Aim with { Y = 0 }, .85f)); var neck = Vector3.Transform(new Vector3(0, .50f, .01f), chest) + lean * .17f; var hat = Matrix4x4.CreateRotationX(.10f + .10f * brace) * Frame(neck, look - lean * Vector3.Dot(look, lean), lean); var stood = hat; hat = Mixed(Matrix4x4.CreateRotationX(.35f + .9f * Dice(seed, 75)) * Matrix4x4.CreateRotationY(Dice(seed, 76) * Tau) * Matrix4x4.CreateTranslation(Mud(2, .9f) + new Vector3(0, .03f, 0)), hat, hatUp); if (dry) hat = Rolls(stood, p.Feet, back, right, falls); else if (hatOff >= 0) { var floats = Floats(p.Feet, back, right, MathF.Max(ground, Marsh.Level), seed, hatOff); hat = p.Up > 0 && hatOff > 60 ? Mixed(floats, stood, hatUp) : floats; } Put(officer ? Chief : Hat_, hat);

        // Both hands are on the shaft: the right one at the hip, the left one before the breast. A spear that is not needed stands beside the foot.
        var level = Vector3.Normalize(Vector3.Lerp(up + right * .04f, p.Aim - up * .06f, Easing.Smooth(brace))); var hand = Vector3.Lerp(L(.27f, 1.02f, .16f), L(.20f, .90f, -.02f) + p.Aim * p.Reach, brace); Vector3 other = Vector3.Lerp(L(-.25f, .74f, .06f), hand + level * .62f, Easing.Smooth(MathF.Min(1, brace * 1.6f)));
        if (bears == Bears.Fan) { hand = Vector3.Lerp(L(.26f, .80f, .14f), L(.30f, 1.62f, .30f), brace) + ahead * (p.Reach * .5f) - up * (MathF.Max(0, p.Reach) * .8f); level = Vector3.Normalize(Vector3.Lerp(ahead * .5f - up, up + ahead * .35f, brace) + ahead * (MathF.Max(0, p.Reach) * 2.2f)); other = L(-.24f, .80f, .10f); }
        var staff = Frame(hand, level, MathF.Abs(level.Y) > .95f ? ahead : up); var lies = Matrix4x4.CreateRotationY(Dice(seed, 77) * Tau) * Matrix4x4.CreateTranslation(Mud(3, .5f) + new Vector3(0, .01f, 0)); staff = Mixed(lies, staff, armUp);
        if (dry)
        {
            // Its foot knocks on the road, then it stands by itself for a moment, and falls last.
            float knocks = Easing.Smooth(Math.Clamp((falls - 14) / 10, 0, 1)), q = Math.Clamp((falls - Gone - 24) / 40, 0, 1); var foot = new Vector3(hand.X, 0, hand.Z); foot.Y = Ground.Height(foot.X, foot.Z) + .02f; var aside = Vector3.Normalize(right + back * .8f); var (s, c) = At(q * q * Pi * .5f);
            var stands = foot + (up * c + aside * s) * Aft; staff = Frame(Vector3.Lerp(staff.Translation, stands, knocks), Vector3.Lerp(level, up * c + aside * s, knocks), ahead); if (knocks < 1) staff.Translation = Vector3.Lerp(hand, stands, knocks);
        }
        Put(bears == Bears.Spear ? Spear_ : bears == Bears.Stump ? Stump : Fan_, staff);
        foreach (int s in (int[])[-1, 1])
        {
            var shoulder = Vector3.Transform(new Vector3(-s * .275f, .40f, .0f), chest); var to = s > 0 ? hand : other; var d = to - shoulder; float far = MathF.Max(.05f, d.Length()), reach = .56f; if (far > reach) { to = shoulder + d * (reach / far); d = to - shoulder; far = reach; }
            // Where the elbow is: down and out.
            const float a = .28f, b = .285f; float x = (a * a - b * b + far * far) / (2 * far), h = MathF.Sqrt(MathF.Max(0, a * a - x * x)); var along = d / far; var pole = right * (s * .55f) - up - ahead * .25f; pole = Vector3.Normalize(pole - along * Vector3.Dot(pole, along)); var elbow = shoulder + along * x + pole * h;
            var outer = Vector3.Normalize(right * s + pole * .3f); var upper = Hang(shoulder, elbow, outer); var lower = Hang(elbow, to, Vector3.Normalize(outer + up * .6f)); var flat = Matrix4x4.CreateRotationX(1.5f) * Matrix4x4.CreateRotationY(Dice(seed * 3 + s, 78) * Tau);
            Put(Upper, dry ? Drops(upper, flat * Matrix4x4.CreateTranslation(Land(5 + s, .7f)), falls, Gone + 2 + s, 29) : Mixed(flat * Matrix4x4.CreateTranslation(Mud(5 + s, .7f)), upper, armUp)); Put(Fore_, dry ? Drops(lower, flat * Matrix4x4.CreateRotationY(.6f) * Matrix4x4.CreateTranslation(Land(8 + s, .9f)), falls, Gone + s, 25) : Mixed(flat * Matrix4x4.CreateRotationY(.6f) * Matrix4x4.CreateTranslation(Mud(8 + s, .9f)), lower, armUp));
            // Feet go one after the other. Braced, the left one stands before the right.
            float swing = MathF.Sin(p.Step + (s > 0 ? 0 : Pi)), lift = MathF.Max(0, MathF.Cos(p.Step + (s > 0 ? 0 : Pi))) * MathF.Min(1, p.Step > 0 ? 1 : 0); var foot = L(s * (.10f + .03f * brace), .09f * lift, (s > 0 ? -.26f : .24f) * brace + .19f * swing * (p.Step > 0 ? 1 : 0)); foot.Y += Ground.Height(foot.X, foot.Z) - p.Feet.Y; var shin = Frame(foot, front + ahead, Vector3.Normalize(Vector3.Lerp(hips - up * .1f, foot + up, .45f) - foot));
            var shinLies = Matrix4x4.CreateRotationX(1.45f) * Matrix4x4.CreateRotationY(Dice(seed * 5 + s, 79) * Tau); Put(Shin_, dry ? Drops(shin, shinLies * Matrix4x4.CreateTranslation(Land(11 + s, .6f)), falls, Gone + 9 + 2 * s, 12) : Mixed(shinLies * Matrix4x4.CreateTranslation(Mud(11 + s, .6f)), shin, legUp));
        }
        return new(hat.Translation, Vector3.Transform(new Vector3(0, .25f, 0), chest), staff.Translation, Vector3.Transform(new Vector3(0, 0, bears == Bears.Spear ? Fore : bears == Bears.Fan ? .3f : Short), staff));
    }

    public void Clear() { foreach (var a in _all) foreach (var l in a) l.Clear(); }
    public void Show(Canvas canvas, string id)
    {
        for (int step = 0; step < 3; step++) for (int i = 0; i < Kinds * 2; i++) if (_all[step][i] is { Count: > 0 } list) { Instance[] at = [.. list]; int n = 0; foreach (var mesh in Made[step][i].Value) canvas.Scene.Batches.Add(new(mesh, at) { Id = $"{id}-{i}-{step}-{n++}", Layers = i / 2 is Spear_ or Stump ? Points : 1 }); }
    }

    public static void Shows()
    {
        // Four of them: at ease, braced, the officer, and one who is just coming out of the water.
        var shape = new RankShape(); Show_("ranks", c =>
        {
            shape.Clear(); var z = Vector3.UnitZ; void One(float x, float up, float level, float reach, Bears bears, bool chief, int side, int seed) { var held = shape.Add(new(new(x, 0, 0), z, up, level, reach, 0, 0, 0, z), side, seed, bears, chief, 0, 0); c.Lights.Add(LocalLight.Point(held.Heart, new Vector3(.6f, .8f, .1f) * .05f, 1.5f)); }
            One(-1.6f, 1, 0, 0, Bears.Spear, false, -1, 1); One(-.5f, 1, 1, 0, Bears.Spear, false, 1, 2); One(.6f, 1, 1, 0, Bears.Fan, true, -1, 3); One(1.7f, .5f, 0, 0, Bears.Stump, false, 1, 4); shape.Show(c, "ranks");
        });
        static void Show_(string name, Action<Canvas> draw) => MantisProject.Show.Add(name, draw);
    }
}
