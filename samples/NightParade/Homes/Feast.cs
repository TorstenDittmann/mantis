using System.Numerics;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>What stands on tables and beside them when a street eats together, and when it mourns.</summary>
internal static partial class Things
{
    /// <summary>A long low table at which one sits on the ground: three boards on trestles, with rings from wet cups. It lies along X.</summary>
    public static void Table(Maker m, float wide = 2, float high = .34f, float deep = .60f, int seed = 0)
    {
        for (int i = 0; i < 3; i++) m.Timber(Looks.Floor, new(-wide / 2 + .02f * Maker.Dice(seed + i, 440), high - .016f, (i - 1) * deep / 3), new(wide / 2 - .02f * Maker.Dice(seed + i, 441), high - .016f, (i - 1) * deep / 3), .034f, deep / 3 - .005f, Vector3.UnitY, new Vector3(1.15f, .98f, .82f) * (.82f + .3f * Maker.Dice(seed + i, 442)), .0022f);
        foreach (int s in (int[])[-1, 1]) { float x = s * (wide / 2 - .24f); m.Timber(Looks.Hinoki, new(x, high - .060f, -deep / 2 + .02f), new(x, high - .060f, deep / 2 - .02f), .05f, .055f, null, new(.62f, .54f, .46f), .002f); foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(x + s * .03f, 0, z * (deep / 2 - .05f)), new(x, high - .06f, z * (deep / 2 - .09f)), .055f, .045f, null, new(.62f, .54f, .46f), .002f); m.Timber(Looks.Hinoki, new(x + s * .015f, high * .42f, -deep / 2 + .06f), new(x + s * .015f, high * .42f, deep / 2 - .06f), .03f, .035f, null, new(.6f, .52f, .44f), .001f); }
    }
    /// <summary>A bench for two, along X.</summary>
    public static void Bench(Maker m, float wide = 1.3f, float high = .40f)
    {
        m.Timber(Looks.Floor, new(-wide / 2, high - .02f, 0), new(wide / 2, high - .02f, 0), .04f, .30f, Vector3.UnitY, new(1.0f, .88f, .76f), .003f); foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Hinoki, new(s * (wide / 2 - .16f), 0, 0), new(s * (wide / 2 - .16f), high - .04f, 0), .045f, .26f, Vector3.UnitX, new(.62f, .54f, .46f), .003f); }
        m.Timber(Looks.Hinoki, new(-wide / 2 + .1f, high * .42f, 0), new(wide / 2 - .1f, high * .42f, 0), .035f, .06f, Vector3.UnitZ, new(.6f, .52f, .44f), .002f);
    }
    /// <summary>A flask for warm rice wine.</summary>
    public static void Flask(Maker m, float high = .17f, Look? look = null) { float h = high; m.Turned(look ?? Looks.Jar, default, [new(0, .003f), new(.20f * h, 0), new(.23f * h, .02f * h), new(.29f * h, .20f * h), new(.28f * h, .42f * h), new(.17f * h, .62f * h), new(.090f * h, .74f * h), new(.085f * h, .88f * h), new(.13f * h, .98f * h), new(.125f * h, h), new(.095f * h, .985f * h), new(.065f * h, .86f * h)], null, 14, null, .01f); }
    public static void Cup(Maker m, Look? look = null) => m.Turned(look ?? Looks.Bowl, default, [new(0, .003f), new(.013f, 0), new(.016f, .004f), new(.027f, .016f), new(.031f, .030f), new(.029f, .030f), new(.022f, .014f), new(0, .008f)], null, 11);
    /// <summary>A heaped bowl of rice, and chopsticks that stand upright in it when it is for a dead one.</summary>
    public static void Rice(Maker m, bool dead)
    {
        Bowl(m, dead ? Looks.Black : Looks.Bowl, .062f, .058f); m.Sheet(Looks.Cake, (u, v) => { float a = u * Tau, r = .058f * v; return new(Cos(a) * r, .050f + .042f * (1 - v * v) + .0022f * Maker.Wave(Cos(a) * r * 260, Sin(a) * r * 260, 443), Sin(a) * r); }, 24, 8, Vector3.UnitY, (u, v) => new(u * .3f, v * .06f)); if (!dead) return;
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Hinoki, [new(s * .008f, .06f, 0), new(s * .011f, .27f, .004f)], _ => .0034f, new(1.0f, .85f, .7f), 6, null, 0, true);
    }
    /// <summary>The same bowl when somebody has eaten from it: some grains, and the sticks laid down beside it.</summary>
    public static void Eaten(Maker m)
    {
        Bowl(m, Looks.Black, .062f, .058f); for (int i = 0; i < 9; i++) { float a = Maker.Dice(i, 486) * Tau, r = .012f + .030f * Maker.Dice(i, 487); m.Turned(Looks.Cake, new(Cos(a) * r, .012f + r * r * 9, Sin(a) * r), [new(0, 0), new(.0024f, .0015f), new(.002f, .0035f), new(0, .004f)], null, 6); }
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Hinoki, [new(.095f + s * .009f, .004f, -.10f), new(.105f + s * .006f, .004f, .11f)], _ => .0034f, new(1.0f, .85f, .7f), 6, null, 0, true);
    }
    /// <summary>What is left of a fish on a long dish.</summary>
    public static void Bones(Maker m)
    {
        m.Turned(Looks.Celadon, default, [new(0, .004f), new(.05f, 0), new(.105f, .014f), new(.107f, .018f), new(.05f, .007f), new(0, .008f)], null, 24); m.Tube(Looks.Cake, [new(-.066f, .016f, 0), new(0, .014f, .006f), new(.070f, .016f, 0)], _ => .0022f, new(.42f, .38f, .30f), 5); for (int i = 0; i < 11; i++) foreach (int s in (int[])[-1, 1]) { float x = -.045f + i * .0095f; m.Tube(Looks.Cake, [new(x, .015f, .003f), new(x + .008f, .013f, s * (.024f - .0014f * i))], t => .0011f * (1.1f - t), new(.40f, .36f, .28f), 3); }
        m.Turned(Looks.Cake, new(-.080f, .010f, 0), [new(0, 0), new(.014f, .004f), new(.017f, .010f), new(.010f, .016f), new(0, .018f)], new(.20f, .16f, .12f), 10); m.Sheet(Looks.Cake, (u, v) => new(.068f + .030f * v, .017f, (u - .5f) * (.008f + .040f * v)), 2, 2, Vector3.UnitY, (u, v) => new(u * .04f, v * .03f), (_, _) => new(.24f, .20f, .15f, 1));
    }
    /// <summary>A bowl of ash with three sticks of incense that burn down.</summary>
    public static void Incense(Maker m, bool lit = true)
    {
        m.Turned(Looks.Brass, default, [new(0, .02f), new(.03f, .016f), new(.036f, 0), new(.046f, 0), new(.048f, .018f), new(.072f, .036f), new(.082f, .070f), new(.078f, .092f), new(.084f, .100f), new(.076f, .100f), new(.070f, .070f), new(0, .068f)], new(.62f, .56f, .48f), 32); m.Turned(Looks.Ash, new(0, .068f, 0), [new(0, .014f), new(.04f, .010f), new(.073f, 0)], new(1.5f), 20);
        for (int i = 0; i < 3; i++) { float a = i * 2.2f, h = lit ? .11f + .035f * i : .012f + .008f * i; var b = new Vector3(Cos(a) * .012f, .075f, Sin(a) * .012f); var t = b + new Vector3(Cos(a) * .010f, h, Sin(a) * .010f); m.Tube(Looks.Ash, [b, t], _ => .0017f, new(.42f, .30f, .20f), 5); if (lit) m.Tube(Looks.Ember, [t, t + new Vector3(0, .004f, 0)], _ => .0021f, null, 5, null, 0, true); }
    }
    /// <summary>A stick for a candle, black, with the candle in it.</summary>
    public static void Candle(Maker m, float high = .34f, float burnt = 0) { float w = 1 - burnt; m.Turned(Looks.Black, default, [new(0, 0), new(.062f, 0), new(.066f, .010f), new(.030f, .022f), new(.011f, .05f), new(.010f, high * .45f), new(.018f, high * .5f), new(.010f, high * .55f), new(.011f, high - .02f), new(.044f, high - .006f), new(.046f, high), new(0, high)], null, 24); m.Turned(Looks.Cake, new(0, high, 0), [new(0, 0), new(.011f + .008f * burnt, 0), new(.013f + .003f * burnt, .03f * w), new(.017f, .078f * w), new(.012f, .082f * w), new(0, .078f * w)], new(.92f, .84f, .68f), 14); m.Tube(Looks.Brush, [new(0, high + .076f * w, 0), new(.001f, high + .076f * w + .018f, 0)], _ => .0014f, null, 4); }

    /// <summary>The board with the name of the dead one: a plank under a little roof, on a foot. It looks along Z.</summary>
    public static void Board(Maker m, string name, float high = 1.35f)
    {
        float w = .27f; m.Box(Looks.Hinoki, new(.52f, .07f, .30f), new Vector3(0, .035f, 0), new(.80f, .70f, .58f)); m.Box(Looks.Hinoki, new(.40f, .05f, .20f), new Vector3(0, .095f, 0), new(.86f, .76f, .62f)); m.Timber(Looks.Clean, new(0, .10f, 0), new(0, high, 0), w, .034f, Vector3.UnitX, new(1.0f, .92f, .80f), .0015f);
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(0, high + .085f, 0), new(s * .25f, high - .01f, 0), .17f, .018f, Vector3.UnitZ, new(.78f, .68f, .56f), .001f); float size = MathF.Min(.20f, (high - .42f) / name.Length / 1.12f); Brushed.Write(m, name, new(-size / 2, high - .14f, .0185f), new(size, 0, 0), new(0, -size, 0), .115f);
    }
    /// <summary>The coffin that was made for you: a tub with a lid and carrying ropes, as poor people have. It is empty, and the lid leans on it.</summary>
    public static void Bier(Maker m)
    {
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(-.52f, .05f, s * .24f), new(.52f, .05f, s * .24f), .09f, .09f, null, new(.78f, .70f, .60f), .003f); Put(m, new(0, .095f, 0), 0, q => Tub(q, .37f, .80f)); Put(m, new(.52f, .02f, .16f), .5f, q => { q.Turned(Looks.Clean, default, [new(0, 0), new(.385f, 0), new(.39f, .01f), new(.385f, .026f), new(0, .026f)], new(.94f, .84f, .70f), 32); foreach (int s in (int[])[-1, 1]) q.Timber(Looks.Clean, new(-.33f, .038f, s * .13f), new(.33f, .038f, s * .13f), .04f, .024f, null, new(.8f, .7f, .58f), .001f); }, 0, 1.20f);
        foreach (float a in (float[])[.6f, 2.2f, 3.8f, 5.3f]) { var o = new Vector3(Cos(a), 0, Sin(a)); m.Cord(Looks.Rope, .010f, o * .30f + new Vector3(0, .10f, 0), o * .395f + new Vector3(0, .42f, 0), o * .385f + new Vector3(0, .88f, 0), o * .33f + new Vector3(0, .93f, 0), o * .30f + new Vector3(0, .78f, 0)); }
        m.Sheet(Looks.Linen, (u, v) => { float a = u * 1.7f + 3.7f; return new(Cos(a) * (.385f + .012f * Sin(u * 17)), .905f - .34f * v + .03f * Sin(u * 11) * v, Sin(a) * (.385f + .012f * Sin(u * 17) + .02f * v)); }, 26, 10, Vector3.UnitZ, (u, v) => new(u * .7f, v * .34f), null, (u, _, n) => { float a = u * 1.7f + 3.7f; return Vector3.Dot(n, new(Cos(a), 0, Sin(a))) < 0 ? -n : n; });
    }
    /// <summary>A cask of rice wine in its coat of straw, with ropes and a sign.</summary>
    public static void Cask(Maker m, bool open)
    {
        const float r = .29f, h = .56f; m.Sheet(Looks.Wrap, (u, v) => { float a = u * Tau, rr = r * (.93f + .07f * Sin(v * PI)) + .012f * Sin(a * 9); return new(Cos(a) * rr, v * h, Sin(a) * rr); }, m.Coarse ? 9 : 36, m.Coarse ? 1 : 4, Vector3.UnitY, (u, v) => new(u * r * Tau, v * h), (_, v) => new(Vector3.One * (.75f + .4f * v), 1), (u, _, n) => { float a = u * Tau; return Vector3.Dot(n, new(Cos(a), 0, Sin(a))) < 0 ? -n : n; }); foreach (float y in (float[])[.06f, .16f, .40f, .50f]) m.Lash(Looks.Rope, new(0, y, 0), Vector3.UnitY, r * (.94f + .05f * Sin(y / h * PI)), .009f, 2, y > .45f);
        m.Sheet(open ? Looks.Water : Looks.Hinoki, (u, v) => new(Cos(u * Tau) * v * r * .93f, open ? h * .72f : h + .002f, Sin(u * Tau) * v * r * .93f), 28, 1, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * r); if (open) m.Turned(Looks.Hinoki, default, [new(.275f, h * .7f), new(.275f, h + .01f), new(.292f, h + .01f)], new(.8f, .72f, .62f), 32);
        m.Sheet(Looks.Sheet, (u, v) => { float a = PI / 2 + (.5f - u) * .95f, rr = r * (.93f + .07f * Sin((.80f - .56f * v) * PI)) + .009f; return new(Cos(a) * rr, h * (.80f - .56f * v), Sin(a) * rr); }, 10, 6, Vector3.UnitZ, (u, v) => new(u * .3f, v * .3f), (_, _) => new(.9f, .84f, .72f, 1)); Brushed.Write(m, "酒", new(-.095f, h * .74f, r + .009f), new(.19f, 0, 0), new(0, -.23f, 0), .15f);
    }
    /// <summary>A straw mat that has been unrolled on the ground, along X.</summary>
    public static void Mat(Maker m, float wide, float deep, int seed)
    {
        m.Sheet(Looks.Mat, (u, v) => new((u - .5f) * wide, .016f + .008f * Maker.Wave(u * wide * 2.1f + seed, v * deep * 2.1f, 444) + (u > .96f && v > .5f ? (u - .96f) * wide * .5f : 0), (v - .5f) * deep + .010f * Maker.Wave(u * wide * 1.3f, seed, 445)), Math.Max(4, (int)(wide * 9)), 7, Vector3.UnitY, (u, v) => new(u * wide, v * deep), (u, v) => new(new Vector3(1.05f, .98f, .80f) * (.80f + .3f * Maker.Wave(u * 4 + seed, v * 3, 446)), 1));
    }
    /// <summary>A half round comb of boxwood, its teeth along -Y. It looks along Z.</summary>
    public static void Hairpiece(Maker m, float wide, Vector3? tint = null)
    {
        float r = wide / 2, thick = wide * .055f, body = wide * .20f; float Top(float x) => body + wide * .20f * Sqrt(Max(0, 1 - x * x));
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Comb, (u, v) => { float x = u * 2 - 1; return new(x * r, float.Lerp(0, Top(x) - wide * .08f, v), s * thick * (1 - .6f * Pow(v, 3)) * Sqrt(Max(.05f, 1 - Pow(x, 6)))); }, 20, 5, new(0, 0, s), (u, v) => new(u * wide, v * wide * .4f), (_, _) => new(tint ?? Vector3.One, 1)); m.Sheet(Looks.Comb, (u, v) => { float x = u * 2 - 1; return new(x * r, Top(x) - wide * .08f, (v * 2 - 1) * thick * .4f); }, 20, 1, Vector3.UnitY, (u, v) => new(u * wide, v * .01f), (_, _) => new(tint ?? Vector3.One, 1));
        for (int i = 0; i < 25; i++) { float x = (i - 12) / 12.6f, l = wide * .28f * (1 - .12f * x * x), w = i % 24 == 0 ? wide * .030f : wide * .017f; m.Quad(Looks.Comb, new(x * r - w / 2, .001f, .001f), new(x * r + w / 2, .001f, .001f), new(x * r + w * .28f, -l, 0), new(x * r - w * .28f, -l, 0), Vector3.UnitZ, new(tint ?? Vector3.One, 1), new(0, 0), new(.004f, 0), new(.004f, l), new(0, l)); }
    }
}
