using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// Where Momiji begins and where it ends. A town that has fed a mountain for fifty-nine years has a palisade to both sides of its gate, a hut for whoever keeps watch, and on the post a sandal as long as a man, so that whatever comes
/// thinks that a giant lives here. Behind the houses are gardens, sheds and trees, and the grass comes up to all of it. S and L are the street's own numbers, see <see cref="Momiji"/>.
/// </summary>
internal static class Outskirts
{
    private static float Dice(int k) => Maker.Dice(k, 2430);
    private static Homestead Stand(float s, float l, float quarters) => new() { House = null!, At = Momiji.On(s, l), Turn = Momiji.Toward(quarters) };

    // ---------------------------------------------------------------- where feet go

    // Everything trodden: a line, how far to its sides, and how far at its end. Between them is grass.
    private static readonly (Vector2 A, Vector2 B, float From, float To)[] Trodden =
    [
        (new(4, 0), new(60, 0), 4.6f, 4.2f), (new(60, 0), new(70, .2f), 4.0f, 1.9f), (new(70, .2f), new(84, .6f), 1.9f, 1.0f), (new(-7, 0), new(3, 0), 11.5f, 10), (new(-19, 1.5f), new(-19, 1.5f), 8.6f, 8.6f), (new(-15, -13), new(-9, -8), 4.4f, 4), (new(-14, 16), new(-6, 11), 4.6f, 4), (new(-7, 18), new(-4, 19.5f), 3.2f, 2.8f),
        (new(62, -8), new(58, -5), 2.9f, 2.6f), (new(21.2f, -3), new(21.2f, -13), 1.5f, .9f), (new(31.6f, -3), new(31.6f, -16), 1.5f, .8f), (new(35.6f, 3), new(35.6f, 12), 4.2f, 2), (new(50.4f, 3), new(50.4f, 13), 1.3f, .8f), (new(18.6f, 3), new(18.6f, 13), 1.1f, .8f), (new(16, -12.6f), new(52, -12.6f), 1.0f, 1.0f), (new(12, 12.4f), new(52, 12.6f), 1.0f, .9f)
    ];
    private static readonly Lazy<(Vector2 Middle, float X, float Z)[]> Floors = new(() => [.. new[] { 12, 11, 13, 14, 15, 22, 24, 23, 25 }.Select(n => { var (h, at) = Momiji.Lot_(n); var p = Momiji.Numbers(at.At); return (p, h.X + .5f, h.Z + .7f); }), (new(-27.5f, 13.5f), 3.2f, 2.6f), (new(-19.6f, 19.6f), 1.2f, 1.6f), (new(-17.6f, -20.6f), 1.2f, 1.6f), (new(72.5f, 14.4f), 1.4f, 1.8f)]);
    /// <summary>Metres from what feet, wheels and walls keep free of grass in Momiji. It is asked for every blade.</summary>
    public static float Bare(Vector3 at)
    {
        var p = Momiji.Numbers(at); if (p.X is < -60 or > 120 || Abs(p.Y) > 60) return 40; float best = 40;
        foreach (var (a, b, from, to) in Trodden) { var d = b - a; float t = d == default ? 0 : Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0, 1); best = Min(best, Vector2.Distance(p, a + d * t) - float.Lerp(from, to, t)); }
        foreach (var (middle, x, z) in Floors.Value) best = Min(best, Max(Abs(p.X - middle.X) - x, Abs(p.Y - middle.Y) - z)); foreach (var (s, l, x, z, _) in Beds) best = Min(best, Max(Abs(p.X - s) - x, Abs(p.Y - l) - z));
        return Max(0, best + 0.8f * Maker.Wave(p.X * .33f, p.Y * .33f, 2431) + .4f * Maker.Wave(p.X * 1.3f, p.Y * 1.3f, 2432));
    }

    // ---------------------------------------------------------------- fences and gardens

    /// <summary>Trunks as thick as an arm, side by side, their ends cut to points. Whoever lives behind them has a reason.</summary>
    private static void Palisade(Maker m, Homestead at, Vector2[] way)
    {
        int k = 0; for (int i = 0; i + 1 < way.Length; i++)
        {
            float wide = Vector2.Distance(way[i], way[i + 1]); int n = (int)(wide / .168f); Vector3 At(float t, float up) { var p = Vector2.Lerp(way[i], way[i + 1], t); return L(at, p.X, p.Y, up); }
            for (int j = 0; j < n; j++) { k++; float t = (j + .5f) / n, high = 2.25f + .20f * Dice(k), r = .070f + .014f * Dice(k + 300); var foot = At(t, -.15f); var top = At(t, high) + new Vector3(.05f * (Dice(k + 600) - .5f), 0, .05f * (Dice(k + 900) - .5f)); var tone = Vector3.Lerp(new(.52f, .47f, .42f), new(.92f, .84f, .74f), Dice(k + 1200)); m.Log(Looks.Cedar, foot, top, r, r * .92f, default, tone, .05f, 7); var way_ = Vector3.Normalize(top - foot); m.Tube(Looks.Rubbed, [top, top + way_ * .17f], q => r * .92f * (1 - .93f * q), new Vector3(.62f, .52f, .41f) * (.7f + .5f * Dice(k + 1500)), 7); }
            foreach (float y in (float[])[.62f, 1.72f]) { m.Log(Looks.Cedar, At(0, y) + Side(way, i) * .11f, At(1, y) + Side(way, i) * .11f, .050f, .046f, default, new(.60f, .54f, .47f), .05f, 7); for (int j = 1; j < n; j += 3) m.Lash(Looks.Rope, At((j + .5f) / n, y) + Side(way, i) * .04f, Vector3.UnitY, .115f, .009f, 2, false); }
        }
    }
    private static Vector3 Side(Vector2[] way, int i) { var d = Vector2.Normalize(way[i + 1] - way[i]); return new(-d.Y, 0, d.X); }
    /// <summary>A point of the ground, in the space of whoever stands there.</summary>
    private static Vector3 L(Homestead at, float s, float l, float up) { var p = Momiji.On(s, l, up) - at.On(0, 0, 0); var (sn, c) = MathF.SinCos(at.Turn); return new(p.X * c - p.Z * sn, p.Y, p.X * sn + p.Z * c); }

    /// <summary>A low fence of split bamboo and brushwood, bound in fours, as everybody has one round the beans.</summary>
    private static void Fence(Maker m, Homestead at, params Vector2[] way)
    {
        int k = (int)(way[0].X * 7 + way[0].Y * 31) + 5000; for (int i = 0; i + 1 < way.Length; i++)
        {
            float wide = Vector2.Distance(way[i], way[i + 1]); int posts = Math.Max(1, (int)(wide / 1.8f)), n = (int)(wide / .135f); Vector3 At(float t, float up) { var p = Vector2.Lerp(way[i], way[i + 1], t); return L(at, p.X, p.Y, up); }
            for (int j = 0; j <= posts; j++) m.Log(Looks.Cedar, At(j / (float)posts, -.1f), At(j / (float)posts, 1.12f + .08f * Dice(k + j)), .036f, .032f, default, new(.52f, .46f, .40f), .05f, 6);
            for (int j = 0; j < posts; j++) foreach (float y in (float[])[.34f, .86f]) m.Bamboo(Looks.Bamboo, At(j / (float)posts, y), At((j + 1) / (float)posts, y + .02f), .014f, new(.8f, .74f, .64f), 5);
            for (int j = 0; j < n; j++) { k++; if (Dice(k) < .06f) continue; float t = (j + .5f) / n; var foot = At(t, .02f); m.Timber(Looks.Cane, foot, At(t, .98f + .20f * Dice(k + 40)) + new Vector3(.06f * (Dice(k + 80) - .5f), 0, .06f * (Dice(k + 120) - .5f)), .026f, .012f, null, new Vector3(1.05f, .96f, .82f) * (.6f + .6f * Dice(k + 160)), 0); }
        }
    }

    /// <summary>Beds: middle, half of length and width, and what grows there: 0 white radish, 1 cabbage, 2 leek, 3 buckwheat stubble.</summary>
    private static readonly (float S, float L, float X, float Z, int What)[] Beds =
    [
        (47.5f, -15.4f, 3.4f, 1.9f, 0), (39.5f, -15.4f, 3.2f, 1.9f, 1), (25.5f, -15.4f, 3.4f, 1.9f, 2), (17.0f, -15.4f, 3.0f, 1.9f, 0), (27.0f, 15.2f, 3.6f, 1.8f, 1), (44.0f, 15.4f, 4.0f, 1.8f, 0), (69.0f, 9.5f, 4.2f, 2.3f, 1), (77.5f, 8.6f, 3.6f, 2.3f, 0), (70.0f, -7.4f, 3.6f, 2.0f, 2),
    ];
    private static void Bed(Maker m, Homestead at, (float S, float L, float X, float Z, int What) bed)
    {
        int rows = (int)(bed.Z * 2 / .62f), k = (int)(bed.S * 13 + bed.L); float each = bed.Z * 2 / rows;
        // Earth thrown up in ridges with a hoe.
        m.Sheet(Looks.Doma, (u, v) => { float s = bed.S + (u * 2 - 1) * bed.X, l = bed.L + (v * 2 - 1) * bed.Z, edge = Math.Clamp(Min(1 - Abs(u * 2 - 1), 1 - Abs(v * 2 - 1)) * 9, 0, 1); return L(at, s, l, -.05f + edge * (.135f + .060f * Cos((v * rows - .5f) * Tau) + .03f * Maker.Wave(s * 3, l * 3, 2433))); }, m.Coarse ? 10 : 40, rows * (m.Coarse ? 2 : 6), Vector3.UnitY, (u, v) => new(u * bed.X * 2, v * bed.Z * 2), (u, v) => new(new Vector3(.62f, .52f, .43f) * (.8f + .3f * Maker.Wave(u * 20, v * 9, 2434)), 1));
        for (int r = 0; r < rows; r++) for (float s = -bed.X + .3f; s < bed.X - .2f; s += bed.What switch { 1 => .46f, 2 => .13f, _ => .27f })
        {
            k++; if (Dice(k + 7000) < .07f) continue; var foot = L(at, bed.S + s + .06f * (Dice(k) - .5f), bed.L - bed.Z + (r + .5f) * each + .05f * (Dice(k + 50) - .5f), .10f); float big = .75f + .5f * Dice(k + 90);
            if (bed.What == 1) { int leaves = m.Coarse ? 5 : 11; for (int j = 0; j < leaves; j++) { float a = j * 2.4f, open = .35f + .75f * (j / (float)leaves), r_ = .20f * big; m.Sheet(Looks.Leafy, (u, v) => { float w = (u - .5f) * .23f * big * Sin(Min(1, v * 1.25f + .1f) * PI * .62f + .2f); float o = r_ * v * open, y = r_ * (v * (1.25f - open) + .06f * Sin(u * 14 + j) * v); return foot + new Vector3(Cos(a) * o - Sin(a) * w, y, Sin(a) * o + Cos(a) * w); }, m.Coarse ? 1 : 3, m.Coarse ? 2 : 4, Vector3.UnitY, (u, v) => new(u * .2f, v * .2f), (u, v) => new(Vector3.Lerp(new(4.2f, 5.0f, 3.8f), new(1.5f, 2.3f, 1.7f), open * v) * (1 - .25f * Exp(-Pow((u - .5f) * 14, 2))), 1)); } }
            else if (bed.What == 2) { for (int j = 0; j < (m.Coarse ? 3 : 6); j++) { float a = Dice(k + j * 7) * Tau; m.Stalk(Looks.Green, foot - new Vector3(0, .04f, 0), foot + new Vector3(Cos(a) * .11f, .30f * big + .05f * j, Sin(a) * .11f), .015f, new Vector3(.62f, 1.0f, .72f) * (.8f + .3f * Dice(k + j)), new(Cos(a) * .03f, -.02f, Sin(a) * .03f)); } }
            else { if (!m.Coarse) m.Tube(Looks.Flour, [foot - new Vector3(0, .06f, 0), foot + new Vector3(0, .045f, 0)], q => .030f - .008f * q, new(.62f, .62f, .52f), 6, null, 0, true); int leaves = m.Coarse ? 4 : 9; for (int j = 0; j < leaves; j++) { float a = j * 2.4f + Dice(k), l = (.24f + .12f * Dice(k + j)) * big; var way = new Vector3(Cos(a), 0, Sin(a)); m.Stalk(Looks.Leafy, foot + new Vector3(0, .03f, 0), foot + way * l * .72f + new Vector3(0, l * .75f, 0), .038f, new Vector3(1.6f, 2.7f, 1.7f) * (.75f + .4f * Dice(k + j * 3)), new Vector3(0, .10f, 0)); } }
        }
    }

    // ---------------------------------------------------------------- persimmon trees

    private static void Tree(Maker m, int seed, float tall)
    {
        List<Vector3> tips = []; void Grow(Vector3 from, Vector3 way, float r, float long_, int deep, int k)
        {
            // Persimmon wood goes on straight for a hand and then changes its mind.
            Vector3[] path = new Vector3[5]; path[0] = from; var d = way; for (int i = 1; i < 5; i++) { d = Vector3.Normalize(d + new Vector3(Dice(k * 5 + i) - .5f, .34f * (Dice(k * 5 + i + 1000) - .32f), Dice(k * 5 + i + 2000) - .5f) * (deep == 0 ? .30f : .85f)); path[i] = path[i - 1] + d * long_ / 4; }
            m.Tube(Looks.Cedar, m.Coarse && deep > 0 ? [path[0], path[2], path[4]] : path, t => r * (1 - .38f * t) * (deep == 0 ? 1 + .55f * Exp(-t * 9) : 1), new Vector3(.30f, .27f, .25f), deep switch { 0 => 11, 1 => 7, 2 => 5, _ => 4 }, null, seed + k); if (deep >= 2) for (int i = 2; i < 5; i++) tips.Add(path[i]); if (deep == 3) return;
            int many = deep switch { 0 => 5, 1 => 4, _ => 3 }; for (int j = 0; j < many; j++) { float a = j * 2.4f + Dice(k + j * 11) * 1.2f, t = deep == 0 ? .62f + .38f * j / many : .30f + .70f * (j + 1) / many; int at = Math.Min(3, (int)(t * 4)); var foot = Vector3.Lerp(path[at], path[at + 1], t * 4 - at); var out_ = Vector3.Normalize(new Vector3(Cos(a), .30f + .45f * Dice(k + j * 13), Sin(a)) + d * .45f); Grow(foot, out_, r * (deep == 0 ? .46f : .44f), long_ * (.72f + .24f * Dice(k + j * 17)), deep + 1, k * 5 + j + 1); }
        }
        Grow(new(0, -.12f, 0), new(.06f, 1, .04f), .155f * tall / 4.5f, tall * .44f, 0, seed * 97 + 1);
        for (int i = 0; i < tips.Count; i++)
        {
            float t = Dice(seed + i * 3 + 400); if (t < .55f) { float s = .036f + .008f * Dice(i + 90); var at = tips[i] - new Vector3(.02f * (Dice(i) - .5f), s + .03f, .02f * (Dice(i + 7) - .5f)); m.Turned(Looks.Fruit, at, m.Coarse ? [new(0, -s), new(s * 1.1f, 0), new(0, s)] : [new(0, -s * .82f), new(s * .72f, -s * .58f), new(s, 0), new(s * .74f, s * .58f), new(0, s * .74f)], new Vector3(.88f, .245f, .025f) * (.8f + .35f * Dice(i + 31)), m.Coarse ? 4 : 8); if (!m.Coarse) m.Stalk(Looks.Leafy, at + new Vector3(0, s * .70f, 0), tips[i], .006f, new(2, 2, 2)); }
            // A few leaves are still up there.
            if (t > .50f && !(m.Coarse && i % 2 == 0)) { float a = Dice(i + 800) * Tau, l = .11f + .05f * Dice(i + 830); m.Stalk(Looks.Leafy, tips[i], tips[i] + new Vector3(Cos(a) * l, -.06f - .06f * Dice(i + 860), Sin(a) * l), .070f, Vector3.Lerp(new(9.5f, 2.2f, 1.2f), new(8.5f, 4.6f, 1.6f), Dice(i + 890)), new(0, .03f, 0)); }
        }
        for (int i = 0; i < 26; i++) { float a = Dice(i + seed + 1300) * Tau, r = .4f + tall * .42f * Dice(i + seed + 1340); if (i < 6 && !m.Coarse) m.Turned(Looks.Fruit, new(Cos(a) * r, .035f, Sin(a) * r), [new(0, -.028f), new(.030f, -.02f), new(.040f, 0), new(.028f, .022f), new(0, .026f)], new(.55f, .13f, .02f), 8); else m.Stalk(Looks.Leafy, new(Cos(a) * r, .025f, Sin(a) * r), new(Cos(a) * r + .09f, .03f, Sin(a) * r + .07f * (Dice(i) - .5f)), .070f, Vector3.Lerp(new(8, 1.8f, 1.1f), new(5.5f, 2.6f, 1.2f), Dice(i + 1380)), default); }
    }

    // ---------------------------------------------------------------- sheds and stacks

    /// <summary>A shed with one slope, for what must not get wet. What it holds: 0 wood, 1 straw and tools, 2 nothing one can see, 3 the hut of the watch.</summary>
    private static void Shed(Maker m, Maker fine, int seed, float wide, float deep, int holds)
    {
        float x = wide / 2, z = deep / 2, front = 2.25f, back = 1.80f; var h = new Townhouse(300 + seed, [Opening.Wall]) { Coarse = m.Coarse || holds != 3 }; bool open = holds is 0 or 1 or 3; Vector3 Tone(int i) => new Vector3(.80f, .74f, .67f) * (.62f + .55f * Dice(seed * 50 + i));
        foreach (int s in (int[])[-1, 1]) { m.Log(Looks.Cedar, new(s * x, -.1f, z), new(s * x, front, z), .065f, .058f, new(.02f, 0, 0), new(.62f, .56f, .5f), .05f, 8); m.Log(Looks.Cedar, new(s * x, -.1f, -z), new(s * x, back, -z), .065f, .058f, default, new(.62f, .56f, .5f), .05f, 8); m.Timber(Looks.Cedar, new(s * x, back + .02f, -z - .35f), new(s * x, front + .06f, z + .5f), .08f, .10f, Vector3.UnitX, new(.58f, .52f, .46f), .005f); }
        int n = (int)(wide / .22f); float each = wide / n; for (int i = 0; i < n; i++) { m.Timber(Looks.Grime, new(-x + (i + .5f) * each, .05f, -z), new(-x + (i + .5f) * each, back, -z), each - .008f, .022f, Vector3.UnitX, Tone(i) * 1.6f, .003f); if (!open) m.Timber(Looks.Grime, new(-x + (i + .5f) * each, .06f, z), new(-x + (i + .5f) * each, front, z), each - .008f, .022f, Vector3.UnitX, Tone(i + 20) * 1.6f, .003f); }
        n = (int)(deep / .22f); each = deep / n; for (int i = 0; i < n; i++) { float q = -z + (i + .5f) * each, top = float.Lerp(back, front, (q + z) / deep); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Grime, new(s * x, .05f, q), new(s * x, top, q), each - .008f, .022f, Vector3.UnitZ, Tone(i + 40 + s * 9) * 1.6f, .003f); }
        m.Flat(Looks.Reed, new(-x - .3f, back + .10f, -z - .38f), new(wide + .6f, 0, 0), new(0, front - back + .10f, deep + .92f), -Vector3.UnitY, new(1.6f)); h.Shingles(m, new(-x - .3f, front + .22f, z + .54f), new(wide + .6f, 0, 0), new(0, back - front - .10f, -deep - .94f), 8); for (int i = 0; i < 3; i++) { float t = .12f + i * .38f; var a = new Vector3(-x - .25f, float.Lerp(front + .27f, back + .17f, t), z + .54f - t * (deep + .94f)); m.Bamboo(Looks.Bamboo, a, a + Vector3.UnitX * (wide + .5f), .018f, null, 6); for (int k = 0; k < (int)(wide / .7f); k++) m.Stone(Looks.Field, a + new Vector3(.35f + k * .72f + .3f * Dice(seed + k + i * 9), .04f, -.06f), new Vector3(.24f, .13f, .19f) * (.8f + .5f * Dice(k + i * 4 + seed)), k, .4f, null, 6); }
        if (holds == 0) Put(m, new(-x + .12f, 0, -.05f), 0, q => Firewood(q, wide - .3f, 1.45f, .42f)); if (holds == 0 && deep > 1.6f) Put(m, new(-x + .12f, 0, -.55f), 0, q => Firewood(q, wide - .3f, 1.62f, .42f));
        if (holds == 1) { for (int i = 0; i < 3; i++) Put(m, new(-x + .52f + i * .82f, 0, -z + .32f), .1f * (i - 1), Bale); Put(m, new(-x + .9f, .42f, -z + .32f), .05f, Bale); Put(fine, new(x - .25f, 0, -z + .20f), .3f, Hoe, -.08f); Put(fine, new(x - .5f, 0, -z + .20f), -.2f, Hoe, -.08f); Put(fine, new(x - .30f, 0, .1f), .4f, q => Basket(q, .26f, .30f)); }
        if (holds == 2) { m.Timber(Looks.Smoked, new(-.35f, 1.98f, z + .02f), new(.35f, 1.98f, z + .02f), .07f, .05f); foreach (float y in (float[])[.5f, 1.5f]) m.Timber(Looks.Smoked, new(-.36f, y, z + .025f), new(.36f, y, z + .025f), .07f, .03f, Vector3.UnitY); m.Box(Looks.Iron, new(.05f, .10f, .02f), new Vector3(.28f, 1.0f, z + .035f)); }
        if (holds != 3) return;
        // The hut of the watch: a bench, a brazier, two spears, clappers on a cord, and marks for each night on which nothing came.
        m.Timber(Looks.Rubbed, new(-x + .1f, .42f, -z + .28f), new(x - .1f, .42f, -z + .28f), .36f, .04f, Vector3.UnitZ, new(.75f, .62f, .50f), .003f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * (x - .3f), 0, -z + .28f), new(s * (x - .3f), .40f, -z + .28f), .07f, .28f, Vector3.UnitX, new(.55f, .5f, .44f)); Put(m, new(-.35f, 0, .15f), 0, q => { q.Turned(Looks.Iron, new(0, .28f, 0), [new(0, 0), new(.16f, .02f), new(.22f, .14f), new(.20f, .14f), new(.15f, .05f), new(0, .04f)], null, 20); for (int i = 0; i < 3; i++) { float a = i * Tau / 3; q.Tube(Looks.Iron, [new(Cos(a) * .24f, 0, Sin(a) * .24f), new(Cos(a) * .17f, .36f, Sin(a) * .17f)], _ => .010f, null, 6); } for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = .13f * Sqrt(i / 14f); q.Tube(Looks.Coal, [new(Cos(a) * r - .03f, .37f, Sin(a) * r), new(Cos(a) * r + .03f, .38f, Sin(a) * r + .02f)], _ => .014f, null, 5, null, 0, true); } });
        foreach (int s in (int[])[0, 1]) { var foot = new Vector3(x - .16f - s * .16f, .02f, z - .35f); var top = foot + new Vector3(.06f, 2.35f, -.42f); m.Log(Looks.Hinoki, foot, top, .017f, .015f, default, new(.62f, .50f, .40f), .01f, 7); m.Tube(Looks.Steel, [top, top + (top - foot) * .085f, top + (top - foot) * .12f], t => .013f * (1 - .9f * t), null, 6); m.Lash(Looks.Thread, top - (top - foot) * .02f, top - foot, .017f, .004f, 6, false); } for (int i = 0; i < 31; i++) if (i != 17) m.Quad(Looks.Comb, new(-x + .25f + i * .035f + (i / 5) * .03f, 1.28f, -z + .014f), new(-x + .257f + i * .035f + (i / 5) * .03f, 1.28f, -z + .014f), new(-x + .262f + i * .035f + (i / 5) * .03f, 1.38f, -z + .014f), new(-x + .255f + i * .035f + (i / 5) * .03f, 1.38f, -z + .014f), Vector3.UnitZ, new(1.5f, 1.2f, .9f, 1), default, new(.1f, 0), new(.1f, .1f), new(0, .1f));
        fine.Cord(Looks.Rope, .006f, new(-x + .35f, 2.02f, z), new(-x + .37f, 1.62f, z + .02f)); foreach (int s in (int[])[-1, 1]) fine.Box(Looks.Hinoki, new(.045f, .24f, .045f), new Vector3(-x + .37f + s * .035f, 1.50f, z + .02f), new(.75f, .6f, .45f), .005f, s * .2f); Put(fine, new(-x + .06f, 1.65f, -.1f), PI / 2, Hat); Put(fine, new(.25f, .44f, -z + .28f), .4f, q => Bowl(q, Looks.Clay, .06f, .05f));
    }
    /// <summary>Straw round a pole, as high as two men, with a cap.</summary>
    private static void Stack(Maker m, int seed)
    {
        float high = 2.5f + .5f * Dice(seed), r = .95f + .2f * Dice(seed + 9); m.Log(Looks.Cedar, new(0, 0, 0), new(.03f, high + .55f, 0), .05f, .035f, default, new(.55f, .5f, .44f), .05f, 7); Vector3 At(float u, float v) { float a = u * Tau, y = v * high, w = r * (v < .28f ? .90f + .14f * v / .28f : 1.04f * Max(.05f, 1 - Pow((v - .28f) / .74f, 1.35f))) * (1 + .05f * Maker.Wave(Cos(a) * 2 + seed, Sin(a) * 2 + v * 3, 2435)); return new(Cos(a) * w, y, Sin(a) * w); }
        m.Sheet(Looks.Thatch, At, m.Coarse ? 14 : 30, m.Coarse ? 9 : 16, Vector3.UnitY, (u, v) => new(u * 6, v * 2.6f), (u, v) => new(new Vector3(.80f, .72f, .60f) * (.52f + .36f * v + .22f * Maker.Wave(u * 16, v * 5, 2436)), 1), (u, v, n) => { var o = At(u, v) with { Y = .1f }; return Vector3.Dot(n, o) < 0 ? -n : n; }); if (m.Coarse) return;
        for (int i = 0; i < 520; i++) { float u = Dice(i + seed * 700), v = Dice(i + seed * 700 + 5000) * .97f; var p = At(u, v); var o = Vector3.Normalize(p with { Y = 0 } + new Vector3(1e-4f, 0, 0)); m.Stalk(Looks.Straw, p, p + o * (.03f + .06f * Dice(i)) - new Vector3(0, .20f + .14f * Dice(i + 90), 0), .0055f, new Vector3(1.0f, .84f, .56f) * (.6f + .6f * Dice(i + 180)), default); } m.Lash(Looks.Rope, new(0, high * .97f, 0), Vector3.UnitY, .17f, .012f, 4);
    }

    /// <summary>The white house in which the headman keeps the rice of everybody: thick clay, black boards below, one door as thick as a forearm.</summary>
    private static void Store(Maker m)
    {
        const float x = 2.1f, z = 2.7f, high = 4.3f, ridge = 5.7f; foreach (int s in (int[])[-1, 1])
        {
            m.Flat(Looks.Lime, new(s * x, .2f, -z), new(0, 0, z * 2), new(0, high - .2f, 0), new(s, 0, 0), new(1.12f), 16, 14, .010f, p => new(Vector3.One * (1.08f - .22f * Math.Clamp(1.9f - p.Y, 0, 1) * (.5f + .5f * Maker.Wave(p.Z * 1.3f, p.Y, 2437))), 1)); m.Sheet(Looks.Lime, (u, v) => { float q = (u * 2 - 1) * x, top = float.Lerp(ridge, high, Abs(q) / x); return new(q, float.Lerp(.2f, top, v), s * z); }, 16, 16, new(0, 0, s), (u, v) => new(u * x * 2, -v * 5), (u, v) => new(Vector3.One * (1.1f - .2f * Math.Clamp(1 - v * 3, 0, 1)), 1));
            for (int i = 0; i < 24; i++) { m.Timber(Looks.Sootboard, new(s * (x + .02f), .10f, -z + .11f + i * .226f), new(s * (x + .02f), 1.55f, -z + .11f + i * .226f), .218f, .022f, Vector3.UnitZ, new Vector3(.60f, .54f, .48f) * (.8f + .4f * Dice(i + s))); if (i < 19 && !(s > 0 && i is > 6 and < 12)) m.Timber(Looks.Sootboard, new(-x + .11f + i * .220f, .10f, s * (z + .02f)), new(-x + .11f + i * .220f, 1.55f, s * (z + .02f)), .212f, .022f, Vector3.UnitX, new Vector3(.60f, .54f, .48f) * (.8f + .4f * Dice(i + s * 40))); }
            m.Timber(Looks.Sootboard, new(s * (x + .04f), 1.58f, -z - .04f), new(s * (x + .04f), 1.58f, z + .04f), .06f, .06f); m.Timber(Looks.Sootboard, new(-x - .04f, 1.58f, s * (z + .04f)), new(x + .04f, 1.58f, s * (z + .04f)), .06f, .06f); m.Box(Looks.Granite, new(.4f, .4f, z * 2 + .3f), new Vector3(s * (x - .08f), 0, 0), new(.8f), .03f); m.Box(Looks.Granite, new(x * 2, .4f, .4f), new Vector3(0, 0, s * (z - .08f)), new(.8f), .03f);
        }
        var h = new Townhouse(341, [Opening.Wall]) { Coarse = m.Coarse }; foreach (int s in (int[])[-1, 1]) { m.Sheet(Looks.Lime, (u, v) => new(s * (.02f + v * (x + .30f)), ridge + .10f - v * (x + .30f) * .667f, (u * 2 - 1) * (z + .28f)), 8, 6, new(-s, -1, 0), (u, v) => new(u * 5, v * 2)); h.Shingles(m, new(0, ridge + .22f, s > 0 ? z + .55f : -z - .55f), new(0, 0, -s * (z * 2 + 1.1f)), new(s * (x + .62f), -(x + .62f) * .667f, 0), 9 + s); } m.Log(Looks.Sootboard, new(0, ridge + .30f, -z - .6f), new(0, ridge + .30f, z + .6f), .11f, .11f, default, new(.5f), .02f, 9);
        foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Timber(Looks.Sootboard, new(a * (x + .015f), .10f, b * (z + .015f)), new(a * (x + .015f), 1.56f, b * (z + .015f)), .09f, .09f, null, new(.45f, .41f, .37f), .003f);
        // Its door, and above it the small window through which the rice breathes.
        foreach (int s in (int[])[-1, 1]) { m.Box(Looks.Lime, new(.10f, 1.95f, .56f), Matrix4x4.CreateTranslation(0, 0, .28f) * Matrix4x4.CreateRotationY(s * 1.02f) * Matrix4x4.CreateTranslation(s * .55f, 1.27f, z + .06f), new(1.05f), .03f); for (int k = 0; k < 3; k++) m.Box(Looks.Sootboard, new(.018f, 1.85f - k * .1f, .50f - k * .07f), Matrix4x4.CreateTranslation(-s * (.055f + k * .008f), 0, .28f) * Matrix4x4.CreateRotationY(s * 1.02f) * Matrix4x4.CreateTranslation(s * .55f, 1.27f, z + .06f), new(.5f), .004f); } m.Box(Looks.Rubbed, new(1.06f, 1.92f, .06f), new Vector3(0, 1.27f, z + .035f), new(.70f, .57f, .44f), .008f); for (int i = 0; i < 6; i++) m.Box(Looks.Smoked, new(.02f, 1.9f, .02f), new Vector3(-.46f + i * .184f, 1.27f, z + .07f)); m.Box(Looks.Iron, new(.13f, .18f, .05f), new Vector3(.18f, 1.18f, z + .09f), null, .012f); m.Slab(Looks.Granite, new(0, .10f, z + .5f), new(1.4f, .32f, .7f));
        m.Box(Looks.Lime, new(.96f, .92f, .10f), new Vector3(0, 3.55f, z + .04f), new(1.0f), .02f); m.Box(Looks.Dark, new(.66f, .62f, .03f), new Vector3(0, 3.55f, z + .09f)); for (int i = 0; i < 5; i++) m.Box(Looks.Iron, new(.022f, .62f, .022f), new Vector3(-.26f + i * .13f, 3.55f, z + .11f)); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Lime, new(.42f, .80f, .09f), Matrix4x4.CreateTranslation(s * .21f, 0, 0) * Matrix4x4.CreateRotationY(-s * .9f) * Matrix4x4.CreateTranslation(s * .48f, 3.55f, z + .08f), new(1.05f), .02f);
    }

    /// <summary>A small roof along the bare wall at the end of the street, over wood, tubs and radishes that dry. X runs along the wall, Z away from it.</summary>
    private static void Gable(Maker m, Maker fine)
    {
        const float wide = 5.4f, x = wide / 2; for (int i = 0; i < 4; i++) { float px = -x + .2f + i * (wide - .4f) / 3; m.Log(Looks.Cedar, new(px, 0, 1.25f), new(px, 2.18f, 1.25f), .060f, .052f, new(.02f, 0, 0), new(.62f, .56f, .5f), .05f, 8); m.Timber(Looks.Cedar, new(px, 2.62f, .02f), new(px, 2.16f, 1.62f), .07f, .09f, Vector3.UnitX, new(.58f, .52f, .46f), .004f); m.Stone(Looks.Field, new(px, .02f, 1.25f), new(.30f, .2f, .28f), i, .6f, null, 9); }
        m.Log(Looks.Cedar, new(-x, 2.24f, 1.25f), new(x, 2.24f, 1.25f), .055f, .050f, default, new(.58f, .52f, .46f), .05f, 8); m.Flat(Looks.Reed, new(-x - .2f, 2.66f, 0), new(wide + .4f, 0, 0), new(0, -.52f, 1.75f), -Vector3.UnitY, new(1.6f)); new Townhouse(355, [Opening.Wall]) { Coarse = m.Coarse }.Shingles(m, new(-x - .2f, 2.74f, 0), new(wide + .4f, 0, 0), new(0, -.52f, 1.78f), 3); for (int i = 0; i < 2; i++) { var a = new Vector3(-x - .1f, 2.70f - .16f * (i * 2 + 1), .52f * (i * 2 + 1) * .95f); m.Bamboo(Looks.Bamboo, a, a + Vector3.UnitX * (wide + .2f), .019f, null, 6); for (int k = 0; k < 7; k++) m.Stone(Looks.Field, a + new Vector3(.4f + k * .74f + .2f * Dice(k + i * 9), .04f, -.05f), new Vector3(.26f, .14f, .2f) * (.8f + .5f * Dice(k + i * 5)), k, .4f, null, 7); }
        Put(m, new(-x + .25f, 0, .30f), 0, q => Firewood(q, 2.05f, 1.30f, .42f)); Put(m, new(.10f, 0, .42f), .2f, q => Tub(q, .36f, .78f)); m.Stone(Looks.Granite, new(.10f, .88f, .42f), new(.40f, .24f, .34f), 1, .5f, null, 12); m.Turned(Looks.Hinoki, new(.10f, .74f, .42f), [new(0, 0), new(.33f, 0), new(.33f, .035f), new(0, .035f)], new(.6f, .52f, .44f), 22); Put(m, new(.98f, 0, .38f), 1, q => Tub(q, .30f, .62f)); Put(m, new(1.75f, 0, .40f), .4f, q => Jar(q, .58f)); Put(m, new(2.35f, 0, .22f), .2f, Broom, -.08f); Put(m, new(2.52f, 0, .22f), .5f, Hoe, -.08f);
        // Radishes, tied in pairs over a pole, white at the top and already limp below.
        m.Bamboo(Looks.Bamboo, new(-x + .1f, 1.98f, 1.12f), new(x - .1f, 1.97f, 1.12f), .017f, null, 7); for (int i = 0; i < 34; i++) { float px = -x + .3f + i * .145f, l = .30f + .10f * Dice(i + 60), dry = Dice(i + 90); if (i is 14 or 15 or 16 or 25) continue; foreach (int s in (int[])[-1, 1]) { var top = new Vector3(px, 1.93f, 1.12f + s * .035f); fine.Tube(Looks.Flour, [top, top - new Vector3(.01f * s, l * .5f, -s * .015f), top - new Vector3(.02f * (Dice(i) - .5f), l, -s * .005f)], t => (.027f - .004f * dry) * (t < .8f ? 1 : (1 - t) * 4.6f + .08f), Vector3.Lerp(new(.72f, .70f, .60f), new(.62f, .52f, .34f), dry), 7, null, 0, true); for (int j = 0; j < 4; j++) fine.Stalk(Looks.Leafy, top, top + new Vector3(.05f * (Dice(i * 4 + j) - .5f), .05f + .04f * Dice(j + i), -s * .03f * j / 2), .015f, new(2.6f, 2.8f, 1.2f), default); } }
        // Above the roof a window with a shutter that is propped open, and a gourd that has climbed up to it on strings.
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(.9f + s * .62f, 3.35f, .03f), new(.9f + s * .62f, 4.25f, .03f), .08f, .08f); foreach (float y in (float[])[3.33f, 4.27f]) m.Timber(Looks.Smoked, new(.2f, y, .03f), new(1.6f, y, .03f), .08f, .10f, Vector3.UnitY); m.Flat(Looks.Dark, new(.3f, 3.36f, .012f), new(1.2f, 0, 0), new(0, .9f, 0), Vector3.UnitZ); for (int i = 0; i < 9; i++) m.Timber(Looks.Smoked, new(.42f + i * .12f, 3.36f, .03f), new(.42f + i * .12f, 4.26f, .03f), .03f, .03f); for (int i = 0; i < 5; i++) m.Timber(Looks.Cedar, new(.42f + i * .24f, 4.30f, .06f), new(.42f + i * .24f, 3.72f, .72f), .232f, .018f, Vector3.UnitX, new Vector3(.66f, .60f, .53f) * (.8f + .4f * Dice(i))); m.Log(Looks.Hinoki, new(1.1f, 3.36f, .06f), new(1.12f, 3.74f, .68f), .014f, .012f, default, new(.7f, .6f, .5f), .02f, 6);
        for (int i = 0; i < 6; i++) { float px = -x + .25f + i * .42f; m.Tube(Looks.Rope, [new(px, 2.62f, .16f), new(px + .06f, 4.5f - .12f * i, .03f)], _ => .004f, null, 4); Vector3 P(float t) => new(px + .06f * t + .03f * Sin(t * 19 + i), float.Lerp(2.62f, 4.5f - .12f * i, t), .16f - .13f * t + .015f * Cos(t * 19)); fine.Tube(Looks.Leafy, [.. Enumerable.Range(0, 12).Select(j => P(j / 11f))], t => .007f - .004f * t, new(1.4f, 1.2f, .8f), 5); for (int j = 0; j < 20; j++) { float t = Dice(i * 20 + j + 300), a = Dice(i * 20 + j + 500) * 3; var p = P(t); fine.Stalk(Looks.Leafy, p, p + new Vector3(Cos(a) * .10f, -.05f + .06f * Dice(j), .06f + .05f * Dice(j + i)), .085f, Vector3.Lerp(new(2.3f, 2.9f, 1.3f), new(6.5f, 4.4f, 1.3f), Dice(i * 20 + j + 700)), new(0, .03f, 0)); } if (i % 2 == 0) Put(fine, P(.35f + .2f * Dice(i)) + new Vector3(0, -.02f, .07f), 0, q => Gourd(q, .085f)); }
    }

    /// <summary>What stands before the gate: a board with the orders of the lord, and what is left of offerings.</summary>
    private static void Orders(Maker m, Maker fine)
    {
        foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Cedar, new(s * 1.02f, -.1f, 0), new(s * 1.02f, 2.62f, 0), .11f, .11f, null, new(.62f, .56f, .49f), .006f); m.Stone(Looks.Field, new(s * 1.02f, .03f, .08f), new(.36f, .22f, .32f), s, .6f, null, 10); } for (int i = 0; i < 5; i++) m.Timber(Looks.Rubbed, new(-1.0f, 1.12f + i * .245f, .02f), new(1.0f, 1.12f + i * .245f, .02f), .240f, .028f, Vector3.UnitY, new Vector3(.86f, .74f, .60f) * (.8f + .3f * Dice(i + 20)), .002f); var h = new Townhouse(360, [Opening.Wall]) { Coarse = m.Coarse }; foreach (int e in (int[])[-1, 1]) h.Shingles(m, new(e > 0 ? -1.4f : 1.4f, 2.90f, 0), new(e * 2.8f, 0, 0), new(0, -.26f, e * .58f), 5 + e); m.Timber(Looks.Cedar, new(-1.42f, 2.93f, 0), new(1.42f, 2.93f, 0), .12f, .05f, Vector3.UnitZ, new(.55f, .5f, .44f));
        (float X, float Y, float W, float H, string Sign, float Old)[] boards = [(-.62f, 2.18f, .50f, .62f, "止", .1f), (.05f, 2.20f, .62f, .46f, "酒", .5f), (.66f, 2.16f, .40f, .72f, "人", .8f), (.02f, 1.62f, .56f, .40f, "", .9f)]; foreach (var (x, y, w, high, sign, old) in boards) { m.Timber(Looks.Clean, new(x, y - high, .052f), new(x, y, .052f), w, .020f, Vector3.UnitX, Vector3.Lerp(new(.98f, .84f, .66f), new(.52f, .48f, .43f), old), .002f); if (sign != "") Brushed.Write(m, sign, new(x + w * .5f - .17f, y - .05f, .0655f), new(.13f, 0, 0), new(0, -.13f, 0), .13f); for (int c = 0; c < (int)(w / .085f) - 1; c++) if (c > 0 || sign == "") Brushed.Scrawl(m, new(x + w * .5f - .15f - c * .080f, y - .07f, .0655f), new(.050f, 0, 0), new(0, -.050f, 0), (int)(x * 40) + c + 900, Math.Max(2, (int)(high / .064f) - 2)); }
        Put(fine, new(-1.5f, 0, .5f), .3f, q => { q.Stone(Looks.Field, new(0, .24f, 0), new(.36f, .62f, .30f), 0, .35f, new(.85f), 16); q.Stone(Looks.Field, new(0, .60f, .01f), new(.23f, .25f, .23f), 1, .2f, new(.95f), 14); q.Sheet(Looks.Dyed, (u, v) => { float a = (u - .5f) * 2.4f; return new(Sin(a) * (.15f + .05f * v), .49f - v * .20f, Cos(a) * (.13f + .06f * v)); }, 12, 4, Vector3.UnitZ, (u, v) => new(u * .3f, v * .2f)); Put(q, new(.05f, .02f, .30f), 0, w => Bowl(w, Looks.Clay, .045f, .035f)); });
    }
    /// <summary>A sandal as long as a man. The giant who wears it has never been seen, and that is what one tells at the gate.</summary>
    private static void Giant(Maker m) { Put(m, new(0, 1.15f, 0), PI / 2, q => { Put(q, default, 0, w => Sandal(w, .25f), 0, PI / 2, 7.4f); }); foreach (float y in (float[])[.55f, 1.85f]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 25).Select(i => new Vector3(Cos(i * Tau / 24) * .33f, y + .02f * Sin(i), Sin(i * Tau / 24) * .36f - .20f))], _ => .020f, null, 6); Put(m, new(.02f, 1.15f, .20f), 0, q => Strip(q, .30f)); }

    // ---------------------------------------------------------------- all of it, and where

    private sealed record Thing(House House, Homestead At, float Reach);
    private static readonly Lazy<Thing[]> All = new(() =>
    {
        var all = new List<Thing>(); void Add(string id, float s, float l, float quarters, float round, Action<Maker, Maker, Homestead> make, float plain = 22, int casts = 0b0111) { var at = Stand(s, l, quarters); all.Add(new(new("edge-" + id, (m, fine, _) => { m.Spare = true; make(m, fine, at); }, round) { Plain = plain, Casts = casts }, at, round)); }
        Add("palisade-n", 57.5f, -11, 0, 7, (m, _, at) => Palisade(m, at, [new(59, -5.1f), new(58.9f, -9.4f), new(57.4f, -13.2f), new(53.8f, -15.6f)]), 40); Add("palisade-s", 57.5f, 11, 0, 7, (m, _, at) => Palisade(m, at, [new(59, 5.1f), new(58.8f, 9.6f), new(57.2f, 13.4f), new(53.6f, 15.8f)]), 40);
        Add("watch", 57.0f, -7.6f, 0, 2.6f, (m, fine, _) => Shed(m, fine, 3, 2.7f, 1.9f, 3)); Add("orders", 66.0f, 5.4f, -.30f, 2.4f, (m, fine, _) => Orders(m, fine), 14); Add("giant", 59.35f, 2.65f, 0, 1.4f, (m, _, _) => Giant(m), float.PositiveInfinity);
        for (int i = 0; i < Beds.Length; i++) { var bed = Beds[i]; Add("bed-" + i, bed.S, bed.L, 0, bed.X + .6f, (m, _, at) => Bed(m, at, bed), 10, 0b0001); }
        (float S, float L, float Tall)[] trees = [(65.5f, 13.6f, 5.0f), (74.5f, -12.5f, 4.6f), (33.0f, -14.4f, 4.4f), (21.6f, 15.4f, 4.8f), (-26.0f, -8.6f, 5.2f), (-8.6f, 24.0f, 4.4f), (12.4f, -14.8f, 4.2f)]; for (int i = 0; i < trees.Length; i++) { int k = i; var (s, l, tall) = trees[i]; Add("persimmon-" + i, s, l, k * .7f, tall * .55f, (m, _, _) => Tree(m, k + 1, tall), 13); }
        (float S, float L, float Q, float W, float D, int Holds)[] sheds = [(43.8f, -13.2f, 3, 2.6f, 1.5f, 0), (29.4f, -13.4f, 3, 3.2f, 2.0f, 1), (20.6f, -12.4f, 2.9f, 1.3f, 1.4f, 2), (48.6f, 12.4f, 1, 3.0f, 1.9f, 1), (31.6f, 13.2f, 1, 2.4f, 1.5f, 0), (15.2f, 13.4f, 1, 1.3f, 1.4f, 2), (72.5f, 14.4f, 2.8f, 3.2f, 2.1f, 1), (-17.6f, -20.6f, .2f, 2.6f, 1.6f, 0), (-19.6f, 19.6f, -.3f, 2.6f, 1.6f, 0)]; for (int i = 0; i < sheds.Length; i++) { int k = i; var (s, l, q, w, d, holds) = sheds[i]; Add("shed-" + i, s, l, q, w * .75f, (m, fine, _) => Shed(m, fine, k + 10, w, d, holds), 13); }
        (float S, float L)[] stacks = [(78, -9.5f), (81, -12.2f), (76.2f, 15.2f), (-28, 21)]; for (int i = 0; i < stacks.Length; i++) { int k = i; Add("stack-" + i, stacks[i].S, stacks[i].L, i, 1.7f, (m, _, _) => Stack(m, k + 1), 12); }
        Add("store", -27.5f, 13.5f, .1f, 4, (m, _, _) => Store(m), 24); var (h25, at25) = Momiji.Lot_(25); var g = Momiji.Numbers(at25.On(h25.X + .05f, 0, -.9f)); Add("gable", g.X, g.Y, 2, 3.4f, (m, fine, _) => Gable(m, fine), 13);
        (string Id, float S, float L, Vector2[] Way)[] fences = [("a", 45, -18, [new(51.6f, -13.6f), new(51.6f, -17.8f), new(36, -17.8f), new(36, -13.8f)]), ("b", 21, -18, [new(29.4f, -17.8f), new(13.6f, -17.8f), new(13.6f, -13.8f)]), ("c", 27, 17.5f, [new(22.8f, 13.4f), new(22.8f, 17.6f), new(31.4f, 17.6f)]), ("d", 44, 17.8f, [new(39.4f, 13.4f), new(39.4f, 17.8f), new(48.8f, 17.8f), new(48.8f, 14)]), ("e", 73, 11.4f, [new(63.8f, 12.3f), new(81.8f, 12.3f), new(81.8f, 7.0f)]), ("f", 70, -10, [new(65.6f, -9.9f), new(74.2f, -9.9f), new(74.2f, -5.0f)]), ("g", -22, -7.5f, [new(-15.4f, -6.6f), new(-22, -7.2f), new(-29.5f, -7.0f), new(-29.8f, 2)]), ("h", -22, 10.4f, [new(-15.6f, 9.4f), new(-22, 9.8f), new(-24.6f, 9.8f)])];
        foreach (var (id, s, l, way) in fences) Add("fence-" + id, s, l, 0, 9.5f, (m, _, at) => Fence(m, at, way), 26, 0b0011); return [.. all];
    });

    public static void Solids(Plan plan)
    {
        void Box(float s, float l, float quarters, float wide, float deep, float high) => Stand(s, l, quarters).Solid(plan, 0, 0, wide, deep, -.3f, high);
        void Line(float high, float thick, params Vector2[] way) { for (int i = 0; i + 1 < way.Length; i++) { var d = way[i + 1] - way[i]; int n = Math.Max(1, (int)(d.Length() / 2.6f)); for (int k = 0; k < n; k++) { var p = way[i] + d * ((k + .5f) / n); plan.Box(Momiji.On(p.X, p.Y, -.3f), new(d.Length() / n + .05f, high + .3f, thick), Momiji.Toward(1) - Atan2(d.Y, d.X), new(1, 1, 1, 0)); } } }
        Line(2.4f, .24f, new(59, -5.1f), new(58.9f, -9.4f), new(57.4f, -13.2f), new(53.8f, -15.6f)); Line(2.4f, .24f, new(59, 5.1f), new(58.8f, 9.6f), new(57.2f, 13.4f), new(53.6f, 15.8f));
        foreach (var w in (Vector2[][])[[new(51.6f, -13.6f), new(51.6f, -17.8f), new(36, -17.8f), new(36, -13.8f)], [new(29.4f, -17.8f), new(13.6f, -17.8f), new(13.6f, -13.8f)], [new(22.8f, 13.4f), new(22.8f, 17.6f), new(31.4f, 17.6f)], [new(39.4f, 13.4f), new(39.4f, 17.8f), new(48.8f, 17.8f), new(48.8f, 14)], [new(63.8f, 12.3f), new(81.8f, 12.3f), new(81.8f, 7.0f)], [new(65.6f, -9.9f), new(74.2f, -9.9f), new(74.2f, -5.0f)], [new(-15.4f, -6.6f), new(-22, -7.2f), new(-29.5f, -7.0f), new(-29.8f, 2)], [new(-15.6f, 9.4f), new(-22, 9.8f), new(-24.6f, 9.8f)]]) Line(1.05f, .14f, w);
        Box(66.0f, 5.4f, -.30f, 2.3f, .3f, 2.8f); Box(-27.5f, 13.5f, .1f, 4.4f, 5.6f, 5); Box(43.8f, -13.2f, 3, 2.7f, 1.6f, 2.2f); Box(29.4f, -13.4f, 3, 3.3f, 2.1f, 2.2f); Box(20.6f, -12.4f, 2.9f, 1.4f, 1.5f, 2.2f); Box(48.6f, 12.4f, 1, 3.1f, 2.0f, 2.2f); Box(31.6f, 13.2f, 1, 2.5f, 1.6f, 2.2f); Box(15.2f, 13.4f, 1, 1.4f, 1.5f, 2.2f); Box(72.5f, 14.4f, 2.8f, 3.3f, 2.2f, 2.2f); Box(-17.6f, -20.6f, .2f, 2.7f, 1.7f, 2.2f); Box(-19.6f, 19.6f, -.3f, 2.7f, 1.7f, 2.2f);
        // One can go into the hut of the watch, and under the roof at the gable only as far as the wood.
        var hut = Stand(57.0f, -7.6f, 0); hut.Solid(plan, 0, -.95f, 2.7f, .7f, -.3f, 2.2f); foreach (int s in (int[])[-1, 1]) hut.Solid(plan, s * 1.35f, 0, .14f, 1.9f, -.3f, 2.2f); hut.Solid(plan, -.35f, .15f, .4f, .4f, -.3f, .4f); var (h, at) = Momiji.Lot_(25); var g = Momiji.Numbers(at.On(h.X + .05f, 0, -.9f)); var gable = Stand(g.X, g.Y, 2); gable.Solid(plan, -.2f, .35f, 4.6f, .75f, -.3f, 1.2f); for (int i = 0; i < 4; i++) gable.Solid(plan, -2.5f + i * 5 / 3f, 1.25f, .14f, .14f, -.3f, 2.2f);
        foreach (var (s, l) in ((float, float)[])[(65.5f, 13.6f), (74.5f, -12.5f), (33.0f, -14.4f), (21.6f, 15.4f), (-26.0f, -8.6f), (-8.6f, 24.0f), (12.4f, -14.8f)]) Box(s, l, 0, .36f, .36f, 2.5f); foreach (var (s, l) in ((float, float)[])[(78, -9.5f), (81, -12.2f), (76.2f, 15.2f), (-28, 21)]) Box(s, l, 0, 1.6f, 1.6f, 2.5f);
    }

    public static void Draw(Canvas canvas)
    {
        if (Vector3.Distance(canvas.Eye, Momiji.On(20, 0)) > 260) return; foreach (var t in All.Value) { float far = Vector3.Distance(canvas.Eye, t.At.On(0, 1, 0)); if (far > t.Reach * 26 + 70) continue; t.House.Draw(canvas, t.At.Place); }
    }
}
