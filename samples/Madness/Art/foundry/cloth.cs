using System.Numerics;
using static System.MathF;
using static Noise;

static class ClothWorks
{
    public static readonly Recipe[] All =
    [
        new("canvas", "cloth.cs", .16f, .16f, 2048, m => Weave(m, new(168, 0xb9ab8c, 0xcbc1a8, 0x6b5a41, .52f, 1, 1, .16f, .075f, .93f, 1))),
        new("gabardine", "cloth.cs", .07f, .07f, 2048, m => Weave(m, new(180, 0x6f6a52, 0x7d775d, 0x37321f, .40f, 2, 1, .04f, .05f, .82f, 2))),
        new("blanket", "cloth.cs", .22f, .22f, 2048, Blanket), new("knit", "cloth.cs", .20f, .20f, 2048, Knit), new("rope", "cloth.cs", .12f, .06f, 1024, Rope),
    ];

    /// <summary>Threads across the tile, the colours of a clean thread, a bleached one and dirt, how deep, over and under how many, how lumpy the threads are, how fuzzy, how rough.</summary>
    private readonly record struct Yarn(int Count, int Clean, int Pale, int Dirt, float Deep, int Over, int Under, float Slub, float Fuzz, float Rough, int Seed);

    /// <summary>Two sets of threads that go over and under each other. One over, one under makes tent duck, two over makes the steep lines of a windproof smock.</summary>
    private static void Weave(Matter m, Yarn yarn)
    {
        int N = yarn.Count, s = yarn.Seed * 100, round = yarn.Over + yarn.Under; float pitch = m.Recipe.Wide / N; bool plain = round == 2;
        // Threads wander a little, and swell and thin along their way.
        m.Each((u, v, at) =>
        {
            float U = u * N + Wave(u, v, 5, 7, s + 1) * .9f + Wave(u, v, 31, 23, s + 2) * .16f, W = v * N + Wave(u, v, 7, 5, s + 3) * .9f + Wave(u, v, 21, 37, s + 4) * .16f;
            int i = (int)Floor(U), j = (int)Floor(W), wi = (i % N + N) % N, wj = (j % N + N) % N; float x = U - i - .5f, y = W - j - .5f;
            float Thick(int thread, float along, int seed) => .47f + .055f * (Dice(thread, 0, seed) - .5f) * 2 + .05f * Wave(along, (thread + .5f) / N, 14, N, seed + 1) + yarn.Slub * Smooth(.62f, .8f, Wave(along, (thread + .5f) / N, 9, N, seed + 2));
            float tw = Thick(wi, v, s + 11), tf = Thick(wj, u, s + 21), rise, fall;
            if (plain) { float turn = (wi + wj & 1) == 0 ? 1 : -1; rise = Cos(PI * y) * turn; fall = -Cos(PI * x) * turn; }
            else { bool Up(int a, int b) => ((a + b) % round + round) % round < yarn.Over; float Lift(bool me, bool before, bool after, float t) { float a = me ? 1 : -1, n = t < 0 ? before ? 1 : -1 : after ? 1 : -1; return a == n ? a : a * Cos(PI * Max(Abs(t), 0)); } rise = Lift(Up(wi, wj), Up(wi, wj - 1), Up(wi, wj + 1), y); fall = -Lift(Up(wi, wj), Up(wi - 1, wj), Up(wi + 1, wj), x); tw *= 1.12f; tf *= .9f; }
            float warp = Abs(x) < tw ? rise * .30f + .46f * Sqrt(1 - x * x / (tw * tw)) : -1, weft = Abs(y) < tf ? fall * .30f + .46f * Sqrt(1 - y * y / (tf * tf)) : -1;
            bool up = warp > weft; float h = Max(Max(warp, weft), -.35f);
            // Each thread is twisted from fibres.
            float run = up ? W : U, across = up ? x : y; float twist = Sin(Tau * (across * 1.5f + run * 1.15f) + 4 * Wave(u, v, 60, 60, s + 5)), fibre = up ? Fbm(u, v, 900, 160, 2, s + 6) : Fbm(u, v, 160, 900, 2, s + 7); if (h > -.3f) h += twist * .035f + fibre * yarn.Fuzz;
            m.Height.V[at] = h * pitch * yarn.Deep; m.Metal.V[at] = up ? Dice(wi, 3, s + 31) : Dice(wj, 5, s + 32); m.Rough.V[at] = Smooth(-.25f, .45f, h);
        });
        // The large stains come from the shader, because here they would repeat.
        Vector3 clean = Matter.Hex(yarn.Clean), pale = Matter.Hex(yarn.Pale), dirt = Matter.Hex(yarn.Dirt);
        m.Each((u, v, at) =>
        {
            float own = m.Metal.V[at], gap = m.Rough.V[at], c = .5f + .5f * Fbm(u, v, 7, 5, s + 41, .6f); var col = Vector3.Lerp(clean, pale, own * .8f + .2f * (1 - c));
            float dark = Math.Clamp((1 - gap) * .75f + .16f * Smooth(.45f, .8f, c) + .08f * Fbm(u, v, 40, 3, s + 45), 0, 1); col = Vector3.Lerp(col, dirt * (.35f + .65f * gap), dark); col *= 1 + .10f * Fbm(u, v, 300, 2, s + 46);
            m.Color[at] = col; m.Rough.V[at] = Math.Clamp(yarn.Rough - .05f * own + .03f * c, 0, 1); m.Metal.V[at] = 0;
        });
    }

