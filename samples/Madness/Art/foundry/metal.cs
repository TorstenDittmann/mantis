using System.Numerics;
using static System.MathF;
using static Noise;

static class MetalWorks
{
    public static readonly Recipe[] All =
    [
        new("gunsteel", "metal.cs", .20f, .20f, 1024, m => Sheet(m, new(0x4b4e54, 0x9a9a98, 0x54331f, .34f, .45f, .10f, 0, 1))), new("tin", "metal.cs", .60f, .60f, 2048, m => Sheet(m, new(0xa9acad, 0xcfd1d0, 0x6b6459, .36f, .35f, .28f, .0007f, 2))),
        new("brass", "metal.cs", .16f, .16f, 1024, m => Sheet(m, new(0xb08d4c, 0xe0c07c, 0x3c3320, .30f, .55f, .42f, .0001f, 3))), new("rust", "metal.cs", .80f, .80f, 2048, Rust), new("paint", "metal.cs", .90f, .90f, 2048, Paint),
    ];

    /// <summary>The metal, the bare metal of a scratch, the tarnish, how rough, how scratched, how tarnished, how dented in metres.</summary>
    private readonly record struct Plate(int Metal, int Bare, int Tarnish, float Rough, float Scratched, float Old, float Dents, int Seed);

    /// <summary>Metal that hands have used for years: rolled or filed in one direction, scratched in all, duller where fingers rest, with tarnish in the hollows.</summary>
    private static void Sheet(Matter m, Plate plate)
    {
        int s = plate.Seed * 100; var brush = m.Grow((u, v) => Fbm(u, v, 6, m.Size / 4, 3, s + 1, .7f)); var few = m.Grow((u, v) => Scratches(u, v, 5, s + 10, .012f, .6f)); var many = m.Grow((u, v) => Scratches(u, v, 16, s + 20, .022f, .7f, 0, .35f)); var haze = m.Grow((u, v) => Scratches(u, v, 44, s + 30, .05f, .7f)); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 4, 6, s + 40, .58f)).Even(); var smear = m.Grow((u, v) => .5f + .5f * Fbm(u + .06f * Fbm(u, v, 5, 3, s + 45), v + .06f * Fbm(u, v, 5, 3, s + 46), 11, 6, s + 50, .68f)).Even();
        var dents = m.Grow((u, v) => { float sum = .5f * Fbm(u, v, 3, 3, s + 60); var c = Cells(u, v, 7, 7, s + 61); if (Of(c.Id, 1) > .5f) sum -= Smooth(.45f, 0, c.Near) * (.3f + .7f * Of(c.Id, 2)); return sum; }); var pock = m.Grow((u, v) => { var c = Cells(u, v, 90, 90, s + 70); return Of(c.Id, 1) > .82f ? Smooth(.4f * Of(c.Id, 2), 0, c.Near) : 0; });
        Vector3 metal = Matter.Hex(plate.Metal), bare = Matter.Hex(plate.Bare), old = Matter.Hex(plate.Tarnish);
        m.Each((u, v, at) =>
        {
            float cut = Math.Clamp(few.V[at] + many.V[at] * .5f, 0, 1) * plate.Scratched * 1.6f, c = cloud.V[at], tarnish = plate.Old * (.55f * Smooth(.45f, 1, smear.V[at]) + .35f * Smooth(.4f, 1, c)) + Smooth(.93f, 1.12f, c * .55f + smear.V[at] * .5f + .12f * plate.Old + pock.V[at] * .4f) * .8f; m.Height.V[at] = dents.V[at] * plate.Dents + brush.V[at] * .0000022f - few.V[at] * .000028f - many.V[at] * .000010f - haze.V[at] * .000004f - pock.V[at] * .00002f * (1 + 2 * tarnish);
            var col = metal * (.90f + .10f * brush.V[at] + .12f * smear.V[at]); col = Vector3.Lerp(col, bare, Math.Clamp(cut, 0, .85f)); col = Vector3.Lerp(col, old, tarnish * .8f); m.Color[at] = col; m.Metal.V[at] = 1 - .75f * tarnish; m.Rough.V[at] = Math.Clamp(plate.Rough + .20f * (smear.V[at] - .5f) + .07f * brush.V[at] + .12f * haze.V[at] + .35f * tarnish + .08f * cut, .08f, 1);
        });
    }

    /// <summary>Iron that salt water has had for a hundred years: flakes in layers, blisters, orange dust in the hollows and dark scale on top.</summary>
    private static void Rust(Matter m)
    {
        var flakes = m.Grow((u, v) => { float n = .5f + .5f * Fbm(u + .02f * Fbm(u, v, 9, 4, 1), v + .02f * Fbm(u, v, 9, 4, 2), 6, 6, 3, .55f); return Steps(n * 9 + .5f * Fbm(u, v, 40, 4, 4), 5) / 9; }); var blister = m.Grow((u, v) => { var c = Cells(u + .01f * Fbm(u, v, 16, 3, 5), v + .01f * Fbm(u, v, 16, 3, 6), 24, 24, 7); return Of(c.Id, 1) > .5f ? Smooth(.5f, .1f, c.Near) * Of(c.Id, 2) : 0; }); var grit = m.Grow((u, v) => Fbm(u, v, 150, 3, 8, .75f)); var fine = m.Grow((u, v) => Fbm(u, v, 26, 6, 9, .62f));
        m.Each((u, v, at) => m.Height.V[at] = flakes.V[at] * .006f + blister.V[at] * .0016f + fine.V[at] * .0011f + grit.V[at] * .00028f); var low = m.Hollow(.012f); var edge = m.Crest(.004f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 9, 6, 40, .68f)).Even(); var run = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 22, 2, 5, 41, .55f)).Even();
        Vector3 scale = Matter.Hex(0x3a2820), red = Matter.Hex(0x6e3a20), orange = Matter.Hex(0xa8612c), dark = Matter.Hex(0x1b1310), pale = Matter.Hex(0xb98a5a);
        m.Each((u, v, at) => { float c = cloud.V[at], g = grit.V[at], d = low.V[at]; var col = Vector3.Lerp(scale, red, Smooth(0, .75f, c + .4f * fine.V[at])); col = Vector3.Lerp(col, orange, Smooth(.55f, .95f, run.V[at] * .5f + c * .4f + .25f * fine.V[at] + .2f * d) * .8f); col = Vector3.Lerp(col, dark, d * .55f); col = Vector3.Lerp(col, pale, Smooth(.3f, .9f, edge.V[at]) * .22f); m.Color[at] = Vector3.Max(col * (1 + .28f * g), new(.004f)); m.Metal.V[at] = .15f * (1 - c); m.Rough.V[at] = Math.Clamp(.84f + .10f * g - .12f * (1 - c), .3f, 1); });
    }

    /// <summary>Oil paint on steel, brushed on over older coats. It has dulled, cracked and come off in chips with rust below. White here, so that a model gives it its color.</summary>
    private static void Paint(Matter m)
    {
        var strokes = m.Grow((u, v) => Fbm(u, v, 3, 90, 4, 1, .65f)); var chip = m.Grow((u, v) => { float a = u + .012f * Fbm(u, v, 14, 5, 2, .6f), b = v + .012f * Fbm(u, v, 14, 5, 3, .6f); float n = .5f + .5f * Fbm(a, b, 5, 5, 4, .6f), t = .5f + .5f * Fbm(a, b, 17, 5, 5, .62f), where = Smooth(.45f, .75f, .5f + .5f * Wave(u, v, 4, 4, 16)); return Max(Smooth(.715f, .724f, n), Smooth(0, .012f, t - .775f + .12f * where)); }); var lift = chip.Blur(5); var craze = m.Grow((u, v) => { var c = Cells(u + .004f * Fbm(u, v, 40, 3, 6), v + .004f * Fbm(u, v, 40, 3, 7), 60, 60, 8); return (1 - Smooth(.01f, .05f, c.Border)) * Smooth(.0f, .4f, Fbm(u, v, 5, 4, 9)); });
        var grit = m.Grow((u, v) => Fbm(u, v, 170, 3, 10, .75f)); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 6, 11, .56f)).Even(); var run = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 40, 2, 4, 12, .5f)).Even(); var scratch = m.Grow((u, v) => Scratches(u, v, 9, 13, .012f, .6f));
        Vector3 paint = Matter.Hex(0xdedbd2), dirt = Matter.Hex(0x8d8371), rust = Matter.Hex(0x6b3a21), orange = Matter.Hex(0x9c5a2b);
        m.Each((u, v, at) =>
        {
            float off = chip.V[at], near = lift.V[at], g = grit.V[at], stain = Smooth(.62f, .98f, run.V[at] * .6f + near * .7f + .25f * cloud.V[at]); m.Height.V[at] = (1 - off) * .00045f + strokes.V[at] * .00007f - craze.V[at] * .00012f * (1 - off) + off * g * .00020f - scratch.V[at] * .00006f; var col = Vector3.Lerp(paint, dirt, Math.Clamp(.30f * cloud.V[at] + .5f * craze.V[at] + .25f * scratch.V[at] + .10f * strokes.V[at], 0, 1)); col = Vector3.Lerp(col, orange, stain * .45f);
            col = Vector3.Lerp(col, Vector3.Lerp(rust, orange, Smooth(-.2f, .5f, g)) * (1 + .25f * g), off); m.Color[at] = Vector3.Max(col, new(.004f)); m.Rough.V[at] = Math.Clamp(float.Lerp(.46f + .22f * cloud.V[at] + .05f * strokes.V[at], .88f, off), .1f, 1);
        });
    }
}
