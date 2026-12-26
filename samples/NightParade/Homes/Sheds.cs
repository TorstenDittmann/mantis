using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>What one knows a small house by from the road.</summary>
internal enum Shape { Fruit, Sunken, Lean, Stilts, Cap, Slant, Low }

/// <summary>
/// The small houses at the edge of Momiji, for wood, straw and tools. Each has an outline of its own, so that one can say "at the one with the persimmons" and everybody knows where:
/// fruit that dries under deep eaves, a ridge that has given way, a tower with a low roof at its side, a room on stilts, a hut under a straw hat, and roofs that come down to the ground.
/// X runs along the front, Z out of it, Y up.
/// </summary>
internal static class Sheds
{
    private static float Roll(int k) => Maker.Dice(k, 2460);
    private static readonly Vector3 Trunk = new(.66f, .55f, .48f), Grey = new(1.30f, 1.20f, 1.12f);

    public static void Build(Maker m, Maker fine, Shape shape, int seed, float wide, float deep)
    {
        float x = wide / 2, z = deep / 2; int k = seed * 1000;
        switch (shape)
        {
            case Shape.Fruit: Fruit(m, x, z, k); break;
            case Shape.Sunken: Sunken(m, fine, x, z, k); break;
            case Shape.Lean: Lean(m, fine, x, z, k); break;
            case Shape.Stilts: Stilts(m, x, z, k); break;
            case Shape.Cap: Cap(m, x, z, k); break;
            case Shape.Slant: Slant(m, x, z, k); break;
            default: Low(m, x, z, k); break;
        }
    }

    // ---------------------------------------------------------------- what they are made of

    internal static void Post(Maker m, Vector3 foot, float high, int k, float thick = .115f, Vector3 lean = default)
    {
        m.Log(Looks.Pillar, foot - new Vector3(0, .1f, 0), foot + lean + new Vector3(0, high, 0), thick * (1 + .25f * Roll(k)), thick * .78f, new((Roll(k + 1) - .5f) * .16f, 0, (Roll(k + 2) - .5f) * .12f), Trunk * (.8f + .3f * Roll(k + 3)), .08f, 7);
        float r = .34f + .12f * Roll(k + 4); m.Stone(Looks.Field, foot + new Vector3(.02f, .04f, .02f), new(r, r * .6f, r * .85f), Roll(k + 5) * 6, .85f, new Vector3(.95f, .98f, 1.04f) * (.8f + .3f * Roll(k + 6)), 8);
    }
    internal static void Beam(Maker m, Vector3 a, Vector3 b, int k, float thick = .095f, float bow = .05f) => m.Log(Looks.Pillar, a, b, thick, thick * .84f, new(0, bow, 0), Trunk * (.72f + .3f * Roll(k)), .07f, 7);

    /// <summary>A wall of boards, and no two equal. From <paramref name="a"/> to <paramref name="b"/>, as high as <paramref name="top"/> says at each part of the way.</summary>
    internal static void Boards(Maker m, Vector3 a, Vector3 b, Vector3 out_, Func<float, float> top, int k, float dark = 1)
    {
        var way = b - a; float l = way.Length(); way /= l; for (float q = 0; q < l - .05f;)
        {
            k++; float w = (.20f + .24f * Roll(k)) * (m.Coarse ? 1.7f : 1); if (q + w > l - .14f) w = l - q; float t = (q + w / 2) / l, lean = .04f * (Roll(k + 100) - .5f); var foot = a + way * (q + w / 2) + out_ * (.022f * Roll(k + 200));
            m.Timber(Looks.Grime, foot - way * lean + new Vector3(0, .05f + .06f * Roll(k + 300), 0), foot + way * lean + new Vector3(0, top(t) - .02f, 0), w - .014f, .042f, way, Grey * ((.55f + .60f * Roll(k + 400)) * dark), .004f); q += w;
        }
    }

