using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The Maple Rest three winters after the fire. No roof and no walls are left: stones in rows where posts stood, one post by the door, black beams that fell inward, and outside the bar.
/// X and Z are those of the world, measured from the middle of the house, so that the hunt on this road can name points in it.
/// </summary>
internal static class Ruin
{
    private const float West = -2.55f, East = 2.6f, North = -2.25f, South = 1.45f;
    private static readonly Look Char = new("cedar", new Wear(.2f, 0) { Uneven = .9f, Relief = 1.6f, Tint = new(.075f, .070f, .068f, .25f) }), Singed = new("cedar", new Wear(.5f, .2f, .15f) { Uneven = 1, Tint = new(.30f, .24f, .20f, .8f) }), Cinder = new("ash", new Wear(0, 0) { Uneven = 1, Tint = new(.10f, .096f, .094f, .4f) }), Soot = new("loam", new Wear(.2f, 0) { Uneven = .8f, Relief = 1.3f, Tint = new(.17f, .165f, .16f, .55f) }, 1, true), Rust = new("rust", new Wear(.4f, .3f)) , Moss = new("fieldstone", new Wear(.5f, .1f, 1), 1, true);
    private static Vector3 Middle => field == default ? field = Ground.On(Isle.Of("teahouse").At) : field;
    private static float Dice(int k) => Maker.Dice(k, 490);
    private static Vector3 On(float x, float z, float up = 0) => new(x, Ground.Height(Middle.X + x, Middle.Z + z) - Middle.Y + up, z);

    /// <summary>The yard that somebody once dug into the slope. The island asks for it.</summary>
    public static float Level(float x, float z, float land)
    {
        const float high = 4.1f; float dx = (x + 311 - .6f) / 4.8f, dz = (z + 385 - .2f) / 3.8f, far = MathF.Sqrt(dx * dx + dz * dz); if (far >= 2.4f) return land; float t = Math.Clamp((far - 1) / 1.4f, 0, 1); t = t * t * (3 - 2 * t); return high + (land - high) * t;
    }

    private static readonly House Built = new("teahouse-ruin", (m, fine, _) => { Bones(m); Ashes(m, fine); Outside(m, fine); Life(m, fine); }, 7) { Plain = 22 };

    /// <summary>A timber that has burnt: black, eaten away, and at its broken end only splinters.</summary>
    private static void Burnt(Maker m, Vector3 a, Vector3 b, float wide, int seed, bool both = false, Look? look = null)
    {
        var way = Vector3.Normalize(b - a); var x = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(way, x); float l = Vector3.Distance(a, b); bool fine = wide > .09f; float cell = wide * .62f;
        // Fire leaves a skin of small cushions with cracks between them, and eats the edges first.
        float Skin(float turn, float s)
        {
            float c = Cos(turn), n = Sin(turn), flat = 1 / Pow(Pow(Abs(c), 7) + Pow(Abs(n), 7), 1 / 7f), gone = .16f * Maker.Wave(s * 2.3f + seed, turn * .9f, 498) + .10f * Maker.Wave(s * 7 + seed, c * 2 + n, 499); if (!fine) return (flat - .10f + gone) * wide / 2;
            float along = s / cell + .35f * Maker.Wave(s * 9, turn * 2, 500), row = Floor(along), about = turn / Tau * 6 + .5f * (row % 2) + .3f * Maker.Dice((int)row, 501), u = along - row, v = about - Floor(about); float edge = Min(Min(u, 1 - u), Min(v, 1 - v)), cushion = Min(1, edge * 4.5f); cushion = 1 - (1 - cushion) * (1 - cushion);
            return (flat - .10f + gone) * wide / 2 + wide * .11f * (cushion - .7f) * (.55f + .45f * Maker.Dice((int)row * 7 + (int)Floor(about), 502));
        }
        Vector3 At(float u, float v) { float s = v * l, turn = u * Tau; return a + way * s + (x * Cos(turn) + y * Sin(turn)) * Skin(turn, s); }
        m.Sheet(look ?? Char, At, fine ? m.Coarse ? 6 : 18 : m.Coarse ? 4 : 6, Math.Max(2, (int)(l / (m.Coarse ? .6f : fine ? cell * .34f : .30f))), y, (u, v) => new(v * l, u * wide * 3.6f), null, (u, v, n) => { var o = x * Cos(u * Tau) + y * Sin(u * Tau); return Vector3.Dot(n, o) < 0 ? -n : n; });
        for (int e = both ? 0 : 1; e < 2; e++) { var end = e == 0 ? a : b; var o = e == 0 ? -way : way; for (int i = 0; i < (m.Coarse ? 0 : fine ? 5 : 2); i++) { int k = seed * 31 + i + e * 9; var p = end + x * (wide * .7f * (Dice(k) - .5f)) + y * (wide * .7f * (Dice(k + 40) - .5f)); float r = wide * (.17f + .16f * Dice(k + 80)), h = wide * (.5f + 1.9f * Dice(k + 120)); m.Tube(Char, [p - o * .04f, p + o * h * .5f, p + o * h + x * (r * (Dice(k + 160) - .5f))], t => r * (1.05f - t), null, 4, (t, q) => 1 + .3f * Sin(q * 2 + k), 0, false); } }
    }

