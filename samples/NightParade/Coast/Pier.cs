using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The pier of Amagaura. Feet have worn its boards bright up to the middle, and beyond that moss grows, because nobody likes to stand out there. At its end hangs a new
/// ladle on a red cord. Z runs out to sea and is 0 at the last board, X runs to the left of whoever looks out, and Y is 0 on the boards.
/// </summary>
internal static class Pier
{
    public const float Long = 31, Half = 1.05f, Head = 5.2f, Wide = 2.75f;
    /// <summary>How high the boards lie over the sea at rest.</summary>
    public const float High = 1.15f;
    public static readonly Vector3 Ladle = new(-2.42f, 0, -.42f), Moored = new(-4.05f, 0, -4.1f);

    private static readonly Look Trodden = new("cedar", new Wear(.30f, .35f, .02f, .8f) { Uneven = .9f, Tint = new(1.25f, 1.14f, 1.02f, 1) }), Lonely = new("cedar", new Wear(.65f, .16f, .55f, .9f) { Uneven = 1, Tint = new(.62f, .60f, .54f, 1) });
    private static readonly Look Pile = new("cedar", new Wear(.7f, .5f, .25f, .7f) { Uneven = 1, Relief = 1.4f, Tint = new(.46f, .42f, .37f, 1) }), Beam = new("cedar", new Wear(.75f, .4f, .3f, .7f) { Uneven = 1, Tint = new(.44f, .40f, .36f, 1) }), Shell = new("fieldstone", new Wear(.3f, .6f, 0, .8f) { Uneven = 1, Tint = new(1.5f, 1.45f, 1.35f, .3f) }, .4f, true), Weed = new("washi", new Wear(.3f, 0, 0, 1) { Both = true, Uneven = .6f, Tint = new(.045f, .062f, .018f, .2f) });
    private static readonly Look Clay = new("stoneware", new Wear(.55f, .5f, .12f, .6f) { Uneven = 1, Tint = new(1.15f, .80f, .60f, .8f) }), Netting = new("rope", new Wear(.4f, 0, 0, .7f) { Tint = new(.30f, .21f, .145f, .6f) }), Red = new("canvas", new Wear(.05f, 0) { Uneven = .3f, Tint = new(.80f, .045f, .028f, .1f) }), Bleached = new("rope", new Wear(.4f, 0) { Tint = new(.52f, .36f, .32f, .4f) }), New = new("hinoki", new Wear(.02f, .1f) { Uneven = .3f, Tint = new(1.18f, 1.0f, .78f, 1) });

    private static float Dice(int k) => Maker.Dice(k, 910);
    public static readonly House Made = new("coast-pier", (m, fine, _) => { Boards(m); Below(m, fine); Rack(m, fine); Bundle(m, fine); Pots(m, fine); Hanging(m, fine); }, 17) { Plain = 60 };

    private static bool Post(int i) => i % 2 == 1;

    // ---------------------------------------------------------------- what one stands on

    private static void Boards(Maker m)
    {
        float z = -Long; int k = 0;
        while (z < -.02f)
        {
            float w = Min(.13f + .17f * Dice(k), -z), at = z + w / 2; bool head = at > -Head; float half = head ? Wide : Half, used = Math.Clamp((-9 - at) / 7, 0, 1), old = Dice(k + 200); k++; z += w + .010f + .012f * Dice(k + 300);
            // One board is missing, and one is newer than all the others.
            if (k == 77) continue; bool fresh = k is 58 or 101;
            float a = half + .15f * Dice(k + 400) * Dice(k + 410), b = half + .15f * Dice(k + 500) * Dice(k + 510), tip = .018f * (Dice(k + 600) - .5f), up = -.026f + .014f * (Dice(k + 700) - .5f);
            var tone = fresh ? new Vector3(1.5f, 1.28f, 1.0f) : new Vector3(1, .97f, .93f) * (.74f + .46f * old);
            // The long boards of the head are laid in two pieces that meet over a beam.
            if (head) { float joint = .4f * (k % 2 * 2 - 1); m.Timber(Lonely, new(-a, up + tip, at), new(joint - .004f, up, at), w, .050f, Vector3.UnitZ, tone, .0035f, default, .010f); m.Timber(Lonely, new(joint + .004f, up + .003f, at), new(b, up - tip, at), w, .050f, Vector3.UnitZ, tone * (.86f + .3f * Dice(k + 800)), .0035f, default, .010f); }
            else m.Timber(used > .3f + .4f * Dice(k + 900) ? Trodden : Lonely, new(-a, up + tip, at), new(b, up - tip, at + .02f * (Dice(k + 950) - .5f)), w, .050f, Vector3.UnitZ, tone * (1 + .25f * used), .0035f, new(0, -.014f * used, 0), .010f);
        }
    }

