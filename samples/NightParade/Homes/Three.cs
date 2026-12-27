using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// Three houses of Momiji that one can enter, and nobody is in. In 34 lives whoever lights the lamps, in 35 whoever washes for the town, and in 25 lives nobody. Nobody says why its lamp burns all the same.
/// Facts: "washing.jacket" is "taken" while one carries it and "home" once it lies with the others, "washing.linen" what is left of a white robe a day later, "nobody.chest" whether somebody has opened it.
/// </summary>
internal static class Three
{
    public const int Lamps = 34, Washing = 35, Nobody = 25;
    private static float Dice(int k) => Maker.Dice(k, 2410);
    public static Dwelling[] All => _all ??= Make(); private static Dwelling[]? _all;
    private static Dwelling Of(int number) => All.First(d => d.Number == number);
    private static Dwelling[] Make()
    {
        Dwelling One(int number, float deep, int side, Action<Dwelling, Maker, Maker> things) { var (h, at) = Momiji.Lot_(number); return new(h, at, deep, side, things); }
        return [One(Lamps, 4.6f, -1, Lighter), One(Washing, 4.6f, 1, Washer), One(Nobody, 4.4f, 1, Kept)];
    }

    // ---------------------------------------------------------------- what lies in more than one of them

    private static readonly Look Rush = new("washi", new Wear(.1f, 0) { Uneven = .3f, Both = true, Tint = new(1.05f, 1.0f, .86f, .2f) }), Boy = new("canvas", new Wear(.12f, 0) { Both = true, Uneven = .7f, Tint = new(1, 1, 1, .1f), Thin = new(.11f, .12f, .13f) }), Oil = new("ash", default) { Plain = new(new(.10f, .055f, .012f, 1), 0, .06f) }, Rice = new("ash", new Wear(0, 0) { Uneven = .2f, Relief = 1.2f, Tint = new(2.1f, 2.05f, 1.9f, .1f) });
    private static readonly Vector3 Deep = new(.075f, .115f, .26f), Pale = new(.62f, .64f, .66f);

