using System.Numerics;
using static System.MathF;
using static Noise;

/// <summary>Walls, floors and stones: earth with straw, lime, trodden loam and granite.</summary>
static class EarthWorks
{
    public static readonly Recipe[] All =
    [
        new("clay", "earth.cs", 1.6f, 1.6f, 1024, Clay), new("lime", "earth.cs", 2f, 2f, 1024, Lime), new("loam", "earth.cs", 2f, 2f, 1024, Loam),
        new("granite", "earth.cs", 1.2f, 1.2f, 1024, Granite), new("fieldstone", "earth.cs", 1.4f, 1.4f, 1024, Fieldstone), new("ash", "earth.cs", .6f, .6f, 512, Ash),
    ];

    /// <summary>Short pieces of straw that lie in all directions: how high each place is on one, from 0 to 1, and a number of the piece.</summary>
    private static (float On, float Id) Straw(float u, float v, int n, int seed, float wide, float chance)
    {
        float x = u * n, y = v * n, top = 0, id = 0; int ix = (int)Floor(x), iy = (int)Floor(y);
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++)
        {
            int cx = ((ix + i) % n + n) % n, cy = ((iy + j) % n + n) % n; if (Dice(cx, cy, seed) > chance) continue;
            float a = Tau * Dice(cx, cy, seed + 1), dx = x - (ix + i + Dice(cx, cy, seed + 2)), dy = y - (iy + j + Dice(cx, cy, seed + 3)), c = Cos(a), s = Sin(a), along = dx * c + dy * s, half = .35f + 1.2f * Dice(cx, cy, seed + 4) * Dice(cx, cy, seed + 8);
            if (Abs(along) > half) continue; float off = Abs(dy * c - dx * s + .16f * (Dice(cx, cy, seed + 5) - .5f) * along * along) / (wide * (.5f + Dice(cx, cy, seed + 6))); if (off > 1) continue; float h = Sqrt(1 - off * off) * (.4f + .6f * Dice(cx, cy, seed + 7)); if (h > top) { top = h; id = Dice(cx, cy, seed + 9); }
        }
        return (top, id);
    }
    private static float Crack(float u, float v, int f, float wide, int seed) { float w = Wave(u + .02f * Fbm(u, v, 9, 4, seed + 1), v + .02f * Fbm(u, v, 9, 4, seed + 2), f, f, seed); return (1 - Smooth(wide * .25f, wide, Abs(w))) * Smooth(-.05f, .35f, Wave(u, v, f + 1, f + 1, seed + 5)); }

    /// <summary>The wall of a farmhouse: loam with chopped straw, thrown on and pressed flat with a hand trowel. It has shrunk into plates, crumbs have fallen out, and straw stands out where rain has washed.</summary>
    private static void Clay(Matter m)
    {
        var trowel = m.Grow((u, v) => { float a = u + .04f * Fbm(u, v, 4, 3, 1), b = v + .04f * Fbm(u, v, 4, 3, 2); return Facets(a, b, 7, 11, 3, .5f, .35f); }); var body = m.Grow((u, v) => Fbm(u, v, 5, 8, 4, .52f)); var grit = m.Grow((u, v) => { var c = Cells(u, v, 260, 260, 5); return Of(c.Id, 1) > .62f ? Smooth(.5f, .1f, c.Near) * Of(c.Id, 2) : 0; });
        var plates = m.Grow((u, v) => { float a = u + .022f * Fbm(u, v, 9, 5, 6, .6f), b = v + .022f * Fbm(u, v, 9, 5, 7, .6f); var c = Cells(a, b, 7, 6, 8); return 1 - Smooth(.002f, .009f, c.Border + .03f * Smooth(-.15f, .35f, Wave(u, v, 4, 4, 9)) + .004f * Fbm(u, v, 60, 2, 25)); }); var hair = m.Grow((u, v) => Crack(u, v, 9, .02f, 20));
        var fell = m.Grow((u, v) => Smooth(.30f, .36f, Fbm(u, v, 6, 6, 10, .62f))); var on = new Field(m.Size); var id = new Field(m.Size); m.Each((u, v, at) => { var a = Straw(u, v, 46, 30, .035f, .60f); var b = Straw(u, v, 74, 40, .040f, .45f); (on.V[at], id.V[at]) = a.On > b.On ? a : b; });
        m.Each((u, v, at) => m.Height.V[at] = trowel.V[at] * .0022f + body.V[at] * .0040f + grit.V[at] * .0006f * (1 + 2 * fell.V[at]) - plates.V[at] * .0026f - hair.V[at] * .0014f - fell.V[at] * .0046f + on.V[at] * (.0007f + .0011f * fell.V[at]));
        var low = m.Hollow(.02f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 4, 6, 50, .56f)).Even(); Vector3 loam = Matter.Hex(0x9a7a55), dry = Matter.Hex(0xb79a72), dark = Matter.Hex(0x4c3724), straw = Matter.Hex(0xc9ac6c), old = Matter.Hex(0x7b6644);
        m.Each((u, v, at) =>
        {
            float c = cloud.V[at], s = Smooth(.05f, .5f, on.V[at]); var col = Vector3.Lerp(loam, dry, Smooth(.2f, .95f, c)); col *= .92f + .20f * body.V[at] + .16f * grit.V[at]; col = Vector3.Lerp(col, dark, Math.Clamp(low.V[at] * .55f + plates.V[at] * .75f + hair.V[at] * .5f + fell.V[at] * .22f, 0, .9f)); col = Vector3.Lerp(col, Vector3.Lerp(old, straw, id.V[at]), s * .78f);
            m.Color[at] = Vector3.Max(col, new(.005f)); m.Rough.V[at] = Math.Clamp(.93f - .12f * s, .3f, 1);
        });
    }

    /// <summary>White lime over the loam: nearly flat, with the long curves of the trowel, hair cracks and rain stains. A good wall ages like this.</summary>
    private static void Lime(Matter m)
    {
        var sweep = m.Grow((u, v) => { float a = u + .10f * Fbm(u, v, 3, 3, 1), b = v + .10f * Fbm(u, v, 3, 3, 2); return .35f * Fbm(a, b, 2, 9, 3, 3, .45f) + .65f * Facets(a, b, 3, 4, 4, .35f, .25f); }); var pits = m.Grow((u, v) => { var c = Cells(u, v, 180, 180, 5); return Of(c.Id, 1) > .965f ? Smooth(.22f, .05f, c.Near) * Of(c.Id, 2) : 0; }); var hair = m.Grow((u, v) => Max(Crack(u, v, 4, .008f, 10), .6f * Crack(u, v, 7, .010f, 14))); var off = m.Grow((u, v) => { float n = Fbm(u + .01f * Fbm(u, v, 30, 3, 18), v, 5, 6, 19, .6f); return Smooth(.545f, .553f, n); }); var fine = m.Grow((u, v) => Fbm(u, v, 120, 3, 20, .7f)); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 3, 6, 21, .56f)).Even(); var run = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 30, 2, 5, 22, .52f)).Even();
        m.Each((u, v, at) => m.Height.V[at] = sweep.V[at] * .00022f - pits.V[at] * .0008f - hair.V[at] * .0007f - off.V[at] * .0040f + fine.V[at] * .00012f * (1 + 5 * off.V[at])); var low = m.Hollow(.01f);
        Vector3 white = Matter.Hex(0xd8d2c4), warm = Matter.Hex(0xc2b497), grey = Matter.Hex(0x8c877b), loam = Matter.Hex(0x9a7a55), dark = Matter.Hex(0x4a4034);
        m.Each((u, v, at) => { float c = cloud.V[at]; var col = Vector3.Lerp(white, warm, Smooth(.3f, 1, c) * .7f); col = Vector3.Lerp(col, grey, Smooth(.62f, 1, run.V[at] * .7f + c * .35f) * .4f); col *= 1 + .06f * sweep.V[at] + .05f * fine.V[at]; col = Vector3.Lerp(col, dark, Math.Clamp(hair.V[at] * .7f + pits.V[at] * .5f + low.V[at] * .25f, 0, .85f)); col = Vector3.Lerp(col, loam * (1 + .3f * fine.V[at]), off.V[at]); m.Color[at] = Vector3.Max(col, new(.005f)); m.Rough.V[at] = Math.Clamp(.74f + .10f * c + .08f * fine.V[at] + .1f * off.V[at], .3f, 1); });
    }

    /// <summary>The earth floor of a kitchen: loam, lime and brine, beaten hard and trodden by straw sandals for generations until it is full of low bumps and shines.</summary>
    private static void Loam(Matter m)
    {
        var bumps = m.Grow((u, v) => { var c = Cells(u + .02f * Fbm(u, v, 6, 3, 1), v + .02f * Fbm(u, v, 6, 3, 2), 13, 13, 3); return Smooth(.75f, .05f, c.Near) * (.5f + .5f * Of(c.Id, 1)); }); var body = m.Grow((u, v) => Fbm(u, v, 5, 7, 4, .52f)); var fine = m.Grow((u, v) => Fbm(u, v, 70, 4, 5, .65f)); var stone = m.Grow((u, v) => { var c = Cells(u, v, 70, 70, 6); return Of(c.Id, 1) > .86f ? Smooth(.16f + .22f * Of(c.Id, 2), .06f, c.Near) : 0; }); var crack = m.Grow((u, v) => Crack(u, v, 6, .010f, 30)); var worn = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 3, 5, 7, .55f)).Even(); var on = new Field(m.Size); var id = new Field(m.Size); m.Each((u, v, at) => (on.V[at], id.V[at]) = Straw(u, v, 40, 60, .024f, .16f));
        m.Each((u, v, at) => m.Height.V[at] = bumps.V[at] * .0040f + body.V[at] * .0060f + fine.V[at] * .0004f + stone.V[at] * .0011f - crack.V[at] * .0022f + on.V[at] * .0012f); var low = m.Hollow(.04f);
        Vector3 loam = Matter.Hex(0x5f4b36), pale = Matter.Hex(0x87704f), dark = Matter.Hex(0x2a2018), grey = Matter.Hex(0x857c6c), straw = Matter.Hex(0xb39a62);
        m.Each((u, v, at) => { float w = worn.V[at], d = low.V[at]; var col = Vector3.Lerp(loam, pale, Smooth(.2f, 1.2f, w * .8f + bumps.V[at] * .15f)); col *= .92f + .18f * fine.V[at] + .1f * body.V[at]; col = Vector3.Lerp(col, dark, Math.Clamp(d * .8f + crack.V[at] * .8f, 0, .9f)); col = Vector3.Lerp(col, grey * (.7f + .5f * id.V[at]), stone.V[at] * .5f); col = Vector3.Lerp(col, straw * (.5f + .5f * id.V[at]), Smooth(.1f, .5f, on.V[at]) * .8f); m.Color[at] = Vector3.Max(col, new(.005f)); m.Rough.V[at] = Math.Clamp(.86f - .30f * bumps.V[at] * w + .10f * fine.V[at], .3f, 1); });
    }

    /// <summary>Granite that a mason has dressed with a point: a bed of small pits, worn round, with crystals of quartz, feldspar and mica, and grey lichen.</summary>
    private static void Granite(Matter m) => Rock(m, true, 3);
    /// <summary>The same stone as the river left it: round and smooth in the large, coarse in the small, with lichen in rings.</summary>
    private static void Fieldstone(Matter m) => Rock(m, false, 40);
    private static void Rock(Matter m, bool dressed, int seed)
    {
        var large = m.Grow((u, v) => dressed ? .5f * Fbm(u, v, 4, 4, seed) : Fbm(u, v, 3, 6, seed, .55f)); var point = m.Grow((u, v) => { var c = Cells(u + .004f * Fbm(u, v, 30, 3, seed + 1), v + .004f * Fbm(u, v, 30, 3, seed + 2), 62, 62, seed + 3); return Smooth(.62f, .06f, c.Near) * (.35f + .65f * Of(c.Id, 1)); }); var grain = m.Grow((u, v) => { var c = Cells(u, v, 300, 300, seed + 4); return Smooth(.6f, .1f, c.Near) * (.4f + .6f * Of(c.Id, 1)); }); var kind = m.Grow((u, v) => Of(Cells(u + .002f * Wave(u, v, 200, 200, seed + 5), v, 420, 420, seed + 6).Id, 1)); var crack = m.Grow((u, v) => Crack(u, v, 3, .007f, seed + 7));
        var lichen = m.Grow((u, v) => { float a = u + .012f * Fbm(u, v, 22, 4, seed + 8, .6f), b = v + .012f * Fbm(u, v, 22, 4, seed + 9, .6f); var c = Cells(a, b, 11, 11, seed + 10); float r = .12f + .34f * Of(c.Id, 2); return Of(c.Id, 1) > .58f ? Smooth(r, r * .82f, c.Near) * (.55f + .45f * Smooth(r * .35f, r * .8f, c.Near)) : 0; }); var frill = m.Grow((u, v) => Fbm(u, v, 130, 3, seed + 11, .7f));
        m.Each((u, v, at) => m.Height.V[at] = large.V[at] * (dressed ? .007f : .016f) - (dressed ? point.V[at] * .0030f : point.V[at] * .0007f) + grain.V[at] * .0005f - crack.V[at] * .005f + lichen.V[at] * (.0005f + .0005f * frill.V[at])); var low = m.Hollow(.012f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 4, 6, seed + 12, .56f)).Even();
        Vector3 feld = Matter.Hex(0x8b8780), quartz = Matter.Hex(0x6d6c6b), mica = Matter.Hex(0x232323), rust = Matter.Hex(0x7d6a51), dark = Matter.Hex(0x1f1e1a), pale = Matter.Hex(0xa3a698), green = Matter.Hex(0x5f6748);
        m.Each((u, v, at) =>
        {
            float k = kind.V[at], c = cloud.V[at], l = Smooth(.1f, .6f, lichen.V[at] + .12f * frill.V[at] * lichen.V[at]); var col = k < .16f ? mica : k < .5f ? quartz : feld * (.85f + .3f * (k - .5f)); col = Vector3.Lerp(col, new(.21f, .205f, .195f), .35f); col = Vector3.Lerp(col, rust * .8f, Smooth(.55f, 1, c) * .35f); col = Vector3.Lerp(col, dark, Math.Clamp(low.V[at] * .75f + crack.V[at] * .8f + .20f * Smooth(.6f, .1f, c), 0, .92f));
            col = Vector3.Lerp(col, Vector3.Lerp(pale, green, Smooth(.4f, .8f, c)) * (.8f + .3f * frill.V[at]), l * .62f); m.Color[at] = Vector3.Max(col, new(.006f)); m.Rough.V[at] = Math.Clamp((dressed ? .82f : .74f) + .10f * l - (k < .16f ? .22f : 0) + .08f * frill.V[at], .3f, 1);
        });
    }

    /// <summary>Fine grey ash in a hearth, raked and fallen in, with crumbs of charcoal.</summary>
    private static void Ash(Matter m)
    {
        var heap = m.Grow((u, v) => Fbm(u, v, 5, 6, 1, .55f)); var lump = m.Grow((u, v) => { var c = Cells(u + .01f * Fbm(u, v, 30, 3, 2), v, 60, 60, 3); return Of(c.Id, 1) > .5f ? Smooth(.5f, .1f, c.Near) * Of(c.Id, 2) : 0; }); var coal = m.Grow((u, v) => { var c = Cells(u, v, 26, 26, 4); float r = .05f + .26f * Of(c.Id, 2) * Of(c.Id, 3); return Of(c.Id, 1) > .74f ? Smooth(r, r * .7f, c.Near + .16f * Fbm(u, v, 70, 3, 5)) : 0; }); var fine = m.Grow((u, v) => Fbm(u, v, 160, 3, 6, .7f));
        m.Each((u, v, at) => { m.Height.V[at] = heap.V[at] * .006f + lump.V[at] * .0014f + coal.V[at] * .003f + fine.V[at] * .0003f; var col = Matter.Hex(0x9b958b) * (.85f + .25f * heap.V[at] + .12f * fine.V[at] + .1f * lump.V[at]); m.Color[at] = Vector3.Lerp(col, Matter.Hex(0x15120f) * (1 + .5f * fine.V[at]), coal.V[at]); m.Rough.V[at] = .96f - .2f * coal.V[at]; });
    }
}
