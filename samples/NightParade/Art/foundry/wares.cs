using System.Numerics;
using static System.MathF;
using static Noise;

/// <summary>What fire and brush have made: roof tiles, lacquer, cast iron and glaze.</summary>
static class WareWorks
{
    public static readonly Recipe[] All = [new("tile", "wares.cs", .60f, .60f, 2048, Tile), new("lacquer", "wares.cs", .50f, .50f, 2048, Lacquer), new("castiron", "wares.cs", .30f, .30f, 1024, Iron), new("glaze", "wares.cs", .24f, .24f, 1024, Glaze), new("stoneware", "wares.cs", .30f, .30f, 1024, Ware)];

    /// <summary>A smoked roof tile: silver grey, with a skin of carbon that has weathered off in clouds, small chips and rings of lichen.</summary>
    private static void Tile(Matter m)
    {
        var smooth = m.Grow((u, v) => Fbm(u, v, 4, 50, 4, 1, .6f)); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u + .04f * Fbm(u, v, 5, 3, 2), v, 5, 6, 3, .58f)).Even(); var pock = m.Grow((u, v) => { var c = Cells(u, v, 110, 110, 4); return Of(c.Id, 1) > .8f ? Smooth(.4f * Of(c.Id, 2), 0, c.Near) : 0; }); var spot = m.Grow((u, v) => { float a = u + .01f * Fbm(u, v, 40, 3, 5), b = v + .01f * Fbm(u, v, 40, 3, 6); var c = Cells(a, b, 13, 13, 7); float r = .06f + .26f * Of(c.Id, 2); return Of(c.Id, 1) > .66f ? Smooth(r, r * .7f, c.Near) : 0; }); var fine = m.Grow((u, v) => Fbm(u, v, 150, 3, 8, .7f)); var run = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 26, 2, 4, 9, .55f)).Even();
        m.Each((u, v, at) => { float c = cloud.V[at], s = spot.V[at]; m.Height.V[at] = smooth.V[at] * .00016f - pock.V[at] * .0006f + s * (.0004f + .0003f * fine.V[at]) + fine.V[at] * .00006f; var col = Vector3.Lerp(Matter.Hex(0x3a3d41), Matter.Hex(0x70757a), Smooth(.2f, .9f, c)); col *= 1 + .12f * smooth.V[at] + .1f * fine.V[at]; col = Vector3.Lerp(col, Matter.Hex(0x4a4338), Smooth(.65f, 1, run.V[at]) * .4f + pock.V[at] * .5f); col = Vector3.Lerp(col, Matter.Hex(0x8f927f) * (.85f + .3f * fine.V[at]), s * .6f); m.Color[at] = Vector3.Max(col, new(.006f)); m.Rough.V[at] = Math.Clamp(.42f + .22f * (1 - c) + .25f * s + .1f * fine.V[at] + .2f * pock.V[at], .2f, 1); });
    }

    /// <summary>Black lacquer, to be tinted by hand of the color in it: deep and even, dulled by wiping, with fine scratches and a red or brown ground where hands have worn it through. White here means the color of the tint.</summary>
    private static void Lacquer(Matter m)
    {
        var skin = m.Grow((u, v) => Fbm(u, v, 9, 3, 1, .4f)); var wipe = m.Grow((u, v) => Scratches(u, v, 26, 2, .014f, .8f, .02f, .3f)); var few = m.Grow((u, v) => Scratches(u, v, 6, 3, .008f, .5f)); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 4, 5, 4, .55f)).Even(); var dust = m.Grow((u, v) => { var c = Cells(u, v, 120, 120, 5); return Of(c.Id, 1) > .93f ? Smooth(.2f, .05f, c.Near) : 0; });
        m.Each((u, v, at) => { float w = wipe.V[at], f = few.V[at]; m.Height.V[at] = skin.V[at] * .00010f - f * .00005f - w * .000005f + dust.V[at] * .00004f; m.Color[at] = Vector3.Lerp(new(.80f), new(.52f, .42f, .33f), Math.Clamp(.55f * f + .10f * w + .15f * cloud.V[at], 0, 1)); m.Rough.V[at] = Math.Clamp(.16f + .16f * Smooth(.3f, 1, cloud.V[at]) + .10f * w + .30f * f, .08f, 1); });
    }

    /// <summary>Cast iron of a kettle: the skin of the sand mould, black, with rust that comes through where water runs.</summary>
    private static void Iron(Matter m)
    {
        var sand = m.Grow((u, v) => { var c = Cells(u, v, 150, 150, 1); return Smooth(.6f, .1f, c.Near) * (.3f + .7f * Of(c.Id, 1)); }); var body = m.Grow((u, v) => Fbm(u, v, 9, 5, 2, .55f)); var rust = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 7, 6, 3, .62f)).Even(); var fine = m.Grow((u, v) => Fbm(u, v, 170, 2, 4, .7f));
        m.Each((u, v, at) => { float r = Smooth(.68f, .95f, rust.V[at] + .1f * fine.V[at]); m.Height.V[at] = sand.V[at] * .00030f + body.V[at] * .0006f + r * fine.V[at] * .0001f; var col = Matter.Hex(0x2b2825) * (.8f + .5f * sand.V[at] + .2f * fine.V[at]); m.Color[at] = Vector3.Max(Vector3.Lerp(col, Matter.Hex(0x6a3b22) * (1 + .3f * fine.V[at]), r * .8f), new(.004f)); m.Rough.V[at] = Math.Clamp(.50f + .32f * r + .08f * fine.V[at] - .08f * sand.V[at], .25f, 1); });
    }

    /// <summary>A milky glaze with a net of fine cracks that tea has stained, and pinholes. A model tints it.</summary>
    private static void Glaze(Matter m)
    {
        var net = m.Grow((u, v) => { float a = u + .01f * Fbm(u, v, 16, 3, 1), b = v + .01f * Fbm(u, v, 16, 3, 2); float one = 1 - Smooth(.008f, .03f, Cells(a, b, 15, 15, 3).Border), two = 1 - Smooth(.01f, .04f, Cells(a, b, 38, 38, 4).Border); return Max(one, .45f * two); }); var pool = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 5, 5, .5f)).Even(); var hole = m.Grow((u, v) => { var c = Cells(u, v, 60, 60, 6); return Of(c.Id, 1) > .93f ? Smooth(.18f, .04f, c.Near) : 0; });
        m.Each((u, v, at) => { m.Height.V[at] = pool.V[at] * .0007f - net.V[at] * .000012f - hole.V[at] * .0002f; var col = Vector3.Lerp(Matter.Hex(0xd6d0c0), Matter.Hex(0xb5ad98), pool.V[at] * .7f); m.Color[at] = Vector3.Lerp(col, Matter.Hex(0x6b5238), net.V[at] * .55f + hole.V[at] * .8f); m.Rough.V[at] = .14f + .08f * pool.V[at] + .4f * hole.V[at]; });
    }

    /// <summary>A jar without glaze: red-brown clay with sand, throwing lines, and ash that has melted on its shoulder.</summary>
    private static void Ware(Matter m)
    {
        var turn = m.Grow((u, v) => Fbm(u, v, 2, 60, 3, 1, .6f)); var sand = m.Grow((u, v) => { var c = Cells(u, v, 130, 130, 2); return Of(c.Id, 1) > .75f ? Smooth(.4f, .1f, c.Near) * Of(c.Id, 2) : 0; }); var fire = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 4, 5, 3, .56f)).Even(); var melt = m.Grow((u, v) => Smooth(.62f, .86f, .5f + .5f * Fbm(u, v, 7, 5, 4, .6f)));
        m.Each((u, v, at) => { m.Height.V[at] = turn.V[at] * .0005f + sand.V[at] * .0004f; var col = Vector3.Lerp(Matter.Hex(0x4a2c1e), Matter.Hex(0x82573a), fire.V[at]) * (1 + .15f * turn.V[at]); col = Vector3.Lerp(col, Matter.Hex(0xb9a88a), sand.V[at] * .4f); m.Color[at] = Vector3.Max(Vector3.Lerp(col, Matter.Hex(0x6f6a45), melt.V[at] * .5f), new(.005f)); m.Rough.V[at] = Math.Clamp(.70f - .40f * melt.V[at] + .1f * turn.V[at], .15f, 1); });
    }
}
