using System.Numerics;
using static System.MathF;
using static Noise;

static class WoodWorks
{
    public static readonly Recipe[] All =
    [
        new("cedar", "wood.cs", 1.8f, .45f, 1024, m => Board(m, 66, 7.5f, new(0x8a6846, 0x4a3120, 0x847a6a), .74f, .62f, 3)),
        new("hinoki", "wood.cs", 1.8f, .45f, 1024, m => Board(m, 84, 6, new(0xc39c6c, 0x94633a, 0xa98d69), .16f, .10f, 60)),
        new("smoked", "wood.cs", 1.8f, .45f, 1024, m => Smoke(m, 5)), new("floor", "wood.cs", 1.8f, .45f, 1024, m => Trodden(m, 9)),
        new("bamboo", "wood.cs", .5f, .125f, 1024, Bamboo),
    ];

    /// <summary>The colors of the soft wood, of the hard rings and of what sun and salt have bleached.</summary>
    private readonly record struct Tones(int Early, int Late, int Grey);

    /// <summary>A sawn board, its grain along the tile. Rings meet the cut at a flat angle, so they run in long flames, and they bend around knots. Weather takes the soft wood first.</summary>
    private static void Board(Matter m, int rings, float flames, Tones tones, float weather, float cracks, int seed)
    {
        float ratio = m.Recipe.Wide / m.Recipe.High; var knots = Enumerable.Range(0, 2).Select(i => (U: .22f + i * .47f + .1f * Dice(i, 2, seed), V: .3f + .45f * i, R: .005f + .004f * i)).ToArray();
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


    /// <summary>A beam under a thatched roof: hewn with an adze in shallow bowls, then smoked by a hearth for a hundred years until it is black and shines where the tar has run together.</summary>
    private static void Smoke(Matter m, int seed)
    {
        Board(m, 46, 6, new(0x5a3823, 0x2f1b10, 0x4a3324), .30f, .7f, seed); float ratio = m.Recipe.Wide / m.Recipe.High;
        var bowl = m.Grow((u, v) => { var c = Cells(u + .006f * Wave(u, v, 9, 5, seed + 60), v + .03f * Wave(u, v, 7, 4, seed + 61), 20, 5, seed + 62, .8f); return c.Near * c.Near; }).Blur(14, 14);
        var tar = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 3, 6, seed + 63, .6f)).Even(); var drip = m.Grow((u, v) => Fbm(u, v, 40, 14, 4, seed + 64, .6f));
        m.Each((u, v, at) => m.Height.V[at] += bowl.V[at] * .0060f); var low = m.Hollow(.02f); var crest = m.Crest(.012f);
        Vector3 soot = Matter.Hex(0x0d0907), warm = Matter.Hex(0x6b4024);
        m.Each((u, v, at) =>
        {
            float t = Smooth(.25f, .85f, tar.V[at] + .25f * drip.V[at]), e = Smooth(.15f, .8f, crest.V[at]); var col = m.Color[at] * .62f; col = Vector3.Lerp(col, soot, Math.Clamp(.25f + t * .45f + low.V[at] * .4f, 0, .92f)); col = Vector3.Lerp(col, warm * .55f, e * .35f * (1 - t));
            m.Color[at] = Vector3.Max(col, new(.004f)); m.Rough.V[at] = Math.Clamp(.60f - .27f * t - .08f * e + .10f * drip.V[at] + .2f * low.V[at], .2f, 1);
        });
    }

    /// <summary>Floor boards beside a hearth: dark from smoke, polished by socks and a damp cloth every morning. The hard rings stand out as low ribs.</summary>
    private static void Trodden(Matter m, int seed)
    {
        Board(m, 72, 7, new(0x7a5232, 0x452a18, 0x6b4c33), .22f, .22f, seed); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 3, 6, seed + 70, .58f)).Even(); var scratch = m.Grow((u, v) => Scratches(u, v, 6, seed + 71, .010f, .5f, 0, .5f, 4)); var spot = m.Grow((u, v) => { var c = Cells(u, v, 36, 9, seed + 72); return Of(c.Id, 1) > .86f ? Smooth(.05f + .22f * Of(c.Id, 2), 0, c.Near) : 0; });
        m.Each((u, v, at) =>
        {
            float c = cloud.V[at], s = scratch.V[at]; m.Height.V[at] = m.Height.V[at] * .55f - s * .00010f - spot.V[at] * .00012f; var col = m.Color[at] * (.60f + .32f * c); col = Vector3.Lerp(col, col * 1.7f + new Vector3(.01f), s * .35f); col *= 1 - .45f * spot.V[at];
            m.Color[at] = Vector3.Max(col, new(.004f)); m.Rough.V[at] = Math.Clamp(.27f + .20f * (1 - c) + .22f * s + .12f * spot.V[at] + (m.Rough.V[at] - .7f) * .3f, .16f, 1);
        });
    }

    /// <summary>The skin of old bamboo, its length along u: fine fibres under wax, brown from smoke, with mottles. The knots belong to the shape.</summary>
    private static void Bamboo(Matter m)
    {
        var fibre = m.Grow((u, v) => Fbm(u, v, 3, 130, 4, 1, .65f)); var mottle = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 9, 4, 6, 2, .62f)).Even(); var speck = m.Grow((u, v) => { var c = Cells(u, v, 90, 26, 3); return Of(c.Id, 1) > .8f ? Smooth(.35f, .05f, c.Near) * Of(c.Id, 2) : 0; }); var split = m.Grow((u, v) => { float l = v * 9 + .3f * Wave(u, v, 2, 2, 4); int i = (int)Floor(l); return Dice((i % 9 + 9) % 9, 0, 5) > .86f ? (1 - Smooth(.008f, .02f, Abs(l - i - .5f))) * Smooth(0, .3f, Wave(u, v, 3, 9, 6)) : 0; });
        Vector3 straw = Matter.Hex(0xb08f54), brown = Matter.Hex(0x6d4722), dark = Matter.Hex(0x2a190d);
        m.Each((u, v, at) => { float q = mottle.V[at], f = fibre.V[at]; m.Height.V[at] = f * .00005f - split.V[at] * .0009f - speck.V[at] * .00004f; var col = Vector3.Lerp(straw, brown, Smooth(.15f, 1.3f, q) * .75f); col *= 1 + .30f * f; col = Vector3.Lerp(col, dark, Math.Clamp(speck.V[at] * .6f + split.V[at], 0, 1)); m.Color[at] = Vector3.Max(col, new(.004f)); m.Rough.V[at] = Math.Clamp(.34f + .16f * q + .1f * f + .4f * split.V[at], .15f, 1); });
    }
}