    private static void Bones(Maker m)
    {
        // Rows of stones, each with the dark round where a post stood.
        for (int i = 0; i < 5; i++) for (int k = 0; k < 4; k++) { if (i is > 0 and < 4 && k is > 0 and < 3) continue; float x = float.Lerp(West, East, i / 4f), z = float.Lerp(North, South, k / 3f); var p = On(x, z); m.Stone(Looks.Field, p + new Vector3(0, .02f, 0), new Vector3(.44f, .26f, .40f) * (.9f + .3f * Dice(i * 9 + k)), x * 3 + z, .7f, new(.58f, .55f, .52f)); m.Turned(Cinder, p + new Vector3(0, .135f, 0), [new(0, 0), new(.085f, 0), new(.075f, .010f), new(0, .012f)], null, 12, null, .05f); }
        (float X, float Z, float High)[] posts = [(East, South, 2.5f), (East, North, 1.1f), (-2.4f, 1.5f, .7f), (-2.5f, -2.3f, 1.6f), (0, -2.3f, .45f)]; for (int i = 0; i < posts.Length; i++) { var (x, z, high) = posts[i]; Burnt(m, On(x, z, .02f), On(x + .04f * (Dice(i) - .5f), z, high), .165f, i + 1); }
        // The post by the door kept a stump of the lintel, and in it the nail for the lantern.
        var lintel = On(East, South, 2.22f); Burnt(m, lintel + new Vector3(0, 0, .10f), lintel + new Vector3(0, -.02f, -.34f), .10f, 9); m.Tube(Rust, [lintel + new Vector3(.03f, .02f, -.20f), lintel + new Vector3(.10f, .03f, -.20f), lintel + new Vector3(.115f, .055f, -.20f)], _ => .0042f, null, 7, null, 0, true);
        // The ridge lies across, the beams that it carried fell over it, and thinner ones into the corners.
        Burnt(m, On(-2.35f, -2.05f, 1.35f), On(1.15f, .55f, .12f), .20f, 11, true); Burnt(m, On(-.9f, 1.25f, .10f), On(.35f, -1.75f, .72f), .14f, 12, true); Burnt(m, On(1.9f, -1.9f, .09f), On(-.4f, -1.55f, .16f), .13f, 13, true); Burnt(m, On(2.35f, -1.2f, .62f), On(.95f, .1f, .10f), .12f, 14, true); Burnt(m, On(-2.2f, .6f, .08f), On(-1.05f, -.65f, .60f), .11f, 15, true);
        for (int i = 0; i < 26; i++) { float a = Dice(i + 200) * Tau, l = .22f + .75f * Dice(i + 210), x = -2.1f + 4.1f * Dice(i + 220), z = -1.95f + 3.1f * Dice(i + 230); var o = new Vector3(Cos(a), 0, Sin(a)) * l / 2; var p = On(x, z, .05f + .05f * Dice(i + 240)); Burnt(m, p - o, p + o + new Vector3(0, .10f * (Dice(i + 250) - .3f), 0), .035f + .035f * Dice(i + 260), 20 + i, true, i % 5 == 0 ? Singed : null); }
    }

