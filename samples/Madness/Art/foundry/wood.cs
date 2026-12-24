using System.Numerics;
using static System.MathF;
using static Noise;

static class WoodWorks
{
    public static readonly Recipe[] All = [new("pine", "wood.cs", 1.1f, .275f, 2048, m => Board(m, 52, 6.5f, new(0xa58a64, 0x6e4a2a, 0x8b867c), .62f, .45f, 3)), new("walnut", "wood.cs", .36f, .09f, 1024, m => Stock(m))];

    /// <summary>The colors of the soft wood, of the hard rings and of what sun and salt have bleached.</summary>
    private readonly record struct Tones(int Early, int Late, int Grey);

    /// <summary>A sawn board, its grain along the tile. Rings meet the cut at a flat angle, so they run in long flames, and they bend around knots. Weather takes the soft wood first.</summary>
    private static void Board(Matter m, int rings, float flames, Tones tones, float weather, float cracks, int seed)
    {
        float ratio = m.Recipe.Wide / m.Recipe.High; var knots = Enumerable.Range(0, weather > .5f ? 2 : 0).Select(i => (U: .22f + i * .47f, V: .3f + .45f * i, R: .008f + .006f * i)).ToArray();
        static float Wrap(float d) => d - Round(d);
        var phase = new Field(m.Size); var knot = new Field(m.Size); var core = new Field(m.Size);
        m.Each((u, v, at) =>
        {
            float bend = flames * (Wave(u, v, 1, 2, seed) + .35f * Wave(u, v, 2, 4, seed + 1) + .10f * Wave(u, v, 7, 9, seed + 2)) + 1.6f * Wave(u, v, 1, 13, seed + 4) + .16f * Wave(u, v, 26, 60, seed + 3), p = v * rings + bend, near = 0, inside = 0;
            foreach (var k in knots)
            {
                float du = Wrap(u - k.U) * ratio, dv = Wrap(v - k.V), d = Sqrt(du * du * .75f + dv * dv), way = d / (k.R * ratio); // tile heights
                float push = Exp(-way * way * .10f); p += push * MathF.CopySign(rings * k.R * ratio * 1.25f, dv) * (1 - Smooth(0, .5f, Abs(dv) < 1e-5f ? 0 : 0)); float me = 1 - Smooth(.82f, 1.02f, way + .10f * Wave(u, v, 24, 10, seed + 9)); if (me > inside) { inside = me; core.V[at] = Pow(way, .8f) * 6 + .45f * Wave(u, v, 60, 16, seed + 8); } near = Max(near, Exp(-Pow(Max(way - 1, 0) * 1.1f, 2)));
            }
            phase.V[at] = p; knot.V[at] = inside; m.Metal.V[at] = near;
        });
        var fine = m.Grow((u, v) => Fbm(u, v, 5, 260, 3, seed + 20, .6f)); var hair = m.Grow((u, v) => Fbm(u, v, 14, 640, 2, seed + 21, .7f)); var broad = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 2, 3, 5, seed + 22)).Even();
        var split = m.Grow((u, v) => { float run = v + .006f * Wave(u, v, 3, 6, seed + 30) + .0012f * Wave(u, v, 40, 30, seed + 31); float s = 0; for (int k = 0; k < 4; k++) { int lanes = 9 + k * 14; float lane = run * lanes + k * .37f; int id = (int)Floor(lane), w = (id % lanes + lanes) % lanes; float middle = .3f + .4f * Dice(w, k, seed + 33), start = Dice(w, k + 9, seed + 34), length = (.10f + .28f * Dice(w, k + 5, seed + 35)) / (1 + k * .5f); float along = Abs(Wrap(u - start)) / length; if (along < 1 && Dice(w, k + 3, seed + 36) < .62f) { float wide = (.0034f - k * .0007f) * Sqrt(1 - along * along) * (.6f + .5f * Wave(u, v, 60, 5, seed + 37)); s = Max(s, 1 - Smooth(wide * .35f, wide, Abs(lane - id - middle) / lanes)); } } return s; });
        Vector3 early = Matter.Hex(tones.Early), late = Matter.Hex(tones.Late), grey = Matter.Hex(tones.Grey), pitch = Matter.Hex(0x2a1a10); float depth = .00055f * weather + .00003f;
        m.Each((u, v, at) =>
        {
            float p = phase.V[at] - Floor(phase.V[at]), ring = (int)Floor(phase.V[at]), hard = Pow(Smooth(.18f, .92f, p), 1.6f) * (1 - Smooth(.93f, 1, p)); hard *= .45f + .7f * Dice((int)ring, 0, seed + 40); float k = knot.V[at], nearKnot = m.Metal.V[at];
            if (k > 0) { float q = core.V[at] - Floor(core.V[at]); hard = float.Lerp(hard, .25f + .75f * q * q, k); }
            float f = fine.V[at], h = hair.V[at], crack = split.V[at] * cracks * (1 - k), wear = weather * (.45f + .55f * broad.V[at]);
            m.Height.V[at] = depth * (hard * 1.1f + f * .55f * wear + h * .30f) + depth * k * 1.2f - crack * .0030f + .0005f * weather * Wave(u, v, 6, 3, seed + 41);
            var col = Vector3.Lerp(early, late, Math.Clamp(hard * .78f + nearKnot * .18f + f * .22f, 0, 1)); col = Vector3.Lerp(col, Vector3.Lerp(late * 1.05f, pitch, .75f * hard * hard + .25f * Smooth(.55f, 1, core.V[at] / 6)), k * .85f); col = Vector3.Lerp(col, grey * (.80f + .30f * (1 - hard) + .25f * h), wear * (1 - .55f * k)); col *= 1 + .22f * f + .16f * h; col = Vector3.Lerp(col, pitch * .35f, Math.Clamp(crack * 1.1f, 0, 1));
            m.Color[at] = Vector3.Max(col, new(.004f)); m.Rough.V[at] = Math.Clamp(float.Lerp(.42f, .84f, weather) - hard * .10f + f * .08f + crack * .2f, .2f, 1); m.Metal.V[at] = 0;
        });
    }

    /// <summary>The stock of a rifle: walnut cut along the grain, its pores filled with old oil, polished by hands and dented.</summary>
    private static void Stock(Matter m)
    {
        var figure = m.Grow((u, v) => { float p = v * 5 + 1.9f * Wave(u, v, 1, 2, 1) + .9f * Wave(u, v, 2, 5, 2) + .16f * Wave(u, v, 7, 19, 3), q = p - Floor(p); int id = ((int)Floor(p) % 5 + 5) % 5; return float.Lerp(.5f, Pow(q, 1.5f + Dice(id, 1, 4)) * (1 - Smooth(.86f, 1, q)) * 1.2f, .35f + .65f * Dice(id, 0, 4)); }); var streak = m.Grow((u, v) => Fbm(u + .02f * Wave(u, v, 2, 4, 5), v + .016f * Wave(u, v, 2, 3, 6), 2, 90, 4, 7, .62f));
        var pores = m.Grow((u, v) => { float b = v + .016f * Wave(u, v, 2, 3, 6); float x = Wave(u, b, 34, 420, 8), y = Wave(u, b, 58, 640, 9); return Max(Smooth(.44f, .72f, x), .7f * Smooth(.46f, .74f, y)); }); var dent = m.Grow((u, v) => Scratches(u, v, 7, 21, .03f, .5f, 0, 1, 4)); var shine = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 12, 4, 4, 22));
        Vector3 warm = Matter.Hex(0x5b3b24), dark = Matter.Hex(0x2f1a0e), red = Matter.Hex(0x66391f);
        m.Each((u, v, at) =>
        {
            float f = figure.V[at], s = streak.V[at], p = pores.V[at], d = dent.V[at]; m.Height.V[at] = -p * .00004f + s * .000012f - d * .00006f; var col = Vector3.Lerp(warm, dark, Math.Clamp(.18f + f * .42f + s * .85f, 0, .92f)); col = Vector3.Lerp(col, red, .35f * (1 - f)); col = Vector3.Lerp(col, dark * .3f, p * .8f); col = Vector3.Lerp(col, warm * 1.5f, d * .25f);
            m.Color[at] = col; m.Rough.V[at] = Math.Clamp(.34f + .14f * shine.V[at] + .30f * p + .25f * d, .1f, 1);
        });
    }
}