    /// <summary>A roof of planks as long as an arm span. <paramref name="at"/> takes a place along the ridge and one down the slope, both from 0 to 1.</summary>
    internal static void Planks(Maker m, Func<float, float, Vector3> at, Vector3 up, float wide, int rows, int k, int stones)
    {
        var along = Vector3.Normalize(at(1, .5f) - at(0, .5f)); if (m.Coarse) rows = Math.Max(1, rows / 2);
        m.Sheet(Looks.Reed, (u, v) => at(u, v) - up * .05f, 6, 4, -up, (u, v) => new(u * wide, v * 2), (_, _) => new(1.6f, 1.45f, 1.3f, 1));
        for (int row = 0; row < rows; row++) for (float q = 0; q < wide - .06f;)
        {
            k++; float w = (.28f + .34f * Roll(k)) * (m.Coarse ? 1.8f : 1); if (q + w > wide - .16f) w = wide - q; float u = (q + w / 2) / wide, a = Max(0, (row - .4f) / rows), b = (row + 1) / (float)rows + .10f * (Roll(k + 100) - .35f) / rows * 1.6f; bool fresh = Roll(k + 200) > .93f;
            var tone = fresh ? new(1.35f, 1.10f, .80f) : new Vector3(.88f, .84f, .82f) * (.54f + .62f * Roll(k + 300)); if (Roll(k + 400) > .8f) tone *= new Vector3(.78f, .92f, .66f);
            m.Timber(Looks.Cedar, at(u, a) + up * .015f, at(u + .02f * (Roll(k + 500) - .5f), b) + up * (.08f + .04f * Roll(k + 600)), w - .014f, row == rows - 1 ? .095f : .060f, along, tone, .0039f); q += w;
        }
        for (int i = 0; i < stones; i++) { float u = (i + .5f + .5f * (Roll(k + i + 700) - .5f)) / stones, r = .30f + .20f * Roll(k + i + 720); m.Stone(Looks.Field, at(u, .62f + .12f * Roll(k + i + 740)) + up * .17f, new(r * 1.3f, r * .72f, r), Roll(k + i + 760) * 6, .8f, new Vector3(.95f, .98f, 1.04f) * (.85f + .3f * Roll(k + i + 780)), 8); }
    }

    /// <summary>Straw as thick as an arm is long: a skin above, one below, and the cut edges between them.</summary>
    private static void Straw(Maker m, Func<float, float, Vector3> at, Vector3 up, float thick, int columns, int rows, int k, bool ends = true)
    {
        if (m.Coarse) { columns = Math.Max(4, columns / 2); rows = Math.Max(3, rows / 2); }
        Vector4 Tone(Vector3 p, float lit) { float wet = .5f + .5f * Maker.Wave(p.X * .8f + k, p.Y * .7f + p.Z * .5f, 2461), moss = Math.Clamp(1.8f * Maker.Wave(p.X * .9f + 7, p.Z * .8f + k, 2462) - .2f, 0, 1); return new(Vector3.Lerp(Vector3.Lerp(new(.94f, .86f, .80f), new(.70f, .66f, .74f), wet), new(.50f, .60f, .40f), moss * .75f) * lit, .8f); }
        float l = Vector3.Distance(at(0, .3f), at(1, .3f)), h = Vector3.Distance(at(.5f, 0), at(.5f, 1)); var down = new Vector3(0, -thick, 0);
        m.Sheet(Looks.Thatch, at, columns, rows, up, (u, v) => new(u * l, v * h), (u, v) => Tone(at(u, v), 1.05f - .15f * v)); m.Sheet(Looks.Thatch, (u, v) => at(u, v) + down * .8f, columns / 2, 2, -up, (u, v) => new(u * l, v * h), (_, _) => new(.42f, .36f, .30f, 1));
        m.Sheet(Looks.Ends, (u, v) => at(u, 1) + down * v - up * (.10f * v * v), columns, 2, up with { Y = 0 }, (u, v) => new(u * l, v * thick), (u, v) => new(new Vector3(.86f, .72f, .52f) * (1 - .45f * v), 1)); if (!ends) return;
        foreach (float e in (float[])[0, 1]) { var out_ = Vector3.Normalize(at(e, .5f) - at(1 - e, .5f)); m.Sheet(Looks.Ends, (u, v) => at(e, u) + down * v - out_ * (.08f * v), rows, 2, out_, (u, v) => new(u * h, v * thick), (_, v) => new(new Vector3(.86f, .72f, .52f) * (.95f - .4f * v), 1)); }
    }

