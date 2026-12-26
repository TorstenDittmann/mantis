using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The bridal litter: red and black lacquer, brass, silk and a roof like a small shrine. It has carried seven brides up the mountain and was painted red again each time:
/// the lacquer is rubbed off where hands held on from inside. In the second minute of the game it breaks.
/// </summary>
internal static class Litter
{
    private const float Half = .62f, Low = .18f, High = 1.42f;
    private static readonly Vector3 Gold = new(1, .92f, .80f);

    private static readonly House Whole = new("litter", (shell, fine, inside) => { Frame(shell); Roof(shell, fine); for (int side = 0; side < 4; side++) { int k = side; Put(shell, default, k * PI / 2, m => Side(m, k)); Put(fine, default, k * PI / 2, m => Trim(m, k)); } Room(inside); }, 2) { Plain = 25 };

    // ---------------------------------------------------------------- the parts

    /// <summary>One bar between the rails. Its red has gone at the height of the hands, and under it are black and then the wood.</summary>
    private static void Bar(Maker m, float x, float low, float high, float z)
    {
        float grip = .72f + .16f * Maker.Dice((int)(x * 100) + 40, 301); m.Timber(Looks.Bar, new(x, low, z), new(x, high, z), .052f, .026f, Vector3.UnitX, null, .0008f, default, .005f);
        if (low > .3f || high < 1.2f || m.Coarse) return; int seed = (int)(x * 100 + z * 31) + 40;
        // Where hands held on, first the red is gone, then the black, in the middle there is wood.
        foreach (int s in (int[])[-1, 1]) for (int layer = 0; layer < 2; layer++) { int l = layer; float reach = (.105f - .040f * l) * (.75f + .5f * Maker.Dice(seed, (uint)(303 + s))); float Edge(float u, float v) { float across = (u - .5f) * 2, up = (v - .5f) * 2 * .15f; return Abs(up) / reach + .16f * across * across + .34f * Maker.Wave(across * 1.3f + seed, up * 30, (uint)(304 + s)) + .22f * Maker.Wave(across * 5 + seed, up * 95, (uint)(305 + s)); } Vector3 At(float u, float v) => new(x + (u - .5f) * .044f, grip + (v - .5f) * .30f, z + s * (.01345f + .00035f * l));
            Cutout(m, l == 0 ? Looks.Under : Looks.Rubbed, At, new(0, 0, s), (u, v) => new(v * .30f, u * .044f + seed * .13f), (_, v) => new(l == 0 ? Vector3.One : new Vector3(.52f, .36f, .26f) * (.8f + .3f * Maker.Wave(v * 9, seed, 306)), 1), Edge, -9, .82f, 7, 26); }
    }