    // ---------------------------------------------------------------- what carries it

    private static void Below(Maker m, Maker fine)
    {
        foreach (float x in (float[])[-.78f, .78f]) for (int i = 0; i < 6; i++) { float a = -Long + i * (Long - Head) / 6, b = a + (Long - Head) / 6 + .1f; m.Timber(Beam, new(x, -.135f, a), new(x + .02f * (Dice(i) - .5f), -.135f, b), .15f, .16f, Vector3.UnitX, new Vector3(1, .95f, .9f) * (.8f + .3f * Dice(i + 20)), .007f, default, .014f); }
        foreach (float x in (float[])[-2.45f, -.4f, .4f, 2.45f]) m.Timber(Beam, new(x, -.135f, -Head - .15f), new(x, -.135f, -.03f), .15f, .16f, Vector3.UnitX, null, .007f, default, .014f);
        int piles = 0;
        void Stand(float x, float z, bool tall)
        {
            // Below the tide it is black, there shells sit on it, and weed hangs from them.
            int k = piles++; float lean = .10f * (Dice(k + 40) - .5f), top = tall ? .62f + .35f * Dice(k + 50) : -.24f; Vector3 foot = new(x + lean * 2, -5.2f, z + .2f * (Dice(k + 60) - .5f)), head = new(x, top, z), way = (foot - head) / (top + 5.2f);
            m.Log(Pile, foot, head, .135f + .02f * Dice(k + 70), .112f + .015f * Dice(k + 75), new(.04f * (Dice(k + 80) - .5f), 0, .04f * (Dice(k + 85) - .5f)), new Vector3(1, .96f, .92f) * (.85f + .3f * Dice(k + 90)), .07f, 14);
            for (int i = 0; i < (m.Coarse ? 0 : 70); i++) { float y = -High + .12f - .75f * Pow(Dice(k * 80 + i + 1000), 1.4f), a = Dice(k * 80 + i + 3000) * Tau; var o = new Vector3(Cos(a), 0, Sin(a)); fine.Stone(Shell, head + way * (top - y) + o * .128f, new Vector3(.035f, .030f, .035f) * (.6f + .9f * Dice(k * 80 + i + 5000)), a, .8f, new Vector3(1, .98f, .92f) * (.5f + .7f * Dice(k * 80 + i + 7000)), 6); }
            for (int i = 0; i < (m.Coarse ? 0 : 16); i++) { float y = -High + .02f - .12f * Dice(k * 20 + i + 9000), a = Dice(k * 20 + i + 9400) * Tau; var from = head + way * (top - y) + new Vector3(Cos(a), 0, Sin(a)) * .13f; float l = .16f + .22f * Dice(k * 20 + i + 9800), w = .012f + .014f * Dice(k + i); var side = new Vector3(-Sin(a), 0, Cos(a)); fine.Sheet(Weed, (u, v) => from + side * ((u - .5f) * 2 * w * (1 - .6f * v) + .02f * Sin(v * 6 + i)) + new Vector3(Cos(a) * .02f * v, -l * v, Sin(a) * .02f * v), 1, 4, new(Cos(a), 0, Sin(a)), (u, v) => new(u * .05f, v * .3f)); }
            if (!tall) return;
            // Cut slanting, so that rain runs off, and ropes have eaten into it.
            for (int i = 0; i < 2; i++) if (Dice(k * 3 + i + 100) > .25f) fine.Lash(i == 0 ? Looks.Rope : Netting, new(x, .20f + .16f * i, z), Vector3.UnitY, .121f, .012f, 3 + i, i == 0);
        }
        for (int i = 0; i < 9; i++) { float z = -Long + 2.2f + i * 2.9f; if (z > -Head - .6f) break; foreach (int s in (int[])[-1, 1]) Stand(s * (Half + .02f), z, Post(i) && s < 0 || i % 3 == 2); m.Timber(Beam, new(-Half - .28f, -.30f, z), new(Half + .28f, -.30f, z), .17f, .15f, Vector3.UnitY, null, .008f, default, .014f); if (i > 1) { int s = i % 2 * 2 - 1; m.Timber(Beam, new(-s * Half, -.45f, z + .10f), new(s * Half, -1.5f, z + .10f), .10f, .055f, Vector3.UnitY, new(.8f, .76f, .72f), .005f); } }
        foreach (float z in (float[])[-Head + .25f, -2.6f, -.22f]) { foreach (float x in (float[])[-2.58f, -.85f, .85f, 2.58f]) if (z > -1 && x < -2 || Abs(x) > 2 && z < -4) Stand(x, z, true); else Stand(x, z, false); m.Timber(Beam, new(-Wide - .10f, -.30f, z), new(Wide + .10f, -.30f, z), .17f, .15f, Vector3.UnitY, null, .008f, default, .014f); }
        // The rope that holds the boat.
        fine.Cord(Looks.Rope, .016f, new(-2.60f, .30f, -Head + .25f), new(-2.95f, -.10f, -4.55f), new(-3.45f, -.34f, -3.3f), new(-3.95f, -.16f, -.98f));
        // A coil of it lies where somebody dropped it, and its end hangs through the boards.
        var coil = new Vector3[190]; for (int i = 0; i < coil.Length; i++) { float a = i * .21f, r = .24f - .035f * Sin(a * .37f) - .00035f * i; coil[i] = new(-1.55f + r * Cos(a), .016f + .010f * (i / 30) + .006f * Sin(a * 3.1f), -4.35f + r * .92f * Sin(a)); } fine.Tube(Looks.Rope, coil, _ => .0135f, new(.9f, .86f, .8f), 7, null, 0, true, .06f);
    }

