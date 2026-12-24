using System.Numerics;
using static System.MathF;
using static Noise;

static class HideWorks
{
    public static readonly Recipe[] All = [new("leather", "hide.cs", .18f, .18f, 2048, Leather), new("skin", "hide.cs", .06f, .06f, 2048, Skin), new("fur", "hide.cs", .10f, .10f, 1024, Fur), new("paper", "hide.cs", .21f, .21f, 1024, Paper)];

    /// <summary>Boots, straps and gloves: grain in little cushions, folds where it bends, polish on the high places, bare tan where it is worn.</summary>
    private static void Leather(Matter m)
    {
        var grain = m.Grow((u, v) => { float a = u + .003f * Fbm(u, v, 60, 3, 1), b = v + .003f * Fbm(u, v, 60, 3, 2); var c = Cells(a, b, 120, 130, 3); var f = Cells(a, b, 260, 270, 4); return .7f * Smooth(0, .30f, c.Border) + .3f * Smooth(0, .35f, f.Border); });
        var fold = m.Grow((u, v) => { float a = u + .03f * Fbm(u, v, 5, 4, 5), b = v + .03f * Fbm(u, v, 5, 4, 6); float one = 1 - Smooth(0, .09f, Abs(Wave(a, b, 2, 9, 7))), two = 1 - Smooth(0, .12f, Abs(Wave(a, b, 5, 22, 8))); return Max(one * Smooth(-.1f, .4f, Wave(u, v, 3, 3, 9)), two * .6f * Smooth(0, .4f, Wave(u, v, 4, 4, 10))); }); var wide = m.Grow((u, v) => Fbm(u, v, 5, 5, 11)); var pore = m.Grow((u, v) => { var c = Cells(u, v, 130, 130, 12); return Of(c.Id, 1) > .7f ? Smooth(.22f, .05f, c.Near) : 0; }); var scuff = m.Grow((u, v) => Scratches(u, v, 11, 13, .03f, .5f));
        m.Each((u, v, at) => m.Height.V[at] = grain.V[at] * .00013f * (1 - .5f * fold.V[at]) - fold.V[at] * .00042f + wide.V[at] * .0006f - pore.V[at] * .00007f - scuff.V[at] * .00005f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 6, 14, .55f)).Even();
        Vector3 brown = Matter.Hex(0x4a3020), dark = Matter.Hex(0x1f140d), tan = Matter.Hex(0x8a6340);
        m.Each((u, v, at) => { float g = grain.V[at], f = fold.V[at], c = cloud.V[at], worn = Smooth(.62f, .98f, c + .18f * g - .1f); var col = Vector3.Lerp(dark, brown, .35f + .65f * g); col = Vector3.Lerp(col, dark, f * .7f + .4f * pore.V[at]); col = Vector3.Lerp(col, tan, Math.Clamp(worn * .5f * g + scuff.V[at] * .55f, 0, 1)); m.Color[at] = col * (.88f + .24f * c); m.Rough.V[at] = Math.Clamp(.62f - .20f * g * (1 - worn) + .18f * f + .16f * worn + .2f * scuff.V[at], .2f, 1); });
    }

    /// <summary>Skin from close by: lines that cross in diamonds, pores, fine hair roots, redness and freckles in several depths. The tint belongs to the person, so this is a middle tone to multiply.</summary>
    private static void Skin(Matter m)
    {
        var lines = m.Grow((u, v) => { float a = u + .010f * Fbm(u, v, 14, 3, 1), b = v + .010f * Fbm(u, v, 14, 3, 2); var c = Cells(a, b, 64, 58, 3); var d = Cells(a, b, 150, 140, 4); return .65f * Smooth(0, .24f, c.Border) + .35f * Smooth(0, .3f, d.Border); }); var pores = m.Grow((u, v) => { var c = Cells(u, v, 48, 48, 5); return Of(c.Id, 1) > .25f ? Smooth(.15f + .10f * Of(c.Id, 2), .03f, c.Near) : 0; }); var bumps = m.Grow((u, v) => Fbm(u, v, 30, 4, 6)); var blotch = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 5, 7, .55f)).Even(); var blood = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 16, 5, 8, .62f)).Even(); var freckle = m.Grow((u, v) => { var c = Cells(u + .012f * Fbm(u, v, 24, 3, 11), v + .012f * Fbm(u, v, 24, 3, 12), 22, 22, 9); return Of(c.Id, 1) > .78f ? Smooth(.08f + .20f * Of(c.Id, 2), 0, c.Near) : 0; });
        Vector3 skin = Matter.Hex(0xcfa389), red = Matter.Hex(0xb87362), pale = Matter.Hex(0xddbda4), brown = Matter.Hex(0x9a6a4c);
        m.Each((u, v, at) => { float l = lines.V[at], p = pores.V[at]; m.Height.V[at] = l * .000035f + bumps.V[at] * .00004f - p * .000045f; var col = Vector3.Lerp(skin, red, Smooth(.35f, 1, blood.V[at] * .6f + blotch.V[at] * .5f) * .55f); col = Vector3.Lerp(col, pale, Smooth(.5f, 1, 1 - blotch.V[at]) * .4f); col = Vector3.Lerp(col, brown, freckle.V[at] * .4f + p * .35f); m.Color[at] = col * (.93f + .07f * l); m.Rough.V[at] = Math.Clamp(.46f + .12f * (1 - l) + .14f * blotch.V[at] + .1f * p, .2f, 1); });
    }

    /// <summary>The pelt below the hair: wolf or dog. Wool in little locks, over it hair that lies along u, and a few long pale ones.</summary>
    private static void Fur(Matter m)
    {
        var way = m.Grow((u, v) => .55f * Fbm(u, v, 5, 3, 1) + .45f * Wave(u, v, 9, 22, 2)); Field Strands(int seed, int thick, float chance, int reach) => m.Grow((u, v) => Dice((int)(u * m.Size) / thick, (int)(v * m.Size) / thick, seed) > chance ? 1 : 0).Blur(thick * .6f).Comb(way, reach).Even();
        Field locks = m.Grow((u, v) => Fbm(u + .03f * Fbm(u, v, 6, 3, 6), v, 9, 46, 3, 7, .6f)).Comb(way, 24).Even(), wool = Strands(3, 2, .6f, 26), hair = Strands(4, 2, .90f, 52), guard = Strands(5, 3, .982f, 90);
        m.Each((u, v, at) => m.Height.V[at] = locks.V[at] * .0030f + wool.V[at] * .0007f + hair.V[at] * .0012f + Smooth(.45f, 1, guard.V[at]) * .0012f); m.Height = m.Height.Blur(.6f); var low = m.Hollow(.004f);
        Vector3 root = Matter.Hex(0x2a241e), body = Matter.Hex(0x75695a), tip = Matter.Hex(0xc0b49e);
        m.Each((u, v, at) => { float l = locks.V[at], h = hair.V[at], g = Smooth(.5f, 1, guard.V[at]); var col = Vector3.Lerp(root, body, Smooth(.15f, .75f, l * .55f + h * .35f + wool.V[at] * .2f)); col = Vector3.Lerp(col, tip, Math.Clamp(Smooth(.55f, 1, l * .4f + h * .6f) * .5f + g * .45f, 0, 1)); m.Color[at] = Vector3.Lerp(col, root * .5f, low.V[at] * .6f); m.Rough.V[at] = .82f - .12f * h; });
    }

    /// <summary>A page of a notebook: fibres, a fold or two, foxing, brown at some edges of its history.</summary>
    private static void Paper(Matter m)
    {
        var fibre = m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), 1) > .97f ? 1 : 0).Comb(m.Grow((u, v) => 6 * Fbm(u, v, 12, 3, 2)), 14).Even(); var tooth = m.Grow((u, v) => Fbm(u, v, 200, 2, 3)); var wave = m.Grow((u, v) => Fbm(u, v, 3, 4, 4)); var crease = m.Grow((u, v) => { float a = u + .02f * Fbm(u, v, 6, 3, 5), b = v + .02f * Fbm(u, v, 6, 3, 6); return Facets(a, b, 5, 5, 7, 1.2f); }); var fox = m.Grow((u, v) => { var c = Cells(u, v, 15, 15, 8); return Of(c.Id, 1) > .74f ? Smooth(.32f * Of(c.Id, 2), 0, c.Near) : 0; }); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 3, 5, 9)).Even();
        Vector3 page = Matter.Hex(0xd6cab0), old = Matter.Hex(0xb79f77), brown = Matter.Hex(0x8d6a42); m.Each((u, v, at) => { m.Height.V[at] = tooth.V[at] * .000012f + fibre.V[at] * .00001f + wave.V[at] * .0008f + crease.V[at] * .0011f; var col = Vector3.Lerp(page, old, Smooth(.4f, 1, cloud.V[at]) * .6f); col = Vector3.Lerp(col, brown, fox.V[at] * .4f + .10f * fibre.V[at]); m.Color[at] = col * (1 + .05f * tooth.V[at]); m.Rough.V[at] = .88f; });
    }
}