    private static void Wood(Maker m, Vector3 at, float wide, float high) => Put(m, at, 0, q =>
    {
        // Split logs as thick as a thigh, cut ends to whoever comes for them.
        int k = (int)(wide * 100); for (float y = 0; y < high - .1f; y += .17f) for (float px = y / .17f % 2 < 1 ? 0 : .09f; px < wide - .1f; px += .20f) { k++; float r = .082f + .022f * Roll(k), out_ = .07f * Roll(k + 90); q.Log(Looks.Cedar, new(px + .09f, y + .09f, -.24f + out_), new(px + .09f + .03f * (Roll(k + 50) - .5f), y + .09f, .24f + out_), r, r * .95f, default, new Vector3(1.25f, .98f, .70f) * (.55f + .55f * Roll(k + 30)), 0, m.Coarse ? 4 : 5); }
        q.Flat(Looks.Dark, new(0, 0, -.2f), new(wide, 0, 0), new(0, high - .06f, 0), Vector3.UnitZ);
    });

    // ---------------------------------------------------------------- one after the other

    /// <summary>Under eaves as deep as a man is long hang the persimmons of the whole street, and from the road they are an orange curtain.</summary>
    private static void Fruit(Maker m, float x, float z, int k)
    {
        const float back = 1.75f, front = 2.72f, reach = 1.35f; float slope = (front - back) / (z * 2); float Top(float q) => back + (q + z) * slope; foreach (int s in (int[])[-1, 1]) { Post(m, new(s * x, 0, -z), back, k + s * 10 + 20); Post(m, new(s * x, 0, z), front - .1f, k + s * 10 + 40, .14f); Boards(m, new(s * x, 0, -z), new(s * x, 0, z), new(s, 0, 0), t => Top(-z + t * z * 2), k + s * 30 + 60); Beam(m, new(s * x, back + .02f, -z - .3f), new(s * x, Top(z + reach) - .42f, z + reach), k + s, .10f); Beam(m, new(s * x, 1.35f, z + .06f), new(s * x, Top(z + reach) - .48f, z + reach - .18f), k + s + 5, .085f, .12f); }
        Boards(m, new(-x, 0, -z), new(x, 0, -z), -Vector3.UnitZ, _ => back, k + 150); Boards(m, new(-x, 0, z), new(x, 0, z), Vector3.UnitZ, t => t < .56f ? 2.5f : .92f, k + 190, .9f); m.Flat(Looks.Dark, new(-x, 0, z - .05f), new(x * 2, 0, 0), new(0, front - .1f, 0), Vector3.UnitZ);
        Planks(m, (u, v) => new(float.Lerp(-x - .45f, x + .45f, u), Top(-z - .35f) + .16f + (front - Top(-z - .35f) + slope * .3f) * (1 - v) + .05f * Sin(u * 5) * v, float.Lerp(z + reach + .2f, -z - .35f, v)), Vector3.Normalize(new(0, 1, -.42f)), x * 2 + .9f, 3, k + 230, 4);
        float y = Top(z + reach) - .52f; for (int row = 0; row < 2; row++) { float pz = z + reach - .12f - row * .62f, py = y + .10f - row * .20f; m.Bamboo(Looks.Bamboo, new(-x - .2f, py, pz), new(x + .22f, py + .03f, pz), .032f, null, 6); int n = 7; for (int i = 0; i < n; i++) { int c = k + 300 + row * 40 + i; float px = float.Lerp(-x + .1f, x - .1f, (i + .3f * (Roll(c) - .5f) + row * .4f) / n); int many = 5 + (int)(4 * Roll(c + 90)); if (m.Coarse && row > 0) continue; m.Tube(Looks.Rope, [new(px, py, pz), new(px, py - many * .135f, pz)], _ => .008f, null, 3); for (int j = 0; j < many; j++) { float dry = Roll(c * 9 + j), r = .066f + .014f * Roll(c * 7 + j); m.Turned(Looks.Fruit, new(px + (j % 2 * 2 - 1) * .030f, py - .10f - j * .135f, pz + .03f * (Roll(c * 5 + j) - .5f)), [new(0, -r * .95f), new(r * .8f, -r * .6f), new(r, .1f * r), new(r * .5f, r * .75f), new(0, r * .7f)], Vector3.Lerp(new(.95f, .27f, .025f), new(.52f, .12f, .03f), dry * dry), m.Coarse ? 4 : 6); } } }
    }