    // ---------------------------------------------------------------- nets

    /// <summary>
    /// A net that hangs in folds over a pole along Z. Each cord of it is there, with knots where two of them cross.
    /// </summary>
    private static void Net(Maker m, float x, float top, float z0, float z1, float drop, int side, int seed, float gather)
    {
        float wide = z1 - z0; int across = (int)(wide * gather / .25f), down = (int)(drop / .19f);
        Vector3 At(float u, float v)
        {
            float z = u * across, fold = .5f + .5f * Sin(u * wide * 9.5f + 1.7f * Maker.Wave(u * 6, seed, 920)), sag = .16f * Sin(PI * Math.Clamp(u, 0, 1)) + .10f * Maker.Wave(u * 5, seed + 3, 921);
            float y = top - v * (drop + sag) - .018f * (1 - v), out_ = side * (.030f + (.05f + .17f * fold) * Pow(v, .6f) * (1 - .25f * v)); return new(x + out_, y, z0 + wide * u + .06f * v * Sin(u * wide * 9.5f + 1));
        }
        for (int i = -down; i <= across; i++) foreach (int s in (int[])[-1, 1])
        {
            var line = new List<Vector3>(); for (int k = 0; k <= down; k++) { float u = (s > 0 ? i + k : across - i - k) / (float)across; if (u is >= 0 and <= 1) line.Add(At(u, k / (float)down)); } if (line.Count < 2) continue;
            m.Tube(Netting, line.ToArray(), _ => .0085f, new Vector3(3.2f, 2.1f, 1.4f), 4, null, seed + i + 700, false, .02f);
        }
        // The lower cord carries sinkers of clay, the upper one floats of light wood.
        var hem = new Vector3[61]; var head = new Vector3[41]; for (int i = 0; i <= 60; i++) hem[i] = At(i / 60f, 1); for (int i = 0; i <= 40; i++) head[i] = At(i / 40f, .03f); m.Tube(Looks.Rope, hem, _ => .016f, null, 6, null, 0, true, .05f); m.Tube(Looks.Rope, head, _ => .014f, null, 6, null, 0, true, .05f);
        for (int i = 1; i < 8; i++) { var p = At(i / 8f, 1); m.Turned(Clay, p - new Vector3(0, .085f, 0), [new(.012f, 0), new(.038f, .010f), new(.046f, .055f), new(.036f, .105f), new(.012f, .115f)], new Vector3(.9f, .8f, .72f) * (.7f + .5f * Dice(seed + i)), 9, Quaternion.CreateFromYawPitchRoll(Dice(seed + i + 9) * 6, 0, .3f), .04f); }
        for (int i = 0; i < 7; i++) { var p = At((i + .5f) / 7, .05f) + new Vector3(side * .035f, 0, 0); Float(m, p, .3f * (Dice(seed + i + 20) - .5f), 0, seed + i); }
    }

