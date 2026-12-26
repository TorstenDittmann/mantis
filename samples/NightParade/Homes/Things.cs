using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>Things that people own. Each stands on the point (0, 0, 0) of its maker, and <see cref="Put"/> moves it to its place.</summary>
internal static partial class Things
{
    /// <summary>Make something at a place, turned and leaning.</summary>
    public static void Put(Maker m, Vector3 at, float turn, Action<Maker> make, float lean = 0, float roll = 0, float scale = 1)
    {
        var was = m.At; m.At = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at) * was; make(m); m.At = was;
    }
    private static Quaternion Lying => Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2);

    /// <summary>A bale of rice: straw sewn round, tied with five cords, a plaited lid at each end. It lies along X.</summary>
    public static void Bale(Maker m)
    {
        const float r = .235f, half = .36f; Vector3 At(float u, float v) { float a = v * Tau, x = (u * 2 - 1) * half, tie = 0; for (int i = -2; i <= 2; i++) tie = Max(tie, Exp(-Pow((x - i * .155f) / .022f, 2))); float rr = r * (1 - .09f * tie - .14f * Pow(Abs(u * 2 - 1), 6) + .025f * Maker.Wave(x * 9, Cos(a) * 2 + Sin(a) * 3, 101)); return new(x, r * .93f + rr * Cos(a) * .93f, rr * Sin(a)); }
        m.Sheet(Looks.Mat, At, 30, 18, Vector3.UnitY, (u, v) => new(u * half * 2, v * r * Tau), (u, v) => new(new Vector3(.95f, .9f, .8f) * (.86f + .2f * Maker.Wave(u * 6, v * 9, 102)), 1), (u, v, n) => { var o = At(u, v) - new Vector3(At(u, v).X, r * .93f, 0); return Vector3.Dot(n, o) < 0 ? -n : n; });
        for (int i = -2; i <= 2; i++) m.Lash(Looks.Rope, new(i * .155f, r * .93f, 0), Vector3.UnitX, r * .905f, .0075f, i == 0 ? 3 : 2, i == 0);
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau; return new(s * (half + .012f - .035f * (1 - v) * (1 - v) + .006f * Sin(a * 14 + v * 9)), r * .93f + v * r * .86f * Cos(a), v * r * .88f * Sin(a)); }, 40, 6, new(s, 0, 0), (u, v) => new(v * .24f + u * 2, u * .5f), (u, v) => new(Vector3.One * (.55f + .4f * v), 1));
        for (int i = 0; i < 40; i++) { float a = Maker.Dice(i, 103) * Tau; int s = i % 2 * 2 - 1; var p = new Vector3(s * half * .97f, r * .93f + r * .85f * Cos(a), r * .85f * Sin(a)); m.Stalk(Looks.Straw, p, p + new Vector3(s * .05f, Cos(a) * .03f + .03f * (Maker.Dice(i, 104) - .5f), Sin(a) * .05f), .0022f, new(1, .92f, .75f)); }
    }

    /// <summary>A tub or a bucket of staves with hoops of plaited bamboo. High handles make it a well bucket.</summary>
    public static void Tub(Maker m, float r, float high, bool handle = false, float water = 0)
    {
        int n = (int)(r * Tau / .075f); for (int i = 0; i < n; i++) { float a = i * Tau / n, w = r * Tau / n; var o = new Vector3(Cos(a), 0, Sin(a)); bool ear = handle && (i == 0 || i == n / 2); m.Timber(Looks.Hinoki, o * r * .95f, o * r + new Vector3(0, ear ? high * 1.45f : high, 0), w * 1.02f, .016f, new(-Sin(a), 0, Cos(a)), new(.95f, .9f, .82f), .0008f); }
        foreach (float y in (float[])[.18f, .72f]) { float rr = r * (.95f + .05f * y) + .012f; for (int k = 0; k < 3; k++) { var ring = new Vector3[37]; for (int i = 0; i <= 36; i++) { float a = i * Tau / 36; ring[i] = new(Cos(a) * (rr + .003f * Sin(a * 9 + k * 2.1f)), high * y + .005f * Cos(a * 9 + k * 2.1f), Sin(a) * (rr + .003f * Sin(a * 9 + k * 2.1f))); } m.Tube(Looks.Bamboo, ring, _ => .0042f, null, 5, null, 0, false, .04f); } }
        m.Sheet(Looks.Hinoki, (u, v) => new(Cos(u * Tau) * v * r * .94f, .03f, Sin(u * Tau) * v * r * .94f), 24, 1, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * r, (_, _) => new(.6f, .55f, .5f, 1));
        if (water > 0) m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * r * .96f, high * water, Sin(u * Tau) * v * r * .96f), 24, 1, Vector3.UnitY, (u, v) => new(u, v));
        if (handle) m.Timber(Looks.Hinoki, new(-r * 1.05f, high * 1.32f, 0), new(r * 1.05f, high * 1.32f, 0), .03f, .024f, Vector3.UnitY, null, .001f);
    }

    /// <summary>A tall jar for water, with a wooden lid and a ladle of bamboo on it.</summary>
    public static void Jar(Maker m, float high, bool lid = true)
    {
        m.Turned(Looks.Jar, default, [new(0, 0), new(.52f * high * .62f, 0), new(.56f * high * .66f, .06f * high), new(.60f * high * .82f, .35f * high), new(.60f * high * .88f, .62f * high), new(.60f * high * .78f, .82f * high), new(.60f * high * .64f, .92f * high), new(.60f * high * .70f, .97f * high), new(.60f * high * .68f, high), new(.60f * high * .60f, .985f * high), new(.60f * high * .56f, .90f * high), new(.60f * high * .7f, .75f * high)], null, 40, null, .012f); if (!lid) return;
        float r = .60f * high * .72f; for (int i = 0; i < 3; i++) { float z = (i - 1) * r * .64f, w = Sqrt(Max(.01f, r * r - z * z * 1.2f)); m.Timber(Looks.Hinoki, new(-w, high + .012f, z), new(w, high + .012f, z), r * .635f, .018f, Vector3.UnitZ, null, .001f); } m.Timber(Looks.Hinoki, new(0, high + .034f, -r * .7f), new(0, high + .034f, r * .7f), .035f, .026f, Vector3.UnitX, null, .001f);
        Put(m, new(.05f, high + .05f, -.04f), .7f, Ladle);
    }
    /// <summary>A dipper: a cup from one joint of bamboo on a long handle.</summary>
    public static void Ladle(Maker m) { m.Turned(Looks.Bamboo, new(-.16f, 0, 0), [new(0, .004f), new(.030f, 0), new(.033f, .002f), new(.033f, .062f), new(.029f, .063f), new(.028f, .01f)], new(1.2f, 1.1f, 1), 20); m.Tube(Looks.Bamboo, [new(-.135f, .035f, 0), new(.08f, .055f, 0), new(.30f, .062f, .004f)], t => .0062f - .0015f * t, null, 7, null, 0, true, .04f); }

    /// <summary>A pot with a wide brim for the stove, and its heavy lid of wood.</summary>
    public static void Kettle(Maker m, float r, bool lid = true)
    {
        m.Turned(Looks.Iron, default, [new(0, -.62f * r), new(.55f * r, -.52f * r), new(.90f * r, -.22f * r), new(r, 0), new(1.24f * r, .02f * r), new(1.24f * r, .06f * r), new(1.01f * r, .07f * r), new(.97f * r, .34f * r), new(.99f * r, .40f * r), new(.93f * r, .40f * r), new(.90f * r, .1f * r)], null, 36);
        if (lid) { m.Turned(Looks.Hinoki, new(0, .40f * r, 0), [new(0, 0), new(1.06f * r, 0), new(1.08f * r, .02f), new(1.07f * r, .045f), new(0, .048f)], new(.75f, .68f, .6f), 36); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(-.92f * r, .40f * r + .064f, s * .34f * r), new(.92f * r, .40f * r + .064f, s * .34f * r), .04f, .034f, Vector3.UnitZ, new(.7f, .62f, .55f), .001f); }
    }

    /// <summary>The iron kettle that hangs over a hearth, with a bail and a spout.</summary>
    public static void TeaKettle(Maker m)
    {
        m.Turned(Looks.Iron, default, [new(0, -.085f), new(.075f, -.082f), new(.105f, -.045f), new(.112f, 0), new(.100f, .045f), new(.070f, .072f), new(.050f, .078f), new(.050f, .084f), new(.054f, .088f), new(.040f, .096f), new(.012f, .102f), new(.010f, .110f), new(.015f, .120f), new(.008f, .128f), new(0, .129f)], null, 40);
        m.Tube(Looks.Iron, [new(.09f, .005f, 0), new(.135f, .025f, 0), new(.160f, .062f, 0), new(.176f, .070f, 0)], t => .021f - .010f * t, null, 10, null, 0, true); var bail = new Vector3[17]; for (int i = 0; i <= 16; i++) { float a = PI * i / 16; bail[i] = new(-.086f * Cos(a), .052f + .150f * Sin(a), 0); } m.Tube(Looks.Iron, bail, t => .0052f + .003f * Sin(PI * t), null, 8, null, 0, true);
        for (int i = 0; i < 48; i++) { float a = i * Tau / 48; for (int k = 0; k < 3; k++) { float y = .008f + k * .013f, r = .1115f - k * k * .0014f - k * .0015f; m.Add(Looks.Iron, Bead, Matrix4x4.CreateTranslation(r * Cos(a + k * .065f), y, r * Sin(a + k * .065f))); } }
    }
    private static readonly Mesh Bead = Solid.Sphere(.0032f, 6, 4).Mesh;

    public static void Bowl(Maker m, Look look, float r, float high, Vector3? tint = null) => m.Turned(look, default, [new(0, .006f), new(.42f * r, .005f), new(.44f * r, 0), new(.50f * r, 0), new(.50f * r, .012f), new(.80f * r, .35f * high), new(.97f * r, .80f * high), new(r, high), new(.965f * r, high + .001f), new(.92f * r, .80f * high), new(.72f * r, .38f * high), new(.30f * r, .16f * high), new(0, .15f * high)], tint, 32);

    /// <summary>A low table for one, black with a red edge: bowls, a dish, chopsticks.</summary>
    public static void Tray(Maker m, bool child)
    {
        float s = child ? .13f : .165f, y = child ? .10f : .13f; m.Box(Looks.Black, new(s * 2, .012f, s * 2), new Vector3(0, y, 0)); foreach (int i in (int[])[-1, 1]) { m.Box(Looks.Red, new(s * 2 + .006f, .022f, .010f), new Vector3(0, y + .006f, i * s)); m.Box(Looks.Red, new(.010f, .022f, s * 2 + .006f), new Vector3(i * s, y + .006f, 0)); m.Box(Looks.Black, new(s * 1.7f, y, .012f), new Vector3(0, y / 2, i * s * .78f)); }
        Put(m, new(-s * .48f, y + .006f, s * .42f), 0, q => Bowl(q, Looks.Bowl, .056f, .052f)); Put(m, new(s * .48f, y + .006f, s * .42f), 0, q => Bowl(q, Looks.Red, .054f, .055f)); Put(m, new(0, y + .006f, -s * .42f), 0, q => q.Turned(Looks.Celadon, default, [new(0, 0), new(.03f, 0), new(.066f, .014f), new(.068f, .017f), new(.03f, .006f), new(0, .005f)]));
        foreach (int i in (int[])[-1, 1]) m.Tube(Looks.Hinoki, [new(-s * .6f, y + .0105f, s * .86f + i * .005f), new(s * .55f, y + .0105f, s * .86f + i * .003f)], t => .0036f - .0014f * t, new(.5f, .3f, .25f), 6, null, 0, true);
    }

    /// <summary>A round seat of plaited straw.</summary>
    public static void Seat(Maker m) => m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, r = .235f * Min(1, v * 1.12f), ring = r / .235f * 11 % 1, edge = v > .9f ? (v - .9f) * 10 : 0; return new(Cos(a) * (r + .014f * Sin(edge * PI)), (.030f + .006f * Abs(Sin(PI * ring)) + .0025f * Sin(a * 46 + r * 160)) * (1 - edge) - .008f * Exp(-r * r * 90), Sin(a) * (r + .014f * Sin(edge * PI))); }, 72, 30, Vector3.UnitY, (u, v) => new(u * 1.4f, v * 1.3f), (u, v) => new(new Vector3(.92f, .84f, .7f) * (.7f + .3f * Abs(Sin(PI * v * 12.3f))), 1), (u, v, n) => v < .9f && n.Y < 0 ? -n : v >= .9f && n.X * Cos(u * Tau) + n.Z * Sin(u * Tau) < 0 ? -n : n);

    /// <summary>A flat or deep basket: canes woven over and under ribs.</summary>
    public static void Basket(Maker m, float r, float high, Look? look = null)
    {
        // The wall is one surface, dark where the light does not reach. Only broad bands stand out from it, over one rib and under the next, and no two are equally wide.
        look ??= Looks.Bamboo; bool few = m.Coarse; int ribs = few ? 9 : 13, bands = few ? 4 : Math.Clamp((int)(high / .062f), 4, 7), n = ribs * 2; Vector3 At(float a, float t, float o) { float rr = r * (.72f + .28f * Sin(t * PI / 2)) + o; return new(Cos(a) * rr, .008f + t * high, Sin(a) * rr); }
        foreach (int s in (int[])[1, -1]) m.Sheet(look, (u, v) => At(u * Tau, v, s * .003f - .004f), n, 3, s > 0 ? Vector3.UnitY : -Vector3.UnitY, (u, v) => new(u * r * 6, v * high), (u, v) => new(Vector3.One * (s > 0 ? .50f + .12f * v : .34f + .22f * v), 1), (u, v, _) => { float a = u * Tau; return Vector3.Normalize(new(Cos(a) * s, .12f, Sin(a) * s)); });
        m.Sheet(look, (u, v) => { var p = At(u * Tau, 0, 0); return new(p.X * v, .012f, p.Z * v); }, ribs, 1, Vector3.UnitY, (u, v) => new(u * r * 4, v * r), (_, _) => new(Vector3.One * .42f, 1));
        for (int k = 0; k < bands; k++) { float t = (k + .45f) / bands, wide = high / bands * (.30f + .10f * Maker.Dice(k + (int)(r * 100), 436)); var ring = new Vector3[n + 1]; for (int i = 0; i <= n; i++) ring[i] = At(i * Tau / n, t, .006f * Cos(i * PI + k * PI)); m.Tube(look, ring, _ => wide, new Vector3(1, .97f, .92f) * (.85f + .3f * Maker.Dice(k + (int)(r * 100), 437)), 4, null, 0, false, .04f); }
        { var rim = new Vector3[n + 1]; for (int i = 0; i <= n; i++) rim[i] = At(i * Tau / n, 1, 0) + new Vector3(0, .006f * Sin(i * 1.7f), 0); m.Tube(look, rim, _ => .015f, new(1.15f, 1.08f, .98f), 5, null, 0, false, .05f); }
    }

    /// <summary>A straw sandal: a sole of rope sewn side by side, a thong and two loops. It points along X.</summary>
    public static void Sandal(Maker m, float length)
    {
        m.Sheet(Looks.Straw, (u, v) => { float x = (u - .5f) * length, w = length * .20f * (.86f + .14f * Cos(u * PI)) * Pow(Max(0, 1 - Pow(Abs(u * 2 - 1), 6)), .4f); return new(x, .013f + (m.Spare ? 0 : .0035f) * Sin(u * length / .009f * PI) * (1 - Abs(v * 2 - 1)) - .010f * Pow(Abs(v * 2 - 1), 8) + .010f * Pow(u, 6), (v * 2 - 1) * w); }, m.Spare ? 32 : 60, m.Spare ? 8 : 14, Vector3.UnitY, (u, v) => new(v * length * .4f, u * length), (u, v) => new(new Vector3(.95f, .86f, .7f) * (1 - .35f * Exp(-Pow((u - .22f) * 6, 2) - Pow(v * 2 - 1, 2)) - .3f * Exp(-Pow((u - .75f) * 6, 2) - Pow(v * 2 - 1, 2))), 1));
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Straw, .0042f, new Vector3(length * .30f, .016f, 0), new Vector3(length * .12f, .045f, s * length * .12f), new Vector3(-length * .12f, .030f, s * length * .19f), new Vector3(-length * .18f, .012f, s * length * .19f));
    }

    /// <summary>A hat of sedge, and a cape of straw. Both hang on a peg, their backs along Z.</summary>
    public static void Hat(Maker m)
    {
        Vector3 At(float u, float v) { float a = u * Tau, r = .235f * v; return new(Cos(a) * r, Sin(a) * r, .15f * (1 - Pow(v, 1.25f)) + .0035f * Abs(Sin(a * 22)) * v); } m.Sheet(Looks.Straw, At, 132, 14, Vector3.UnitZ, (u, v) => new(v * .24f, u * 1.4f), (u, v) => new(new Vector3(.82f, .74f, .56f) * (.75f + .3f * v), 1)); m.Sheet(Looks.Straw, (u, v) => At(u, v) - new Vector3(0, 0, .004f), 44, 6, -Vector3.UnitZ, (u, v) => new(v * .24f, u * 1.4f), (_, _) => new(.4f, .34f, .25f, 1)); var ring = new Vector3[41]; for (int i = 0; i <= 40; i++) ring[i] = At(i / 40f, 1); m.Tube(Looks.Bamboo, ring, _ => .005f, null, 6);
    }
    public static void Cape(Maker m)
    {
        for (int layer = 0; layer < 4; layer++) for (int i = 0; i < 420; i++) { float t = Maker.Dice(i + layer * 400, 111), a = (t - .5f) * 2.1f, top = .92f - layer * .20f, w = .16f + .10f * layer; var p = new Vector3(Sin(a) * w, top + .03f * Maker.Dice(i, 112), .05f + Cos(a) * .10f + .012f * (3 - layer)); float l = .30f + .14f * Maker.Dice(i + layer * 7, 113); m.Stalk(i % 3 == 0 ? Looks.Grey : Looks.Straw, p, p + new Vector3(Sin(a) * .11f + .03f * (Maker.Dice(i, 114) - .5f), -l, .035f * Maker.Dice(i, 115)), .0021f, new Vector3(.42f, .35f, .25f) * (.6f + .7f * Maker.Dice(i, 116)), new(-Sin(a) * .03f, 0, -.02f)); }
        m.Cord(Looks.Rope, .007f, new Vector3(-.16f, .93f, .06f), new Vector3(0, .98f, .10f), new Vector3(.16f, .93f, .06f)); m.Cord(Looks.Rope, .005f, new Vector3(-.03f, .97f, .09f), new Vector3(0, 1.08f, .02f), new Vector3(.03f, .97f, .09f));
    }

    /// <summary>Firewood, split and stacked with its cut ends outward along Z.</summary>
    public static void Firewood(Maker m, float wide, float high, float deep)
    {
        int seed = 0; for (float y = .05f; y < high; y += .088f) for (float x = .05f + .04f * ((int)(y / .088f) % 2); x < wide - .04f; x += .094f)
        {
            seed++; if (y > high - .2f && Maker.Dice(seed, 121) > .72f) continue; float r = .044f + .012f * Maker.Dice(seed, 122), z = deep * (.03f * (Maker.Dice(seed, 123) - .5f)), a = Maker.Dice(seed, 124) * Tau; var bark = Maker.Dice(seed, 125) > .5f;
            m.Tube(Looks.Cedar, [new(x, y, -deep / 2 + z), new(x + .006f, y + .004f, deep / 2 + z)], _ => r, bark ? new(.42f, .34f, .28f) : new(.95f, .80f, .62f), 8, (t, turn) => { float c = Cos(turn - a); return c > .35f ? .35f / c * 1.05f : 1; }, seed + 300, true);
        }
    }

    /// <summary>Persimmons that dry on strings under the eaves, peeled, their skin wrinkled and dusted with sugar.</summary>
    public static void Persimmons(Maker m, float length, int seed)
    {
        m.Tube(Looks.Rope, [new(0, 0, 0), new(.004f, -length / 2, .003f), new(0, -length, 0)], _ => .0028f, null, 5); int n = (int)(length / .092f);
        for (int i = 0; i < n; i++) { float dry = Maker.Dice(seed * 31 + i, 131), s = .031f - .006f * dry, side = i % 2 * 2 - 1; var at = new Vector3(side * .020f, -.09f - i * .092f, .012f * (Maker.Dice(seed + i, 132) - .5f)); var tint = Vector3.Lerp(new(.82f, .235f, .025f), new(.30f, .075f, .025f), dry); Vector3 P(float u, float v) { float a = u * Tau, b = v * PI; float r = s * (1 - .10f * dry * Abs(Sin(a * 4 + v * 3)) + .05f * Maker.Wave(Cos(a) * 2 + i, v * 5 + Sin(a) * 2, 133)); return at + new Vector3(r * Sin(b) * Cos(a), r * 1.12f * Cos(b), r * Sin(b) * Sin(a)); } m.Sheet(Looks.Fruit, P, 8, 6, Vector3.UnitY, (u, v) => new(u * .2f, v * .1f), (u, v) => new(Vector3.Lerp(tint, new(.7f, .6f, .5f), .22f * dry * Max(0, Maker.Wave(u * 9, v * 6 + i, 134))), 1), (u, v, q) => Vector3.Normalize(P(u, v) - at + q * .001f)); for (int k = 0; k < 3; k++) { float a = k * Tau / 3 + i; m.Stalk(Looks.Straw, at + new Vector3(0, s * 1.05f, 0), at + new Vector3(Cos(a) * s * .75f, s * .98f, Sin(a) * s * .75f), .0035f, new(.35f, .28f, .15f)); } }
    }

    /// <summary>A gourd on a cord. Things from the water do not like them, people say.</summary>
    public static void Gourd(Maker m, float s) { m.Turned(Looks.Clean, new(0, -s * 2.3f, 0), [new(0, 0), new(.45f * s, .06f * s), new(.62f * s, .38f * s), new(.58f * s, .72f * s), new(.32f * s, 1.02f * s), new(.27f * s, 1.12f * s), new(.36f * s, 1.32f * s), new(.34f * s, 1.58f * s), new(.14f * s, 1.80f * s), new(.07f * s, 2.02f * s), new(.05f * s, 2.12f * s), new(0, 2.13f * s)], new(1.1f, .78f, .42f), 26, null, .03f); m.Lash(Looks.Rope, new(0, -s * 1.18f, 0), Vector3.UnitY, .26f * s, .0035f, 2, false); m.Cord(Looks.Rope, .003f, new Vector3(.26f * s, -s * 1.18f, 0), new Vector3(.14f * s, -s * .4f, 0), new Vector3(0, 0, 0)); }

    /// <summary>A strip of white paper in zigzag, that marks what is holy.</summary>
    public static void Strip(Maker m, float s) { for (int i = 0; i < 4; i++) { float x = (i % 2) * s * .22f, y = -i * s * .24f; m.Sheet(Looks.Sheet, (u, v) => new(x + (u - .5f) * s * .26f, y - v * s * .27f, .004f * i + .012f * s * Sin(u * 3 + i) + v * .01f), 2, 2, Vector3.UnitZ, (u, v) => new(u * s, v * s), (_, _) => new(1.1f, 1.08f, 1.02f, 1)); } }

    /// <summary>A lamp of paper on a frame of black wood, with a dish of oil in it.</summary>
    public static void Lamp(Maker m)
    {
        const float r = .115f; foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Black, new(x * r, 0, z * r), new(x * r * .94f, .62f, z * r * .94f), .014f, .014f, null, null, .0004f); m.Box(Looks.Black, new(.29f, .03f, .29f), new Vector3(0, .035f, 0));
        foreach (float y in (float[])[.17f, .34f, .60f]) foreach (int i in (int[])[-1, 1]) { m.Timber(Looks.Black, new(-r, y, i * r), new(r, y, i * r), .009f, .009f, null, null, .0002f); m.Timber(Looks.Black, new(i * r, y, -r), new(i * r, y, r), .009f, .009f, null, null, .0002f); }
        for (int k = 0; k < 4; k++) { float a = k * PI / 2; var o = new Vector3(Cos(a), 0, Sin(a)); var s = new Vector3(-Sin(a), 0, Cos(a)); m.Flat(Looks.Glow, o * (r - .007f) + s * -r + new Vector3(0, .17f, 0), s * r * 2, new(0, .43f, 0), o, null, 6, 8, .0015f); } m.Turned(Looks.Bowl, new(0, .19f, 0), [new(0, 0), new(.03f, 0), new(.05f, .018f), new(.047f, .018f), new(0, .006f)]);
    }

    /// <summary>A chest with drawers and iron on its corners.</summary>
    public static void Chest(Maker m, float wide, float high, float deep)
    {
        m.Box(Looks.Floor, new(wide, high, deep), new Vector3(0, high / 2, 0), new(.9f, .7f, .55f), .008f); int rows = 4; float each = (high - .06f) / rows;
        for (int i = 0; i < rows; i++) { int many = i == rows - 1 ? 2 : 1; for (int k = 0; k < many; k++) { float w = (wide - .06f) / many, x = -wide / 2 + .03f + w * (k + .5f), y = .03f + each * (i + .5f); m.Box(Looks.Floor, new(w - .010f, each - .012f, .02f), new Vector3(x, y, deep / 2 + .006f), new Vector3(1.25f, .95f, .72f) * (.85f + .25f * Maker.Dice(i * 3 + k, 141)), .004f); foreach (int s in (int[])[-1, 1]) { float hx = x + s * w * (many == 1 ? .26f : 0); if (many > 1 && s < 0) continue; m.Turned(Looks.Iron, new(hx, y, deep / 2 + .016f), [new(0, 0), new(.026f, 0), new(.026f, .003f), new(0, .004f)], null, 18, Lying); m.Tube(Looks.Iron, [new(hx - .035f, y, deep / 2 + .021f), new(hx - .034f, y - .022f, deep / 2 + .026f), new(hx, y - .030f, deep / 2 + .028f), new(hx + .034f, y - .022f, deep / 2 + .026f), new(hx + .035f, y, deep / 2 + .021f)], _ => .0036f, null, 6); } } }
        foreach (int x in (int[])[-1, 1]) foreach (float y in (float[])[.045f, high - .045f]) { m.Box(Looks.Iron, new(.075f, .085f, .004f), new Vector3(x * (wide / 2 - .037f), y, deep / 2 + .018f)); m.Box(Looks.Iron, new(.004f, .085f, .09f), new Vector3(x * (wide / 2 + .001f), y, deep / 2 - .04f)); }
    }

    /// <summary>A tool on a long handle: hoe, sickle. It stands up along Y.</summary>
    public static void Hoe(Maker m) { m.Log(Looks.Hinoki, default, new(0, 1.25f, 0), .016f, .014f, new(.012f, 0, 0), new(.85f, .74f, .62f), .03f, 8); m.Box(Looks.Hinoki, new(.10f, .035f, .20f), Matrix4x4.CreateRotationX(.35f) * Matrix4x4.CreateTranslation(0, .03f, .08f), new(.8f, .7f, .6f)); m.Box(Looks.Steel, new(.125f, .010f, .17f), Matrix4x4.CreateRotationX(.35f) * Matrix4x4.CreateTranslation(0, -.015f, .22f), new(.55f, .5f, .46f), .004f); }
    public static void Sickle(Maker m)
    {
        m.Log(Looks.Hinoki, default, new(0, .30f, 0), .013f, .012f, default, new(.85f, .74f, .62f), .03f, 8); m.Lash(Looks.Iron, new(0, .285f, 0), Vector3.UnitY, .012f, .002f, 5, false);
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Steel, (u, v) => { float a = u * 1.5f; var spine = new Vector3(.17f * Sin(a), .30f + .10f * Sin(a * .9f) - .12f * (1 - Cos(a)), 0); var in_ = Vector3.Normalize(new(-.25f * Sin(a) + .05f, -1, 0)); return spine + in_ * v * .036f * (1 - .85f * u * u) + new Vector3(0, 0, s * .0022f * (1 - v)); }, 20, 3, new(0, 0, s), (u, v) => new(u * .25f, v * .04f), (u, v) => new(Vector3.One * (.55f + .5f * v), 1));
    }

    /// <summary>A hollowed trunk in which rice is pounded, and its mallet leaning in it.</summary>
    public static void Mortar(Maker m)
    {
        m.Turned(Looks.Cedar, default, [new(0, 0), new(.24f, 0), new(.25f, .02f), new(.205f, .16f), new(.20f, .24f), new(.245f, .36f), new(.265f, .52f), new(.258f, .535f), new(.205f, .535f), new(.19f, .50f), new(.13f, .34f), new(0, .28f)], new(.9f, .74f, .56f), 36, null, .02f);
        var a = new Vector3(.06f, .33f, .02f); m.Log(Looks.Hinoki, a, new(-.22f, .98f, .05f), .042f, .036f, default, new(.95f, .85f, .72f), .02f, 12); m.Log(Looks.Hinoki, new(-.155f, .83f, .02f), new(-.03f, .90f, .64f), .014f, .013f, default, new(.85f, .74f, .62f), .02f, 8);
    }
    /// <summary>Two stones that grind buckwheat, on a round tray, the upper with a wooden handle.</summary>
    public static void Quern(Maker m)
    {
        m.Turned(Looks.Hinoki, default, [new(0, 0), new(.33f, 0), new(.34f, .06f), new(.325f, .06f), new(.32f, .02f), new(0, .018f)], new(.8f, .72f, .64f), 40); m.Turned(Looks.Mill, new(0, .02f, 0), [new(0, 0), new(.17f, 0), new(.172f, .01f), new(.170f, .085f), new(0, .09f)], null, 36, null, .006f); m.Turned(Looks.Mill, new(0, .112f, 0), [new(0, 0), new(.168f, 0), new(.172f, .008f), new(.171f, .095f), new(.162f, .102f), new(.150f, .100f), new(.142f, .088f), new(0, .080f)], new(.94f, .93f, .92f), 36, null, .006f);
        m.Log(Looks.Hinoki, new(.12f, .175f, .10f), new(.125f, .33f, .10f), .016f, .014f, default, null, .02f, 8); m.Lash(Looks.Rope, new(0, .165f, 0), Vector3.UnitY, .172f, .005f, 2, true);
        m.Sheet(Looks.Flour, (u, v) => new(Cos(u * Tau) * (.165f + .14f * v), .022f + .026f * (1 - v) * (.6f + .5f * Maker.Wave(u * 9, 2, 143)), Sin(u * Tau) * (.165f + .14f * v)), 48, 4, Vector3.UnitY, (u, v) => new(u, v * .2f));
    }

    public static void Broom(Maker m) { m.Tube(Looks.Bamboo, [new(0, .34f, 0), new(.01f, .8f, 0), new(0, 1.28f, 0)], _ => .011f, null, 8, null, 0, true, .06f); for (int i = 0; i < 170; i++) { float a = Maker.Dice(i, 151) * Tau, r = Maker.Dice(i, 152); m.Stalk(Looks.Straw, new(Cos(a) * .012f, .40f, Sin(a) * .010f), new(Cos(a) * (.02f + .10f * r) + .02f, .01f * Maker.Dice(i, 153), Sin(a) * .035f * r), .0022f, new Vector3(.62f, .48f, .32f) * (.6f + .7f * Maker.Dice(i, 154)), new(-Cos(a) * .012f, 0, 0)); } m.Lash(Looks.Rope, new(0, .37f, 0), Vector3.UnitY, .018f, .003f, 6, false); }
}