    /// <summary>An army blanket: thick yarn in a twill, felted by years of use until the hairs lie over the weave, with little balls of wool.</summary>
    private static void Blanket(Matter m)
    {
        const int N = 84; float pitch = m.Recipe.Wide / N;
        var weave = m.Grow((u, v) => { float U = u * N + .5f * Wave(u, v, 9, 9, 1), W = v * N + .5f * Wave(u, v, 9, 9, 2); int i = (int)Floor(U), j = (int)Floor(W); float x = U - i - .5f, y = W - j - .5f; bool up = ((i + j) % 4 + 4) % 4 < 2; float t = up ? x : y; return (up ? .62f : .40f) * Sqrt(Max(0, 1 - t * t * 3.2f)); }).Blur(3);
        Field Hair(int seed, float chance, int reach) { var angle = m.Grow((u, v) => Tau * (Dice((int)(u * 90), (int)(v * 90), seed) * .25f + Fbm(u, v, 34, 3, seed + 1) * 1.1f)).Blur(3); return m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), seed + 5) > chance ? 1 : 0).Comb(angle, reach); }
        Field one = Hair(20, .9f, 20), two = Hair(30, .95f, 26), three = Hair(40, .97f, 40); var hairs = new Field(m.Size); m.Each((u, v, at) => hairs.V[at] = Max(one.V[at] * 1.4f, Max(two.V[at] * 2.2f, three.V[at] * 3))); hairs = hairs.Even(); var over = three.Even();
        var pill = m.Grow((u, v) => { var c = Cells(u + .003f * Wave(u, v, 90, 90, 3), v + .003f * Wave(u, v, 90, 90, 4), 26, 26, 9); return Of(c.Id, 2) > .80f ? Smooth(.17f + .1f * Of(c.Id, 3), .02f, c.Near) : 0; });
        m.Each((u, v, at) => m.Height.V[at] = (weave.V[at] * .9f + hairs.V[at] * .26f + over.V[at] * .10f + pill.V[at] * (.5f + .2f * hairs.V[at])) * pitch * .42f);
        Vector3 wool = Matter.Hex(0x5f594e), light = Matter.Hex(0x978d7b), dark = Matter.Hex(0x2f2b26);
        m.Each((u, v, at) =>
        {
            float h = hairs.V[at], o = over.V[at], low = 1 - Math.Clamp(weave.V[at] * 1.5f + h * .4f, 0, 1); var col = Vector3.Lerp(wool, light, Math.Clamp(o * .55f + h * .22f + pill.V[at] * .25f, 0, 1)); col = Vector3.Lerp(col, dark, low * .75f); float fleck = Dice((int)(u * m.Size / 2), (int)(v * m.Size / 2), 12); if (fleck > .985f) col *= 1.35f; else if (fleck < .02f) col *= .6f;
            m.Color[at] = col * (1 + .10f * Fbm(u, v, 11, 3, 13)); m.Rough.V[at] = .97f;
        });
    }

    /// <summary>The front of a hand-knitted jersey: columns of V, each from two legs of a soft yarn of three plies.</summary>
    private static void Knit(Matter m)
    {
        const int Columns = 40, Rows = 54; var tone = new Field(m.Size); var ply = new Field(m.Size); var way = new Field(m.Size);
        m.Each((u, v, at) =>
        {
            float X = u * Columns + .10f * Wave(u, v, 8, 11, 1) + .05f * Wave(u, v, 40, 54, 2), Y = v * Rows + .16f * Wave(u, v, 9, 8, 3) + .07f * Wave(u, v, 40, 54, 4); int c = (int)Floor(X), wc = (c % Columns + Columns) % Columns; float x = X - c - .5f, out_ = Abs(x) * 2; int side = x < 0 ? 0 : 1;
            // A leg starts deep in the middle of the column, climbs outward over the row above and dives at the edge.
            float s = Y + out_ * .86f - .12f * out_ * out_, k = Floor(s), t = s - k - .5f; int row = ((int)k % Rows + Rows) % Rows; float swell = .50f + .05f * (Dice(wc * 2 + side, row, 5) - .5f), across = t / swell, dome = Abs(across) < 1 ? Sqrt(1 - across * across) : 0, ends = Smooth(-.06f, .30f, out_) * (1 - Smooth(.70f, 1.04f, out_)); dome *= .25f + .75f * Sqrt(ends);
            float strand = across * 1.1f + out_ * 1.5f + Dice(wc * 2 + side, row, 7), three = Abs((strand - Floor(strand)) * 2 - 1); m.Height.V[at] = dome + .13f * Sqrt(three) * dome; ply.V[at] = three; tone.V[at] = Dice(wc * 2 + side, row, 6); way.V[at] = (side == 0 ? 1 : -1) * .62f + 1.1f * Fbm(u, v, 60, 2, 7);
        });
        var fuzz = m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), 8) > .94f ? 1 : 0).Comb(way, 16).Even(); var halo = m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), 9) > .994f ? 1 : 0).Comb(m.Grow((u, v) => 5 * Fbm(u, v, 24, 3, 10)), 38).Even();
        float deep = m.Recipe.Wide / Columns * .34f; Vector3 wool = Matter.Hex(0x7d776b), light = Matter.Hex(0xaaa392), dark = Matter.Hex(0x1f1c19);
        m.Each((u, v, at) =>
        {
            float h = m.Height.V[at], f = fuzz.V[at], o = halo.V[at]; m.Height.V[at] = (h + f * .09f + o * .10f) * deep; var col = Vector3.Lerp(wool, light, Math.Clamp(f * .35f + o * .4f + tone.V[at] * .18f, 0, 1)); col = Vector3.Lerp(dark, col, Smooth(.05f, .75f, h) * (.86f + .14f * ply.V[at]));
            m.Color[at] = col * (1 + .08f * Fbm(u, v, 9, 3, 13)); m.Rough.V[at] = .95f;
        });
    }

    /// <summary>Hemp rope of three strands. The tile goes once around it, and its length runs along u.</summary>
    private static void Rope(Matter m)
    {
        var angle = m.Grow((u, v) => { float p = (v + u * 2) * 3; float x = p - Floor(p) - .5f; return -.30f + x * .5f + .13f * Fbm(u, v, 20, 3, 4); }); var hemp = m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), 3) > .8f ? 1 : 0).Comb(angle, 40).Even(); var loose = m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), 5) > .993f ? 1 : 0).Comb(m.Grow((u, v) => 1.6f * Fbm(u, v, 9, 3, 6)), 46).Even();
        m.Each((u, v, at) =>
        {
            float p = (v + u * 2 + .008f * Wave(u, v, 8, 6, 1)) * 3; float x = p - Floor(p) - .5f, dome = Sqrt(Max(0, 1 - x * x * 3.6f)), yarn = Abs(((x * 5 + u * 26) % 1 + 1) % 1 * 2 - 1); float h = dome * .0052f + yarn * .0007f * dome + hemp.V[at] * .0006f + loose.V[at] * .0009f; m.Height.V[at] = h;
            var col = Vector3.Lerp(Matter.Hex(0x7d6743), Matter.Hex(0xb79f73), Math.Clamp(hemp.V[at] * .6f + loose.V[at] * .6f, 0, 1)); col = Vector3.Lerp(Matter.Hex(0x2a2015), col, Smooth(.05f, .65f, dome * (.72f + .28f * yarn))); m.Color[at] = col * (1 + .15f * Fbm(u, v, 6, 3, 9)); m.Rough.V[at] = .92f;
        });
    }
}
