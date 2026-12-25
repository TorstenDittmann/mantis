using System.Numerics;
using static System.MathF;
using static Noise;

/// <summary>What grows in a field and becomes a house: thatch, tatami, mats, and paper from bark.</summary>
static class ReedWorks
{
    public static readonly Recipe[] All =
    [
        new("thatch", "reed.cs", 1.2f, 1.2f, 1024, Thatch), new("reedends", "reed.cs", .5f, .5f, 1024, Ends), new("tatami", "reed.cs", .30f, .30f, 1024, Tatami), new("mat", "reed.cs", .40f, .40f, 1024, Mat),
        new("washi", "reed.cs", .60f, .60f, 1024, Washi), new("straw", "reed.cs", .24f, .12f, 1024, Bundle),
    ];

    /// <summary>One layer of stalks that run down along v and lean a little: how high, which stalk, and how far along it is.</summary>
    private static (float High, float Id) Stalks(float u, float v, int n, int seed, float lean, int lengths)
    {
        float x = (u + lean * Fbm(u, v, 5, 3, 3, seed) + .25f * lean * Wave(u, v, 23, 9, seed + 1)) * n; int i = (int)Floor(x); float best = -1, id = 0;
        for (int k = -1; k <= 1; k++) { int c = ((i + k) % n + n) % n; float mid = i + k + .5f + .5f * (Dice(c, 0, seed + 2) - .5f), w = .42f + .35f * Dice(c, 1, seed + 2), d = Abs(x - mid) / w; if (d >= 1) continue; float along = v * lengths + Dice(c, 2, seed + 2); int part = (int)Floor(along); float a = along - part; int p = (part % lengths + lengths) % lengths; float h = Sqrt(1 - d * d) * (.35f + .65f * Dice(c, p + 7, seed + 3)) * (.55f + .45f * Smooth(0, .06f, a)) + .35f * a * Dice(c, p + 3, seed + 4); if (h > best) { best = h; id = Dice(c, p + 19, seed + 5); } }
        return (best, id);
    }