    /// <summary>Straw whose ridge has given way in the middle, as the back of an old horse does.</summary>
    private static void Sunken(Maker m, Maker fine, float x, float z, int k)
    {
        const float eave = 1.62f; float end = x + .62f, run = z + .72f, high = 2.05f + x * .72f, sag = x * .44f; Vector3 lean = new(.10f, 0, .04f); foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) Post(m, new(s * x, 0, e * z), eave + .05f, k + s * 10 + e * 3 + 20, .13f, lean);
        foreach (int s in (int[])[-1, 1]) { Boards(m, new(s * x, 0, -z), new(s * x, 0, z), new(s, 0, 0), t => float.Lerp(eave, high - .35f, 1 - Abs(t * 2 - 1)), k + s * 30 + 60); Beam(m, new(-x - .4f, eave + .06f, s * z), new(x + .45f, eave + .10f, s * z), k + s, .11f, -.06f); } Boards(m, new(-x, 0, -z), new(x, 0, -z), -Vector3.UnitZ, _ => eave, k + 150); Boards(m, new(-x, 0, z), new(-x * .35f, 0, z), Vector3.UnitZ, _ => eave, k + 190); Boards(m, new(x * .72f, 0, z), new(x, 0, z), Vector3.UnitZ, _ => eave, k + 220); m.Flat(Looks.Dark, new(-x, 0, -.1f), new(x * 2, 0, 0), new(0, eave, 0), Vector3.UnitZ);
        float Ridge(float px) => high - sag * Exp(-Pow((px - .18f * x) / (x * .52f), 2)); foreach (int s in (int[])[-1, 1]) Straw(m, (u, v) => { float px = float.Lerp(-end, end, u), t = 1 - v, down = .16f * Maker.Wave(u * 3 + s, .5f, 2463) * v; return new Vector3(px + .10f * v * t, float.Lerp(eave + .20f - down, Ridge(px), t) + .20f * Sin(PI * t) * (1 - .6f * t), s * run * v); }, Vector3.Normalize(new(0, 1, s * .9f)), .34f, 16, 8, k + s);
        // The ridge: a roll of straw that sinks with it, and crossed sticks that ride on it.
        m.Tube(Looks.Thatch, [.. Enumerable.Range(0, 11).Select(i => { float px = float.Lerp(-end - .08f, end + .08f, i / 10f); return new Vector3(px, Ridge(px) + .06f, 0); })], t => .20f - .04f * Abs(t * 2 - 1), new Vector3(.72f, .74f, .56f), 8, null, 0, true); for (int i = 0; i < 4; i++) { float px = float.Lerp(-end + .3f, end - .3f, (i + .3f * Roll(k + i + 240)) / 3); var up = new Vector3(px, Ridge(px) + .06f, 0); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Pillar, up + new Vector3(.05f * s, -.42f, -s * .50f), up + new Vector3(-.03f * s, .46f, s * .22f), .062f, .046f, default, Trunk * .9f, .05f, 6); }
        for (int i = 0; i < 2; i++) Put(m, new(-.05f * x + i * .30f, i * .40f, z - .42f), .1f * i, Bale); Put(fine, new(x * .60f, 0, z + .12f), .3f, Hoe, -.12f);
    }

    /// <summary>A tower as wide as a door is high, and at its side a long low roof for whatever came later.</summary>
    private static void Lean(Maker m, Maker fine, float x, float z, int k)
    {
        float left = -x, right = x * .22f, mid = (left + right) / 2, half = (right - left) / 2; const float wall = 2.75f, ridge = 4.15f, low = 1.15f; foreach (int e in (int[])[-1, 1]) { Post(m, new(left, 0, e * z), wall, k + e * 5 + 20, .14f); Post(m, new(right, 0, e * z), wall, k + e * 5 + 40, .14f); Post(m, new(x + .30f, 0, e * z), low, k + e * 5 + 60, .10f); Boards(m, new(left, 0, e * z), new(right, 0, e * z), new(0, 0, e), t => float.Lerp(wall, ridge - .14f, 1 - Abs(t * 2 - 1)), k + e * 40 + 90); Beam(m, new(left - .5f, wall - .12f, e * (z + .06f)), new(right + .46f, wall - .06f, e * (z + .06f)), k + e, .11f); }
        Boards(m, new(left, 0, -z), new(left, 0, z), -Vector3.UnitX, _ => wall, k + 170); Boards(m, new(right, 0, -z), new(right, 0, z), Vector3.UnitX, _ => wall, k + 200); Boards(m, new(right, 0, -z), new(x + .30f, 0, -z), -Vector3.UnitZ, t => float.Lerp(2.1f, low, t), k + 230, .8f); m.Flat(Looks.Dark, new(right, 0, -z + .1f), new(x + .30f - right, 0, 0), new(0, low, 0), Vector3.UnitZ);
        foreach (int s in (int[])[-1, 1]) Planks(m, (u, v) => new(mid + s * (half + .46f) * v, ridge + .10f - (ridge - wall + .55f) * v + .04f * Sin(u * 6 + s), float.Lerp(-z - .5f, z + .62f, u)), Vector3.Normalize(new(s * 1.1f, 1, 0)), z * 2 + 1.12f, 3, k + 300 + s * 100, 0); Beam(m, new(mid, ridge + .20f, -z - .72f), new(mid, ridge + .26f, z + .86f), k + 6, .13f, -.07f);
        Planks(m, (u, v) => new(float.Lerp(right + .04f, x + .72f, v), float.Lerp(2.32f, low + .02f, v) - .07f * Sin(PI * v), float.Lerp(-z - .3f, z + .36f, u)), Vector3.Normalize(new(.75f, 1, 0)), z * 2 + .66f, 2, k + 600, 3);
        // A door of two boards, and above it the hatch for the straw with its beam and hook.
        m.Box(Looks.Rubbed, new(.86f, 1.75f, .06f), new Vector3(mid - .05f, .98f, z + .06f), new Vector3(.40f, .35f, .31f), .012f, 0); foreach (float y in (float[])[.55f, 1.45f]) m.Timber(Looks.Smoked, new(mid - .47f, y, z + .11f), new(mid + .37f, y + .02f, z + .11f), .12f, .04f, Vector3.UnitY, Trunk * 1.3f, .004f); m.Box(Looks.Dark, new(.62f, .66f, .03f), new Vector3(mid, 2.72f, z + .07f)); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(mid + s * .35f, 2.35f, z + .09f), new(mid + s * .34f, 3.10f, z + .09f), .09f, .06f, Vector3.UnitX, Trunk * 1.4f, .004f); Beam(m, new(mid, 3.32f, z - .3f), new(mid, 3.36f, z + .95f), k + 7, .08f, 0); m.Tube(Looks.Rope, [new(mid, 3.32f, z + .85f), new(mid + .02f, 2.30f, z + .87f)], _ => .018f, null, 4);
        for (int i = 0; i < 2; i++) Put(m, new(right + .55f + i * .5f, 0, i * .3f - .1f), .2f + i, Bale); Put(fine, new(right + .16f, 0, z + .08f), .3f, Hoe, -.08f);
    }

    /// <summary>A room for seed on four legs, out of the way of mice, below a hat of straw. One goes up a trunk with notches.</summary>
    private static void Stilts(Maker m, float x, float z, int k)
    {
        const float floor = 1.55f, wall = 2.72f, top = 4.35f; x -= .12f; foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) { Post(m, new(s * (x + .05f), 0, e * (z + .05f)), floor, k + s * 10 + e * 3 + 20, .15f, new(-s * .10f, 0, -e * .06f)); m.Turned(Looks.Cedar, new(s * (x - .04f), floor - .16f, e * z), [new(0, 0), new(.27f, .01f), new(.27f, .06f), new(0, .07f)], Trunk * 1.5f, 9); }
        foreach (int e in (int[])[-1, 1]) Beam(m, new(-x - .42f, floor, e * z), new(x + .45f, floor + .03f, e * z), k + e, .12f, 0); m.Box(Looks.Cedar, new(x * 2 + .5f, .09f, z * 2 + .5f), new Vector3(0, floor + .12f, 0), Trunk * 1.2f, .015f);
        void Side(Vector3 a, Vector3 b, Vector3 o, int c) => Boards(m, a + new Vector3(0, floor + .1f, 0), b + new Vector3(0, floor + .1f, 0), o, _ => wall - floor - .1f, k + c); Side(new(-x, 0, z), new(x, 0, z), Vector3.UnitZ, 60); Side(new(-x, 0, -z), new(x, 0, -z), -Vector3.UnitZ, 90); foreach (int s in (int[])[-1, 1]) Side(new(s * x, 0, -z), new(s * x, 0, z), new(s, 0, 0), 120 + s * 20); m.Box(Looks.Dark, new(.62f, .74f, .04f), new Vector3(.12f, floor + .56f, z + .05f)); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(.12f + s * .35f, floor + .16f, z + .08f), new(.12f + s * .35f, floor + .98f, z + .08f), .09f, .06f, Vector3.UnitX, Trunk * 1.4f, .004f);
        // Four slopes that meet in a short ridge.
        float ex = x + .70f, ez = z + .72f, r = x * .30f; Vector3 Bow(Vector3 p, float t) => p + new Vector3(0, .15f * Sin(PI * t), 0); foreach (int s in (int[])[-1, 1]) { Straw(m, (u, v) => Bow(new((u * 2 - 1) * float.Lerp(r, ex, v), float.Lerp(top, wall - .12f, v), s * float.Lerp(.02f, ez, v)), v), Vector3.Normalize(new(0, .7f, s)), .32f, 12, 6, k + s, false); Straw(m, (u, v) => Bow(new(s * float.Lerp(r, ex, v), float.Lerp(top, wall - .12f, v), (u * 2 - 1) * float.Lerp(.02f, ez, v)), v), Vector3.Normalize(new(s, .7f, 0)), .32f, 10, 6, k + s + 5, false); }
        m.Tube(Looks.Thatch, [new(-r - .22f, top + .02f, 0), new(0, top + .08f, 0), new(r + .24f, top + .05f, 0)], _ => .19f, new Vector3(.95f, .82f, .62f), 8, null, 0, true); foreach (int s in (int[])[-1, 1]) m.Lash(Looks.Rope, new(s * r * .7f, top + .06f, 0), Vector3.UnitX, .20f, .022f, 3, false);
        var foot = new Vector3(.30f, 0, z + 1.05f); var head = new Vector3(.14f, floor + .42f, z + .16f); m.Log(Looks.Pillar, foot, head, .10f, .085f, default, Trunk * 1.5f, .04f, 7); for (int i = 1; i < 6; i++) { var p = Vector3.Lerp(foot, head, i / 6.2f); m.Timber(Looks.Cedar, p + new Vector3(-.19f, .02f, .07f), p + new Vector3(.19f, .03f, .07f), .07f, .05f, Vector3.UnitZ, Trunk * 1.7f, .004f); } Wood(m, new(-x + .22f, 0, -.1f), x * 2 - .45f, 1.05f);
    }

    /// <summary>The smallest house of the town below the largest hat of straw.</summary>
    private static void Cap(Maker m, float x, float z, int k)
    {
        const float high = 1.98f; var lean = new Vector3(-.07f, 0, .03f); foreach (int s in (int[])[-1, 1]) { foreach (int e in (int[])[-1, 1]) Post(m, new(s * x, 0, e * z), high, k + s * 10 + e * 3 + 20, .10f, lean); Boards(m, new(s * x, 0, -z), new(s * x, 0, z), new(s, 0, 0), _ => high, k + s * 30 + 60); } Boards(m, new(-x, 0, -z), new(x, 0, -z), -Vector3.UnitZ, _ => high, k + 120); Boards(m, new(-x, 0, z), new(x, 0, z), Vector3.UnitZ, _ => high, k + 150); Door(m, z);
        float r = x + .72f; int n = m.Coarse ? 10 : 18; Vector3 At(float u, float v) { float a = u * Tau, w = r * (.05f + .95f * Pow(v, .82f)) * (1 + .05f * Maker.Wave(Cos(a) * 2 + k, Sin(a) * 2, 2464)); return new(Cos(a) * w + .30f * Pow(1 - v, 2) + lean.X, 3.62f - 1.86f * v + .10f * Sin(PI * v), Sin(a) * w - .12f * Pow(1 - v, 2)); }
        m.Sheet(Looks.Thatch, At, n, m.Coarse ? 4 : 7, Vector3.UnitY, (u, v) => new(u * r * 6, v * 2.3f), (u, v) => new(Vector3.Lerp(new(1.04f, .90f, .72f), new(.60f, .62f, .52f), .5f + .5f * Maker.Wave(u * 7, v * 2 + k, 2465)) * (1.05f - .15f * v), .8f)); m.Sheet(Looks.Ends, (u, v) => At(u, 1) * new Vector3(1 - .10f * v, 1, 1 - .10f * v) - new Vector3(0, .24f * v, 0), n, 1, Vector3.UnitY, (u, v) => new(u * r * 6, v * .24f), (_, v) => new(new Vector3(.86f, .72f, .52f) * (1 - .45f * v), 1), (u, v, g) => { float a = u * Tau; return new(Cos(a), 0, Sin(a)); }); m.Sheet(Looks.Thatch, (u, v) => At(u, v) * new Vector3(.92f, 1, .92f) - new Vector3(0, .24f, 0), n, 1, -Vector3.UnitY, (u, v) => new(u * r * 6, v * 2), (_, _) => new(.40f, .34f, .28f, 1));
        var tip = At(0, 0); m.Log(Looks.Thatch, tip - new Vector3(.02f, .22f, 0), tip + new Vector3(.20f, .40f, -.05f), .12f, .05f, new(-.05f, 0, 0), new Vector3(1.05f, .90f, .66f), .1f, 7); m.Lash(Looks.Rope, tip + new Vector3(.02f, .02f, 0), Vector3.Normalize(new(.25f, 1, 0)), .13f, .024f, 3, false);
    }
    private static void Door(Maker m, float z)
    {
        m.Box(Looks.Rubbed, new(.70f, 1.68f, .05f), new Vector3(.04f, .92f, z + .075f), new Vector3(.44f, .38f, .33f), .012f); foreach (float y in (float[])[.45f, 1.42f]) m.Timber(Looks.Smoked, new(-.31f, y, z + .12f), new(.39f, y + .02f, z + .12f), .10f, .035f, Vector3.UnitY, Trunk * 1.3f, .004f); m.Tube(Looks.Rope, [new(.30f, 1.02f, z + .11f), new(.33f, .90f, z + .16f), new(.31f, .80f, z + .11f)], _ => .014f, null, 4);
    }

    /// <summary>Narrow, tall in front and low behind, with a roof far too large for it.</summary>
    private static void Slant(Maker m, float x, float z, int k)
    {
        const float front = 2.75f, back = 1.62f; float Top(float t) => float.Lerp(back, front, t); foreach (int s in (int[])[-1, 1]) { Post(m, new(s * x, 0, z), front, k + s * 5 + 20, .11f, new(.05f, 0, 0)); Post(m, new(s * x, 0, -z), back, k + s * 5 + 40, .11f, new(.05f, 0, 0)); Boards(m, new(s * x, 0, -z), new(s * x, 0, z), new(s, 0, 0), Top, k + s * 30 + 60); } Boards(m, new(-x, 0, -z), new(x, 0, -z), -Vector3.UnitZ, _ => back, k + 120); Boards(m, new(-x, 0, z), new(x, 0, z), Vector3.UnitZ, _ => front, k + 150); Door(m, z);
        // The moon over the door is where the air goes.
        m.Turned(Looks.Dark, new(.04f, 2.20f, z + .055f), [new(0, .012f), new(.15f, .010f), new(.16f, 0)], null, 12, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); m.Turned(Looks.Grime, new(.10f, 2.24f, z + .064f), [new(0, .012f), new(.12f, .010f), new(.13f, 0)], Grey * .9f, 12, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
        Planks(m, (u, v) => new(float.Lerp(-x - .42f, x + .48f, u), float.Lerp(front + .52f, back - .20f, v) + .05f * u, float.Lerp(z + .85f, -z - .55f, v)), Vector3.Normalize(new(0, 1, -.62f)), x * 2 + .9f, 2, k + 200, 2);
    }

    /// <summary>A roof that begins above a man's head and ends in the grass. Moss has climbed up on it from there.</summary>
    private static void Low(Maker m, float x, float z, int k)
    {
        const float front = 2.42f; float lean = Roll(k + 8) > .5f ? .12f : -.12f; foreach (int s in (int[])[-1, 1]) { Post(m, new(s * x, 0, z - .1f), front - .1f, k + s * 5 + 20, .14f, new(lean, 0, 0)); Beam(m, new(s * (x + .02f) + lean * .3f, .42f, -z - .75f), new(s * (x + .02f) + lean, front + .02f, z + .28f), k + s, .11f, .08f); Boards(m, new(s * x, 0, -z - .4f), new(s * x, 0, z - .2f), new(s, 0, 0), t => float.Lerp(.75f, front - .28f, t), k + s * 30 + 60, .9f); } Beam(m, new(-x - .5f + lean, front, z - .06f), new(x + .54f + lean, front + .05f, z - .06f), k + 3, .12f, -.06f);
        m.Flat(Looks.Dark, new(-x, 0, -z + .2f), new(x * 2, 0, 0), new(0, 1.7f, 0), Vector3.UnitZ); Planks(m, (u, v) => new(float.Lerp(-x - .40f, x + .44f, u) + lean * (1 - v), float.Lerp(front + .46f, .22f, v) - .16f * Sin(PI * v), float.Lerp(z + .62f, -z - 1.15f, v)), Vector3.Normalize(new(0, 1, -.72f)), x * 2 + .84f, 4, k + 200, 4); Wood(m, new(-x + .14f, 0, z - .42f), x * 2 - .3f, 1.45f);
    }
}
