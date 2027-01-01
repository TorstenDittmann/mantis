using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// A rock in the middle of the bay, with a small shrine on it, a red gate that stands in the sea before it, and a stair that ends in the water. When the sea falls, five more steps come out.
/// Ume, who has the shrine, waited on the shore and died there. Her husband is still out in the water. Every low tide he brings her rice, as far up as he can go, and that is the lowest step.
/// Somebody has to carry the bowl up the rest of the way.
/// X runs along the shore, Z to the stair and the gate, Y is 0 at the full sea. Facts: "rock.bowl" is empty, then hand, up, two, ate and top; "rock.end" is fed.
/// </summary>
internal static class DryStep
{
    public static readonly Vector3 Middle = new(-174, Isle.Sea, 700); private static readonly Vector3 Front = Exact.Unit(new Vector3(-62, 0, -54));
    private static readonly Matrix4x4 Set = Matrix4x4.CreateRotationY(Atan2(Front.X, Front.Z)) * Matrix4x4.CreateTranslation(Middle);
    public static Vector3 On(float x, float y, float z) => Vector3.Transform(new(x, y, z), Set);
    internal static Vector3 In(Vector3 p) { var d = p - Middle; float s = Front.X, c = Front.Z; return new(d.X * c - d.Z * s, d.Y, d.X * s + d.Z * c); }

    // The stair: each step, and the gate before it.
    public const float Rise = .19f, Tread = .36f, Top = 1.72f, First = 1.70f, Half = .92f, Gate = 13.2f, Legs = 2.15f; private const int Steps = 15;
    /// <summary>How high a step is and where its middle lies. The first one is the highest.</summary>
    private static (float Y, float Z) Step(int i) => (Top - Rise * (i + 1), First + Tread * (i + .5f));
    /// <summary>The lowest step that he reaches. It is dry for two hours around the lowest water.</summary>
    private const int Low = 10; private static readonly Vector3 House_ = new(0, Top, -1.35f);

    // ---------------------------------------------------------------- the shapes