    /// <summary>Something folded, with a round edge toward whoever looks.</summary>
    internal static void Folded(Maker m, Look look, Vector3 tint, float wide, float deep, float high) => m.Sheet(look, (u, v) => { float a = v * Tau, c = Cos(a), s = Sin(a); return new((u - .5f) * wide, high / 2 + Sign(s) * Pow(Abs(s), .5f) * high * .49f + .003f * Sin(u * 9 + v * 6), Sign(c) * Pow(Abs(c), .35f) * deep / 2); }, m.Coarse ? 2 : 7, m.Coarse ? 10 : 24, Vector3.UnitY, (u, v) => new(u * wide, v * deep * 2), (u, v) => new(tint * (.9f + .16f * Maker.Wave(u * 4, v * 7, 2411)), 1), (u, v, n) => { var o = new Vector3(0, Sin(v * Tau), Cos(v * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });

    /// <summary>A robe on a rod that runs through its sleeves along X. It hangs down from the rod and shows its front to +Z.</summary>
    internal static void Robe(Maker m, Look look, Vector3 tint, float s, int seed, float long_ = 1.28f, bool right = true, Look? collar = null)
    {
        int few = m.Coarse || m.Spare ? 2 : 1; Vector4 Tone(float x, float y) => new(tint * (.92f + .14f * Maker.Wave(x * 3 + seed, y * 3, 2412)), 1); float Fold(float x, float v) => (.020f * Sin(x * 15 + seed * 1.7f) + .010f * Sin(x * 31 + seed)) * v;
        foreach (int f in (int[])[-1, 1])
        {
            m.Sheet(look, (u, v) => { float x = (u - .5f) * .62f * (1 + .12f * v); return new Vector3(x, -v * long_ - (f > 0 ? .03f * Exp(-x * x * 90) * (1 - v) : 0), f * (.014f + .030f * v) + Fold(x, v)) * s; }, 20 / few, 16 / few, new(0, 0, f), (u, v) => new(u * .62f * s, v * long_ * s), (u, v) => Tone(u, v));
            foreach (int e in (int[])[-1, 1]) if (e < 0 || right) m.Sheet(look, (u, v) => { float x = .30f + u * .36f; return new Vector3(e * x, -v * .50f - .02f * u, f * .013f + Fold(e * x, v * .8f)) * s; }, 10 / few, 10 / few, new(0, 0, f), (u, v) => new(u * .36f * s, v * .5f * s), (u, v) => Tone(u + 2, v));
        }
        // The collar crosses over the breast, left over right.
        foreach (int e in (int[])[1, -1]) m.Sheet(collar ?? look, (u, v) => { float x = e * (.085f - .125f * v) + (u - .5f) * .050f, y = -.02f - v * .52f; return new Vector3(x, y, .022f + .035f * v + (e < 0 ? .006f : .003f) + Fold(x, v * .4f)) * s; }, 2, 10 / few, Vector3.UnitZ, (u, v) => new(u * .05f, v * .5f), (u, v) => new((collar == null ? tint * .82f : Vector3.One) * (1 - .1f * v), 1));
    }

    private static string Numeral(int n) => (n / 10) switch { 1 => "十", 2 => "二十", _ => "三十" } + "一二三四五"[(n % 10) - 1];
    /// <summary>A tag of wood with the number of a house. It hangs from its upper edge and is read from +Z.</summary>
    private static void Tag(Maker m, string text, float wide, float high, bool struck = false)
    {
        m.Timber(Looks.Clean, new(0, 0, 0), new(0, -high, 0), wide, .008f, Vector3.UnitX, new(.98f, .84f, .66f), .0006f); float size = Min(wide * .66f, high * .88f / (text.Length * 1.12f)); Brushed.Write(m, text, new(-size / 2, -high * .07f, .0052f), new(size, 0, 0), new(0, -size, 0), .13f);
        if (struck) m.Quad(Looks.Brush, new(-wide * .16f, -high * .03f, .0070f), new(-wide * .02f, -high * .02f, .0070f), new(wide * .20f, -high * .97f, .0070f), new(wide * .08f, -high * .98f, .0070f), Vector3.UnitZ, Vector4.One, default, Vector2.UnitX, Vector2.One, Vector2.UnitY);
    }
    /// <summary>Marks in fives, as everybody counts here: each sign has five strokes.</summary>
    private static void Tally(Maker m, Vector3 at, float size, int strokes, int seed)
    {
        (float X0, float Y0, float X1, float Y1)[] five = [(.08f, .06f, .92f, .04f), (.50f, .06f, .50f, .94f), (.52f, .48f, .84f, .46f), (.22f, .44f, .22f, .94f), (.02f, .95f, .98f, .93f)];
        for (int i = 0; i < strokes; i++) { var (x0, y0, x1, y1) = five[i]; float w = .055f + .03f * Maker.Dice(seed * 5 + i, 2413); Vector3 a = at + new Vector3(x0, -y0, 0) * size, b = at + new Vector3(x1, -y1, 0) * size; var side = (Abs(x1 - x0) > Abs(y1 - y0) ? Vector3.UnitY : Vector3.UnitX) * w * size; m.Quad(Looks.Brush, a - side, a + side, b + side * .8f, b - side * .8f, Vector3.UnitZ, Vector4.One, default, Vector2.UnitX, Vector2.One, Vector2.UnitY); }
    }
    private static void Disc(Maker m, Look look, Vector3 at, float r, int sides = 20) => m.Sheet(look, (u, v) => at + new Vector3(Cos(u * Tau), 0, Sin(u * Tau)) * v * r, sides, 1, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * r);
    private static void Shelf(Maker m, Vector3 a, Vector3 b, float deep, Vector3 out_)
    {
        m.Timber(Looks.Cedar, a, b, deep, .028f, out_, new(.78f, .66f, .55f), .001f); var way = b - a; foreach (float t in (float[])[.12f, .88f]) { var p = a + way * t; m.Timber(Looks.Smoked, p - out_ * deep * .5f + new Vector3(0, -.17f, 0), p + out_ * deep * .3f + new Vector3(0, -.02f, 0), .030f, .030f, null, null, .001f); }
    }
    /// <summary>A small stove of clay that one carries to where it is cold, with ash in it.</summary>
    private static void Brazier(Maker m, bool warm)
    {
        m.Turned(Looks.Jar, default, [new(0, 0), new(.15f, 0), new(.19f, .05f), new(.205f, .16f), new(.195f, .235f), new(.215f, .25f), new(.205f, .262f), new(.180f, .25f), new(.175f, .21f), new(0, .205f)], new(.86f, .80f, .72f), 32); m.Sheet(Looks.Ash, (u, v) => new(Cos(u * Tau) * v * .175f, .222f + .022f * Exp(-v * v * 6) + .003f * Sin(u * 40), Sin(u * Tau) * v * .175f), 40, 5, Vector3.UnitY, (u, v) => new(u, v * .2f));
        if (warm) for (int i = 0; i < 6; i++) { float a = i * 1.1f; m.Tube(i % 2 == 0 ? Looks.Ember : Looks.Coal, [new(Cos(a) * .03f, .240f, Sin(a) * .03f), new(Cos(a) * .075f, .246f, Sin(a) * .075f)], _ => .012f, null, 7, null, 0, true); } for (int k = 0; k < 3; k++) { float a = k * Tau / 3; m.Tube(Looks.Iron, [new(Cos(a) * .10f, .22f, Sin(a) * .10f), new(Cos(a) * .10f, .318f, Sin(a) * .10f), new(Cos(a) * .055f, .325f, Sin(a) * .055f)], _ => .005f, null, 6, null, 0, true); } Put(m, new(0, .408f, 0), .6f, TeaKettle);
    }
    private static void Bed(Maker m, float wide, Look cover, Vector3 tint, int layers) { for (int i = 0; i < layers; i++) { int k = i; Put(m, new(0, i * .088f, 0), .02f * (i - 1), q => Folded(q, k == layers - 1 ? cover : Looks.Hemp, k == layers - 1 ? tint : new(.92f, .85f, .74f), wide, .52f, .088f)); } m.Tube(Looks.Hemp, [new(-wide * .24f, layers * .088f + .045f, 0), new(0, layers * .088f + .048f, .01f), new(wide * .24f, layers * .088f + .045f, 0)], t => .050f * (.8f + .2f * Sin(PI * t)), new(.66f, .56f, .46f), 12, null, 0, true); }

    // ---------------------------------------------------------------- 34: whoever lights the lamps

    private static readonly int[] Houses = [11, 12, 13, 14, 15, 22, 23, 24, 25, 31, 34, 35];
    private static void Lighter(Dwelling d, Maker m, Maker fine)
    {
        const float F = Dwelling.Raised, E = Dwelling.Earth; float back = -d.Z, right = d.X, left = -d.X;
        // The board: a tag for each house, and under it a mark for each night. A name that is struck out has the most.
        var board = new Vector3(d.Edge + .16f, 2.02f, back + .035f); for (int i = 0; i < 5; i++) m.Timber(Looks.Rubbed, board + new Vector3(0, -.10f - i * .205f, 0), board + new Vector3(1.50f, -.10f - i * .205f, 0), .202f, .022f, Vector3.UnitY, new Vector3(.80f, .68f, .55f) * (.88f + .2f * Dice(i)), .001f); foreach (float x in (float[])[.05f, 1.45f]) m.Timber(Looks.Smoked, board + new Vector3(x, .03f, .016f), board + new Vector3(x, -1.05f, .016f), .045f, .020f, Vector3.UnitX, null, .001f);
        for (int i = 0; i < Houses.Length; i++)
        {
            var at = board + new Vector3(.20f + (i % 6) * .222f, -.035f - (i / 6) * .51f, .020f); bool nobody = Houses[i] == Nobody; int nights = nobody ? 148 : 23; Put(m, at, .03f * (Dice(i + 10) - .5f), q => { q.Tube(Looks.Iron, [new(0, .008f, -.012f), new(0, .010f, .014f)], _ => .003f, null, 5, null, 0, true); Tag(q, Numeral(Houses[i]), .062f, .155f, nobody); }, 0, .05f * (Dice(i + 30) - .5f));
            for (int k = 0; k * 5 < nights; k++) { int row = k / 6; Tally(m, at + new Vector3(-.098f + (k % 6) * .034f, -.180f - row * .034f, -.0075f), .026f, Math.Min(5, nights - k * 5), i * 40 + k); }
        }
        // A brush on a string.
        m.Tube(Looks.Rope, [board + new Vector3(1.53f, -.1f, .02f), board + new Vector3(1.54f, -.42f, .03f)], _ => .0022f, null, 4); m.Tube(Looks.Bamboo, [board + new Vector3(1.54f, -.42f, .03f), board + new Vector3(1.545f, -.60f, .03f)], _ => .0055f, null, 7, null, 0, true); m.Tube(Looks.Border, [board + new Vector3(1.545f, -.60f, .03f), board + new Vector3(1.547f, -.645f, .03f)], t => .0065f * (1 - t * .9f), null, 7);
        // The old poles lie on pegs. The one of today stands by the door, and is drawn when it is at home.
        for (int i = 0; i < 2; i++) { float y = 1.62f + i * .20f; m.Bamboo(Looks.Bamboo, new(right - .10f, y, -1.75f), new(right - .10f, y + .01f, 1.65f), .016f, new(.72f, .62f, .50f), 9); m.Tube(Looks.Iron, [new(right - .10f, y + .01f, 1.65f), new(right - .10f, y + .03f, 1.74f), new(right - .10f, y + .07f, 1.73f)], _ => .005f, null, 6, null, 0, true); foreach (float z in (float[])[-1.3f, 1.1f]) m.Log(Looks.Smoked, new(right, y - .03f, z), new(right - .16f, y - .01f, z), .013f, .011f, default, null, .02f, 7); }
        // Oil, in what it came in, and in what it goes out in.
        var bench = new Vector3(right - .30f, E + .40f, -1.05f); m.Timber(Looks.Cedar, bench - new Vector3(0, 0, 1.05f), bench + new Vector3(0, 0, .95f), .42f, .045f, Vector3.UnitX, new(.52f, .43f, .34f), .002f); foreach (float z in (float[])[-.9f, .8f]) foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, bench + new Vector3(s * .15f, -.42f, z), bench + new Vector3(s * .14f, -.02f, z), .05f, .05f);
        for (int i = 0; i < 3; i++) { float h = .34f - .03f * i; Put(m, bench + new Vector3(.02f, .022f, -.80f + i * .36f), i * 1.3f, q => { q.Turned(Looks.Jar, default, [new(0, 0), new(.085f, 0), new(.125f, h * .3f), new(.130f, h * .6f), new(.07f, h * .86f), new(.050f, h * .92f), new(.058f, h), new(.046f, h)], new Vector3(.9f, .72f, .52f) * (.8f + .3f * Dice(i + 50)), 26); q.Sheet(Looks.Sheet, (u, v) => new(Cos(u * Tau) * v * (.062f + .012f * Sin(u * 50) * v), h + .012f - .055f * Pow(v, 4), Sin(u * Tau) * v * (.062f + .012f * Sin(u * 50) * v)), 40, 6, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (_, _) => new(.80f, .66f, .44f, 1)); q.Lash(Looks.Rope, new(0, h - .028f, 0), Vector3.UnitY, .060f, .003f, 2, true); }); }
        Put(m, bench + new Vector3(-.02f, .022f, .38f), 0, q => { Put(q, new(0, .16f, 0), 0, w => { var way = Matrix4x4.CreateRotationZ(PI / 2); for (int i = 0; i < 12; i++) { float a = i * Tau / 12; w.Timber(Looks.Hinoki, new(-.20f, Cos(a) * .135f, Sin(a) * .135f), new(.20f, Cos(a) * .135f, Sin(a) * .135f), .073f, .015f, new(0, -Sin(a), Cos(a)), new(.52f, .40f, .28f), .0008f); } foreach (float x in (float[])[-.15f, .15f]) w.Lash(Looks.Bamboo, new(x, 0, 0), Vector3.UnitX, .145f, .006f, 3, false); foreach (int s in (int[])[-1, 1]) w.Sheet(Looks.Hinoki, (u, v) => new(s * .185f, Cos(u * Tau) * v * .13f, Sin(u * Tau) * v * .13f), 20, 1, new(s, 0, 0), (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * .13f, (_, _) => new(.42f, .32f, .22f, 1)); _ = way; w.Tube(Looks.Hinoki, [new(-.18f, -.09f, 0), new(-.26f, -.095f, 0)], _ => .012f, null, 8, null, 0, true); }); foreach (float x in (float[])[-.12f, .12f]) q.Box(Looks.Smoked, new(.05f, .05f, .26f), new Vector3(x, .025f, 0)); });
        Put(m, new(bench.X - .30f, E, bench.Z + .38f), 0, q => { q.Turned(Looks.Iron, default, [new(0, .004f), new(.08f, 0), new(.115f, .045f), new(.110f, .046f), new(.07f, .01f), new(0, .012f)], null, 22); Disc(q, Oil, new(0, .025f, 0), .092f); }); for (int i = 0; i < 9; i++) m.Turned(Oil, new(bench.X - .28f + .30f * (Dice(i + 60) - .5f), E + .016f, bench.Z + .2f + .7f * (Dice(i + 70) - .3f)), [new(0, .0015f), new(.012f + .03f * Dice(i + 80), .001f), new(.014f + .03f * Dice(i + 80), -.012f)], null, 11);
        // The good oil stands by itself on a stand under the board, in the large jar with its sign, a ladle beside it and a flame to see by.
        var stand = new Vector3(d.Edge + Reasons.Feast.X, E, back + Reasons.Feast.Z); foreach (int s in (int[])[-1, 1]) foreach (int v in (int[])[-1, 1]) m.Timber(Looks.Smoked, stand + new Vector3(s * .30f, 0, v * .14f), stand + new Vector3(s * .28f, .50f, v * .13f), .05f, .05f, null, null, .001f); m.Timber(Looks.Cedar, stand + new Vector3(-.42f, .515f, 0), stand + new Vector3(.42f, .515f, 0), .40f, .035f, Vector3.UnitZ, new(.80f, .62f, .46f), .002f);
        Put(m, stand + new Vector3(.02f, .533f, 0), 0, q =>
        {
            const float h = .46f; q.Turned(Looks.Jar, default, [new(0, 0), new(.105f, 0), new(.165f, h * .28f), new(.178f, h * .58f), new(.10f, h * .86f), new(.074f, h * .92f), new(.086f, h), new(.068f, h)], new(.34f, .20f, .13f), 34); q.Lash(Looks.Rope, new(0, h * .895f, 0), Vector3.UnitY, .088f, .006f, 3, true); Disc(q, Oil, new(0, h - .015f, 0), .070f);
            // A sheet pasted onto its belly, with the sign for oil.
            q.Sheet(Looks.Sheet, (u, v) => { float a = (u - .5f) * 1.15f, y = .10f + (1 - v) * .23f, t = y / h, r = (t < .28f ? float.Lerp(.105f, .165f, t / .28f) : t < .58f ? float.Lerp(.165f, .178f, (t - .28f) / .30f) : float.Lerp(.178f, .10f, (t - .58f) / .28f)) + .010f; return new(Sin(a) * r, y, Cos(a) * r); }, 12, 8, Vector3.UnitZ, (u, v) => new(u * .2f, v * .23f), (_, _) => new(1.08f, 1.0f, .84f, 1)); Brushed.Write(q, "油", new(-.068f, .292f, .196f), new(.136f, 0, 0), new(0, -.136f, 0), .15f);
        });
        Put(m, stand + new Vector3(-.29f, .533f, .05f), .4f, q => { q.Turned(Looks.Iron, default, [new(0, .004f), new(.055f, 0), new(.075f, .030f), new(.070f, .031f), new(.045f, .01f), new(0, .010f)], null, 18); Disc(q, Oil, new(0, .022f, 0), .060f); q.Tube(Looks.Ember, [new(.03f, .026f, 0), new(.062f, .040f, 0), new(.066f, .062f, 0)], t => .007f * (1 - .8f * t), null, 7); }); Put(m, stand + new Vector3(.30f, .533f, .06f), -.5f, q => { q.Turned(Looks.Bamboo, default, [new(0, .002f), new(.034f, 0), new(.036f, .055f), new(.031f, .055f), new(.029f, .008f), new(0, .008f)], null, 14); q.Tube(Looks.Bamboo, [new(.03f, .04f, 0), new(.10f, .13f, 0), new(.15f, .20f, 0)], _ => .006f, null, 6, null, 0, true); });
        // The step up to the boards.
        m.Slab(Looks.Field, new(d.Edge + .30f, E + .06f, .85f), new(.50f, .28f, .95f), 0, new(.62f, .59f, .55f)); foreach (int s in (int[])[-1, 1]) Put(fine, new(d.Edge + .31f, E + .205f, .62f + s * .058f), PI + .05f * s, q => Sandal(q, .25f)); foreach (int s in (int[])[-1, 1]) Put(fine, new(d.Edge + .62f, E + .01f, -.35f + s * .075f), 2.8f + .3f * s, q => Sandal(q, .25f));
        // Where they work, by the light of the window: rushes that are peeled and cut to one length, and one that is longer.
        var work = new Vector3(-.55f, F, .85f); Put(m, work + new Vector3(-.05f, 0, -.62f), 0, Seat); Put(m, work, 0, q =>
        {
            q.Box(Looks.Cedar, new(.62f, .055f, .26f), new Vector3(0, .028f, 0), new(1.0f, .82f, .62f), .004f); for (int i = 0; i < 12; i++) { float x = -.21f + i * .021f; q.Tube(Rush, [new(x, .0595f, -.085f), new(x + .001f, .0600f, 0), new(x, .0595f, .055f + .002f * Dice(i + 90))], _ => .0034f, null, 6, null, 0, true); } q.Tube(Rush, [new(.20f, .0595f, -.105f), new(.205f, .061f, 0), new(.20f, .0595f, .105f)], _ => .0040f, null, 6, null, 0, true);
            for (int i = 0; i < 13; i++) q.Timber(Looks.Dark, new(-.225f + .3f * Dice(i + 100), .0558f, .056f), new(-.225f + .3f * Dice(i + 100) + .03f, .0558f, .0565f), .0012f, .0008f, Vector3.UnitZ, null, 0); q.Sheet(Looks.Steel, (u, v) => new(.11f + u * .062f, .0585f + .0015f * (1 - v), .07f + (v - .5f) * .030f * (1 - .6f * u * u)), 6, 3, Vector3.UnitY, (u, v) => new(u * .06f, v * .03f)); q.Tube(Looks.Hinoki, [new(.02f, .063f, .07f), new(.115f, .063f, .07f)], _ => .0095f, new(.6f, .48f, .38f), 8, null, 0, true);
        });
        for (int b = 0; b < 3; b++) Put(m, work + new Vector3(.46f + b * .02f, .03f + (b == 2 ? .05f : 0), -.12f + (b % 2) * .13f), .1f * b, q => { for (int i = 0; i < 40; i++) { float a = i * 2.4f, r = .030f * Sqrt(i / 40f); q.Tube(Rush, [new(-.24f, Cos(a) * r, Sin(a) * r), new(.24f, Cos(a) * r, Sin(a) * r)], _ => .0042f, new Vector3(.9f, .84f, .66f) * (.8f + .3f * Dice(i)), 4); } foreach (float x in (float[])[-.15f, .15f]) q.Lash(Looks.Straw, new(x, 0, 0), Vector3.UnitX, .035f, .004f, 2, true); });
        // A lamp that waits for its paper, the paste, and paper that is cut.
        Put(m, new(-1.55f, F, .95f), .3f, q => { for (int i = 0; i < 9; i++) { float y = .035f + i * .040f, t = i / 8f * 2 - 1, r = .15f * Sqrt(1 - .55f * t * t); q.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 33).Select(k => new Vector3(Cos(k * Tau / 32) * r, y, Sin(k * Tau / 32) * r))], _ => .0028f, new(1.2f, 1.1f, .9f), 5); } foreach (float y in (float[])[.012f, .375f]) q.Turned(Looks.Black, new(0, y, 0), [new(.080f, -.012f), new(.105f, -.012f), new(.105f, .012f), new(.080f, .012f)], null, 30); q.Sheet(Looks.Sheet, (u, v) => { float t = v * 2 - 1, r = .1535f * Sqrt(1 - .55f * t * t), a = .4f + u * 2.6f; return new(Cos(a) * r, .035f + v * .32f, Sin(a) * r); }, 22, 14, Vector3.UnitX, (u, v) => new(u * .35f, v * .3f), (_, v) => new(1.05f, 1.0f, .88f, 1), (u, _, n) => { float a = .4f + u * 2.6f; var o = new Vector3(Cos(a), 0, Sin(a)); return Vector3.Dot(n, o) < 0 ? -n : n; }); });
        Put(m, new(-1.18f, F, 1.35f), 0, q => { Bowl(q, Looks.Clay, .075f, .055f); Disc(q, Rice, new(0, .034f, 0), .062f); q.Tube(Looks.Hinoki, [new(-.03f, .045f, .01f), new(.13f, .085f, .03f)], _ => .006f, null, 6, null, 0, true); }); for (int i = 0; i < 6; i++) m.Box(Looks.Sheet, new(.34f, .0022f, .24f), new Vector3(-1.95f, F + .003f + i * .0024f, 1.35f), new Vector3(1.05f, 1.0f, .88f) * (.9f + .1f * Dice(i)), .0002f, .05f * (Dice(i + 5) - .5f));
        // The largest lamp of the town stands on the boards. Half of its paper is on, a flame is in it to see where the light comes through, and its hoops go over all walls.
        Put(m, Great, .5f, Hoops);
        foreach (var (x, z, r) in ((float, float, float)[])[(-.35f, -.55f, .15f), (-.80f, -.50f, .15f), (-1.28f, -.58f, .135f)]) Dress.Lantern(m, new(x, 2.42f, z), r, Looks.Pane, .30f);
        // Over the place where they sleep hangs one that is too small for a door.
        Dress.Lantern(m, new(-2.12f, 1.86f, -1.55f), .068f, Looks.Dyed, .52f); Put(m, new(-2.02f, F, -1.72f), 0, q => Bed(q, .78f, Looks.Quilt, new(5.2f, 3.8f, 2.6f), 3));
        Put(m, new(-.62f, F, -1.10f), 0, q => Brazier(q, true)); Put(fine, new(-1.10f, F, -.98f), .2f, q => { q.Box(Looks.Black, new(.30f, .012f, .30f), new Vector3(0, .10f, 0)); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Black, new(.012f, .10f, .26f), new Vector3(s * .12f, .05f, 0)); Put(q, new(-.05f, .106f, .03f), 0, w => Bowl(w, Looks.Bowl, .056f, .052f)); q.Tube(Looks.Hinoki, [new(.05f, .110f, -.10f), new(.055f, .110f, .10f)], _ => .003f, new(.5f, .3f, .25f), 5, null, 0, true); q.Tube(Looks.Hinoki, [new(.063f, .110f, -.10f), new(.066f, .110f, .10f)], _ => .003f, new(.5f, .3f, .25f), 5, null, 0, true); });
        // What they wear, and where drops of fire have fallen, for years.
        Put(m, new(left + .04f, 1.72f, .35f), PI / 2, Hat); Put(fine, new(left + .02f, .92f, -.35f), PI / 2, Cape); for (int i = 0; i < 34; i++) Disc(m, Looks.Dark, new(-.55f + 1.7f * (Dice(i + 120) - .5f), F + .0016f, .30f + 1.4f * (Dice(i + 160) - .5f)), .004f + .008f * Dice(i + 200), 7);
        Shelf(m, new(-2.55f, 1.62f, back + .15f), new(-1.62f, 1.62f, back + .15f), .22f, Vector3.UnitZ); for (int i = 0; i < 4; i++) Put(m, new(-2.42f + i * .20f, 1.636f, back + .15f), i, q => q.Turned(Looks.Clay, default, [new(0, 0), new(.035f, 0), new(.055f, .018f), new(.052f, .020f), new(.03f, .008f), new(0, .007f)], new(.75f, .56f, .40f), 18));
    }
    private static readonly Vector3 Great = new(-1.62f, Dwelling.Raised, -.55f);
    private static void Hoops(Maker m)
    {
        const float high = .92f; float Round(float t) => .37f * Sqrt(1 - .62f * Pow(t * 2 - 1, 2)); m.Turned(Looks.Black, default, [new(0, 0), new(.27f, 0), new(.27f, .05f), new(.235f, .06f), new(0, .055f)], null, 30); m.Turned(Looks.Black, new(0, high, 0), [new(.19f, 0), new(.27f, 0), new(.27f, .05f), new(.19f, .05f)], null, 30);
        for (int i = 1; i < 11; i++) { float y = .05f + (high - .05f) * i / 11, r = Round(i / 11f); m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 33).Select(k => new Vector3(Cos(k * Tau / 32) * r, y + .004f * Sin(k * 1.1f + i), Sin(k * Tau / 32) * r))], _ => .0062f, new(1.25f, 1.1f, .82f), 5); }
        for (int k = 0; k < 6; k++) { float a = k * Tau / 6; m.Tube(Looks.Rope, [.. Enumerable.Range(0, 10).Select(j => { float t = j / 9f, r = Round(t) + .004f; return new Vector3(Cos(a) * r, .05f + (high - .05f) * t, Sin(a) * r); })], _ => .003f, null, 4); }
        // Paper up to the brush that lies beside it: it goes round the side that looks at the wall.
        m.Sheet(Looks.Lit, (u, v) => { float a = PI * (.98f + .92f * u), r = Round(v) + .006f + .008f * Abs(Sin(v * 11 * PI)); return new(Cos(a) * r, .05f + (high - .05f) * v, Sin(a) * r); }, 26, 33, new(-1, 0, 0), (u, v) => new(u * 1.1f, v * high), (_, v) => new(Vector3.One * (.35f + .55f * Exp(-Pow((v - .4f) * 2.4f, 2))), 1), (u, _, n) => { float a = PI * (.98f + .92f * u); return Vector3.Dot(n, new(Cos(a), 0, Sin(a))) < 0 ? -n : n; });
        m.Turned(Looks.Clay, new(0, .055f, 0), [new(0, .004f), new(.05f, 0), new(.075f, .03f), new(.07f, .032f), new(0, .014f)], null, 18); m.Turned(Looks.Lit, new(0, .085f, 0), [new(0, 0), new(.013f, .012f), new(.010f, .035f), new(0, .065f)], new(3), 9);
    }
    /// <summary>The long pole with a wick in its iron, as somebody carries it. It stands on (0, 0, 0).</summary>
    internal static void Pole(Maker m) { m.Bamboo(Looks.Bamboo, new(0, .01f, 0), new(0, 2.02f, 0), .015f, new(1.0f, .90f, .74f), 9); m.Tube(Looks.Iron, [new(0, 2.00f, 0), new(0, 2.07f, 0), new(.02f, 2.11f, 0), new(.055f, 2.10f, 0), new(.06f, 2.07f, 0)], _ => .0048f, null, 6, null, 0, true); m.Turned(Looks.Iron, new(0, 2.05f, 0), [new(0, 0), new(.020f, .003f), new(.026f, .022f), new(.022f, .022f), new(0, .008f)], null, 12); m.Tube(Rush, [new(0, 2.06f, 0), new(.004f, 2.088f, 0)], _ => .0045f, new(.4f), 6, null, 0, true); m.Lash(Looks.Hemp, new(0, 1.02f, 0), Vector3.UnitY, .0165f, .005f, 9, false); }

    // ---------------------------------------------------------------- 35: whoever washes

    private static readonly Vector3 Basket25 = new(-.52f, Dwelling.Raised, 1.62f), Stand = new(1.72f, Dwelling.Raised, -1.72f), Hunters = new(1.05f, Dwelling.Raised, 1.72f);
    private static void Washer(Dwelling d, Maker m, Maker fine)
    {
        const float F = Dwelling.Raised, E = Dwelling.Earth; float back = -d.Z, left = -d.X, right = d.X;
        // A stove of clay with the great kettle, lye beside it, and wood for a day.
        Put(m, new(left + .48f, E, back + .62f), 0, q => { q.Sheet(Looks.Stove, (u, v) => { float a = u * Tau, y = v < .8f ? v / .8f * .56f : .56f + .03f * Sin((v - .8f) / .2f * PI / 2), r = v < .8f ? .43f + .03f * Cos(v * 4) : .43f - (v - .8f) / .2f * .17f; float mouth = Exp(-Pow((a - PI / 2) / .30f, 4)) * Exp(-Pow((y - .17f) / .15f, 4)); return new(Cos(a) * (r - .22f * mouth), y, Sin(a) * (r - .22f * mouth)); }, 64, 22, Vector3.UnitY, (u, v) => new(u * 2.6f, v * .9f), (u, v) => { float a = u * Tau, soot = Exp(-Pow((a - PI / 2) / .5f, 2)) * Math.Clamp(v * 1.5f, 0, 1); return new(Vector3.One * (1 - .8f * soot), 1); }, (u, _, n) => { var o = new Vector3(Cos(u * Tau), .4f, Sin(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; }); Put(q, new(0, .60f, 0), 0, w => Kettle(w, .25f)); for (int i = 0; i < 7; i++) q.Tube(i % 2 == 0 ? Looks.Ember : Looks.Coal, [new(-.10f + i * .032f, .05f, .24f), new(-.09f + i * .032f, .06f, .33f)], _ => .014f, null, 6, null, 0, true); });
        Put(m, new(left + .19f, E, back + 1.40f), PI / 2, q => Firewood(q, .75f, .52f, .34f));
        // The tub with the board, a block and two mallets that beat cloth until it shines.
        var tub = new Vector3(-1.82f, E, -.62f); Put(m, tub, 0, q => { Tub(q, .34f, .34f, false, .72f); Put(q, new(.05f, .02f, -.08f), .2f, w => { w.Timber(Looks.Hinoki, new(0, .02f, 0), new(0, .60f, 0), .24f, .022f, Vector3.UnitX, new(.95f, .88f, .76f), .001f); for (int i = 0; i < 13; i++) w.Log(Looks.Hinoki, new(-.10f, .10f + i * .034f, .014f), new(.10f, .10f + i * .034f, .014f), .008f, .008f, default, new(1.05f, .96f, .82f), .01f, 6); }, -.42f); q.Sheet(Looks.Linen, (u, v) => { float a = u * 2.2f + .4f, r = .20f + .15f * v, y = .262f + .10f * Sin(Min(1, v * 1.4f) * PI / 2) - .35f * Max(0, v - .72f); return new(Cos(a) * r + .02f * Sin(v * 9), y + .012f * Sin(u * 23 + v * 6), Sin(a) * r); }, 30, 16, Vector3.UnitY, (u, v) => new(u * .8f, v * .5f), (_, _) => new(.92f, .92f, .92f, 1)); });
        Put(m, new(-1.12f, E, -1.62f), .1f, q => { q.Stone(Looks.Granite, new(0, .09f, 0), new(.52f, .22f, .30f), 0, .8f, new(.95f), 20); foreach (int s in (int[])[-1, 1]) q.Log(Looks.Hinoki, new(s * .10f - .20f, .235f, .03f * s), new(s * .10f + .19f, .232f, .05f * s + .02f), .021f, .032f, default, new(1.05f, .90f, .70f), .01f, 10); });
        Put(m, new(left + .28f, E, .62f), 0, q => Tub(q, .20f, .42f, true, .8f)); m.Sheet(Looks.Water, (u, v) => { float a = u * Tau, r = v * (.36f + .10f * Sin(a * 3 + 1)); return new(tub.X + .42f + Cos(a) * r * .8f, E + .0145f - .012f * v * v, tub.Z + .12f + Sin(a) * r * 1.2f); }, 26, 3, Vector3.UnitY, (u, v) => new(u, v));
        m.Slab(Looks.Field, new(d.Edge - .32f, E + .06f, .55f), new(.50f, .28f, 1.0f), 0, new(.62f, .59f, .55f)); foreach (int s in (int[])[-1, 1]) Put(fine, new(d.Edge - .33f, E + .205f, .40f + s * .055f), .05f * s, q => Sandal(q, .225f));
        // What is wet hangs under the beams: the clothes of a whole street, large and small.
        for (int r = 0; r < 2; r++) { float z = -1.05f + r * 1.12f, y = 2.62f - r * .06f; m.Bamboo(Looks.Bamboo, new(d.Edge + .02f, y, z), new(right - .02f, y + .01f, z), .018f, null, 8); foreach (float x in (float[])[d.Edge + .35f, right - .4f]) m.Cord(Looks.Rope, .005f, new(x, y, z), new(x, y + .52f, z + .02f)); }
        (float X, int Row, float S, Look Look, Vector3 Tint, float Long)[] hung = [(-.22f, 0, .92f, Boy, Deep, 1.05f), (.62f, 0, .80f, Looks.Plum, new(1.2f), .98f), (1.42f, 0, .55f, Boy, new(.30f, .12f, .05f), 1.0f), (2.06f, 0, .92f, Boy, new(.36f, .37f, .34f), .92f), (.42f, 1, .72f, Boy, new(.46f, .43f, .35f), 1.0f), (1.95f, 1, .62f, Looks.Persimmon, new(1), .95f)];
        foreach (var (x, r, s, look, tint, long_) in hung) Put(m, new(x, 2.615f - r * .06f, -1.05f + r * 1.12f), 0, q => Robe(q, look, tint, s, (int)(x * 10), long_, true, Looks.Border)); foreach (var (x, w, l) in ((float, float, float)[])[(1.22f, .34f, .85f)]) m.Sheet(Looks.Linen, (u, v) => new(x + (u - .5f) * w, 2.575f - v * l, .07f + .025f * Sin(u * 7) * v + .02f), 12, 10, Vector3.UnitZ, (u, v) => new(u * w, v * l));
        // A basket for each house, with its number. The one before the door belongs to nobody.
        int[] whose = [11, 12, 13, 14, 15, 22, 23, 24]; for (int i = 0; i < whose.Length; i++)
        {
            var at = i < 6 ? new Vector3(right - .26f, F, -.85f + i * .46f) : new(right - .74f - (i - 6) * .47f, F, 1.98f); int k = i; float turn = i < 6 ? -PI / 2 : PI; Put(m, at, turn, q => { Basket(q, .195f, .17f); int pile = 1 + (int)(3.4f * Dice(k + 300)); for (int j = 0; j < pile; j++) { float a = Dice(k * 5 + j + 310); var (look, tint) = a < .4f ? (Boy, Deep * (1 + 2 * Dice(k + j))) : a < .6f ? (Looks.Linen, Vector3.One) : a < .8f ? (Boy, new Vector3(.34f, .27f, .17f)) : (Looks.Plum, new(1.3f)); Put(q, new(0, .045f + j * .046f, 0), .12f * (Dice(k + j * 9) - .5f), w => Folded(w, look, tint, .25f, .20f, .046f)); } Put(q, new(.02f, .165f, .197f), 0, w => Tag(w, Numeral(whose[k]), .050f, .105f), .06f); });
        }
        Put(m, Basket25, PI, q => { Basket(q, .195f, .15f); Put(q, new(0, .020f, 0), 0, w => Folded(w, Looks.Linen, new(.95f), .27f, .22f, .03f)); Put(q, new(.0f, .150f, .197f), 0, w => Tag(w, Numeral(Nobody), .054f, .125f), .06f); });
        // Cloth is smoothed with a pan of coals. It has just been put down.
        var place = new Vector3(.55f, F, .72f); Put(m, place + new Vector3(.02f, 0, -.60f), 0, Seat); m.Box(Looks.Clean, new(.86f, .035f, .30f), place + new Vector3(0, .050f, 0), new(.92f, .78f, .60f), .003f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Clean, new(.05f, .034f, .28f), place + new Vector3(s * .34f, .017f, 0)); Put(m, place + new Vector3(-.08f, .069f, 0), 0, q => q.Sheet(Boy, (u, v) => new((u - .5f) * .66f, .004f + .010f * Max(0, u - .72f) * Sin(v * 11) + (u > .7f ? .012f * Pow((u - .7f) / .3f, 2) * (1 + Sin(v * 9 + u * 14)) : 0), (v - .5f) * .27f), 26, 10, Vector3.UnitY, (u, v) => new(u * .66f, v * .27f), (u, v) => new(Pale * new Vector3(.55f, .70f, 1.0f) * .7f, 1)));
        Put(m, place + new Vector3(.62f, 0, .08f), -.5f, q => { q.Turned(Looks.Clay, default, [new(0, 0), new(.10f, 0), new(.11f, .03f), new(.075f, .036f), new(0, .034f)], new(.8f, .62f, .46f), 22); q.Turned(Looks.Brass, new(0, .036f, 0), [new(0, 0), new(.070f, 0), new(.082f, .010f), new(.086f, .058f), new(.098f, .062f), new(.098f, .066f), new(.080f, .062f), new(.076f, .016f), new(0, .012f)], new(.75f, .62f, .45f), 30); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .055f * Sqrt(i / 9f); q.Tube(i % 3 != 2 ? Looks.Ember : Looks.Coal, [new(Cos(a) * r - .012f, .062f, Sin(a) * r), new(Cos(a) * r + .014f, .066f, Sin(a) * r + .006f)], _ => .011f, null, 6, null, 0, true); } q.Log(Looks.Hinoki, new(.09f, .088f, 0), new(.42f, .125f, 0), .013f, .015f, default, new(.52f, .40f, .30f), .01f, 9); });
        // Needles, thread, and a shell with fat for hands that are always wet.
        Put(m, new(-.38f, F, .10f), .3f, q => { Chest(q, .26f, .22f, .20f); Put(q, new(.03f, .222f, 0), 0, w => { w.Turned(Looks.Dyed, default, [new(0, .045f), new(.030f, .040f), new(.042f, .020f), new(.034f, 0), new(0, 0)], null, 18); for (int i = 0; i < 6; i++) { float a = i * 1.1f; w.Tube(Looks.Steel, [new(Cos(a) * .012f, .036f, Sin(a) * .012f), new(Cos(a) * .026f, .070f, Sin(a) * .026f)], _ => .0007f, null, 4); } }); Put(q, new(-.08f, .222f, .03f), 0, w => { w.Turned(Looks.Hinoki, default, [new(.018f, 0), new(.018f, .004f), new(.007f, .006f), new(.007f, .030f), new(.018f, .032f), new(.018f, .036f), new(0, .036f)], null, 14); w.Turned(Looks.Linen, new(0, .006f, 0), [new(.013f, 0), new(.0145f, .012f), new(.013f, .024f)], null, 12); }); });
        for (int i = 0; i < 4; i++) Put(m, new(.02f + i * .10f, F + .004f, .36f + .05f * (i % 2)), i * 1.7f, q => { q.Sheet(Looks.Celadon, (u, v) => { float a = (u - .5f) * 2.6f, r = v * .038f; return new(Sin(a) * r, .003f + .012f * Pow(v, 2) + .0008f * Sin(u * 60) * v, Cos(a) * r - .012f); }, 26, 6, Vector3.UnitY, (u, v) => new(u * .05f, v * .04f), (_, v) => new(1.7f - .3f * v, 1.4f, 1.3f, 1)); if (i < 2) q.Turned(Rice, new(0, .004f, .008f), [new(0, .006f), new(.014f, .004f), new(.018f, 0)], new(.9f, .82f, .56f), 12); });
        // A white robe for somebody who was dead. The threads are being drawn out of it again.
        var s0 = Stand; foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Black, s0 + new Vector3(s * .72f, 0, 0), s0 + new Vector3(s * .72f, 1.52f, 0), .035f, .035f); m.Timber(Looks.Black, s0 + new Vector3(s * .72f, .02f, -.15f), s0 + new Vector3(s * .72f, .02f, .15f), .05f, .04f); } m.Timber(Looks.Black, s0 + new Vector3(-.80f, 1.50f, 0), s0 + new Vector3(.80f, 1.50f, 0), .030f, .030f); m.Timber(Looks.Black, s0 + new Vector3(-.72f, .28f, 0), s0 + new Vector3(.72f, .28f, 0), .030f, .020f);
        Put(m, new(-.32f, F, -1.92f), .15f, q => Bed(q, .74f, Looks.Quilt, new(3.6f, 4.4f, 3.0f), 3));
    }
    /// <summary>One sleeve is off already, and long threads hang where it was.</summary>
    private static void White(Maker m)
    {
        Put(m, Stand + new Vector3(0, 1.485f, 0), 0, q => { Robe(q, Looks.Linen, new(1.08f), .94f, 4, 1.24f, false); for (int i = 0; i < 14; i++) { float y = -.02f - i * .032f, l = .06f + .16f * Dice(i + 400); q.Tube(Looks.Linen, [new(.285f, y, .014f), new(.310f + .02f * Dice(i + 420), y - .01f, .022f), new(.318f + .03f * Dice(i + 440), y - l, .024f + .01f * Dice(i + 460))], _ => .0008f, new(1.1f), 4); } });
        Put(m, new(Stand.X + .30f, Dwelling.Raised + .003f, -1.18f), .4f, q => { Folded(q, Looks.Linen, new(1.08f), .42f, .30f, .018f); Put(q, new(.12f, .020f, .10f), .7f, w => { foreach (int s in (int[])[-1, 1]) w.Tube(Looks.Steel, [new(-.05f, .003f, s * .012f), new(0, .004f, s * .004f), new(.055f, .003f, -s * .003f)], t => .004f - .003f * t, null, 6, null, 0, true); }); });
        Put(m, Stand + new Vector3(-.60f, 1.47f, .035f), 0, q => { q.Tube(Looks.Rope, [new(0, .03f, 0), new(0, 0, 0)], _ => .002f, null, 4); Tag(q, "狩人", .060f, .150f); });
    }
    private static void Strips(Maker m) => Put(m, Hunters, PI, q => { Basket(q, .195f, .15f); for (int i = 0; i < 5; i++) { float a = i * Tau / 5, r = i == 4 ? 0 : .075f; Put(q, new(Cos(a) * r, .02f + (i == 4 ? .055f : 0), Sin(a) * r), a, w => { w.Turned(Looks.Linen, default, [new(0, .070f), new(.022f, .071f), new(.040f, .068f), new(.042f, .035f), new(.040f, .002f), new(0, 0)], new(1.05f), 18); for (int k = 0; k < 3; k++) w.Tube(Looks.Border, [.. Enumerable.Range(0, 17).Select(j => new Vector3(Cos(j * Tau / 16), 0, Sin(j * Tau / 16)) * (.012f + .009f * k) + new Vector3(0, .0712f, 0))], _ => .0006f, new(8, 7, 5), 3); }); } Put(q, new(.0f, .150f, .197f), 0, w => Tag(w, "狩人", .054f, .115f), .06f); });
    /// <summary>The jacket of a child of five. How often it has been washed says its blue.</summary>
    private static void Jacket(Maker m, float washed) => Folded(m, Boy, Vector3.Lerp(Deep, Pale, washed), .23f, .18f, .034f);

    // ---------------------------------------------------------------- 25: nobody

    private static readonly Vector3 Chest_ = new(2.98f, Dwelling.Raised, -1.78f), Table = new(1.42f, Dwelling.Raised, .28f);
    private const float ChestHigh = .62f, ChestWide = .92f, ChestDeep = .46f;
    private static void Kept(Dwelling d, Maker m, Maker fine)
    {
        const float F = Dwelling.Raised, E = Dwelling.Earth; float back = -d.Z, left = -d.X, right = d.X;
        // Earth that is swept every morning: the arcs of the broom, and no step on them but one's own.
        for (int i = 0; i < 60; i++)
        {
            float x = left + .3f + (d.Edge - left - .5f) * Dice(i + 500), z = back + .4f + (d.Z * 2 - .6f) * Dice(i + 560), a = -.6f + .5f * Dice(i + 620), r = .55f + .2f * Dice(i + 680); for (int k = 0; k < 4; k++)
            {
                float rr = r + k * .022f; Vector3[] arc = [.. Enumerable.Range(0, 7).Select(j => { float t = a + j * .16f, px = x + Cos(t) * rr - r, pz = z + Sin(t) * rr; return new Vector3(px, E + .0035f + .010f * Maker.Wave(px * 1.9f, pz * 1.9f, 2403), pz); })]; if (arc.All(p => p.X > left + .1f && p.X < d.Edge - .15f && Abs(p.Z) < d.Z - .05f)) m.Tube(Looks.Doma, arc, _ => .0055f, new(.90f, .82f, .72f), 3);
            }
        }
        // A stove that shines. The wood in it is laid, and has never been lit.
        Put(m, new(left + .60f, E, back + .60f), 0, q => { q.Box(Looks.Stove, new(1.05f, .60f, .84f), new Vector3(0, .30f, 0), new(1.08f, 1.02f, .94f), .06f); foreach (int s in (int[])[-1, 1]) { q.Box(Looks.Dark, new(.24f, .20f, .02f), new Vector3(s * .25f, .20f, .415f)); for (int i = 0; i < 3; i++) q.Log(Looks.Cedar, new(s * .25f - .06f + i * .06f, .13f + .03f * (i % 2), .22f), new(s * .25f - .055f + i * .06f, .13f + .03f * (i % 2), .47f), .018f, .017f, default, new(1.0f, .82f, .62f), .05f, 8); Put(q, new(s * .25f, .66f, 0), 0, w => Kettle(w, s < 0 ? .20f : .16f)); } });
        Put(m, new(left + .30f, E, back + 1.55f), 0, q => Jar(q, .66f)); Put(m, new(left + .22f, E, .55f), PI / 2, q => Firewood(q, 1.10f, .72f, .36f)); Put(m, new(-.30f, E, back + .16f), .1f, Broom, -.10f);
        Shelf(m, new(left + .16f, 1.55f, -.55f), new(left + .16f, 1.55f, .55f), .24f, Vector3.UnitX); for (int i = 0; i < 6; i++) { int k = i; Put(m, new(left + .17f, 1.565f, -.42f + i * .165f), 0, q => { for (int j = 0; j < (k == 5 ? 1 : 3); j++) Put(q, new(0, j * .022f, 0), 0, w => Bowl(w, k % 2 == 0 ? Looks.Bowl : Looks.Celadon, k == 5 ? .045f : .058f, k == 5 ? .040f : .050f)); }); }
        // Three pairs before the step. The straw of the smallest is still green, as that of the others.
        m.Slab(Looks.Granite, new(d.Edge - .34f, E + .06f, .30f), new(.52f, .28f, 1.25f), 0, new(.95f, .92f, .88f)); foreach (var (z, l) in ((float, float)[])[(-.08f, .26f), (.22f, .225f), (.47f, .145f)]) foreach (int s in (int[])[-1, 1]) Put(fine, new(d.Edge - .33f, E + .205f, z + s * l * .235f), 0, q => Sandal(q, l));
        // Mats that nobody has sat on: green still at the edges.
        float wide = right - d.Edge - .12f, deep = d.Z * 2 - .06f; for (int i = 0; i < 4; i++) { float x = d.Edge + .10f + wide * (i % 2 + .5f) / 2, z = back + .03f + deep * (i / 2 + .5f) / 2; m.Box(Looks.Tatami, new(wide / 2 - .004f, .030f, deep / 2 - .004f), new Vector3(x, F + .015f, z), new(.92f, .98f, .66f), .004f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Border, new(.030f, .0305f, deep / 2 - .004f), new Vector3(x + s * (wide / 4 - .017f), F + .0158f, z), null, .002f); }
        const float M = F + .031f; // on the mats
        foreach (var (x, z, turn, child) in ((float, float, float, bool)[])[(-.52f, 0, PI / 2, false), (.52f, 0, -PI / 2, false), (0, .56f, PI, true)]) { Put(fine, new(Table.X + x, M, Table.Z + z), turn + PI, q => Tray(q, child)); var o = Vector3.Normalize(new Vector3(x, 0, z)); Put(m, new Vector3(Table.X, M, Table.Z) + o * (child ? 1.00f : 1.02f), 0, q => { var was = q.At; if (child) q.At = Matrix4x4.CreateScale(.72f) * q.At; q.Box(Looks.Quilt, new(.48f, .055f, .48f), new Vector3(0, .030f, 0), child ? new(9.5f, 1.4f, .5f) : new(1.6f), .024f); q.At = was; }); }
        // In the small bowl is rice, and it is today's.
        Put(fine, new(Table.X + .062f, M + .150f, Table.Z + .505f), 0, q => q.Sheet(Rice, (u, v) => { float a = u * Tau, r = v * .046f; return new(Cos(a) * r, .026f * (1 - v * v) + .0022f * Maker.Wave(Cos(a) * r * 190, Sin(a) * r * 190, 2414), Sin(a) * r); }, 40, 12, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .1f, Sin(u * Tau) * v * .1f)));
        Put(m, new(Table.X, M, Table.Z), 0, q => Brazier(q, false)); 
        // A kite as large as the child: an owl, painted by somebody who had time. It has never been outside.
        Put(m, new(right - .05f, 1.86f, -.80f), -PI / 2, Kite);
        // One twig of the maple, cut this morning, in a joint of bamboo on the wall.
        var vase = new Vector3(right - .09f, 1.62f, .35f); m.Bamboo(Looks.Bamboo, vase, vase + new Vector3(0, .26f, 0), .032f, new(1.0f, .86f, .66f), 14); Vector3[] twig = [vase + new Vector3(0, .22f, 0), vase + new Vector3(-.05f, .36f, .05f), vase + new Vector3(-.13f, .46f, .14f), vase + new Vector3(-.24f, .50f, .27f)]; m.Tube(Looks.Cedar, twig, t => .0052f - .0036f * t, new(.45f, .36f, .30f), 6); m.Tube(Looks.Cedar, [twig[1], twig[1] + new Vector3(-.03f, .13f, -.06f), twig[1] + new Vector3(-.09f, .21f, -.13f)], t => .0036f - .002f * t, new(.45f, .36f, .30f), 5); for (int i = 0; i < 26; i++) { float t = .25f + .75f * Dice(i + 700); var p = i % 3 == 0 ? twig[1] + new Vector3(-.09f, .21f, -.13f) * t : Vector3.Lerp(twig[1], twig[3], t); Maple(fine, p + new Vector3(.05f * (Dice(i + 730) - .5f), .04f * (Dice(i + 760) - .6f), .05f * (Dice(i + 790) - .5f)), .036f + .018f * Dice(i + 820), i); }
        // Bedding for three. The smallest lies on top.
        Put(m, new(.62f, M, back + .42f), 0, q => { Bed(q, .84f, Looks.Quilt, new(1.5f), 3); Put(q, new(0, .37f, 0), 0, w => Folded(w, Looks.Quilt, new(1.7f), .84f, .52f, .088f)); Put(q, new(-.04f, .46f, .02f), .06f, w => Folded(w, Looks.Dyed, new(1.0f), .52f, .36f, .070f)); });
        // A horse on wheels and a ball, side by side against the wall, where a hand has put them.
        Put(m, new(right - .24f, M, 1.02f), -PI / 2, Horse); Put(m, new(right - .20f, M + .055f, .72f), 0, q => { q.Turned(Looks.Linen, new(0, -.055f, 0), [.. Enumerable.Range(0, 13).Select(i => new Vector2(Max(0, .055f * Sin(i * PI / 12)), .055f - .055f * Cos(i * PI / 12)))], null, 26); for (int k = 0; k < 6; k++) { var turn = Quaternion.CreateFromYawPitchRoll(k * PI / 6, 0, PI / 2); q.Tube(k % 2 == 0 ? Looks.Thread : Looks.Border, [.. Enumerable.Range(0, 33).Select(j => Vector3.Transform(new Vector3(Cos(j * Tau / 32), 0, Sin(j * Tau / 32)) * .0560f, turn))], _ => .0018f, k % 2 == 0 ? null : new(2, 4, 7), 4); } });
        // On the post beside the step somebody was measured, each autumn. The last mark is not higher than a table and a half.
        foreach (var (y, k) in ((float, int)[])[(.70f, 0), (.79f, 1), (.87f, 2), (.94f, 3), (1.00f, 4)]) { m.Timber(Looks.Comb, new(d.Edge - .046f, F + y, back + .0925f), new(d.Edge + .030f, F + y + .002f, back + .0925f), .0045f, .003f, Vector3.UnitY, new(1.25f, 1.05f, .8f), .0001f); for (int j = 0; j <= k; j++) m.Timber(Looks.Comb, new(d.Edge - .040f + j * .009f, F + y + .010f, back + .0925f), new(d.Edge - .040f + j * .009f, F + y + .026f, back + .0925f), .0028f, .003f, Vector3.UnitX, new(1.25f, 1.05f, .8f), .0001f); }
        // The chest, whose upper drawer is drawn by itself.
        Put(m, Chest_, 0, q =>
        {
            q.Box(Looks.Floor, new(ChestWide, ChestHigh - .20f, ChestDeep), new Vector3(0, (ChestHigh - .20f) / 2, 0), new(.86f, .66f, .52f), .006f); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Floor, new(.022f, .20f, ChestDeep), new Vector3(s * (ChestWide / 2 - .011f), ChestHigh - .10f, 0), new(.86f, .66f, .52f), .002f); q.Box(Looks.Floor, new(ChestWide, .20f, .02f), new Vector3(0, ChestHigh - .10f, -ChestDeep / 2 + .01f), new(.86f, .66f, .52f), .002f); q.Box(Looks.Floor, new(ChestWide + .012f, .022f, ChestDeep + .012f), new Vector3(0, ChestHigh + .010f, 0), new(1.02f, .78f, .60f), .004f); q.Flat(Looks.Dark, new(-ChestWide / 2 + .02f, ChestHigh - .1995f, -ChestDeep / 2), new(ChestWide - .04f, 0, 0), new(0, 0, ChestDeep), Vector3.UnitY);
            for (int i = 0; i < 2; i++) { float y = .11f + i * .20f; q.Box(Looks.Floor, new(ChestWide - .05f, .188f, .016f), new Vector3(0, y, ChestDeep / 2 + .005f), new Vector3(1.2f, .92f, .70f) * (.9f + .1f * i), .004f); Pull(q, new(0, y, ChestDeep / 2 + .013f)); } foreach (int x in (int[])[-1, 1]) foreach (float y in (float[])[.045f, ChestHigh - .245f]) q.Box(Looks.Iron, new(.075f, .085f, .004f), new Vector3(x * (ChestWide / 2 - .037f), y, ChestDeep / 2 + .014f));
        });
    }
    private static readonly Vector3 Evenings = new(1.42f, Dwelling.Raised + .031f, -.72f);
    private static void Kite(Maker m)
    {
        float Side(float v) => .40f * (.62f + .38f * Sin(PI * Min(1, v * 1.15f))); Vector3 At(float x, float v, float o) => new(x, .52f - v * 1.04f, o + .03f * (1 - x * x * 6));
        m.Sheet(Looks.Sheet, (u, v) => At((u * 2 - 1) * Side(v), v, 0), 12, 16, Vector3.UnitZ, (u, v) => new(u * .8f, v), (u, v) => { float x = Abs(u * 2 - 1), wing = Exp(-Pow((x - 1) / .34f, 2)) * (v > .25f ? 1 : .3f), brow = Exp(-Pow((v - .16f - .10f * (1 - x)) / .05f, 2)); return new(Vector3.Lerp(new(1.05f, .95f, .76f), new(.12f, .20f, .36f), Min(1, wing + brow)), 1); });
        foreach (int s in (int[])[-1, 1]) { m.Turned(Looks.Sheet, At(s * .155f, .33f, .006f), [new(0, .006f), new(.105f, .004f), new(.112f, 0)], new(1.15f, .80f, .28f), 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); m.Turned(Looks.Black, At(s * .145f, .34f, .013f), [new(0, .005f), new(.050f, .004f), new(.054f, 0)], null, 16, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); }
        m.Quad(Looks.Persimmon, At(-.045f, .42f, .014f), At(.045f, .42f, .014f), At(.004f, .54f, .016f), At(-.004f, .54f, .016f), Vector3.UnitZ, Vector4.One, default, Vector2.UnitX, Vector2.One, Vector2.UnitY); for (int r = 0; r < 3; r++) for (int i = 0; i < 4 - r; i++) { float x = (i - (3 - r) / 2f) * .115f, v = .64f + r * .09f; m.Tube(Looks.Dark, [At(x - .04f, v, .012f), At(x, v + .035f, .012f), At(x + .04f, v, .012f)], _ => .006f, null, 4); }
        m.Bamboo(Looks.Bamboo, At(-.44f, .30f, .02f), At(.44f, .30f, .02f), .007f, null, 6); for (int i = 0; i < 2; i++) { int s = i * 2 - 1; m.Tube(Looks.Linen, [At(s * .10f, 1, 0), At(s * .13f, 1.18f, .01f), At(s * .09f, 1.36f, 0), At(s * .14f, 1.52f, .01f)], _ => .012f, new(.9f), 5); }
    }
    private static void Pull(Maker m, Vector3 at) { foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Iron, at + new Vector3(s * .052f, 0, 0), [new(0, .012f), new(.009f, .010f), new(.016f, 0)], null, 12, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); m.Tube(Looks.Iron, [at + new Vector3(-.052f, 0, .010f), at + new Vector3(-.044f, -.032f, .014f), at + new Vector3(.044f, -.032f, .014f), at + new Vector3(.052f, 0, .010f)], _ => .0042f, null, 7); }
    /// <summary>The upper drawer, and in it one jacket over the other, from blue to nothing.</summary>
    private static void Drawer(Maker m, int jackets)
    {
        m.Box(Looks.Floor, new(ChestWide - .05f, .188f, .016f), new Vector3(0, 0, .009f), new(1.2f, .92f, .70f), .004f); Pull(m, new(0, 0, .017f)); if (jackets == 0) return; foreach (int s in (int[])[-1, 1]) m.Box(Looks.Clean, new(.012f, .15f, ChestDeep - .05f), new Vector3(s * (ChestWide / 2 - .04f), -.01f, -ChestDeep / 2 + .02f), new(.9f, .76f, .6f), .001f); m.Box(Looks.Clean, new(ChestWide - .08f, .010f, ChestDeep - .05f), new Vector3(0, -.085f, -ChestDeep / 2 + .02f), new(.9f, .76f, .6f), .001f);
        for (int i = 0; i < jackets; i++) { int k = i; int pile = i % 3; Put(m, new(-.275f + pile * .275f, -.078f + (i / 3) * .036f, -.215f), .03f * (Dice(i + 900) - .5f), q => Jacket(q, Math.Clamp((k + .5f) / 10, 0, 1))); }
    }
    private static void Horse(Maker m)
    {
        m.Box(Looks.Hinoki, new(.17f, .012f, .062f), new Vector3(0, .030f, 0), new(1.0f, .82f, .62f)); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Turned(Looks.Red, new(x * .062f, .020f, z * .034f), [new(0, .009f), new(.019f, .008f), new(.020f, 0), new(0, 0)], null, 18, Quaternion.CreateFromAxisAngle(Vector3.UnitX, z * PI / 2));
        var wood = new Vector3(1.05f, .86f, .64f); m.Tube(Looks.Hinoki, [new(-.055f, .095f, 0), new(-.02f, .092f, 0), new(.03f, .098f, 0), new(.055f, .118f, 0), new(.078f, .152f, 0)], t => .024f - .008f * t, wood, 14, null, 0, true); m.Tube(Looks.Hinoki, [new(.066f, .158f, 0), new(.090f, .150f, 0), new(.112f, .134f, 0)], t => .015f - .005f * t, wood, 12, null, 0, true); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Tube(Looks.Hinoki, [new(x * .042f, .085f, z * .012f), new(x * .048f, .034f, z * .016f)], _ => .0072f, wood, 8, null, 0, true);
        m.Tube(Looks.Border, [new(.058f, .176f, 0), new(.046f, .148f, 0), new(.026f, .124f, 0)], _ => .005f, null, 6, null, 0, true); m.Tube(Looks.Border, [new(-.076f, .100f, 0), new(-.094f, .082f, 0), new(-.098f, .056f, 0)], t => .006f - .004f * t, null, 6, null, 0, true); m.Tube(Looks.Red, [.. Enumerable.Range(0, 17).Select(i => new Vector3(-.004f, .0935f + Cos(i * Tau / 16) * .0245f, Sin(i * Tau / 16) * .0245f))], _ => .003f, null, 5); m.Tube(Looks.Thread, [new(.085f, .030f, 0), new(.15f, .006f, .02f), new(.20f, .004f, -.02f), new(.27f, .004f, .015f)], _ => .0016f, null, 4);
    }
    private static void Maple(Maker m, Vector3 at, float s, int k)
    {
        var turn = Quaternion.CreateFromYawPitchRoll(Dice(k + 1000) * Tau, .9f * (Dice(k + 1030) - .5f), .9f * (Dice(k + 1060) - .5f)); var c = new Vector3(2.6f, .42f, .20f) * (.7f + .5f * Dice(k + 1090)); m.Sheet(Looks.Flower, (u, v) => { float a = (u - .5f) * 4.6f, lobe = .45f + .55f * Pow(Abs(Cos(a * 1.71f)), 3); return at + Vector3.Transform(new(Sin(a) * v * s * lobe, .12f * s * v * v * Sin(a * 3), Cos(a) * v * s * lobe), turn); }, 20, 2, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(c * (1 - .25f * v), 1));
    }

    // ---------------------------------------------------------------- what the hands do there

    private static string Jacketed(ProjectGame w) => w.Fact("washing.jacket");
    /// <summary>At night they are in bed, and the bolt is before the door. Nobody bolts 25.</summary>
    /// <summary>In the street many doors look alike. One that a hunter may push open stands ajar, wide enough for a look inside, as long as it is not bolted, and all others are shut.</summary>
    internal static float Ajar(ProjectGame w, int house) => house is Lamps or Washing or Nobody && w.Running is not Tale.Parade && (house == Nobody || Bolted(w) == null) ? .40f : 0;
    private static string? Bolted(ProjectGame w) => w.Hour is > 20.5f or < 5.8f ? "There is a bolt before it. They open again when it gets light." : null;
    public static void Solids(Plan plan)
    {
        const float F = Dwelling.Raised, E = Dwelling.Earth; foreach (var d in All) d.Solids(plan, d.Number == Nobody ? null : Bolted); Dwelling a = Of(Lamps), b = Of(Washing), c = Of(Nobody);
        void Box(Dwelling d, float x, float z, float wide, float deep, float low, float high) => d.Home.Solid(plan, x, z, wide, deep, low, high);
        Box(a, a.X - .30f, -1.10f, .46f, 2.05f, E, 1.1f); Box(a, a.Edge + Reasons.Feast.X, -a.Z + Reasons.Feast.Z, .80f, .38f, E, 1.2f); Box(a, a.Edge + .30f, .85f, .50f, .95f, E, E + .20f); Box(a, -1.55f, .95f, .34f, .34f, F, F + .4f); Box(a, -2.02f, -1.72f, .85f, .60f, F, F + .32f); Box(a, -.62f, -1.10f, .42f, .42f, F, F + .5f); Box(a, Great.X, Great.Z, .62f, .62f, F, F + .95f); Box(a, -.50f, .85f, .9f, .30f, F, F + .1f);
        Box(b, -b.X + .48f, -b.Z + .62f, .92f, .92f, E, E + .8f); Box(b, -1.82f, -.62f, .68f, .68f, E, E + .36f); Box(b, -1.12f, -1.62f, .5f, .3f, E, E + .24f); Box(b, b.Edge - .32f, .55f, .50f, 1.0f, E, E + .20f); Box(b, b.X - .26f, .30f, .42f, 2.75f, F, F + .3f); Box(b, Stand.X, Stand.Z, 1.5f, .3f, F, F + 1.5f); Box(b, Basket25.X, Basket25.Z, .36f, .36f, F, F + .2f); Box(b, .55f, .72f, .9f, .32f, F, F + .1f); Box(b, 1.35f, 1.98f, 1.9f, .4f, F, F + .25f); Box(b, -.32f, -1.92f, .8f, .55f, F, F + .32f); Box(b, -b.X + .28f, .62f, .42f, .42f, E, E + .5f);
        Box(c, -c.X + .60f, -c.Z + .60f, 1.1f, .9f, E, E + .8f); Box(c, -c.X + .30f, -c.Z + 1.55f, .5f, .5f, E, E + .7f); Box(c, -c.X + .22f, 1.1f, .4f, 1.15f, E, E + .74f); Box(c, c.Edge - .34f, .30f, .52f, 1.25f, E, E + .20f); Box(c, Chest_.X, Chest_.Z, ChestWide, ChestDeep + .1f, F, F + ChestHigh); Box(c, Table.X, Table.Z, 1.4f, .42f, F, F + .22f); Box(c, Table.X, Table.Z + .5f, .3f, .4f, F, F + .16f); Box(c, .62f, -c.Z + .42f, .9f, .55f, F, F + .52f); Box(c, Evenings.X, Evenings.Z, .28f, .28f, F, F + .65f);
        void Offer(Dwelling d, string id, Vector3 at, string text, Func<ProjectGame, bool> when, Action<ProjectGame> use) => plan.Handles.Add(new(id, d.On(at), text, use) { Reach = 2.1f, When = g => d.Inside(g.Hunter.Feet) && when(g) });
        Offer(a, "lamps.board", new(a.Edge + .9f, 1.55f, -a.Z + .06f), "Read the board", g => g.Fact("lamps.board") == "", g => { g.Facts["lamps.board"] = "1"; g.Cue("rub", g.Hunter.Eyes, .3f); g.Tell("Twelve houses, and a mark for each night. One number is struck out. It has the most marks.", 360); });
        Offer(a, "lamps.oil", new Vector3(a.Edge, .30f, -a.Z) + Reasons.Feast, "Fill your lantern", g => g.Fact("lamp.oil") == "" && g.Hunter.Lamp.Yours && !g.Hunter.Lamp.Taken, Reasons.Oil);
        Offer(b, "washing.robe", Stand + new Vector3(0, 1.0f, .05f), "Look at the white robe", g => g.Fact("washing.robe") == "" && g.Fact("washing.linen") == "", g => { g.Facts["washing.robe"] = "1"; g.Cue("cloth", g.Hunter.Eyes, .4f); g.Tell("A robe for the dead. The tag says “hunter”. Somebody is drawing the threads out of it again.", 380); });
        Offer(b, "washing.look", Basket25 + new Vector3(0, .14f, 0), "Look into the basket", g => g.Fact("washing.look") == "" && Jacketed(g) == "", g => { g.Facts["washing.look"] = "1"; g.Cue("cloth", g.Hunter.Eyes, .4f); g.Tell("The jacket of a child. It has been washed until the blue was gone. The tag says twenty-five.", 360); });
        Offer(b, "washing.take", Basket25 + new Vector3(0, .14f, 0), "Take it along to twenty-five", g => g.Fact("washing.look") != "" && Jacketed(g) == "", g => { g.Facts["washing.jacket"] = "taken"; g.Cue("cloth", g.Hunter.Eyes, .8f); });
        Offer(b, "washing.linen", Hunters + new Vector3(0, .14f, 0), "Bind your wounds with the linen", g => g.Fact("washing.linen") == "1", g => { g.Facts["washing.linen"] = "used"; g.Hunter.Health = 100; g.Cue("cloth", g.Hunter.Eyes, .9f); g.Tell("It is the robe, in strips.", 260); });
        Offer(c, "nobody.table", Table + new Vector3(.06f, .20f, .52f), "Look at the small bowl", g => g.Fact("nobody.table") == "", g => { g.Facts["nobody.table"] = "1"; g.Tell("The rice is still warm. The bowls of the two others are clean, and always were.", 340); });
        Offer(c, "nobody.post", new(c.Edge, F + .90f, -c.Z + .12f), "Feel the marks in the post", g => g.Fact("nobody.post") == "", g => { g.Facts["nobody.post"] = "1"; g.Cue("rub", g.Hunter.Eyes, .3f); g.Tell("One year, two, three, four, five. Above them the wood is smooth.", 320); });
        var drawer = Chest_ + new Vector3(0, ChestHigh - .1f, ChestDeep / 2 + .1f);
        Offer(c, "nobody.open", drawer, "Open the chest", g => g.Fact("nobody.chest") == "", g => { g.Facts["nobody.chest"] = "open"; g.Cue("wood", c.On(drawer), .6f); if (Jacketed(g) != "taken") g.Tell("Nine jackets for a child, all of one size. The lowest is blue, and the uppermost is nearly white.", 380); });
        Offer(c, "nobody.lay", drawer, "Lay the jacket with the others", g => g.Fact("nobody.chest") == "open" && Jacketed(g) == "taken", g => { g.Facts["washing.jacket"] = "home"; g.Cue("cloth", c.On(drawer), .9f); g.Tell("It is the tenth. They are all of one size.", 340); });
        Offer(c, "nobody.shut", drawer, "Shut the chest", g => g.Fact("nobody.chest") == "open" && Jacketed(g) != "taken", g => { g.Facts.Remove("nobody.chest"); g.Cue("wood", c.On(drawer), .5f); });
    }
    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Exact.Far(w.Hunter.Feet, Momiji.On(0, 0)) > 160) return; foreach (var d in All) d.Tick(w); ThreeYards.Tick(w); Daily.Tick(w);
        // Whoever washes finds the basket empty, understands, and has cut the robe into strips by the next time.
        if (Jacketed(w) == "home" && w.Fact("washing.linen") == "" && Exact.Far(w.Hunter.Feet, Of(Washing).Home.At) > 60 && w.Hour is > 7 and < 16) w.Facts["washing.linen"] = "1";
    }

    // ---------------------------------------------------------------- the picture

    private static House Small(string id, Action<Maker> make) => new(id, (m, _, _) => make(m), 3) { Casts = 1 };
    private static readonly House Burning = Small("three-lamp", m => Put(m, Evenings, .2f, Lamp)), Robed = Small("three-robe", White), Linen = Small("three-linen", Strips), Child = Small("three-jacket", m => Put(m, Basket25 + new Vector3(0, .055f, 0), .1f, q => Jacket(q, .97f))), Closed = Small("three-drawer", m => Drawer(m, 0)), Nine = Small("three-drawer-9", m => Drawer(m, 9)), Ten = Small("three-drawer-10", m => Drawer(m, 10)); internal static readonly House Long = Small("three-pole", Pole);
    public static bool Shows(Canvas canvas, ProjectGame w, Homestead home) => All.FirstOrDefault(d => d.Home == home) is not { } d || d.Shows(canvas, w);
    /// <summary>What a house of these has besides its walls. <see cref="Homestead"/> draws those.</summary>
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Momiji.On(0, 0)) > 90) return; float glow = Homestead.Glow(canvas); foreach (var d in All)
        {
            d.Shade(canvas, w); if (!d.Shows(canvas, w)) continue; var at = d.Home.Place; float t = canvas.Time;
            bool dark = w.Hour is > 17.1f or < 6.4f;
            void Flame(Vector3 p, float strong, float range) => canvas.Lights.Add(LocalLight.Point(d.On(p), new Vector3(1, .52f, .22f) * strong * (dark ? 1 : Math.Clamp(glow * 1.6f, .30f, 1)) * (1 + .05f * Sin(t * 9) + .03f * Sin(t * 21)), range, true) with { Scatter = .25f, Falloff = 1.5f });
            switch (d.Number)
            {
                case Lamps: if (!Daily.Walks(w.Hour)) Long.Draw(canvas, Matrix4x4.CreateRotationZ(-.09f) * Matrix4x4.CreateTranslation(d.Edge + .34f, Dwelling.Earth, -d.Z + .22f) * at); Flame(Great + new Vector3(0, .34f, 0), dark ? 1.3f : .16f, dark ? 9 : 4); break;
                case Washing: string robe = w.Fact("washing.linen"); if (robe == "") Robed.Draw(canvas, at); else if (robe == "1") Linen.Draw(canvas, at); if (Jacketed(w) == "") Child.Draw(canvas, at); Flame(new(-d.X + .62f, .82f, -d.Z + 1.32f), dark ? 1.5f : .16f, dark ? 8 : 4); break;
                default: bool open = w.Fact("nobody.chest") == "open"; (!open ? Closed : Jacketed(w) == "home" ? Ten : Nine).Draw(canvas, Matrix4x4.CreateTranslation(Chest_ + new Vector3(0, ChestHigh - .1f, ChestDeep / 2 + (open ? .30f : 0))) * at); Burning.Draw(canvas, at, RenderPass.Color); if (dark) Flame(Evenings + new Vector3(0, .40f, 0), 1.0f, 8); break;
            }
        }
    }
}