    private static void Stud(Maker m, Vector3 at, Vector3 out_, float r) { var turn = Vector3.Dot(out_, Vector3.UnitY) > .99f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)), PI / 2); m.Turned(Looks.Brass, at, [new(r * 1.15f, -.002f), new(r * .8f, .005f), new(0, .009f)], Gold, 7, turn); }

    /// <summary>A side, seen as the one toward +Z.</summary>
    private static void Side(Maker m, int side)
    {
        const float z = Half; for (int i = -3; i <= 3; i++) if (i != 1) Bar(m, i * .165f, Low + .02f, High - .02f, z);
        m.Timber(Looks.Ebony, new(-Half, Low, z), new(Half, Low, z), .075f, .055f, Vector3.UnitY, null, .001f, default, .006f); m.Timber(Looks.Ebony, new(-Half, High, z), new(Half, High, z), .080f, .055f, Vector3.UnitY, null, .001f, default, .006f);
        // A low board in a frame. Outside it has waves and a crane in gold, inside it is bare red.
        m.Timber(Looks.Red, new(-Half + .04f, .29f, z + .001f), new(Half - .04f, .29f, z + .001f), .16f, .016f, Vector3.UnitY, null, .0008f, default, .002f); m.Timber(Looks.Ebony, new(-Half, .385f, z), new(Half, .385f, z), .034f, .040f, Vector3.UnitY, null, .001f, default, .004f);
        if (!m.Coarse) for (int row = 0; row < 2; row++) for (int i = 0; i < 6; i++) { float x = -.49f + i * .184f + row % 2 * .092f, y = .222f + row * .062f; for (int ring = 0; ring < 2; ring++) { float r = .080f - ring * .032f; var arc = new Vector3[8]; for (int k = 0; k <= 7; k++) { float a = PI * k / 7; arc[k] = new(x + r * Cos(a), y + r * .8f * Sin(a), z + .0098f); } m.Tube(Looks.Brass, arc, _ => .0036f, Gold, 3); } }
        _ = side;
    }

    /// <summary>What hangs on a side and shines there.</summary>
    private static void Trim(Maker m, int side)
    {
        const float z = Half; for (int i = -3; i <= 3; i++) foreach (float y in (float[])[Low, High]) Stud(m, new(i * .165f, y, z + .027f), Vector3.UnitZ, .012f);
        foreach (int s in (int[])[-1, 1])
        {
            // Plates on the corners, a silk curtain bound to the post, and a tassel under the eaves.
            foreach (float y in (float[])[Low, High]) { m.Box(Looks.Brass, new(.12f, .055f, .003f), new Vector3(s * .545f, y, z + .0285f), Gold, .0012f); foreach (int k in (int[])[-1, 1]) Stud(m, new(s * .545f + k * .042f, y, z + .030f), Vector3.UnitZ, .006f); }
            int seed = side * 2 + (s + 1) / 2; bool torn = seed is 3 or 6; float bottom = torn ? .92f : .50f;
            m.Sheet(Looks.Silk, (u, v) =>
            {
                // It falls from the rail, is gathered at the knot, and opens again below.
                float y = float.Lerp(High - .05f, bottom + (torn ? .22f * Maker.Wave(u * 9 + seed, 3, 302) + .12f * u : .02f * Sin(u * 9)), v), knot = Exp(-Pow((y - .86f) / .13f, 2)), wide = float.Lerp(.235f, .045f, knot); float fold = Sin(u * 15 + seed) * (.026f - .016f * knot); return new(s * (Half - .055f - u * wide - .02f * knot), y, z - .042f + fold);
            }, m.Coarse ? 7 : 20, m.Coarse ? 5 : 11, -Vector3.UnitZ, (u, v) => new(u * .5f, v * .95f), (u, v) => new(new Vector3(1, .94f, .9f) * (.72f + .28f * Sin(u * 15 + seed + .6f)), 1)); m.Lash(Looks.GoldCord, new(s * (Half - .10f), .86f, z - .042f), Vector3.UnitY, .026f, .0045f, 3);
        }
        // A blind of split bamboo, rolled up under the rail and tied.
        for (int i = 0; i < 30; i++) { float a = i * 2.4f, r = .0052f * Sqrt(i); m.Tube(Looks.Bamboo, [new(-.52f, High - .078f + r * Cos(a), z - .062f + r * Sin(a)), new(.52f, High - .078f + r * Cos(a + .3f), z - .062f + r * Sin(a + .3f))], _ => .0032f, new(.72f, .58f, .38f), 5, null, 0, true); }
        foreach (float x in (float[])[-.34f, .34f]) { m.Lash(Looks.GoldCord, new(x, High - .078f, z - .062f), Vector3.UnitX, .031f, .0032f, 2, false); m.Cord(Looks.GoldCord, .0026f, new Vector3(x, High - .11f, z - .062f), new Vector3(x + .006f, High - .17f, z - .060f), new Vector3(x - .003f, High - .22f, z - .064f)); }
    }

    private static void Frame(Maker m)
    {
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1])
        {
            m.Timber(Looks.Ebony, new(x * Half, .02f, z * Half), new(x * Half, 1.56f, z * Half), .088f, .088f, Vector3.UnitX, null, .001f, default, .010f);
            foreach (var (y, h) in ((float, float)[])[(.075f, .11f), (.86f, .030f), (1.47f, .07f)]) m.Box(Looks.Brass, new(.095f, h, .095f), new Vector3(x * Half, y, z * Half), Gold, .008f);
        }
        // Runners under the floor, scratched by every stone where it was put down.
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .42f, .04f, -.80f), new(s * .42f, .04f, .80f), .07f, .08f, Vector3.UnitX, new(.6f, .5f, .42f), .003f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Ebony, new(-.60f, .10f, s * .60f), new(.60f, .10f, s * .60f), .06f, .09f, Vector3.UnitZ, null, .001f);
        for (int i = 0; i < 7; i++) m.Timber(Looks.Floor, new(-.60f + (i + .5f) * .1715f, .112f, -.61f), new(-.60f + (i + .5f) * .1715f, .112f, .61f), .170f, .022f, Vector3.UnitX, null, .001f);
        // The pole on which it hangs, longer than two men in front and two behind. Shoulders have polished it.
        // They dropped it, and it slid a little in its hooks.
        static Vector3 Along(float z) => new(.020f * z, 1.93f + .016f * z, z - .45f);
        m.Log(Looks.Pole, Along(-2.7f), Along(2.7f), .062f, .058f, new(0, .05f, 0), null, .01f, 16); foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Brass, [Along(s * 2.62f), Along(s * 2.74f)], _ => .066f, Gold, 18, null, 0, true); foreach (float z in (float[])[1.65f, 2.1f]) m.Lash(Looks.Rope, Along(s * z), Vector3.UnitZ, .062f, .007f, 5, false); }
        foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Iron, [new(0, 1.56f, s * .60f), new(0, 1.72f, s * .66f), new(0, 1.87f, s * .66f)], _ => .017f, null, 10, null, 0, true); m.Tube(Looks.Iron, [new(0, 1.965f, s * .63f), new(0, 1.965f, s * .69f)], _ => .078f, null, 18, null, 0, true); }
    }

    /// <summary>How high the roof is over a place: steep in the middle, almost flat at the eaves, lifted at the corners.</summary>
    private static Vector3 Top(float x, float z, float up = 0) { float a = Max(Abs(x), Abs(z)), b = Min(Abs(x), Abs(z)), t = 1 - a / .86f; return new(x * (1 + .06f * Pow(b / .86f, 6)), 1.565f + up + .30f * Pow(t, 1.6f) + .055f * Pow(b / .86f, 4) * (1 - t), z * (1 + .06f * Pow(b / .86f, 6))); }
    private static void Roof(Maker m, Maker fine)
    {
        for (int k = 0; k < 4; k++) Put(m, default, k * PI / 2, q =>
        {
            Vector3 On(float u, float v, float up) { float a = .86f * (1 - v); return Top((u * 2 - 1) * a, a, up); } q.Sheet(Looks.RoofBlack, (u, v) => On(u, v, .035f), 24, 14, new(0, 1, .3f), (u, v) => new((u - .5f) * 1.7f * (1 - v), v)); q.Sheet(Looks.Red, (u, v) => On(u, v, 0), 24, 8, new(0, -1, 0), (u, v) => new((u - .5f) * 1.7f * (1 - v), v), (_, _) => new(.7f, .7f, .7f, 1)); q.Sheet(Looks.Red, (u, v) => On(u, 0, .035f * v) + new Vector3(0, 0, .004f * Sin(PI * v)), 24, 2, Vector3.UnitZ, (u, v) => new(u * 1.7f, v * .03f));
            var hip = new Vector3[13]; for (int i = 0; i <= 12; i++) hip[i] = On(1, i / 12f * .94f, .042f); q.Tube(Looks.RoofBlack, hip, t => .017f, null, 10, null, 0, true); q.Tube(Looks.Brass, [hip[0] + new Vector3(.03f, .035f, .03f), hip[0] + new Vector3(.012f, .008f, .012f), hip[1]], t => .012f + .010f * t, Gold, 10, null, 0, true); foreach (float v in (float[])[.0f, .0f]) { var edge = new Vector3[25]; for (int i = 0; i <= 24; i++) edge[i] = On(i / 24f, v, .037f); q.Tube(Looks.Brass, edge, _ => .006f, Gold, 6); break; }
        });
        m.Turned(Looks.Brass, new(0, 1.86f, 0), [new(.10f, 0), new(.10f, .015f), new(.05f, .022f), new(.035f, .03f)], Gold, 28);
        // Under the roof: a ceiling in squares, red and gold.
        m.Sheet(Looks.Leaf, (u, v) => new((u - .5f) * 1.2f, 1.542f, (v - .5f) * 1.2f), 1, 1, -Vector3.UnitY, (u, v) => new(u * 1.2f, v * 1.2f)); for (int i = 0; i <= 5; i++) { float x = -.6f + i * .24f; m.Timber(Looks.Red, new(x, 1.532f, -.62f), new(x, 1.532f, .62f), .030f, .028f, Vector3.UnitX, null, .0006f, default, .004f); m.Timber(Looks.Red, new(-.62f, 1.533f, x), new(.62f, 1.533f, x), .028f, .026f, Vector3.UnitZ, null, .0006f, default, .004f); }
        foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Ebony, new(-.62f, 1.505f, s * .62f), new(.62f, 1.505f, s * .62f), .09f, .06f, Vector3.UnitY, null, .001f); m.Timber(Looks.Ebony, new(s * .62f, 1.505f, -.62f), new(s * .62f, 1.505f, .62f), .09f, .06f, Vector3.UnitY, null, .001f); }
        for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) { int k = x * 5 + z; for (int p = 0; p < 5; p++) { float a = p * Tau / 5 + k; Vector3 c = new(x * .24f, 1.5405f, z * .24f), d = new(Cos(a), 0, Sin(a)); fine.Sheet(Looks.Flower, (u, v) => c + d * (.012f + v * .062f) + new Vector3(-d.Z, 0, d.X) * (u - .5f) * .055f * Sin(PI * Clamp01(v * .8f + .15f)) - new Vector3(0, .0008f, 0), 2, 3, -Vector3.UnitY, (u, v) => new(u * .05f, v * .06f), (u, v) => new(Vector3.One * (.65f + .5f * v), 1)); } }
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) Put(fine, Top(x * .84f, z * .84f) + new Vector3(0, .005f, 0), 0, q => Tassel(q, .20f));
        for (int i = 0; i < 5; i++) Put(fine, new(-.4f + i * .2f, 1.555f, .87f), i == 3 ? .5f : 0, q => Strip(q, .13f), i == 3 ? .35f : 0, i == 3 ? .55f : 0);
    }
    private static float Clamp01(float t) => Math.Clamp(t, 0, 1);

    /// <summary>A cord, a knot, and a skirt of red silk threads.</summary>
    private static void Tassel(Maker m, float long_)
    {
        m.Cord(Looks.GoldCord, .004f, Vector3.Zero, new Vector3(.003f, -.06f, 0), new Vector3(0, -.10f, 0)); m.Turned(Looks.GoldCord, new(0, -.135f, 0), [new(0, 0), new(.014f, .004f), new(.018f, .018f), new(.012f, .032f), new(0, .036f)], null, 14);
        for (int i = 0; i < 22; i++) { float a = Maker.Dice(i, 303) * Tau, r = Sqrt(Maker.Dice(i, 304)); m.Stalk(Looks.Thread, new(Cos(a) * .010f * r, -.128f, Sin(a) * .010f * r), new(Cos(a) * .021f * r, -.13f - long_ * (.92f + .08f * Maker.Dice(i, 305)), Sin(a) * .021f * r), .0052f, Vector3.One * (.7f + .5f * Maker.Dice(i, 306)), new(-Cos(a) * .006f * r, 0, -Sin(a) * .006f * r)); }
    }

    /// <summary>Inside: a mat, a cushion, and what the last bride left between the boards.</summary>
    private static void Room(Maker m)
    {
        m.Sheet(Looks.Tatami, (u, v) => new((u - .5f) * 1.13f, .131f, (v - .5f) * 1.13f), 6, 6, Vector3.UnitY, (u, v) => new(u * 1.13f, v * 1.13f)); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Silk, new(.035f, .010f, 1.13f), new Vector3(s * .548f, .129f, 0), new(.6f, .6f, .6f), .003f);
        m.Sheet(Looks.Silk, (u, v) => { float x = u * 2 - 1, z = v * 2 - 1, e = Max(Pow(Abs(x), 6), Pow(Abs(z), 6)); return new(x * .29f, .135f + .062f * Sqrt(Max(0, 1 - e)) * (.85f + .15f * Exp(-(x * x + z * z) * 3)) - .018f * Exp(-(x * x + z * z) * 5), .10f + z * .29f); }, 30, 30, Vector3.UnitY, (u, v) => new(u * .6f, v * .6f)); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) Put(m, new(x * .285f, .150f, .10f + z * .285f), Atan2(x, z), q => Tassel(q, .07f), 1.35f, 0, .6f);
        // Seven strokes, scratched with a hairpin into the low board, where only one who sits here can see them.
        for (int i = 0; i < 7; i++) m.Timber(Looks.Rubbed, new(-.40f + i * .021f, .315f + .006f * Maker.Dice(i, 351), -Half + .0088f), new(-.403f + i * .021f, .272f, -Half + .0088f), .0026f, .003f, Vector3.UnitX, new(.95f, .75f, .55f), .0004f);
        // The small lamp at the knees: a dish of oil in a twist of paper. View.cs puts its light there.
        Put(m, new(.16f, .137f, -.30f), 0, q => { q.Turned(Looks.Brass, default, [new(0, 0), new(.045f, 0), new(.047f, .006f), new(.018f, .012f), new(.015f, .045f), new(.034f, .056f), new(.040f, .070f), new(.036f, .070f), new(0, .060f)], Gold, 24); });
    }

    /// <summary>The part of a sheet where <paramref name="f"/> lies between two values, cut along its true outline and not along the squares of the grid.</summary>
    private static void Cutout(Maker m, Look look, Func<float, float, Vector3> at, Vector3 toward, Func<float, float, Vector2> uv, Func<float, float, Vector4> color, Func<float, float, float> f, float low, float high, int columns, int rows)
    {
        var line = new List<Vector3>(8); var next = new List<Vector3>(8); var values = new float[columns + 1, rows + 1]; for (int i = 0; i <= columns; i++) for (int k = 0; k <= rows; k++) values[i, k] = f(i / (float)columns, k / (float)rows);
        void Clip(float limit, float sign) { next.Clear(); for (int i = 0; i < line.Count; i++) { var a = line[i]; var b = line[(i + 1) % line.Count]; float p = (limit - a.Z) * sign, q = (limit - b.Z) * sign; if (p >= 0) next.Add(a); if (p >= 0 != q >= 0) next.Add(Vector3.Lerp(a, b, p / (p - q))); } (line, next) = (next, line); }
        for (int i = 0; i < columns; i++) for (int k = 0; k < rows; k++)
        {
            Vector3 P(int c, int r) => new(c / (float)columns, r / (float)rows, values[c, r]); line.Clear(); line.AddRange([P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1)]); if (line.All(p => p.Z > high) || line.All(p => p.Z < low)) continue; Clip(high, 1); if (low > -5) Clip(low, -1); if (line.Count < 3) continue;
            for (int n = 1; n < line.Count - 1; n += 2) { Vector3 a = line[0], b = line[n], c = line[n + 1], d = n + 2 < line.Count ? line[n + 2] : c; m.Quad(look, at(a.X, a.Y), at(b.X, b.Y), at(c.X, c.Y), at(d.X, d.Y), toward, color(a.X, a.Y), uv(a.X, a.Y), uv(b.X, b.Y), uv(c.X, c.Y), uv(d.X, d.Y)); }
        }
    }

    // ---------------------------------------------------------------- the lamp that was dropped

    /// <summary>A round paper lamp on ribs, with caps of black wood. It lies on its side, and one side is crushed. It throws no shadow, because its light is inside it.</summary>
    private static readonly House Lantern = new("litter-lamp", (shell, fine, inside) =>
    {
        const float r = .155f, h = .21f; Vector3 At(float u, float v) { float a = u * Tau, y = (v * 2 - 1) * h, w = r * Sqrt(Max(.12f, 1 - .80f * Pow(y / h, 2))), rib = .0045f * Abs(Sin(v * 14 * PI)), dent = .035f * Exp(-Pow((a - 1.2f) / .5f, 2) - Pow(y / .09f, 2)); w += rib - dent; return new(w * Cos(a), y, w * Sin(a)); }
        shell.Sheet(Looks.LampPaper, At, 40, 84, Vector3.UnitY, (u, v) => new(u * .97f, v * .45f), (u, v) => { bool sign = Abs(u * Tau - 4.2f) < .42f && Abs(v - .5f) < .24f; float n = sign ? Mark((u * Tau - 4.2f) / .42f, (v - .5f) / .24f) : 0; return new(Vector3.Lerp(Vector3.One, new(.12f, .02f, .015f), n), 1); }, (u, v, n) => { var o = At(u, v) with { Y = 0 }; return Vector3.Dot(n, o) < 0 ? -n : n; });
        for (int i = 1; i < 14; i++) { var ring = new Vector3[29]; for (int k = 0; k <= 28; k++) ring[k] = At(k / 28f, i / 14f) * new Vector3(1.004f, 1, 1.004f); shell.Tube(Looks.Bamboo, ring, _ => .0013f, new(.4f, .3f, .2f), 4); }
        foreach (int s in (int[])[-1, 1]) shell.Turned(Looks.Ebony, new(0, s * h - .012f, 0), [new(.056f, 0), new(.070f, .002f), new(.071f, .024f), new(.056f, .026f)], null, 28); shell.Tube(Looks.Iron, [new(-.066f, h, 0), new(-.05f, h + .07f, 0), new(0, h + .10f, 0), new(.05f, h + .07f, 0), new(.066f, h, 0)], _ => .0035f, null, 6, null, 0, true); shell.Log(Looks.Hinoki, new(0, h + .10f, 0), new(.55f, h + .13f, .35f), .011f, .010f, default, new(.5f, .4f, .32f), .03f, 8);
    }, 1);
    /// <summary>The sign of a wedding house: two crossed feathers in a ring.</summary>
    private static float Mark(float x, float y) { float d = Sqrt(x * x + y * y); bool ring = d is > .82f and < .97f, feather = d < .70f && (Abs(x - y * .8f) < .13f || Abs(x + y * .8f) < .13f) && Abs(Sin(y * 14)) > .25f; return ring || feather ? 1 : 0; }

    /// <summary>Where the bearers put the litter down. The grass is trodden into the earth, and in front of it stand rice cakes, put down in a hurry, one with a bite taken out.</summary>
    private static readonly House Trodden = new("trodden", (shell, fine, inside) =>
    {
        for (int i = 0; i < 900; i++) { float a = Maker.Dice(i, 367) * Tau, r = Sqrt(Maker.Dice(i, 368)) * 1.32f, w = Maker.Dice(i, 369) * Tau; var at = new Vector3(Cos(a) * r, .057f, Sin(a) * r * .92f); if (Abs(at.X) < .66f && Abs(at.Z) < .66f) continue; fine.Stalk(Looks.Straw, at, at + new Vector3(Cos(w), .06f, Sin(w)) * (.04f + .05f * Maker.Dice(i, 370)), .0014f, new Vector3(.55f, .34f, .20f) * (.5f + .7f * Maker.Dice(i, 371))); }
        Put(fine, new(-.75f, .056f, -1.02f), .25f, m =>
        {
            m.Timber(Looks.Hinoki, new(-.24f, .055f, 0), new(.24f, .055f, 0), .17f, .014f, Vector3.UnitZ, null, .0008f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(s * .17f, .025f, -.08f), new(s * .17f, .025f, .08f), .012f, .05f, Vector3.UnitX, null, .0008f);
            for (int i = 0; i < 5; i++) { int k = i; float x = -.18f + i * .09f, r = .036f, y = .062f; if (i == 4) x += .02f; m.Sheet(Looks.Cake, (u, v) => { float a = u * Tau, b = v * PI; var p = new Vector3(Cos(a) * Sin(b), .62f * Cos(b) + .52f, Sin(a) * Sin(b)) * r; p.Y = Max(p.Y, .002f); if (k == 3) { float d = Vector2.Distance(new(p.X, p.Z), new(.030f, -.022f)); if (d < .022f) { var o = Vector2.Normalize(new Vector2(p.X - .030f, p.Z + .022f) + new Vector2(1e-5f, 0)); p.X = .030f + o.X * (.022f + .0015f * Sin(p.Y * 700)); p.Z = -.022f + o.Y * .022f; } } return p + new Vector3(x, y, .012f * (Maker.Dice(k, 352) - .5f)); }, 30, 18, Vector3.UnitY, (u, v) => new(u * .2f, v * .1f), null, (u, v, n) => { var o = new Vector3(Cos(u * Tau) * Sin(v * PI), Cos(v * PI), Sin(u * Tau) * Sin(v * PI)); return Vector3.Dot(n, o) < 0 ? -n : n; }); }
        });
    }, 2);

    // ---------------------------------------------------------------- broken

    /// <summary>The torn end of a piece of wood: long splinters, pale inside.</summary>
    private static void Torn(Maker m, Vector3 at, Vector3 way, float wide, float thick, int seed)
    {
        int n = 7 + (int)(wide * 60); var x = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(way, x);
        for (int i = 0; i < n; i++) { float a = Maker.Dice(seed * 41 + i, 311) - .5f, b = Maker.Dice(seed * 41 + i, 312) - .5f, l = .05f + .17f * Pow(Maker.Dice(seed * 41 + i, 313), 2); m.Stalk(Looks.Clean, at + x * a * thick * .9f + y * b * wide * .9f - way * .02f, at + (x * a * 1.4f + y * b * 1.3f) * thick + y * b * wide * .5f + way * l, Min(thick * .30f, .010f), new Vector3(1, .82f, .62f) * (.75f + .4f * Maker.Dice(i + seed, 314)), y * .006f * a); }
    }
    private static House Piece(string name, Action<Maker, Maker> make, float size, bool lies = false) => new("litter-" + name, (shell, fine, _) => make(shell, fine), size) { Plain = lies ? 14 : 4, Casts = lies ? 0 : 0b0011 };
    private static readonly House[] Pieces =
    [
        Piece("bar1", (m, _) => { m.Timber(Looks.Bar, new(-.42f, 0, 0), new(.10f, 0, 0), .052f, .026f, Vector3.UnitZ, null, .0008f, default, .005f); Torn(m, new(.10f, 0, 0), Vector3.UnitX, .05f, .024f, 1); }, 1),
        Piece("bar2", (m, _) => { m.Timber(Looks.Bar, new(-.15f, 0, 0), new(.22f, 0, 0), .052f, .026f, Vector3.UnitZ, null, .0008f, default, .005f); Torn(m, new(.22f, 0, 0), Vector3.UnitX, .05f, .024f, 2); Torn(m, new(-.15f, 0, 0), -Vector3.UnitX, .05f, .024f, 3); }, 1),
        Piece("bar3", (m, _) => m.Timber(Looks.Bar, new(-.6f, 0, 0), new(.6f, .03f, 0), .052f, .026f, Vector3.UnitZ, null, .0008f, new(0, .03f, 0), .005f), 1),
        Piece("post", (m, _) => { m.Timber(Looks.Dusty, new(-.45f, 0, 0), new(.34f, 0, 0), .088f, .088f, Vector3.UnitZ, null, .001f, default, .010f); m.Box(Looks.Dented, new(.11f, .095f, .095f), new Vector3(-.39f, 0, 0), Gold, .008f); Torn(m, new(.34f, 0, 0), Vector3.UnitX, .085f, .08f, 4); }, 1),
        Piece("rail", (m, _) => { m.Timber(Looks.Dusty, new(-.62f, 0, 0), new(.30f, 0, 0), .08f, .055f, Vector3.UnitZ, null, .001f, default, .006f); Torn(m, new(.30f, 0, 0), Vector3.UnitX, .075f, .05f, 5); for (int i = 0; i < 5; i++) Stud(m, new(-.495f + i * .165f, .028f, 0), Vector3.UnitY, .012f); m.Timber(Looks.Bar, new(-.33f, 0, 0), new(-.33f, .05f, .30f), .052f, .026f, Vector3.UnitX, null, .0008f, default, .005f); Torn(m, new(-.33f, .05f, .30f), Vector3.Normalize(new(0, .16f, 1)), .05f, .024f, 6); }, 1),
        Piece("silk", (m, _) => m.Sheet(Looks.Silk, (u, v) => new((u - .5f) * .55f + .05f * Sin(v * 7), .018f + .030f * Abs(Sin(u * 9 + v * 4)) * (.4f + .6f * Sin(v * PI)) + .012f * Maker.Wave(u * 6, v * 8, 321), (v - .5f) * .95f + .04f * Sin(u * 6)), 40, 44, Vector3.UnitY, (u, v) => new(u * .6f, v), (u, v) => new(Vector3.One * (.7f + .3f * Abs(Sin(u * 9 + v * 4))), 1), null, (u, v) => v > .86f + .12f * Maker.Wave(u * 11, 1, 322) || u < .06f + .08f * Maker.Wave(v * 12, 2, 323)), 1),
    ];
    /// <summary>The roof was thrown off in one piece. The floor stayed where it was, with its lamp and its mat.</summary>
    private static readonly House Hat = Piece("roof", (m, fine) => { m.At = Matrix4x4.CreateTranslation(0, -1.56f, 0); fine.At = m.At; Roof(m, fine); }, 2, true), Stump = new("litter-stump", (shell, fine, inside) =>
    {
        foreach (int s in (int[])[-1, 1]) shell.Timber(Looks.Cedar, new(s * .42f, .04f, -.80f), new(s * .42f, .04f, .80f), .07f, .08f, Vector3.UnitX, new(.6f, .5f, .42f), .003f); foreach (int s in (int[])[-1, 1]) shell.Timber(Looks.Ebony, new(-.60f, .10f, s * .60f), new(.60f, .10f, s * .60f), .06f, .09f, Vector3.UnitZ, null, .001f);
        for (int i = 0; i < 7; i++) if (i != 5) shell.Timber(Looks.Floor, new(-.60f + (i + .5f) * .1715f, .112f, -.61f), new(-.60f + (i + .5f) * .1715f, .112f, i == 4 ? .2f : .61f), .170f, .022f, Vector3.UnitX, null, .001f); Torn(shell, new(.1715f, .112f, .2f), Vector3.UnitZ, .16f, .02f, 7);
        int k = 0; foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { float h = k switch { 0 => .74f, 1 => .33f, 2 => 1.12f, _ => .22f }; var lean = new Vector3(x * .06f * k, h, z * .05f * (3 - k)); k++; shell.Timber(Looks.Ebony, new(x * Half, .02f, z * Half), new Vector3(x * Half, 0, z * Half) + lean, .088f, .088f, Vector3.UnitX, null, .001f, default, .010f); shell.Box(Looks.Brass, new(.095f, .11f, .095f), new Vector3(x * Half, .075f, z * Half), Gold, .008f); Torn(shell, new Vector3(x * Half, 0, z * Half) + lean, Vector3.Normalize(lean), .085f, .08f, 10 + k); }
        shell.Timber(Looks.Ebony, new(-Half, Low, -Half), new(Half, Low, -Half), .075f, .055f, Vector3.UnitY, null, .001f, default, .006f); for (int i = -3; i <= 3; i++) { float h = .30f + .55f * Maker.Dice(i + 9, 331); if (i is 1) continue; var end = new Vector3(i * .165f + .04f * (Maker.Dice(i + 9, 332) - .5f), h, -Half + .06f * Maker.Dice(i + 9, 333)); shell.Timber(Looks.Bar, new(i * .165f, Low, -Half), end, .052f, .026f, Vector3.UnitX, null, .0008f, default, .005f); Torn(shell, end, Vector3.UnitY, .05f, .024f, 20 + i); }
        Room(inside);
    }, 2) { Plain = 14, Casts = 0b0001 }, Pole = Piece("pole", (m, _) => { m.Log(Looks.Pole, new(-1.9f, 0, 0), new(1.05f, 0, 0), .060f, .058f, new(0, .02f, 0), null, .01f, 16); m.Tube(Looks.Brass, [new(-1.94f, 0, 0), new(-1.82f, 0, 0)], _ => .066f, Gold, 18, null, 0, true); m.Lash(Looks.Rope, new(-1.2f, .012f, 0), Vector3.UnitX, .062f, .007f, 5, false); Torn(m, new(1.05f, 0, 0), Vector3.UnitX, .11f, .10f, 8); Torn(m, new(1.05f, 0, 0), Vector3.UnitX, .10f, .10f, 9); }, 3, true);

    /// <summary>The one bar of a side that the ape can break, and what is left of it above and below. See Great/Slats.cs.</summary>
    private static readonly House Fourth = Piece("fourth", (m, _) => Bar(m, ProjectGame.GapAt, Low + .02f, High - .02f, Half), 1), Snapped = Piece("snapped", (m, _) =>
    {
        const float x = ProjectGame.GapAt; Vector3 low = new(x + .012f, .47f, Half - .035f), high = new(x - .010f, 1.27f, Half - .05f);
        m.Timber(Looks.Bar, new(x, Low + .02f, Half), low, .052f, .026f, Vector3.UnitX, null, .0008f, default, .005f); Torn(m, low, Vector3.Normalize(new(.05f, 1, -.12f)), .05f, .024f, 31);
        m.Timber(Looks.Bar, new(x, High - .02f, Half), high, .052f, .026f, Vector3.UnitX, null, .0008f, default, .005f); Torn(m, high, Vector3.Normalize(new(-.05f, -1, -.25f)), .05f, .024f, 32);
    }, 1);

    // ---------------------------------------------------------------- the picture

    /// <summary>Before the mouth of the hole behind the den lie the litters of the autumns before yours. Nobody ever came to look.</summary>
    public static void Older(Canvas canvas)
    {
        var at = Ground.On(Valley.Cave + new Vector3(0, 0, 3)); if (!canvas.Sees(at, 5, 60)) return;
        // The moon finds what they were: a gold fitting and red lacquer. It is a little whiter than outside, or red would be black.
        var on = Ground.On(at + new Vector3(-.3f, 0, 1.6f), .3f); var from = new Vector3(-2.6f, 5.2f, 4.6f);
        canvas.Lights.Add(LocalLight.Spot(on + from, new Vector3(.78f, .84f, 1) * .95f, 12, Vector3.Normalize(-from), .03f, .40f) with { Falloff = 0, Scatter = 0 });
        void Lie(House piece, float x, float z, float up, float turn, float pitch, float roll, float light) => piece.Draw(canvas, Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateRotationX(pitch) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(Ground.On(Valley.Cave + new Vector3(x, 0, z), up)), light: light);
        Lie(Stump, 1.1f, 3.4f, -.06f, .5f, .05f, -.09f, 1.43f); Lie(Stump, -1.3f, 2.3f, .10f, 2.2f, .42f, .12f, 0.99f); Lie(Stump, .4f, .9f, .22f, 3.9f, -.30f, .5f, 0.57f);
        Lie(Hat, -.4f, 4.3f, .22f, 1.2f, 2.75f, .05f, 1.30f); Lie(Hat, 2.0f, 1.5f, .75f, .3f, 1.15f, .1f, 0.73f); Lie(Pole, -.6f, 3.3f, .30f, .8f, 0, .13f, 1.30f); Lie(Pole, 1.7f, 2.4f, .8f, 1.9f, 0, .42f, 0.91f);
    }

    /// <summary>It stands somewhere and waits, whole.</summary>
    public static void Stand(Canvas canvas, Matrix4x4 at) { Whole.Draw(canvas, at); for (int side = 0; side < 4; side++) Fourth.Draw(canvas, Matrix4x4.CreateRotationY(side * PI / 2) * at); }

    /// <summary>The four who carried it. One sees them from behind. Jinbei climbs a cedar, and one meets him again there.</summary>
    private static readonly string[] Bearers = ["jinbei", "heita", "jiro", "gonta"];
    private static IEnumerator<Action>? _bodies; private static int _waits;
    /// <summary>Their bodies are made while the title stands there: beside the game on a computer, and one piece in every few pictures in a browser.</summary>
    private static void Come()
    {
        if (_bodies == null) { var all = Folk.People.Ahead([.. Bearers.Select(b => (b, Folk.Likeness.Kind.Out, false))]).ToArray(); _bodies = ((IEnumerable<Action>)all).GetEnumerator(); if (!OperatingSystem.IsBrowser() && !MantisProject.Show.Still) { while (_bodies.MoveNext()) { } Backstage.Run(() => { foreach (var piece in all) piece(); }); } }
        if (OperatingSystem.IsBrowser() && ++_waits % 4 == 0 && _bodies.MoveNext()) _bodies.Current();
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        // Before that night it still stands in the town, and nothing lies here.
        if (game.Chapter == Chapter.Free && Tale.Bride.Waits(game)) return;
        var at = Ground.On(Valley.Litter); if (!canvas.Sees(at, 12, 160)) return;
        Trodden.Draw(canvas, Matrix4x4.CreateTranslation(at - new Vector3(0, .054f, 0)));
        if (game.Stage != Stage.Title)
        {
            // Two bearers carried a lamp. This one is crushed. The other stands on its foot across the road (Core/Lamp.cs), and one can take it up.
            var lamp = Ground.On(new(-1.5f, 0, -5.1f), .148f); Lantern.Draw(canvas, Matrix4x4.CreateRotationZ(PI / 2 - .12f) * Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(lamp), RenderPass.Color);
            // The lamp that was dropped goes on burning.
            if (Vector3.Distance(canvas.Eye, lamp) < 40) canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .62f, .3f) * .3f * (1 + .08f * Sin(canvas.Time * 11) + .05f * Sin(canvas.Time * 23)), 12) with { Scatter = .35f });
        }
        if (game.Chapter == Chapter.Litter || game.Stage == Stage.Title)
        {
            Come();
            // It creaks and gives when a fist takes hold of it.
            var ape = game.Ape; float near = game.Chapter == Chapter.Litter ? Math.Clamp((3.0f - Exact.Far(ape.Feet, Valley.Litter)) / .8f, 0, 1) : 0, t = canvas.Time; var way = near > 0 ? Vector3.Normalize((ape.Feet - Valley.Litter) with { Y = 0 } + new Vector3(1e-4f, 0, 0)) : Vector3.UnitX; float give = near * (.010f + .007f * Sin(t * 2.7f) + .004f * Sin(t * 7.9f));
            var stand = Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)), give) * Matrix4x4.CreateTranslation(at); Whole.Draw(canvas, stand);
            for (int side = 0; side < 4; side++) (game.Chapter == Chapter.Litter && side == game.Gap && game.Smell >= ProjectGame.Nose.Breaks ? Snapped : Fourth).Draw(canvas, Matrix4x4.CreateRotationY(side * PI / 2) * stand);
            if (game.Chapter == Chapter.Litter && game.Since < 420 && game.Stage != Stage.Title)
                for (int i = 0; i < 4; i++)
                {
                    // The bearers, running for their lives.
                    float go = Max(0, game.Since + canvas.Blend - 40 - i * 9) / 60;
                    var b = Ground.On(new((i % 2 * 2 - 1) * .7f + i * .5f * go, 0, (i < 2 ? -2.4f : 2.4f) + (i < 2 ? 0 : 1) + go * 5.2f + (i < 2 ? -.6f : 0)));
                    if (Abs(b.X) < .9f && Abs(b.Z) < 1.2f) b.X = b.X < 0 ? -1.1f : 1.1f;
                    if (b.Z < 40) Folk.People.Draw(canvas, new(Bearers[i] + "/runs", b, new(0, 0, 1), Speed: go > 0 ? 5.2f : 0, Bow: go > 0 ? .12f : 0, Idles: false));
                }
            return;
        }
        // What is left of it. Every piece flies its own way, turns over, and lies.
        float since = game.Chapter == Chapter.Clearing ? (game.Since + canvas.Blend) / 60 : 9; Stump.Draw(canvas, Matrix4x4.CreateTranslation(at));
        void Fly(House piece, int seed, float angle, float far, float high, float lie, float turn, Quaternion rest)
        {
            float time = .45f + .35f * high, u = Math.Clamp(since / time, 0, 1), slide = 1 - Pow(1 - u, 1.7f); var from = new Vector3(Sin(angle) * .5f, .8f, Cos(angle) * .5f); var to = Ground.On(new Vector3(Sin(angle) * far, 0, Cos(angle) * far) + Valley.Litter, lie); var p = Vector3.Lerp(at + from, to, slide); p.Y = float.Lerp(at.Y + from.Y, to.Y, u) + high * 4 * u * (1 - u);
            var axis = Vector3.Normalize(new Vector3(Maker.Dice(seed, 341) - .5f, .3f, Maker.Dice(seed, 342) - .5f)); var spin = Quaternion.CreateFromAxisAngle(axis, (1 - u) * (5 + 9 * Maker.Dice(seed, 343)));
            // On a slope it lies along the slope.
            float dx = Ground.Height(to.X + .3f, to.Z) - Ground.Height(to.X - .3f, to.Z), dz = Ground.Height(to.X, to.Z + .3f) - Ground.Height(to.X, to.Z - .3f); var up = Vector3.Normalize(new(-dx / .6f, 1, -dz / .6f)); var lean = Quaternion.CreateFromRotationMatrix(Canvas.Upright(up)); lean = Quaternion.Slerp(Quaternion.Identity, lean, u);
            piece.Draw(canvas, Matrix4x4.CreateFromQuaternion(rest * Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * spin * lean) * Matrix4x4.CreateTranslation(p), RenderPass.Both, u < 1, seed);
        }
        static Quaternion Rest(int axis, float a) => Quaternion.CreateFromAxisAngle(axis == 0 ? Vector3.UnitX : axis == 1 ? Vector3.UnitY : Vector3.UnitZ, a);
        for (int i = 0; i < 34; i++) { int kind = i % 11 is 3 ? 3 : i % 11 is 7 ? 4 : i % 11 is 9 ? 5 : i % 3; float far = 1.1f + 3.9f * Pow(Maker.Dice(i, 344), 1.3f); if (kind == 3) far = 4.2f + .25f * far; Fly(Pieces[kind], i, i * 2.399f, far, .5f + 1.1f * Maker.Dice(i, 345), kind switch { 3 => .042f, 4 => .030f, 5 => .004f, _ => .013f }, i * 1.7f, kind is 0 or 1 && i % 4 == 0 ? Rest(2, .16f) : Quaternion.Identity); }
        Fly(Hat, 90, 2.55f, 3.1f, 1.5f, .30f, .9f, Rest(0, 2.62f)); Fly(Pole, 91, 5.2f, 2.0f, .9f, .10f, .5f, Rest(2, .05f)); Fly(Pole, 92, 1.3f, 2.6f, .7f, .10f, 2.3f, Rest(2, .05f));
    }

    public static void Show() => MantisProject.Show.Add("litter", c => { Whole.Draw(c, Matrix4x4.Identity); for (int side = 0; side < 4; side++) (side == 0 ? Snapped : Fourth).Draw(c, Matrix4x4.CreateRotationY(side * PI / 2)); });
}