    private static void Ashes(Maker m, Maker fine)
    {
        // Ash that rain has beaten flat, thicker where the straw of the roof came down.
        m.Sheet(Soot, (u, v) => { float a = u * Tau, edge = 1 + .16f * Maker.Wave(Cos(a) * 2.1f, Sin(a) * 2.1f, 491) + .06f * Maker.Wave(Cos(a) * 9, Sin(a) * 9, 503); float x = Cos(a) * v * 2.95f * edge, z = -.4f + Sin(a) * v * 2.35f * edge; return On(x, z, (1 - Pow(v, 5)) * (.035f + .10f * Max(0, Maker.Wave(x * .9f, z * .9f, 492)) + .012f * Maker.Wave(x * 5, z * 5, 493)) - .04f * Pow(v, 5)); }, m.Coarse ? 24 : 48, m.Coarse ? 6 : 14, Vector3.UnitY, (_, _) => default, (u, v) => { float a = u * Tau; float w = .5f + .5f * Maker.Wave(Cos(a) * v * 4, Sin(a) * v * 4, 494); float pale = .8f + 3.4f * w * w * w, rim = Math.Clamp((v - .50f) / .42f + .25f * Maker.Wave(Cos(a) * v * 9, Sin(a) * v * 9, 504), 0, 1); return new(Vector3.Lerp(new(pale, pale * .98f, pale * .96f), new(3.4f, 2.9f, 2.4f), rim * rim), 1); });
        for (int i = 0; i < (m.Coarse ? 0 : 70); i++) { float a = Dice(i + 2000) * Tau, r = .75f + .45f * Dice(i + 2200); m.Stone(Char, On(Cos(a) * 2.95f * r, -.4f + Sin(a) * 2.35f * r, .012f), new Vector3(.055f, .03f, .04f) * (.4f + 1.3f * Dice(i + 2400)), a, .9f, null, 5); }
        // The hearth is whole. Its kettle lies beside it.
        for (int i = 0; i < 11; i++) { float a = i * Tau / 11; m.Stone(Looks.Field, On(-.95f + Cos(a) * .42f, -.25f + Sin(a) * .42f, .05f), new Vector3(.24f, .20f, .20f) * (.8f + .4f * Dice(i + 300)), -a, .7f, new(.36f, .34f, .32f), 14); }
        Put(fine, On(-.32f, .28f, .10f), 1.9f, TeaKettle, 1.35f); foreach (var (x, z, a) in ((float, float, float)[])[(.9f, -.9f, .4f), (-1.7f, -1.3f, 1.9f), (1.5f, .85f, 2.8f)]) m.Sheet(new Look("tatami", new Wear(.6f, 0) { Uneven = 1, Both = true, Tint = new(.20f, .17f, .14f, .8f) }), (u, v) => { float s = Sin(a), c = Cos(a), px = (u - .5f) * .74f, pz = (v - .5f) * .52f; float tear = .10f * Maker.Wave(u * 6, v * 6 + a, 495); px *= 1 + tear; pz *= 1 + tear; return On(x + px * c - pz * s, z + px * s + pz * c, .10f + .02f * Maker.Wave(u * 3, v * 3, 496)); }, 14, 10, Vector3.UnitY, (u, v) => new(u * .8f, v * .55f), null, null, (u, v) => Min(Min(u, 1 - u), Min(v, 1 - v)) < .10f + .10f * Maker.Wave(u * 9 + a, v * 9, 497));
        // Eight cups on a stone by the wall. Seven are full of rain. The eighth stands upside down.
        var shelf = On(-1.25f, North - .55f); fine.Slab(Looks.Field, shelf + new Vector3(0, .13f, 0), new(1.05f, .30f, .40f), .06f); for (int i = 0; i < 8; i++) { var p = shelf + new Vector3(-.36f + i * .103f, .285f, .03f * (Dice(i + 320) - .5f)); if (i == 7) { fine.Turned(Looks.Bowl, p, [new(0, .030f), new(.013f, .030f), new(.016f, .026f), new(.027f, .014f), new(.031f, 0), new(.028f, 0), new(0, .024f)], null, 16); continue; } Put(fine, p, i, q => Cup(q)); fine.Turned(Looks.Water, p + new Vector3(0, .0235f, 0), [new(0, 0), new(.0265f, 0), new(.0265f, .001f), new(0, .001f)], null, 14); }
    }