    private static readonly Look Reef = new("fieldstone", new Wear(.35f, .5f, .10f) { Uneven = 1, Tint = new(.60f, .62f, .61f, .7f) }, 1.1f, true), Hewn = new("granite", new Wear(.6f, .7f, .22f) { Uneven = .95f, Relief = .9f, Tint = new(.80f, .81f, .79f, .7f) }, .5f, true), Grey = new("cedar", new Wear(.6f, .45f, .22f) { Uneven = 1, Tint = new(.62f, .62f, .60f, .8f) }),
        Red = new("cedar", new Wear(.75f, .25f, .10f, .5f) { Uneven = 1, Tint = new(.62f, .13f, .055f, .82f) }), Dark = new("cedar", new Wear(.8f, .4f, .4f, .4f) { Uneven = 1, Tint = new(.23f, .20f, .16f, .8f) }), Cut = new("granite", new Wear(.6f, 0) { Tint = new(.10f, .09f, .08f, .5f) }, .5f), Damp = new("ash", default) { Plain = new(new(.017f, .018f, .017f, 1), 0, .12f) }, White = new("lime", new Wear(.35f, .35f) { Uneven = .9f, Tint = new(.86f, .84f, .78f, .8f) });
    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>How far the rock reaches at an angle and a height. It has broken along flat faces, and it lies in beds, some of which the sea has eaten more than others.</summary>
    private static float Reach(float a, float y)
    {
        float deep = Top - y, least = 0; const int Faces = 9;
        for (int k = 0; k < Faces; k++) { float at = (k + .62f * (Maker.Dice(k, 4401) - .5f)) / Faces * Tau, c = Cos(a - at); if (c < .08f) continue; float front = Pow(MathF.Max(0, Sin(at)), 3), far = (2.75f + .75f * (Maker.Dice(k, 4402) - .4f)) * (1 - .06f * front) + deep * (.16f + .30f * Maker.Dice(k, 4403) + .30f * front); least += Pow(far / c, -14); }
        float r = Pow(least, -1 / 14f), bed = (y + .16f * Sin(a * 1 + 1) + .05f * Sin(a * 5)) / .62f, on = bed - Floor(bed), into = Maker.Dice((int)Floor(bed) + 40, 4404) * .34f, next = Maker.Dice((int)Floor(bed) + 41, 4404) * .34f;
        return r - (into + (next - into) * S(.86f, 1, on)) * S(.15f, .6f, deep) - .13f * Exp(-on * on * 160) * S(.2f, .6f, deep) + .10f * Maker.Wave(a * 4, y * 2.4f, 4405) + .035f * Maker.Wave(a * 17, y * 7, 4406);
    }
    /// <summary>The rock: steep, broken, flat only where people have made it flat, and long toward the stair.</summary>
    private static Vector3 Rock(float u, float v)
    {
        float a = u * Tau, c = Cos(a), s = Sin(a), top = Min(1, v / .42f), down = Max(0, (v - .42f) / .58f); float y = Top - .16f - 7.4f * down, r = Reach(a, y) * (v < .42f ? top : 1); var o = new Vector2(c, s) * r;
        if (down <= 0) { float edge = S(.80f, 1, top); y = Top - .03f - .13f * edge + (1 - edge) * (.07f * Maker.Wave(o.X * 1.3f, o.Y * 1.3f, 4407) * S(.3f, .7f, top) + .03f * Maker.Wave(o.X * 5, o.Y * 5, 4408) + .55f * S(-.35f, -.9f, s) * S(.62f, .80f, top) * (.45f + .55f * MathF.Max(0, Maker.Wave(c * 3.4f, 1, 4409)))); }
        // The stair lies in the rock and not under it.
        float line = o.Y < First ? 99 : Top - Rise * (1 + (o.Y - First) / Tread) - .16f; return new(o.X, Min(y, line + 7 * S(Half + .10f, Half + .85f, Abs(o.X))), o.Y);
    }
    private static void Stands(Maker m, Maker fine)
    {
        m.Sheet(Reef, Rock, 120, 76, Vector3.UnitY, (u, v) => { var p = Rock(u, v); return v < .42f ? new(p.X, p.Z) : new(u * 22, p.Y + 9); }, (u, v) =>
        {
            // Where the sea goes up and down it is white with shells, and below that dark with weed.
            var p = Rock(u, v); float dice = .5f + .5f * Maker.Wave(p.X * 4 + p.Z * 3, p.Y * 5, 4408), band = S(-.95f, -.55f, p.Y) * (1 - S(-.10f, .30f, p.Y)) * S(.30f, .62f, dice), weed = 1 - S(-1.05f, -.60f, p.Y + .3f * dice), wet = 1 - S(.05f, .55f, p.Y); var tone = Vector3.One * (.90f + .34f * Maker.Wave(p.X * 1.7f, p.Z * 1.7f + p.Y, 4409)) * (1 - .42f * wet);
            return new(Vector3.Lerp(Vector3.Lerp(tone, new(2.2f, 2.15f, 1.95f), band * .75f), new(.36f, .44f, .20f), weed * .85f), 1);
        }, (u, v, n) => { var p = Rock(u, v); return v < .42f ? n.Y < 0 ? -n : n : Vector3.Dot(n, new(p.X, 0, p.Z)) < 0 ? -n : n; });
        // The stair: long stones, hollow in the middle, and each one a little different.
        for (int i = 0; i < Steps; i++)
        {
            var (y, z) = Step(i); float dry = S(-.2f, .5f, y); int k = i; float tilt = .018f * (Maker.Dice(i, 4410) - .5f);
            m.Slab(Hewn, new(.05f * (Maker.Dice(i, 4411) - .5f), y - .17f, z - .05f), new(Half * 2 + .10f * Maker.Dice(i, 4412), .34f, Tread + .13f), tilt, Vector3.One * (.70f + .24f * dry) * (y < -.55f ? new Vector3(.80f, .95f, .66f) : Vector3.One), 18, p => -.030f * Exp(-p.X * p.X * 5) * (.6f + .5f * Maker.Dice(k, 4413)), 24);
            // Only here and there a piece of the rock has stayed beside it.
            foreach (int s in (int[])[-1, 1]) { float d = Maker.Dice(i, (uint)(4414 + s)); if (d < .45f) continue; Broken(m, new(s * (Half + .20f + .28f * d), y - 1.75f, z), new(.55f + .75f * d, 1.85f + .45f * Maker.Dice(i, (uint)(4416 + s)), .5f + .7f * d), s * (.3f + .5f * d), s * -.16f, i * 5 + s + 300); }
        }
        // The stair is masonry: rows of blocks on both sides, down to the bed of the bay.
        for (int row = 0; row < 12; row++)
        {
            float y = Top - .30f - row * .44f, end = First + Tread * ((Top - y - .22f) / Rise - .1f); if (y < -1.3f) end = First + Tread * Steps + .02f; int block = 0;
            for (float z = 1.2f + .3f * Maker.Dice(row, 4460); z < end - .15f; block++) { int id = row * 31 + block; float wide = Min(.60f + .75f * Maker.Dice(id, 4462), end - z); foreach (int s in (int[])[-1, 1]) m.Slab(Hewn, new(s * (Half - .12f + .05f * Maker.Dice(id, 4463 + (uint)(s + 1))), y - .21f, z + wide / 2), new(.50f, .43f, wide - .012f), 0, new Vector3(.62f + .30f * Maker.Dice(id, 4464)) * (.62f + .38f * S(-.3f, .5f, y)) * (y < -.4f ? new Vector3(.85f, 1, .7f) : Vector3.One), 5 + id, null, 10); z += wide; }
            if (y < -1.2f) for (int k = 0; k < 3; k++) m.Slab(Hewn, new((k - 1) * .60f, y - .21f, First + Tread * Steps - .2f), new(.59f, .43f, .5f), 0, new(.45f, .55f, .38f), 5 + k + row, null, 10);
        }
        // Shells and weed on whatever the sea covers. Shells keep to the corners, where nobody steps.
        for (int i = 0; i < 200; i++) { int step = 9 + (int)(5.99f * Maker.Dice(i / 4, 4420)), s = i / 4 % 2 * 2 - 1; var (y, z) = Step(step); float x = s * (Half - .03f - .22f * Pow(Maker.Dice(i / 4, 4421), 2)) + .10f * (Maker.Dice(i, 4424) - .5f), big = .020f + .026f * Maker.Dice(i, 4423); if (Abs(x) > Half + .02f) continue; fine.Stone(White, new(x, y + big * .3f, z - Tread * .36f + .16f * Pow(Maker.Dice(i, 4422), 2)), new(big * 1.2f, big * 1.1f, big * 1.2f), i, .3f, new Vector3(.42f, .42f, .38f) * (.7f + .6f * Maker.Dice(i, 4425)), 6); }
        for (int i = 0; i < 150; i++) { float u = Maker.Dice(i, 4424); var p = Rock(u, .42f + .58f * Maker.Dice(i, 4425)); for (int t = 0; t < 14 && (p.Y > -.30f || p.Y < -1.3f); t++) p = Rock(u, .42f + .58f * Maker.Dice(i * 17 + t, 4426)); if (Abs(p.X) < Half + .2f && p.Z > 0) continue; var out_ = Vector3.Normalize(new Vector3(p.X, 0, p.Z)); m.Stalk(Looks.Leafy, p + out_ * .02f, p + out_ * (.05f + .08f * Maker.Dice(i, 4427)) - new Vector3(.1f * (Maker.Dice(i, 4465) - .5f), .42f + .50f * Maker.Dice(i, 4428), 0), .062f, new Vector3(.36f, .34f, .10f) * (.6f + .6f * Maker.Dice(i, 4429)), out_ * .07f); }
        // Grass holds on in the cracks behind the shrine, in bunches, and leans away from the sea.
        for (int i = 0; i < 30; i++) { float a = PI * .92f + PI * 1.16f * Maker.Dice(i, 4430), r = .50f + .47f * Maker.Dice(i, 4431); var root = Rock(a / Tau, .42f * r); if (Abs(root.X) < .75f && root.Z > -2) continue; float big = .6f + .7f * Maker.Dice(i, 4436); for (int k = 0; k < 8; k++) { float turn = k * 2.4f, wide = .03f + .05f * Maker.Dice(k + i * 13, 4432); var p = root + new Vector3(Cos(turn) * wide, -.02f, Sin(turn) * wide); float h = big * (.26f + .30f * Maker.Dice(k + i * 13, 4433)); m.Stalk(Looks.Leafy, p, p + new Vector3(Cos(turn) * h * .45f + .05f, h, Sin(turn) * h * .45f + .03f), .030f, new Vector3(1.0f, 1.2f, .48f) * (.55f + .5f * Maker.Dice(k + i * 13, 4435)), new(-Cos(turn) * h * .08f, h * .10f, -Sin(turn) * h * .08f)); } }
        // The edge has broken into blocks.
        for (int i = 0; i < 26; i++) { float a = (i + .6f * Maker.Dice(i, 4470)) / 26 * Tau, y = Top - .30f - .14f * Maker.Dice(i, 4471), r = Reach(a, y) - .20f; var p = new Vector3(Cos(a) * r, y, Sin(a) * r); if (p.Z > 0 && Abs(p.X) < Half + .45f) continue; Broken(m, p - new Vector3(0, .36f, 0), new(.62f + .50f * Maker.Dice(i, 4472), .42f + .24f * Maker.Dice(i, 4473), .70f), PI / 2 - a, .10f * (Maker.Dice(i, 4474) - .5f), i + 400); }
        // One tall stone keeps the wind from the back of the shrine.
        Broken(m, House_ + new Vector3(-.72f, -1.5f, -.92f), new(1.05f, 4.2f, .85f), .35f, -.17f, 463);
        // Small stones have come to rest wherever it is flat.
        for (int i = 0; i < 90; i++) { var p = Rock(Maker.Dice(i, 4437), .42f * Sqrt(Maker.Dice(i, 4438)) * .96f); if (Abs(p.X) < .7f && p.Z > -.8f) continue; float big = .02f + .09f * Pow(Maker.Dice(i, 4439), 3); m.Stone(Reef, p + new Vector3(0, big * .2f, 0), new(big * 1.5f, big, big * 1.2f), i, .5f, new(.7f + .4f * Maker.Dice(i, 4445)), 10); }
        Shrine(m, fine);
    }
    /// <summary>A piece of the rock with large flat faces, dyed by the sea as far as it reaches.</summary>
    private static void Broken(Maker m, Vector3 foot, Vector3 size, float turn, float aside, int own) { var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, aside); Crag.Cut(m, Ledges.Reef, Crag.Slab(foot, size, lean, own), .05f + .03f * size.Y, (p, n, rim) => Ledges.Dyed(p, Ledges.Lit(n, rim)), Ledges.Lines(own)); }
    /// <summary>The house of one who waited: no higher than a child, with a roof of three boards, and its door stands open a hand's width.</summary>
    private static void Shrine(Maker m, Maker fine)
    {
        Vector3 P(float x, float y, float z) => House_ + new Vector3(x, y, z); m.Slab(Hewn, P(0, .07f, 0), new(1.30f, .30f, 1.12f), .02f, new(.85f), 7, null, 32); m.Slab(Hewn, P(0, .27f, 0), new(.96f, .14f, .82f), -.01f, new(.95f), 8, null, 32);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Grey, P(x * .32f, .32f, z * .25f), P(x * .32f, 1.10f, z * .25f), .065f, .065f, Vector3.UnitX, null, .003f);
        foreach (float y in (float[])[.38f, 1.05f]) { foreach (int z in (int[])[-1, 1]) m.Timber(Grey, P(-.42f, y, z * .25f), P(.42f, y, z * .25f), .06f, .05f, Vector3.UnitY, null, .003f); foreach (int x in (int[])[-1, 1]) m.Timber(Grey, P(x * .32f, y, -.34f), P(x * .32f, y, .34f), .06f, .05f, Vector3.UnitY, null, .003f); }
        for (int k = 0; k < 4; k++) { foreach (int x in (int[])[-1, 1]) m.Timber(Looks.Damp, P(x * .315f, .40f, -.18f + k * .12f), P(x * .315f, 1.04f, -.18f + k * .12f), .118f, .016f, Vector3.UnitZ, new(.8f + .2f * Maker.Dice(k, 4440)), .002f); m.Timber(Looks.Damp, P(-.225f + k * .15f, .40f, -.245f), P(-.225f + k * .15f, 1.04f, -.245f), .148f, .016f, Vector3.UnitX, new(.8f + .2f * Maker.Dice(k, 4441)), .002f); }
        // It is dark inside. The left leaf is closed, and the right one is not.
        m.Box(Looks.Black, new(.56f, .62f, .30f), P(0, .72f, -.06f), new(.25f), .004f); void Leaf(Vector3 hinge, float turn, int s) => Things.Put(m, hinge, turn, q => { q.Box(Grey, new(.27f, .62f, .018f), new Vector3(s * .135f, 0, 0), new(.95f), .004f); foreach (float y in (float[])[-.20f, .20f]) q.Box(Grey, new(.25f, .035f, .012f), new Vector3(s * .135f, y, .013f), new(.85f), .002f); });
        Leaf(P(-.285f, .72f, .262f), 0, 1); Leaf(P(.285f, .72f, .262f), .62f, -1); m.Timber(Looks.Black, P(.02f, .52f, .12f), P(.02f, .90f, .11f), .11f, .02f, Vector3.UnitX, new(1.6f), .002f);
        // Three boards on each side for a roof, and stones on them, because there is always wind.
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 3; k++) { float t = k / 3f; Vector3 A(float q, float z) => P(s * (.02f + q * .68f), 1.52f - .42f * q - .05f * Sin(q * PI) + .014f * (2 - k), z); m.Timber(Grey, Vector3.Lerp(A(t, -.58f), A(t + .36f, -.58f), .5f), Vector3.Lerp(A(t, .60f), A(t + .36f, .60f), .5f), .29f, .024f, Vector3.Normalize(new(s * .68f, -.42f, 0)), new(.72f + .3f * Maker.Dice(k + s * 3, 4442)), .004f); }
        m.Log(Grey, P(0, 1.545f, -.66f), P(0, 1.55f, .68f), .042f, .038f, new(0, .012f, 0), null, .05f, 10); foreach (var (x, z) in ((float, float)[])[(-.36f, .32f), (-.30f, -.28f), (.38f, .05f), (.30f, -.40f)]) m.Stone(Reef, P(x, 1.52f - .42f * Abs(x) / .68f + .03f, z), new(.15f, .09f, .13f), x * 9, .4f, new(.9f), 12);
        // The gable: narrow boards up to the roof, and a wide board along each slope that hides where they end.
        foreach (float z in (float[])[-.25f, .25f]) for (int k = 0; k < 8; k++) { float x = -.315f + k * .09f, top = 1.50f - .42f * Abs(x) / .68f - .05f * Sin(Abs(x) / .68f * PI); m.Timber(Looks.Damp, P(x, 1.05f, z), P(x, top, z), .088f, .016f, Vector3.UnitX, new(.6f + .25f * Maker.Dice(k, 4443)), .002f); }
        foreach (int s in (int[])[-1, 1]) foreach (float z in (float[])[-.60f, .615f]) for (int k = 0; k < 4; k++) { Vector3 A(float q) => P(s * (q * .70f), 1.475f - .43f * q - .05f * Sin(q * PI), z); m.Timber(Grey, A(k / 4f), A((k + 1) / 4f + .01f), .022f, .085f, Vector3.UnitZ, new(.8f), .002f); }
        // A straw rope over the door, and what somebody has hung on it: a comb.
        m.Tube(Looks.Straw, [.. Enumerable.Range(0, 21).Select(i => { float t = i / 10f - 1; return P(t * .36f, 1.10f - .07f * (1 - t * t), .29f); })], t => .015f, new(.95f, .88f, .72f), 8, (t, a) => 1 + .25f * Sin(a * 2 + t * 40)); foreach (float t in (float[])[-.6f, .05f, .6f]) fine.Stalk(Looks.Straw, P(t * .36f, 1.04f, .295f), P(t * .36f + .01f, .90f, .30f), .020f, new(.8f, .74f, .6f));
    }
    /// <summary>The gate in the sea. Its legs are whole trunks with smaller ones that hold them, and everything the water reaches is black.</summary>
    private static void Red_(Maker m, Maker fine)
    {
        foreach (int s in (int[])[-1, 1])
        {
            float x = s * Legs; m.Log(Red, new(x, .55f, 0), new(x - s * .10f, 4.55f, 0), .235f, .185f, new(.02f * s, 0, .01f), null, .035f, 26); m.Log(Dark, new(x + s * .10f, -5.4f, 0), new(x, .62f, 0), .270f, .238f, default, null, .06f, 26);
            foreach (int f in (int[])[-1, 1]) { float z = f * 1.25f; m.Log(Red, new(x, .50f, z), new(x, 1.75f, z * .94f), .115f, .100f, default, null, .04f, 18); m.Log(Dark, new(x, -5.4f, z * 1.12f), new(x, .56f, z), .140f, .117f, default, null, .07f, 18); m.Turned(Dark, new(x, 1.74f, z * .94f), [new(0, 0), new(.16f, 0), new(.17f, .03f), new(.10f, .09f), new(0, .11f)], null, 18); }
            foreach (float y in (float[])[.95f, 1.42f]) m.Timber(Red, new(x, y, -1.42f), new(x, y, 1.42f), .15f, .085f, Vector3.UnitY, new(.92f), .006f);
        }
        // Two beams above: the lower one goes through the legs, the upper one lies on them and rises at both ends.
        m.Timber(Red, new(-Legs - .62f, 3.62f, 0), new(Legs + .62f, 3.62f, 0), .27f, .13f, Vector3.UnitY, null, .006f); foreach (int s in (int[])[-1, 1]) m.Timber(Red, new(s * (Legs - .11f) - .17f, 3.66f, 0), new(s * (Legs - .11f) + .17f, 3.72f, 0), .10f, .30f, Vector3.UnitY, new(.8f), .003f); m.Timber(Red, new(0, 3.74f, 0), new(0, 4.48f, 0), .24f, .10f, Vector3.UnitX, new(.95f), .005f);
        Vector3 Beam(float t, float y) => new(t * (Legs + 1.15f), y + .30f * Pow(Abs(t), 2.6f), 0); foreach (var (y, wide, high, look, tint) in ((float, float, float, Look, float)[])[(4.56f, .30f, .24f, Red, 1), (4.82f, .40f, .17f, Dark, 1.5f)]) for (int i = 0; i < 14; i++) { float a = i / 7f - 1, b = (i + 1) / 7f - 1; m.Timber(look, Beam(a, y) - new Vector3(i == 0 ? 0 : .012f, 0, 0), Beam(b, y) + new Vector3(i == 13 ? 0 : .012f, 0, 0), high, wide, Vector3.UnitY, new(tint), .002f); }
        // Shells sit on the wood where the sea ends.
        for (int i = 0; i < 210; i++) { int s = i / 5 % 2 * 2 - 1; float a = Tau * Maker.Dice(i / 5, 4450) + .5f * (Maker.Dice(i, 4454) - .5f), y = -1.1f + 1.2f * Pow(Maker.Dice(i / 5, 4451), 1.3f) + .16f * (Maker.Dice(i, 4455) - .5f); fine.Stone(White, new(s * Legs + .238f * Cos(a), y, .238f * Sin(a)), new Vector3(.030f, .026f, .030f) * (.9f + .9f * Maker.Dice(i, 4456)), i, .3f, new Vector3(.45f, .45f, .40f) * (.7f + .6f * Maker.Dice(i, 4452)), 6); }
        // On the side where one comes through somebody has cut lines, each with a year. The highest of them is above the head of whoever stands in a boat.
        for (int i = 0; i < 7; i++) { float y = i == 6 ? 3.05f : .78f + .17f * i + .06f * Maker.Dice(i, 4453); fine.Box(Cut, new(.012f, .012f, i == 6 ? .24f : .16f), new Vector3(Legs - .232f + .025f * y / 4, y, 0), null, .001f); }
        // An iron bell hangs under the beam. The swell rings it.
        m.Tube(Looks.Rope, [new(0, 3.50f, 0), new(0, 3.24f, 0)], _ => .011f, null, 7); m.Turned(Looks.Iron, new(0, 2.94f, 0), [new(.105f, 0), new(.115f, .005f), new(.100f, .10f), new(.085f, .22f), new(.05f, .285f), new(0, .30f)], new(.9f, .95f, .85f), 26, null, 0, true);
    }
    private static readonly House Whole = new("dry-step", (m, fine, _) => Stands(m, fine), 9) { Plain = 90 }, Torii = new("dry-gate", (m, fine, _) => Red_(m, fine), 6) { Plain = 90 }, Rice = new("dry-rice", (m, _, _) => { Things.Bowl(m, Looks.Red, .062f, .058f); Things.Put(m, new(0, .050f, 0), 0, q => { for (int i = 0; i < 90; i++) { float a = i * 2.4f, r = .048f * Sqrt(i / 90f); q.Stone(White, new(Cos(a) * r, .016f * (1 - r * r / .0023f), Sin(a) * r), new(.013f, .008f, .008f), a, .2f, new(1.15f), 6); } }); }, .2f), Empty = new("dry-bowl", (m, _, _) => Things.Bowl(m, Looks.Red, .062f, .058f), .2f);
    /// <summary>One wet foot: the ball, the heel and five toes.</summary>
    private static readonly House Foot = new("dry-foot", (m, _, _) => { void Spot(float x, float z, float a, float b) => m.Sheet(Damp, (u, v) => { float t = u * Tau; return new(x + Cos(t) * a * v, .0035f, z + Sin(t) * b * v); }, 14, 2, Vector3.UnitY, (u, v) => new(u, v), null, (_, _, _) => Vector3.UnitY); Spot(0, .065f, .040f, .045f); Spot(.004f, -.075f, .030f, .036f); Spot(.018f, -.01f, .017f, .06f); for (int i = 0; i < 5; i++) Spot(-.036f + .018f * i, .128f - .0045f * i * i * .55f + (i == 0 ? .004f : 0), i == 0 ? .012f : .0085f, i == 0 ? .015f : .010f); }, .3f);
    /// <summary>The broken beds round the rock, everywhere but at the stair: where each one looks, its shape, its size, and how far from the middle it stands.</summary>
    private static readonly (float Turn, int Kind, float Size, float Back)[] Round = [(1.45f, 0, .56f, 1.5f), (2.55f, 3, .62f, 1.5f), (3.75f, 1, .66f, 1.6f), (4.85f, 4, .55f, 1.4f)];
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Whole, Torii, Rice, Empty, Foot]) yield return () => { while (house.Ahead()) { } }; }

    internal static void Solids(Plan plan)
    {
        float turn = Atan2(Front.X, Front.Z); void Box(float x, float z, float wide, float deep, float top) => plan.Box(On(x, -6, z), new(wide, 6 + top, deep), turn, default);
        Box(0, -.7f, 5.2f, 4.9f, Top - .02f); /* It has to reach the highest step, or the feet fall between the two and nobody gets up. */ /* No edge is higher than one can climb down, or somebody would fall into the bay. */ Box(0, -.7f, 6.1f, 5.2f, .95f); Box(0, -.7f, 6.9f, 5.8f, .2f); for (int i = 0; i < Steps; i++) { var (y, z) = Step(i); Box(0, z, Half * 2 + .1f, Tread + .02f, y); foreach (int s in (int[])[-1, 1]) Box(s * (Half + .55f), z, .9f, Tread + .02f, y + .05f); }
        plan.Post(On(-.8f, Top - 1, -2.3f), .45f, 3.2f); plan.Box(On(House_.X, Top, House_.Z), new(1.2f, 1.5f, 1.0f), turn, default); foreach (int s in (int[])[-1, 1]) foreach (var (z, r) in ((float, float)[])[(0, .27f), (-1.25f, .15f), (1.25f, .15f)]) plan.Post(On(s * Legs, -6, Gate + z), r, 10);
    }

    // ---------------------------------------------------------------- what happens there

    private sealed class Now { public int Bell = 400; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal static bool Dry(ProjectGame w) => Tides.Level(w) < On(0, Step(Low).Y - .05f, 0).Y;
    /// <summary>The whole rock for the side of a boat: which way it is pushed off, and how deep it is in. The stair is made of narrow slabs, and a bow that had got between two of them never came out again.</summary>
    internal static (Vector3 Way, float Deep) Holds(Vector3 rim, Vector3 middle)
    {
        var p = In(rim); if (Abs(p.X) > 3.51f || p.Z < -3.7f || p.Z > 8) return default; var c = In(middle);
        float wide = p.Z < 2.2f ? 3.51f : 1.98f, front = Abs(p.X) < 1.98f ? First + Tread * (Top - p.Y + .25f) / Rise : 2.2f, x = wide - Abs(p.X), z = front - p.Z; if (x <= 0 || z <= 0) return default;
        // Whoever lies beside it goes out sideways, and whoever lies before it goes back.
        bool beside = c.Z < front && Abs(c.X) > wide, before = c.Z >= front && Abs(c.X) <= wide; if (p.Z < 0 && Abs(c.X) <= wide && c.Z < -3.7f) return (Unit3(On(0, 0, -1) - On(0, 0, 0)), p.Z + 3.7f);
        return beside || !before && x < z ? (Unit3(On(c.X < 0 ? -1 : 1, 0, 0) - On(0, 0, 0)), c.X * p.X < 0 ? wide + Abs(p.X) : x) : (Unit3(On(0, 0, 1) - On(0, 0, 0)), z);
        static Vector3 Unit3(Vector3 v) => Vector3.Normalize(v);
    }
    /// <summary>Between the stair and the red gate, where a boat has no room to turn. Whoever is on the way out is out only with the whole boat and room to turn it.</summary>
    internal static bool Lane(Vector3 boat, bool leaves = false) => In(boat) is { X: > -3.5f and < 3.5f, Z: > 6 } p && p.Z < Gate + (leaves ? 10 : 1.8f);
    /// <summary>For a boat each leg of the gate is a row of posts without a gap. It has three, and a bow that had come in between two of them never got out again.</summary>
    internal static readonly Vector3[] Rows = [.. new[] { -Legs, Legs }.SelectMany(x => Enumerable.Range(-4, 9).Select(k => On(x, -6, Gate + k * .34f)))];
    /// <summary>Where the stair goes into the water at low water.</summary>
    internal const float Wet = First + Tread * (Low + 1.5f);
    internal static Vector3 Bowl(int which) { var (y, z) = Step(Low); return On(which == 0 ? .34f : .56f, y + .005f, z + .02f); }
    internal static readonly Vector3 Laid = new(.20f, Top + .34f, -.90f);
    internal static void Tick(ProjectGame w)
    {
        float away = Exact.Far(w.Hunter.Feet, Middle); if (away > 260) return; var n = Games.GetValue(w, _ => new()); string bowl = w.Fact("rock.bowl");
        // What changes here, changes while the stair is under water.
        if (Tides.Ebb(w.Hour) < .15f) { if (bowl == "up") w.Facts["rock.bowl"] = "two"; else if (bowl == "ate") { w.Facts["rock.bowl"] = "top"; w.Facts["rock.end"] = "fed"; } else if (bowl == "hand" && away > 30) w.Facts["rock.bowl"] = ""; }
        if (--n.Bell <= 0) { n.Bell = 420 + (int)(500 * SeededNoise.At((int)(w.Tick % 100000), 3, 0, 4461)); w.Cue("bell", On(0, 3, Gate), .22f); }
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Exact.Far(w.Hunter.Feet, Middle) > 24) yield break; string bowl = w.Fact("rock.bowl"); bool dry = Dry(w);
        yield return new("rock.marks", On(Legs - .2f, 2.1f, Gate), "Look at the lines on the gate", g => { g.Facts["rock.marks"] = "1"; g.Tell("Each line has a year beside it. That is how high the sea stood. The one above your head is from the year of the six boats.", 420); }) { Reach = 3.4f };
        yield return new("rock.read", On(0, Top + .78f, -1.05f), "Read the board behind the door", g => { g.Facts["rock.read"] = "1"; g.Tell(bowl == "top" ? "“Ume. She waited on the shore.” Below it somebody has written with a wet finger: “Not any more.”" : "“Ume. She waited on the shore.”", 330); }) { Reach = 2.3f };
        if (dry && bowl == "") yield return new("rock.bowl", Bowl(0), w.Fact("rock.saw") == "" ? "Look at the bowl" : "Carry the bowl up", g =>
        {
            if (g.Fact("rock.saw") == "") { g.Facts["rock.saw"] = "1"; g.Tell("Rice, and it is still warm. Wet feet have come up out of the sea, as far as this step, and gone back.", 420); } else { g.Facts["rock.bowl"] = "hand"; g.Cue("cup", Bowl(0), .6f); }
        }) { Reach = 2.6f };
        if (bowl == "hand") yield return new("rock.lay", On(Laid.X, Laid.Y, Laid.Z), "Set the bowl down before the door", g => { g.Facts["rock.bowl"] = "up"; g.Cue("cup", On(Laid.X, Laid.Y, Laid.Z), .7f); g.Tell("The door moves a little. There is no wind.", 300); }) { Reach = 2.4f };
        if (dry && bowl == "two") yield return new("rock.eat", Bowl(1), "Eat from the second bowl", g => { g.Facts["rock.bowl"] = "ate"; g.Friends++; g.Hunter.Health = 100; g.Cue("cup", Bowl(1), .6f); g.Tell("It is for you. It tastes of salt.", 300); }) { Reach = 2.6f };
    }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(On(0, 1, 5), 14, 520)) return; Whole.Draw(canvas, Set); for (int i = 0; i < Round.Length; i++) { var (turn, kind, size, back) = Round[i]; Ledges.Shape(kind).Draw(canvas, Matrix4x4.CreateScale(size, .45f, size) * Matrix4x4.CreateTranslation(0, -1.3f, back) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(0, 0, -.4f) * Set, copy: 900 + i); } Torii.Draw(canvas, Matrix4x4.CreateTranslation(0, 0, Gate) * Set); if (Vector3.Distance(canvas.Eye, On(0, 0, 5)) > 45) return; string bowl = w.Fact("rock.bowl"); bool dry = Dry(w);
        void Put(House what, Vector3 at, float turn, int copy = 0) => what.Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), copy: copy); float faces = Atan2(Front.X, Front.Z);
        if (dry && bowl is "" or "two" or "up" && dry && bowl != "up") { Put(Rice, Bowl(0), 1); if (bowl == "two") Put(Rice, Bowl(1), 2, 1); }
        if (bowl is "up" or "top") Put(bowl == "up" ? Rice : Empty, On(Laid.X, Laid.Y, Laid.Z), .4f, 2); if (bowl == "top") Put(Empty, On(-.16f, Laid.Y, Laid.Z), 2.4f, 3);
        // Wet feet: up to the lowest step and back, and in the end all the way.
        if (!dry && bowl != "top") return; int to = bowl == "top" ? 0 : Low; for (int i = to; i < Steps; i++) { var (y, z) = Step(i); if (Isle.Sea + y < Tides.Level(w) - .02f) break; int s = i % 2 * 2 - 1; float x = -.12f + s * .11f; Put(Foot, On(x, y + .006f - .030f * Exp(-x * x * 5) * (.6f + .5f * Maker.Dice(i, 4413)), z - .02f), faces + PI, 10 + i); if (bowl != "top") Put(Foot, On(-.42f - s * .09f, y + .004f, z + .02f), faces + .2f, 40 + i); }
    }
    /// <summary>dry:gate comes from the pier by boat, dry:step stands on the lowest step, dry:top before the shrine. The hour makes the tide: @8.5 is low, @13 is full.</summary>
    internal static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        if (words[1] == "gate") { var from = On(1.0f, 0, Gate + 24); w.Facts["boat.mine"] = "1"; w.Facts["ladle.end"] = w.Facts["hunt.ladle"] = "settled"; w.Facts["boat.at"] = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{from.X} {from.Z} {Atan2(-Front.X, -Front.Z):0.000}"); w.Facts["boat.shown"] = "goes"; return (from, Atan2(Front.X, Front.Z)); }
        if (words.Length > 2) w.Facts["rock.bowl"] = words[2]; bool low = words[1] == "step"; var at = low ? On(-.2f, Step(9).Y, Step(9).Z) : On(0, Top, 1.0f); var to = low ? Bowl(0) - at : On(0, Top + .8f, -1.3f) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
