using System.Numerics;
using static System.MathF;
using static Noise;

static class StoneWorks
{
    public static readonly Recipe[] All = [new("slate", "stone.cs", 2.4f, 2.4f, 2048, Slate), new("sandstone", "stone.cs", 1.8f, 1.8f, 2048, Sandstone), new("polished", "stone.cs", 3.2f, 3.2f, 2048, Polished)];

    /// <summary>A crack that wanders through the whole tile: where a wide noise crosses zero, open only here and there.</summary>
    private static float Crack(float u, float v, int f, float wide, int seed) { float w = Wave(u + .02f * Fbm(u, v, 9, 4, seed + 1), v + .02f * Fbm(u, v, 9, 4, seed + 2), f, f, seed); return (1 - Smooth(wide * .25f, wide, Abs(w))) * Smooth(-.05f, .35f, Wave(u, v, f + 1, f + 1, seed + 5)); }

    /// <summary>Black slate of the mountains, seen from the side: beds upon beds, each split into sheets and broken across, so that blocks stand out and others are gone. The beds run along u.</summary>
    private static void Slate(Matter m)
    {
        const int Beds = 13; var tone = new Field(m.Size); var gap = new Field(m.Size);
        // One level of beds: each has its own height, and joints that run a little askew cut it into blocks.
        (float Out, float Edge, float Tone) Level(float u, float v, int beds, float blocks, int seed, float ragged)
        {
            float w = v + .5f / beds * Wave(u, v, 2, 3, seed) + ragged / beds * Fbm(u, v, beds * 2, beds * 3, 3, seed + 1, .6f), p = w * beds; int k = (int)Floor(p); float f = p - k; int wk = (k % beds + beds) % beds; float cut = .5f * Dice(wk, 1, seed + 2);
            if (f < cut * .5f && Dice(wk, 2, seed + 2) > .4f) { f /= cut * .5f; wk += beds; } // some beds have a thin one on top
            int n = Math.Max(2, (int)(blocks * (.5f + Dice(wk, 3, seed + 2)))); float x = (u + ragged * .35f / n * Fbm(u, v, 9, 40, 3, seed + 3, .6f) + (Dice(wk, 4, seed + 2) - .5f) * .6f * f / n) * n + Dice(wk, 5, seed + 2); int b = (int)Floor(x); float g = x - b; float slide = Dice(((b % n) + n) % n, wk, seed + 4), next = Dice(((b + 1) % n + n) % n, wk, seed + 4);
            if (slide > .72f && g > .4f + .3f * next) slide *= .55f; float edge = Min(Min(f, 1 - f) / beds, Min(g, 1 - g) / n); return (slide, edge, Dice(((b % n) + n) % n, wk, seed + 5));
        }
        m.Each((u, v, at) =>
        {
            float a = u + .012f * Fbm(u, v, 6, 5, 1), b = v + .10f * Wave(u, v, 1, 1, 2) * .35f; var big = Level(a, b, Beds, 3.4f, 10, .18f); var small = Level(a, b, Beds * 4, 8, 20, .34f); var sheet = Level(a, b, Beds * 13, 11, 30, .42f); float strong = Smooth(.2f, .75f, big.Tone);
            m.Height.V[at] = big.Out * .115f + small.Out * .030f * (.35f + .65f * strong) + sheet.Out * .0042f * (.25f + .75f * strong) - .008f * (1 - Smooth(0, .0030f, big.Edge)); tone.V[at] = big.Tone * .45f + small.Tone * .35f + sheet.Tone * .2f; gap.V[at] = 1 - Smooth(0, .0035f, Min(big.Edge, small.Edge * 1.6f));
        });
        var soft = m.Height.Blur(2); var chip = m.Grow((u, v) => .6f * Facets(u + .006f * Fbm(u, v, 30, 3, 8), v, 24, 60, 9, 1.4f) + .4f * Facets(u, v, 70, 150, 10, 1.5f)); var grain = m.Grow((u, v) => Fbm(u, v, 160, 420, 2, 11, .7f)); var fine = m.Grow((u, v) => Fbm(u, v, 14, 34, 6, 12, .6f));
        m.Each((u, v, at) => m.Height.V[at] = soft.V[at] + chip.V[at] * .006f + fine.V[at] * .006f + grain.V[at] * .0007f);
        var low = m.Hollow(.05f); var tiny = m.Hollow(.010f); var edge = m.Crest(.008f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 4, 6, 40, .55f)).Even();
        Vector3 blue = Matter.Hex(0x3a3d40), brown = Matter.Hex(0x48423a), pale = Matter.Hex(0x86857f), rust = Matter.Hex(0x67492f), dark = Matter.Hex(0x101112);
        m.Each((u, v, at) =>
        {
            float c = cloud.V[at], e = Smooth(.2f, .9f, edge.V[at]), d = low.V[at], t = tiny.V[at], own = tone.V[at]; var col = Vector3.Lerp(blue, brown, Smooth(.45f, .9f, c * .6f + own * .5f)); col *= .62f + .72f * own + .26f * fine.V[at] + .14f * grain.V[at];
            col = Vector3.Lerp(col, dark, Math.Clamp(d * .45f + t * .55f + gap.V[at] * .22f, 0, .94f)); col = Vector3.Lerp(col, pale, e * (.22f + .22f * grain.V[at])); col = Vector3.Lerp(col, rust, Smooth(.72f, .95f, c) * Smooth(.55f, .9f, own) * .45f);
            m.Color[at] = Vector3.Max(col, new(.006f)); m.Rough.V[at] = Math.Clamp(.62f + .14f * fine.V[at] + .14f * e + .14f * d - .10f * own, .35f, 1);
        });
    }

    /// <summary>The blocks of the city: a dark, fine sandstone, dressed once, then eaten by a quarter of a million winters. Grains stand out, softer beds lie back, and wind has drilled holes.</summary>
    private static void Sandstone(Matter m)
    {
        var bed = m.Grow((u, v) => { float p = v * 22 + 1.6f * Wave(u, v, 1, 2, 1) + .7f * Fbm(u, v, 3, 5, 2), q = p * 4; float At(float x, int n, int seed) { int k = (int)Floor(x); return float.Lerp(Dice((k % n + n) % n, 0, seed), Dice(((k + 1) % n + n) % n, 0, seed), Smooth(.35f, 1, x - k)); } return .5f * At(p, 22, 3) + .5f * At(q, 88, 4); });
        var wide = m.Grow((u, v) => .6f * Facets(u + .03f * Fbm(u, v, 6, 4, 4), v + .03f * Fbm(u, v, 6, 4, 5), 4, 4, 6, 1.1f, .4f) + .5f * Fbm(u, v, 5, 7, 7, .56f)); var pits = m.Grow((u, v) => { float a = u + .006f * Fbm(u, v, 24, 3, 8), b = v + .006f * Fbm(u, v, 24, 3, 9); var c = Cells(a, b, 46, 60, 10); var s = Cells(a, b, 120, 140, 11); float where = Smooth(.05f, .45f, Fbm(u, v, 4, 4, 12)); return where * (Of(c.Id, 1) > .55f ? Smooth(.42f, .10f, c.Near) * (.5f + .5f * Of(c.Id, 2)) : 0) + .35f * (Of(s.Id, 1) > .7f ? Smooth(.4f, .1f, s.Near) : 0); });
        var grains = m.Grow((u, v) => { var c = Cells(u, v, 520, 520, 13); return (.45f - c.Near) * 1.4f + .4f * Of(c.Id, 1); }); var tool = m.Grow((u, v) => { float a = u + .012f * Wave(u, v, 5, 5, 14); float p = (a * 1 + v) * 58; float f = Abs(p - Floor(p) - .5f) * 2; return f * Smooth(.12f, .5f, Fbm(u, v, 3, 3, 15)); }); var crack = m.Grow((u, v) => .8f * Crack(u, v, 4, .012f, 50));
        m.Each((u, v, at) => m.Height.V[at] = wide.V[at] * .020f + bed.V[at] * .0045f * (.4f + .6f * Smooth(-.2f, .3f, wide.V[at] - .2f)) - pits.V[at] * .0085f + grains.V[at] * .00055f + tool.V[at] * .0016f - crack.V[at] * .009f);
        var low = m.Hollow(.03f); var edge = m.Crest(.008f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 6, 40, .55f)).Even();
        Vector3 stone = Matter.Hex(0x5d5850), cold = Matter.Hex(0x4b4c4c), sand = Matter.Hex(0x7d7362), dark = Matter.Hex(0x211f1c), salt = Matter.Hex(0x9b9890);
        m.Each((u, v, at) =>
        {
            float c = cloud.V[at], b = bed.V[at], g = grains.V[at], d = low.V[at], e = Smooth(.2f, .9f, edge.V[at]); var col = Vector3.Lerp(stone, cold, c); col = Vector3.Lerp(col, sand, Smooth(.35f, .95f, b) * .32f); float speck = Dice((int)(u * 520), (int)(v * 520), 44); col *= .82f + .26f * g + (speck > .93f ? .35f : speck < .08f ? -.25f : 0);
            col = Vector3.Lerp(col, dark, Math.Clamp(d * .8f + pits.V[at] * .5f + crack.V[at] * .9f, 0, .9f)); col = Vector3.Lerp(col, salt, e * .28f + .22f * Smooth(.7f, .98f, 1 - c) * Smooth(.3f, .0f, d)); m.Color[at] = Vector3.Max(col, new(.008f)); m.Rough.V[at] = Math.Clamp(.86f + .08f * g - .05f * e, .4f, 1);
        });
    }

    /// <summary>The same stone where something soft and enormous has gone to and fro for millions of years. Nearly a mirror, with long shallow waves, faint trails, and what is left of the pits filled with something dark.</summary>
    private static void Polished(Matter m)
    {
        var way = m.Grow((u, v) => .22f * Fbm(u, v, 3, 3, 1) * Tau * .5f); var smear = m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), 2) > .9f ? 1 : 0).Comb(way, 120).Even(); var film = m.Grow((u, v) => .5f + .5f * Fbm(u + .05f * Fbm(u, v, 4, 3, 3), v + .02f * Fbm(u, v, 4, 3, 4), 2, 9, 5, 5, .55f)).Even();
        var wave = m.Grow((u, v) => Fbm(u, v, 3, 8, 3, 6, .45f)); var pits = m.Grow((u, v) => { var c = Cells(u + .004f * Fbm(u, v, 30, 3, 7), v + .004f * Fbm(u, v, 30, 3, 8), 60, 60, 9); return Of(c.Id, 1) > .86f ? Smooth(.34f, .16f, c.Near) * Of(c.Id, 2) : 0; }); var vein = m.Grow((u, v) => { float a = u + .02f * Fbm(u, v, 5, 5, 10), b = v + .02f * Fbm(u, v, 5, 5, 11); return Max(1 - Smooth(.003f, .022f, Abs(Wave(a, b, 1, 4, 12))), .5f * (1 - Smooth(.003f, .02f, Abs(Wave(a, b, 5, 2, 13))))) * Smooth(-.1f, .4f, Wave(u, v, 4, 4, 14)); }); var scratch = m.Grow((u, v) => Scratches(u, v, 14, 15, .012f, .5f, 0, .12f)); var grains = m.Grow((u, v) => Fbm(u, v, 200, 3, 16, .7f));
        Vector3 stone = Matter.Hex(0x34322f), warm = Matter.Hex(0x4a443b), white = Matter.Hex(0x8b867b), dark = Matter.Hex(0x0e0e0d);
        m.Each((u, v, at) =>
        {
            float f = film.V[at], s = smear.V[at], p = pits.V[at]; m.Height.V[at] = wave.V[at] * .010f - p * .0016f + s * .00012f - scratch.V[at] * .00025f + grains.V[at] * .00004f; var col = Vector3.Lerp(stone, warm, f) * (.86f + .28f * grains.V[at] + .12f * s); col = Vector3.Lerp(col, white, vein.V[at] * (.25f + .3f * grains.V[at])); col = Vector3.Lerp(col, dark, Math.Clamp(p * .9f + .35f * Smooth(.6f, .95f, 1 - f), 0, 1));
            m.Color[at] = col; m.Rough.V[at] = Math.Clamp(.10f + .22f * Smooth(.35f, .9f, f) + .16f * s + .35f * p + .25f * scratch.V[at], .06f, 1);
        });
    }
}