    private static void Outside(Maker m, Maker fine)
    {
        // The bar. The side that lay on the door is new wood, the other is coal. Its hooks sit on the outside of the post.
        var bar = On(3.42f, .1f, .085f); float turn = .25f; var along = new Vector3(Cos(turn), 0, -Sin(turn)); var across = new Vector3(Sin(turn), 0, Cos(turn)); m.Timber(Looks.Rubbed, bar - along * .78f + new Vector3(0, .022f, 0), bar + along * .78f + new Vector3(0, .028f, 0), .115f, .045f, across, new(1.0f, .86f, .70f), .003f); m.Timber(Char, bar - along * .785f - new Vector3(0, .020f, 0), bar + along * .785f - new Vector3(0, .014f, 0), .125f, .040f, across, null, .008f); Burnt(m, bar + along * .60f - new Vector3(0, .015f, 0), bar + along * .84f - new Vector3(0, .012f, 0), .085f, 17);
        foreach (float up in (float[])[1.04f]) { var hook = On(East + .085f, South - .02f, up); m.Tube(Rust, [hook + new Vector3(-.03f, 0, 0), hook + new Vector3(.03f, 0, 0), hook + new Vector3(.115f, -.03f, 0), hook + new Vector3(.125f, .02f, 0), hook + new Vector3(.125f, .085f, 0)], _ => .011f, null, 8, null, 0, true); m.Box(Rust, new(.008f, .15f, .06f), hook, null, .002f); for (int i = -1; i <= 1; i += 2) m.Turned(Looks.Iron, hook + new Vector3(.004f, i * .055f, 0), [new(.011f, 0), new(.009f, .006f), new(0, .008f)], null, 8, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -PI / 2)); }
        // The other hook hangs from what is left of its post, which lies where it fell, and the door lies on its face.
        Burnt(m, On(2.9f, -.95f, .09f), On(3.65f, -2.0f, .08f), .15f, 18, true); var fallen = On(3.18f, -1.36f, .17f); m.Tube(Rust, [fallen, fallen + new Vector3(.02f, .08f, 0), fallen + new Vector3(.09f, .11f, .03f), fallen + new Vector3(.12f, .04f, .04f)], _ => .011f, null, 8, null, 0, true);
        for (int i = 0; i < 6; i++) { var p = On(3.75f, -.55f + i * .135f, .055f); float l = .62f + .5f * Dice(i + 340); Burnt(m, p - new Vector3(.45f, 0, .1f), p + new Vector3(l - .45f, .01f, .12f), .062f, 50 + i, false, i % 2 == 0 ? Singed : null); m.Timber(Singed, p - new Vector3(.45f, 0, .1f), p + new Vector3(l - .5f, .012f, .11f), .13f, .026f, Vector3.UnitZ, new Vector3(.9f) * (.8f + .4f * Dice(i + 350)), .004f); }
        // A bench on which guests waited, grey and whole, and stones from the road to the door.
        Put(m, On(4.9f, 2.65f), 1.45f, q => Bench(q, 1.5f, .42f)); for (int i = 0; i < 5; i++) m.Slab(Moss, On(3.35f + i * .78f, 1.15f + .22f * Sin(i * 1.7f) + i * .10f, .03f), new Vector3(.58f, .13f, .46f) * (.85f + .3f * Dice(i + 360)), i * .7f);
        // Where the boards lean: a stone for the master, and for the maid only the ground.
        m.Stone(Looks.Field, On(-1.68f, 1.72f, .16f), new(.52f, .62f, .34f), .4f, .5f, new(.6f, .58f, .54f)); m.Stone(Moss, On(-.62f, 2.80f, .06f), new(.60f, .40f, .36f), 1.1f, .5f);
    }

    /// <summary>What has come since: moss, grass, and young maples, which like a place with light and ash.</summary>
    private static void Life(Maker m, Maker fine)
    {
        (float X, float Z, float High)[] young = [(-1.9f, .35f, 1.15f), (.55f, .95f, .55f), (1.7f, -.45f, .80f), (-.35f, -1.15f, .42f), (-3.1f, -.8f, 1.5f), (2.0f, 2.5f, .65f), (.9f, -2.9f, 1.25f), (-1.0f, 3.5f, .9f)];
        for (int i = 0; i < young.Length; i++)
        {
            var (x, z, high) = young[i]; var foot = On(x, z, .02f); Vector3 Stem(float t) => foot + new Vector3(.10f * high * Sin(t * 2.2f + i), high * t, .08f * high * Sin(t * 2.7f + i * 2)); m.Tube(Singed, [Stem(0), Stem(.35f), Stem(.7f), Stem(1)], t => .004f + .008f * high * (1 - t), new(1.15f, .85f, .75f), 6);
            int twigs = 4 + (int)(high * 9); for (int k = 0; k < twigs; k++) { float t = .28f + .72f * (k + .5f) / twigs, a = k * 2.4f + i, l = (.10f + .30f * high * (1.15f - t)); var p = Stem(t); var o = new Vector3(Cos(a), .28f, Sin(a)); var tip = p + o * l; fine.Tube(Singed, [p, tip], q => .0022f * (1.3f - q), new(1.3f, .8f, .7f), 4); for (int n = 0; n < 5; n++) Leaf(fine, Vector3.Lerp(p, tip, .35f + .16f * n) + new Vector3(0, .012f, 0), a + (n % 2 * 2 - 1) * .9f, .040f + .022f * Dice(i * 60 + k * 5 + n), i * 60 + k * 5 + n); }
        }
        for (int i = 0; i < 46; i++) { float a = Dice(i + 400) * Tau, r = 2.7f + 1.4f * Dice(i + 440); float x = Cos(a) * r * 1.05f, z = -.4f + Sin(a) * r * .85f; if (x > 2.7f && Abs(z - .6f) < 1.6f) continue; var p = On(x, z, -.02f); for (int k = 0; k < 9; k++) { float q = Dice(i * 9 + k + 500) * Tau, l = .16f + .28f * Dice(i * 9 + k + 900); var o = new Vector3(Cos(q), 0, Sin(q)); fine.Stalk(k % 3 == 0 ? Looks.Straw : Looks.Green, p + o * .02f, p + o * l * .45f + new Vector3(0, l, 0), .0045f, k % 3 == 0 ? new(.85f, .7f, .45f) : new(.7f, .9f, .55f), new Vector3(o.X, 0, o.Z) * -.05f); } }
        for (int i = 0; i < 90; i++) { float x = -3 + 6.5f * Dice(i + 1300), z = -2.7f + 5.4f * Dice(i + 1400); Leaf(fine, On(x, z, .055f + .03f * Dice(i + 1500)), Dice(i + 1600) * Tau, .045f + .02f * Dice(i + 1700), i + 1800); }
    }
    /// <summary>A maple leaf with five points, a little cupped.</summary>
    internal static void Leaf(Maker m, Vector3 at, float turn, float size, int seed)
    {
        float red = .75f + .5f * Dice(seed); var tone = new Vector4(5.6f * red, 1.15f * (.5f + 1.2f * Dice(seed + 7)), .9f, 1); Vector3 P(float a, float r) => at + new Vector3(Cos(turn + a) * r, r * .22f * Sin(seed + a), Sin(turn + a) * r) * size;
        int tips = m.Coarse ? 0 : 1; size *= 1.15f; for (int i = -tips; i <= tips; i++) { float a = i * .72f, l = i == 0 ? 1.1f : Abs(i) == 1 ? .95f : .62f; m.Quad(Looks.Leafy, at, P(a - .34f, l * .46f), P(a, l), P(a + .34f, l * .46f), Vector3.UnitY, tone, default, new(.01f, 0), new(.02f, .02f), new(0, .01f)); }
    }

    /// <summary>The three boards. One that was taken is gone from its place.</summary>
    private static readonly (string Id, House What)[] Boards =
    [
        ("shichi", new("board-shichi", (m, _, _) => { var p = On(-1.6f, 1.96f, .02f); Put(m, p, .15f, q => { q.Timber(Singed, new(0, 0, 0), new(0, .86f, 0), .165f, .026f, Vector3.UnitX, new(2.3f, 2.3f, 2.2f), .002f); Brushed.Write(q, "七", new(-.055f, .70f, .0145f), new(.11f, 0, 0), new(0, -.11f, 0), .13f); }, -.24f); }, 1)),
        ("rin", new("board-rin", (m, _, _) =>
        {
            Put(m, On(1.1f, -1.4f, .10f), .5f, q =>
            {
                q.Timber(Singed, new(0, 0, 0), new(0, .40f, 0), .125f, .020f, Vector3.UnitX, new(1.9f, 1.8f, 1.7f), .002f); foreach (int s in (int[])[-1, 1]) q.Timber(Char, new(s * .062f, -.01f, 0), new(s * .058f, .41f, 0), .016f, .026f, Vector3.UnitX, null, .004f); q.Timber(Char, new(-.06f, .405f, 0), new(.06f, .395f, 0), .022f, .026f, Vector3.UnitY, null, .005f);
                Brushed.Write(q, "リン", new(-.033f, .36f, .0115f), new(.066f, 0, 0), new(0, -.066f, 0), .13f); void Cut(float ax, float ay, float bx, float by) => q.Timber(Looks.Comb, new(ax, ay, .0105f), new(bx, by, .0105f), .0028f, .0016f, Vector3.UnitX + new Vector3(.01f, .02f, 0), new(1.2f, 1.0f, .8f), .0001f);
                // A lantern, seven strokes, and an eighth that stops.
                Cut(-.012f, .165f, .012f, .165f); Cut(-.018f, .155f, -.018f, .115f); Cut(.018f, .155f, .018f, .115f); Cut(-.012f, .165f, -.018f, .155f); Cut(.012f, .165f, .018f, .155f); Cut(-.018f, .115f, .018f, .115f); Cut(0, .185f, 0, .165f); for (int i = 0; i < 8; i++) Cut(-.040f + i * .0115f, .085f, -.041f + i * .0115f, i == 7 ? .074f : .045f);
            }, -.42f);
        }, 1)),
        ("maple", new("board-maple", (m, _, _) => Put(m, On(-.4f, 3.02f, .03f), .06f, q => { q.Timber(Singed, new(0, 0, 0), new(0, .95f, 0), .30f, .038f, Vector3.UnitX, new(1.8f, 1.7f, 1.6f), .004f); q.Timber(Char, new(.10f, .90f, 0), new(.16f, .97f, 0), .10f, .044f, null, null, .006f); Brushed.Write(q, "カエデ", new(-.095f, .84f, .0215f), new(.19f, 0, 0), new(0, -.19f, 0), .13f); }, -.30f), 1))
    ];

    public static void Solids(Plan plan)
    {
        void Solid(float x, float z, float wide, float deep, float high) => plan.Box(Middle + On(x, z, -.1f), new(wide, high + .1f, deep), 0, new(1, 1, 1, 0));
        Solid(East, South, .22f, .22f, 2.5f); Solid(East, North, .22f, .22f, 1.1f); Solid(-2.4f, 1.5f, .22f, .22f, .7f); Solid(-2.5f, -2.3f, .22f, .22f, 1.6f); Solid(-1.75f, -1.6f, .9f, .7f, .95f); Solid(-1.25f, North - .55f, 1.05f, .42f, .28f); Solid(4.9f, 2.65f, .5f, 1.5f, .42f);
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 220) return; var at = Matrix4x4.CreateTranslation(Middle); Built.Draw(canvas, at); if (far > 45) return;
        foreach (var (id, what) in Boards) if (game.Fact("lantern.name") != id) what.Draw(canvas, at);
    }
}