    /// <summary>A float of light wood, as long as a hand, painted so that one finds it on the water.</summary>
    private static void Float(Maker m, Vector3 at, float lean, float turn, int own) => m.Box(Looks.Hinoki, new(.055f, .085f, .21f), Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), new Vector3(1.10f, .56f, .20f) * (.8f + .4f * Dice(own + 30)), .024f);

    /// <summary>The net for tomorrow, thrown together into one soft heap: broad folds, some of its cords over them, and the floats on top.</summary>
    private static void Bundle(Maker m, Maker fine)
    {
        Vector3 at = new(1.72f, .01f, -2.15f); Vector3 On(float a, float v) { float fold = Sin(a * 3 + 2.2f * v + .6f), r = .74f * v * (1 + .16f * Sin(a * 2 + 1) + .10f * fold * v); return at + new Vector3(Cos(a) * r, .44f * Pow(Max(0, 1 - v), .85f) * (1 + .35f * Sin(a * 2 + .4f) * v) + .055f * (1 + fold) * v * (1 - v) * 4, Sin(a) * r * 1.12f); }
        m.Sheet(Netting, (u, v) => On(u * Tau, v), m.Coarse ? 14 : 34, m.Coarse ? 5 : 10, Vector3.UnitY, (u, v) => new(u * 5, v * 1.2f), (u, v) => { float fold = .5f + .5f * Sin(u * Tau * 3 + 2.2f * v + .6f); return new(Vector3.Lerp(new(1.5f, 1.15f, 1.15f), new(3.9f, 2.6f, 1.7f), Mantis.Core.Easing.Smooth(Math.Clamp((fold - .35f) / .3f, 0, 1))) * (1.05f - .25f * v), 1); });
        for (int i = 0; i < 9; i++) foreach (int s in (int[])[-1, 1]) { var line = new Vector3[11]; for (int k = 0; k <= 10; k++) line[k] = On(i * Tau / 9 + s * k * .16f, .12f + .086f * k) + new Vector3(0, .012f, 0); fine.Tube(Netting, line, _ => .0105f, new(5.2f, 3.8f, 2.6f), 5, null, i, false, .02f); }
        for (int i = 0; i < 6; i++) { float a = i * 1.9f + .5f, v = .30f + .11f * i; Float(m, On(a, v) + new Vector3(0, .035f, 0), .5f * (Dice(i + 60) - .5f), a, i + 60); }
        var rope = new Vector3[25]; for (int i = 0; i < 25; i++) rope[i] = On(-.8f + i * .16f, .80f - .010f * i) + new Vector3(0, .025f, 0); fine.Tube(Looks.Rope, rope, _ => .020f, null, 7, null, 0, true, .05f);
    }

    private static void Rack(Maker m, Maker fine)
    {
        // Three posts with forks, a long cane in them, and a net over it that has dripped for an hour.
        const float x = 2.05f, top = 1.92f, z0 = -4.85f, z1 = -.75f;
        foreach (float z in (float[])[z0 + .12f, (z0 + z1) / 2, z1 - .12f]) { int k = (int)(z * -10); m.Log(Pile, new(x + .03f, -.30f, z), new(x, top + .05f, z), .052f, .040f, new(.02f, 0, .02f), new(1.35f, 1.25f, 1.12f), .08f, 11); foreach (int s in (int[])[-1, 1]) m.Log(Pile, new(x, top - .06f, z), new(x + s * .085f, top + .15f, z), .028f, .020f, default, new(1.35f, 1.25f, 1.12f), .1f, 8); fine.Lash(Looks.Rope, new(x, top - .02f, z), new(.2f, 1, 0), .046f, .007f, 5); if (k % 2 == 0) m.Log(Pile, new(x + .62f, -.02f, z + .1f), new(x + .03f, 1.15f, z), .034f, .028f, default, new(1.2f, 1.1f, 1), .08f, 9); }
        m.Bamboo(Looks.Bamboo, new(x, top + .055f, z0 - .35f), new(x, top + .045f, z1 + .40f), .031f, new(.72f, .66f, .56f)); if (m.Coarse) { foreach (int s in (int[])[-1, 1]) m.Sheet(Netting, (u, v) => new(x + s * .12f * v, top - 1.35f * v, float.Lerp(z0, z1, u)), 9, 3, new(s, 0, 0), (u, v) => new(u, v), null, null, (u, v) => ((int)(u * 9) + (int)(v * 3)) % 2 == 0); return; }
        Net(fine, x, top + .08f, z0 - .1f, z1 - .55f, 1.34f, -1, 40, 1.65f); Net(fine, x, top + .08f, z0 + .05f, z1 - .35f, 1.10f, 1, 90, 1.5f);
    }

    // ---------------------------------------------------------------- pots for octopus

    private static void Pot(Maker q) => q.Turned(Clay, default, [new(0, 0), new(.052f, .002f), new(.078f, .030f), new(.094f, .10f), new(.092f, .18f), new(.070f, .235f), new(.064f, .25f), new(.076f, .275f), new(.078f, .284f), new(.070f, .286f), new(.056f, .25f), new(.060f, .22f), new(.080f, .16f), new(.080f, .10f), new(0, .03f)], null, 26, null, .025f);

    private static void Pots(Maker m, Maker fine)
    {
        // They lie in a heap against the rack, each with a noose around its neck, and whoever lives in one tonight has time until morning.
        (float X, float Y, float Z, float Turn, float Lean)[] all = [(1.30f, 0, -4.62f, .4f, 0), (1.05f, 0, -4.86f, 2.1f, 0), (1.52f, 0, -4.36f, 1.2f, 0), (1.28f, .095f, -4.02f, 2.6f, PI / 2 - .05f), (1.02f, .095f, -4.32f, -.5f, PI / 2), (1.56f, .095f, -3.74f, 1.9f, PI / 2 + .04f)]; int k = 0;
        foreach (var (x, y, z, turn, lean) in all)
        {
            float tone = .72f + .5f * Dice(k++ + 120); Things.Put(m, new(x, y, z), turn, q => q.Turned(Clay, default, [new(0, 0), new(.052f, .002f), new(.078f, .030f), new(.094f, .10f), new(.092f, .18f), new(.070f, .235f), new(.064f, .25f), new(.076f, .275f), new(.078f, .284f), new(.070f, .286f), new(.056f, .25f), new(.060f, .22f), new(.080f, .16f), new(.080f, .10f), new(0, .03f)], new Vector3(1, .92f, .86f) * tone, 26, null, .025f), lean);
            Things.Put(fine, new(x, y, z), turn, q => q.Lash(Looks.Rope, new(0, .246f, 0), Vector3.UnitY, .066f, .006f, 3), lean);
        }
        for (int i = 0; i + 1 < all.Length; i++) { Vector3 a = new(all[i].X, .02f, all[i].Z), b = new(all[i + 1].X, .02f, all[i + 1].Z); fine.Cord(Looks.Rope, .0062f, a + new Vector3(-.10f, .01f, .06f), (a + b) / 2 + new Vector3(-.24f + .1f * Dice(i + 140), -.006f, .05f), b + new Vector3(-.09f, .01f, .03f)); }
        Things.Put(m, new(.72f, .002f, -4.72f), .3f, q => Things.Basket(q, .23f, .26f, Looks.Cane)); Things.Put(m, new(-1.9f, .002f, -3.45f), 1.1f, q => Things.Tub(q, .17f, .24f, true, .74f));
    }

    // ---------------------------------------------------------------- the ladle

    /// <summary>A thin cord with small loops in it, round where <see cref="Maker.Cord"/> would have corners.</summary>
    private static void Soft(Maker m, params ReadOnlySpan<Vector3> through) { var path = Mantis.Core.Curve.Through(through); var line = new Vector3[19]; for (int i = 0; i < 19; i++) line[i] = path.At(i * path.Length / 18).Position; m.Tube(Red, line, _ => .0048f, null, 7, null, 0, true, .03f); }

    private static void Hanging(Maker m, Maker fine)
    {
        // The last post is square and taller than the others, and its nail shines. Under it the wood is grooved by many cords.
        Vector3 foot = Ladle, nail = foot + new Vector3(.085f, 1.42f, -.02f); m.Timber(Lonely, foot - new Vector3(0, .9f, 0), foot + new Vector3(.02f, 1.68f, 0), .135f, .125f, Vector3.UnitX, new(1.0f, .94f, .86f), .006f, default, .016f); m.Turned(Lonely, foot + new Vector3(.02f, 1.675f, 0), [new(.090f, 0), new(.094f, .012f), new(.05f, .055f), new(0, .068f)], new(.8f, .76f, .7f), 4, Quaternion.CreateFromAxisAngle(Vector3.UnitY, PI / 4));
        var out_ = Vector3.Normalize(new(1, .22f, 0)); m.Tube(Looks.Steel, [nail - out_ * .05f, nail, nail + out_ * .098f], _ => .0062f, new(1.2f, 1.2f, 1.2f), 8, null, 0, true); m.Turned(Looks.Steel, nail + out_ * .095f, [new(0, 0), new(.013f, 0), new(.014f, .004f), new(0, .007f)], new(1.2f, 1.2f, 1.2f), 10, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -PI / 2));
        // What is left of the cords before: knots, bleached by salt, two loops of each.
        for (int i = 0; i < 9; i++) { float y = .016f * (Dice(i + 160) - .5f), a = -.9f + 1.8f * Dice(i + 170); var from = nail + out_ * (.006f + .0032f * i) + new Vector3(0, y * .2f, 0); fine.Tube(i < 6 ? Bleached : Red, [from + new Vector3(0, .008f, 0), from + new Vector3(.004f, -.01f, .012f * a), from + new Vector3(.006f, -.05f - .07f * Dice(i + 180), .03f * a), from + new Vector3(.005f, -.08f - .10f * Dice(i + 180), .035f * a)], t => .0032f * (1 - .3f * t), i < 6 ? new Vector3(1, 1, 1) * (.7f + .4f * Dice(i + 190)) : new(.75f), 6, null, 0, true); }
    }

    /// <summary>The ladle that hangs there now, apart from its post, because somebody may take it.</summary>
    public static readonly House Fresh = new("coast-ladle-new", (_, fine, _) => Newest(fine), 3) { Plain = 60 };
    private static void Newest(Maker fine)
    {
        // The new one: a cord that is tied twice, and a cup as wide as two hands, pale as bread.
        var m = fine; Vector3 nail = Ladle + new Vector3(.085f, 1.42f, -.02f), out_ = Vector3.Normalize(new(1, .22f, 0)); var at = nail + out_ * .080f; fine.Lash(Red, at, out_, .008f, .0062f, 2, false); var knot = at + new Vector3(.004f, -.050f, 0); foreach (float d in (float[])[0, -.060f]) { fine.Lash(Red, knot + new Vector3(0, d, 0), new(.2f, 1, .1f), .0085f, .0070f, 2, false); foreach (int s in (int[])[-1, 1]) Soft(fine, knot + new Vector3(0, d, 0), knot + new Vector3(.010f, d + .014f, s * .030f), knot + new Vector3(.014f, d - .004f, s * .058f), knot + new Vector3(.013f, d - .040f, s * .056f), knot + new Vector3(.008f, d - .030f, s * .026f), knot + new Vector3(.002f, d - .004f, 0)); }
        var ring = knot + new Vector3(.004f, -.175f, 0); foreach (int s in (int[])[-1, 1]) { Soft(fine, at + new Vector3(0, -.008f, s * .007f), knot + new Vector3(0, .002f, s * .003f), knot + new Vector3(.002f, -.09f, s * .010f), ring + new Vector3(0, .006f, s * .011f)); Soft(fine, knot + new Vector3(0, -.03f, 0), knot + new Vector3(.014f, -.115f, s * .034f), knot + new Vector3(.012f, -.225f, s * .044f)); }
        // It hangs by the end of its handle, with the cup below, and turns a little to the sea.
        Things.Put(m, ring, -1.05f, q => Dip(q, false));
    }

    /// <summary>A ladle with its handle upward. An open one has no bottom.</summary>
    internal static void Dip(Maker q, bool open)
    {
        const float l = .54f, r = .092f; q.Tube(New, [new(0, .026f, 0), new(0, -.02f, 0), new(.002f, -l * .5f, 0), new(0, -l - .11f, 0)], t => .0115f + .0025f * t, null, 10, (t, a) => 1 + .02f * Sin(a * 3 + t * 9), 0, true);
            // A cup of bent wood, sewn with bark where its ends meet. The handle goes through its wall.
            var tip = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, PI / 2 + .10f); q.Turned(New, new(.085f, -l - .055f, 0), [open ? new(r - .009f, .001f) : new(0, 0), new(r - .004f, 0), new(r, .004f), new(r * 1.03f, .142f), new(r * 1.03f - .004f, .146f), new(r * 1.03f - .008f, .143f), new(r - .008f, .012f), open ? new(r - .009f, .006f) : new(0, .010f)], new(1.04f, 1, .95f), 40, tip, ring: open); foreach (float h in (float[])[.028f, .118f]) q.Turned(New, new(.085f - h, -l - .055f - .1f * h, 0), [new(r, 0), new(r + .0045f, .001f), new(r + .0045f, .010f), new(r, .011f)], new(.62f, .42f, .26f), 40, tip, ring: true);
    }
    /// <summary>From the end of its handle down to the middle of its cup.</summary>
    public const float Grip = .595f;
    public static readonly House Whole = new("coast-ladle", (m, _, _) => Dip(m, false), .8f), Open = new("coast-ladle-open", (m, _, _) => Dip(m, true), .8f);
}