    /// <summary>A roof of reed after twenty winters: stalks that run down, combed, grey and brown, broken and sunk, with moss starting in the damp places. Down is along v.</summary>
    private static void Thatch(Matter m)
    {
        var high = new Field(m.Size); var id = new Field(m.Size); m.Each((u, v, at) => { var a = Stalks(u, v, 190, 1, .030f, 5); var b = Stalks(u, v, 120, 30, .045f, 4); var c = Stalks(u, v, 300, 60, .025f, 7); float h = a.High, i = a.Id; if (b.High * 1.15f - .25f > h) (h, i) = (b.High * 1.15f - .25f, b.Id); if (c.High * .8f > h) (h, i) = (c.High * .8f, c.Id); high.V[at] = h; id.V[at] = i; });
        var sunk = m.Grow((u, v) => Fbm(u, v, 7, 3, 5, 80, .55f)); var tuft = m.Grow((u, v) => Fbm(u, v, 34, 7, 4, 81, .6f)); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 6, 82, .57f)).Even();
        m.Each((u, v, at) => m.Height.V[at] = Max(high.V[at], -.3f) * .0052f + sunk.V[at] * .016f + tuft.V[at] * .008f); var low = m.Hollow(.02f);
        Vector3 grey = Matter.Hex(0x7a7060), pale = Matter.Hex(0xa89a7c), brown = Matter.Hex(0x5a452e), dark = Matter.Hex(0x1c1611);
        m.Each((u, v, at) => { float i = id.V[at], c = cloud.V[at], h = high.V[at]; var col = i < .3f ? Vector3.Lerp(brown, grey, i / .3f) : Vector3.Lerp(grey, pale, (i - .3f) / .7f * (i > .85f ? 1.2f : .7f)); col = Vector3.Lerp(col, brown, .30f * c); col *= .55f + .55f * Smooth(-.1f, 1, h); col = Vector3.Lerp(col, dark, Math.Clamp(low.V[at] * .95f, 0, .92f)); m.Color[at] = Vector3.Max(col, new(.005f)); m.Rough.V[at] = .92f - .08f * h; });
    }

    /// <summary>The cut edge of a thatched roof, seen from below: thousands of stalks end on, straw-coloured inside, dark between.</summary>
    private static void Ends(Matter m)
    {
        var round = m.Grow((u, v) => { var c = Cells(u, v, 92, 92, 1, .85f); float r = .34f + .16f * Of(c.Id, 1); return c.Near < r ? .4f + .6f * Of(c.Id, 2) - .55f * Smooth(r * .62f, r * .3f, c.Near) * (Of(c.Id, 3) > .35f ? 1 : 0) : -.6f; }); var id = m.Grow((u, v) => Of(Cells(u, v, 92, 92, 1, .85f).Id, 4)); var wave = m.Grow((u, v) => Fbm(u, v, 5, 14, 4, 5)); var layer = m.Grow((u, v) => { float p = v * 7 + .35f * Wave(u, v, 4, 5, 6); return 1 - Smooth(.02f, .16f, Abs(p - Round(p))); });
        m.Each((u, v, at) => m.Height.V[at] = round.V[at] * .0026f + wave.V[at] * .005f - layer.V[at] * .003f); m.Height = m.Height.Blur(.7f); var low = m.Hollow(.006f); Vector3 straw = Matter.Hex(0xa98f5e), smoke = Matter.Hex(0x4a3823), dark = Matter.Hex(0x140e09);
        m.Each((u, v, at) => { var col = Vector3.Lerp(smoke, straw, Math.Clamp(id.V[at] * 1.1f + .2f * wave.V[at], 0, 1)); col = Vector3.Lerp(col, dark, Math.Clamp(low.V[at] * .9f + (round.V[at] < 0 ? .75f : 0) + layer.V[at] * .35f, 0, .95f)); m.Color[at] = Vector3.Max(col, new(.004f)); m.Rough.V[at] = .9f; });
    }

    /// <summary>The cover of a tatami: rush, woven in fine double ribs over hemp threads, gone from green to gold, darker where people sit. Ribs run along v.</summary>
    private static void Tatami(Matter m)
    {
        const int Ribs = 40, Rush = 150; var rush = m.Grow((u, v) => { float y = (v + .0016f * Wave(u, v, 30, 20, 1)) * Rush; int j = (int)Floor(y), w = (j % Rush + Rush) % Rush; float a = y - j - .5f, x = u * Ribs * 1f; float phase = Cos(PI * (x + (w & 1))); return Sqrt(Max(0, 1 - a * a * 3.4f)) * (.55f + .45f * Abs(phase)) * (.8f + .4f * Dice(w, 1, 2)); }); var tone = m.Grow((u, v) => { int w = ((int)Floor(v * Rush) % Rush + Rush) % Rush; return .55f * Dice(w, (int)(u * 7) , 3) + .45f * Dice(w, 0, 4); }).Blur(3, 0); var groove = m.Grow((u, v) => { float x = u * Ribs * .5f, f = x - Floor(x); return 1 - Smooth(.02f, .10f, Min(f, 1 - f)); }); var worn = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 4, 5, 5, .6f)).Even(); var fibre = m.Grow((u, v) => Fbm(u, v, 40, 700, 2, 6, .7f));
        m.Each((u, v, at) => m.Height.V[at] = rush.V[at] * .00055f - groove.V[at] * .00045f + fibre.V[at] * .00003f); Vector3 gold = Matter.Hex(0xb79c5f), green = Matter.Hex(0x9a9560), brown = Matter.Hex(0x8a6a3a), dark = Matter.Hex(0x3a2c18);
        m.Each((u, v, at) => { float t = tone.V[at], w = worn.V[at]; var col = Vector3.Lerp(gold, green, Smooth(.5f, .9f, t) * .55f); col = Vector3.Lerp(col, brown, Smooth(.75f, .3f, t) * .22f + .25f * Smooth(.6f, 1, w)); col *= 1 + .16f * fibre.V[at]; col = Vector3.Lerp(dark, col, Smooth(.12f, .75f, rush.V[at]) * (1 - .55f * groove.V[at])); m.Color[at] = col; m.Rough.V[at] = Math.Clamp(.56f + .16f * w + .2f * (1 - rush.V[at]), .3f, 1); });
    }

    /// <summary>A mat of rice straw as farmers weave it at night: thick bundles across, thin twisted cords along v every few centimetres, ends sticking out.</summary>
    private static void Mat(Matter m)
    {
        const int Rows = 30, Cords = 8; var way = m.Grow((u, v) => .10f * Fbm(u, v, 12, 3, 1)); var straw = m.Grow((u, v) => Dice((int)(u * m.Size) / 2, (int)(v * m.Size) / 2, 2) > .7f ? 1 : 0).Blur(2).Comb(way, 60).Even(); var body = m.Grow((u, v) => { float y = v * Rows + .20f * Wave(u, v, 5, 4, 3); int j = (int)Floor(y), w = (j % Rows + Rows) % Rows; float a = y - j - .5f, x = u * Cords, f = x - Floor(x) - .5f; bool over = ((w + (int)Floor(x)) & 1) == 0; float pinch = Exp(-f * f * 60); return Sqrt(Max(0, 1 - a * a * (3.2f + 1.5f * pinch))) * (1 - .35f * pinch * (over ? 1 : .2f)); }); var cord = m.Grow((u, v) => { float x = u * Cords + .06f * Wave(u, v, 8, 30, 4), f = x - Floor(x) - .5f, y = v * Rows * .5f; float d = Abs(f) / .055f; return d < 1 ? Sqrt(1 - d * d) * (.7f + .3f * Abs(Sin(PI * (y * 3 + f * 9)))) * (.35f + .65f * Pow(.5f + .5f * Cos(Tau * (y + .5f * ((int)Floor(x) & 1))), 1)) : 0; }); var loose = m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), 5) > .9965f ? 1 : 0).Comb(m.Grow((u, v) => 1.2f * Fbm(u, v, 9, 3, 6)), 70).Even();
        m.Each((u, v, at) => m.Height.V[at] = body.V[at] * .0040f + straw.V[at] * .0011f * body.V[at] + cord.V[at] * .0026f + loose.V[at] * .0014f); m.Height = m.Height.Blur(1.4f); var low = m.Hollow(.008f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 5, 5, 7)).Even();
        m.Each((u, v, at) => { var col = Vector3.Lerp(Matter.Hex(0x85693c), Matter.Hex(0xc7aa6c), Math.Clamp(straw.V[at] * .75f + loose.V[at] * .5f + .15f * cloud.V[at], 0, 1)); col = Vector3.Lerp(col, Matter.Hex(0x9a7d4c), Smooth(.2f, .7f, cord.V[at]) * .6f); m.Color[at] = Vector3.Lerp(col, Matter.Hex(0x241a0e), Math.Clamp(low.V[at] * .9f + Smooth(.35f, 0, body.V[at] + cord.V[at]) * .5f, 0, .92f)); m.Rough.V[at] = .82f; });
    }

    /// <summary>Paper from mulberry bark, as on a sliding door: long fibres in knots and curls, thicker clouds, a yellow of age. Thick places let less light through, and that is the height.</summary>
    private static void Washi(Matter m)
    {
        Field Fibres(int seed, float chance, int reach, int f, float bend) => m.Grow((u, v) => Dice((int)(u * m.Size), (int)(v * m.Size), seed) > chance ? 1 : 0).Comb(m.Grow((u, v) => bend * Fbm(u, v, f, 3, seed + 1)), reach).Even(); Field fine = Fibres(1, .96f, 26, 26, 7), mid = Fibres(4, .995f, 60, 11, 8), big = Fibres(7, .99965f, 130, 7, 7); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 10, 5, 10, .6f)).Even(); var age = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 3, 5, 11)).Even();
        m.Each((u, v, at) => { float t = .34f * cloud.V[at] + .24f * fine.V[at] + .30f * mid.V[at] + .55f * Smooth(.15f, .8f, big.V[at]); m.Height.V[at] = t * .00009f; var col = Vector3.Lerp(Matter.Hex(0xe3dac3), Matter.Hex(0xc9b78f), Smooth(.2f, 1.2f, age.V[at]) * .35f); col *= .93f + .05f * fine.V[at] + .06f * mid.V[at]; col = Vector3.Lerp(col, Matter.Hex(0xb79f73), .30f * Smooth(.3f, .9f, big.V[at])); m.Color[at] = col; m.Rough.V[at] = .86f; });
    }

    /// <summary>A bundle or a twisted cord of rice straw, its length along u: single stalks, flat and shining, with some that have come loose.</summary>
    private static void Bundle(Matter m)
    {
        var high = new Field(m.Size); var id = new Field(m.Size); m.Each((u, v, at) => { var a = Stalks(v, u, 30, 1, .03f, 2); var b = Stalks(v, u, 46, 30, .05f, 3); (high.V[at], id.V[at]) = a.High > b.High * .9f ? a : (b.High * .9f, b.Id); }); var fibre = m.Grow((u, v) => Fbm(u, v, 8, 220, 3, 5, .65f)); m.Each((u, v, at) => m.Height.V[at] = Max(high.V[at], -.2f) * .0024f + fibre.V[at] * .00008f); var low = m.Hollow(.004f);
        m.Each((u, v, at) => { var col = Vector3.Lerp(Matter.Hex(0x8d7142), Matter.Hex(0xd3b873), id.V[at]) * (1 + .22f * fibre.V[at]); m.Color[at] = Vector3.Max(Vector3.Lerp(col, Matter.Hex(0x22180c), Math.Clamp(low.V[at] * .9f, 0, .92f)), new(.004f)); m.Rough.V[at] = .62f + .15f * id.V[at]; });
    }
}
