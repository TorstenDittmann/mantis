using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>What the children's castle is made of. See <see cref="Fort"/>, whose points these are: Z goes out through the gate.</summary>
internal static class FortShape
{
    private const float Ring = Fort.Ring, Half = Fort.Half;
    private static float Dice(int k, uint row) => Maker.Dice(k, 7600 + row);
    private static readonly Look Bark = new("cedar", new Wear(.5f, .3f, .22f) { Uneven = 1, Relief = 1.4f, Tint = new(.62f, .50f, .44f, 1) }, .8f), Rotten = new("cedar", new Wear(.5f, .2f) { Uneven = 1, Relief = 1.2f, Tint = new(.30f, .17f, .13f, 1) }), Stick = new("cedar", new Wear(.45f, .4f, .06f) { Uneven = 1, Tint = new(.80f, .62f, .46f, 1) }),
        Chalk = new("lime", new Wear(.05f, 0) { Uneven = .3f, Tint = new(1.25f, 1.22f, 1.14f, .9f) }), Flag = new("canvas", new Wear(.12f, .25f) { Both = true, Uneven = .6f, Tint = new(.10f, .21f, .46f, .5f) }), Rag = new("canvas", new Wear(.1f, .2f) { Both = true, Uneven = .6f }), Leaf = new("washi", new Wear(.05f, 0) { Uneven = .5f, Both = true, Tint = new(.78f, .29f, .045f, .9f), Thin = new(.62f, .19f, .02f) }), Nut = new("lacquer", new Wear(.1f, .2f) { Uneven = .4f, Tint = new(.50f, .27f, .09f, 1) }), Coal = new("castiron", default) { Plain = new(new(.030f, .028f, .034f, 1), 0, .95f) };

    /// <summary>The living half of it, which grows out of the hollow one. Woods plants it.</summary>
    public static PlacedPlant Crown { get { var at = Fort.World(Fort.Trunk.X + .05f, Fort.Trunk.Y - .20f); return new(at.X, at.Z) { Height = at.Y + 2.0f, Scale = .68f, Turn = 2.1f, Tint = new(.90f, .36f, .045f), Rank = 0 }; } }

    private static readonly House Walls = new("fort", (m, fine, _) => { Few.Steps(m, fine); Trunk(m, fine); Fence(m, fine); Gate(m, fine); Inside(m, fine); }, 6) { Plain = 16 };

    // ---------------------------------------------------------------- the maple

    private static float High(float a) => 4.1f + .75f * Cos(a - 2.5f) + .42f * Maker.Wave(a * 1.6f, 3, 7630) + .55f * Pow(Abs(Sin(a * 3.5f + .4f)), 3);
    private static float Wide(float a, float y) { float root = Pow(Abs(Cos(a * 2.5f + .5f)), 3); return .80f + .07f * Cos(a * 5 + 1) + .05f * Maker.Wave(a * 2, y * .7f, 7631) - .035f * y + (.16f + .52f * root) * Exp(-y * 3.0f) + .10f * Exp(-Pow((y - 3.4f) / .5f, 2)) * (1 + Cos(a * 2)); }
    /// <summary>How far to each side the hollow is open at a height.</summary>
    private static float Mouth(float y) => y > 1.42f ? 0 : .60f * Sqrt(Max(0, 1 - Pow(y / 1.42f, 2.4f)));
    private static Vector3 At(float a, float r, float y) => new(Sin(a) * r, y, Fort.Trunk.Y + Cos(a) * r);
    private static void Trunk(Maker m, Maker fine)
    {
        static Vector3 Out(float u, Vector3 n, int side) { float a = u * Tau; return (n.X * Sin(a) + n.Z * Cos(a)) * side < 0 ? -n : n; }
        Vector3 Skin(float u, float v, bool inside) { float high = High(u * Tau), y = -.12f + v * (high + .12f), open = Mouth(Max(0, y)), a = open + u * (Tau - 2 * open); float r = Wide(a, Max(0, y)); if (inside) r = Min(r - .05f, Easing.Smooth(Math.Clamp((1 - v) * 9, 0, 1)) * -.20f + r - .03f); return At(a, r, y); }
        // Planes as broad as a hand, each a tone of its own: warm where the evening sun was, violet in the furrows, moss where it is wet.
        m.Sheet(Bark, (u, v) => Skin(u, v, false), 46, 17, Vector3.UnitY, (u, v) => new(v * 4, u * 5), (u, v) => { var p = Skin(u, v, false); float a = u * Tau, moss = Math.Clamp(1.1f - p.Y * .9f, 0, 1) * Math.Clamp(.5f + 1.3f * Maker.Wave(a * 2, p.Y, 7632), 0, 1); var tone = Vector3.Lerp(new(1.25f, 1.02f, .86f), new(.66f, .58f, .86f), Math.Clamp(.5f + .9f * Maker.Wave(a * 4, p.Y * 1.1f, 7633), 0, 1)); return new(Vector3.Lerp(tone, new(.72f, 1.10f, .34f), moss * .85f), 1); }, (u, _, n) => Out(u, n, 1));
        m.Sheet(Rotten, (u, v) => Skin(u, v, true), 40, 12, Vector3.UnitY, (u, v) => new(v * 4, u * 4), (_, v) => new(Vector3.One * (.35f + .85f * v * v), 1), (u, _, n) => Out(u, n, -1));
        foreach (int s in (int[])[-1, 1]) m.Sheet(Rotten, (u, v) => { float y = -.05f + v * 1.45f, open = Mouth(Max(0, y)), a = s * open, r = Wide(s > 0 ? a : Tau + a, Max(0, y)); return At(a * (1 - .10f * u), r + .02f - .24f * u, y); }, 3, 12, Vector3.UnitZ, (u, v) => new(v * 1.4f, u * .2f), (u, _) => new(Vector3.One * (1.5f - .6f * u), 1));
        m.Sheet(Rotten, (u, v) => { float a = (u - .5f) * 3.6f; return new(Sin(a) * .60f, -.05f + v * 1.7f, Fort.Trunk.Y - .22f + Cos(a) * .56f); }, 10, 5, Vector3.UnitZ, (u, v) => new(v * 1.7f, u * 2), (u, v) => new(new Vector3(.42f, .34f, .40f) * (.7f + .5f * Maker.Wave(u * 6, v * 2, 7635)), 1));
        // Roots that hold on.
        for (int k = 0; k < 6; k++) { float a = .85f + k * .92f, b = a + .35f * (Dice(k, 1) - .5f), l = 1.35f + .7f * Dice(k, 2); if (k == 3) l = 1.1f; m.Tube(Bark, [At(a, .72f, .62f), At(a, 1.0f, .30f), At(b, 1.0f + l * .45f, .10f), At(b + .12f, 1.0f + l, -.07f)], t => .24f * (1 - .74f * t), new Vector3(1.05f, .92f, .84f), 7, null, k + 3); }
        // The knothole, out of which it speaks.
        var hole = new Vector3(.12f, 2.1f, Fort.Trunk.Y + Wide(.13f, 2.1f)); m.Tube(Bark, [.. Enumerable.Range(0, 13).Select(i => { float a = i * Tau / 12; return hole + new Vector3(Cos(a) * .19f, Sin(a) * .23f, .02f); })], _ => .062f, new(1.15f, .96f, .84f), 6, null, 5); m.Turned(Coal, hole + new Vector3(0, 0, .015f), [new(0, .004f), new(.20f, .004f), new(.20f, 0), new(0, 0)], null, 12, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
        // Broken off long ago, and alive on one side.
        Vector3[] arm = [At(2.4f, .55f, 3.7f), At(2.3f, 1.0f, 4.5f), At(2.1f, 1.7f, 5.1f), At(1.9f, 2.5f, 5.3f), At(1.75f, 3.2f, 5.8f)], low = [At(4.1f, .62f, 3.2f), At(4.3f, 1.4f, 3.9f), At(4.5f, 2.2f, 4.1f), At(4.4f, 2.9f, 4.6f)];
        m.Tube(Bark, arm, t => .26f * (1 - .80f * t), new(1.0f, .86f, .82f), 7, null, 11); m.Tube(Bark, low, t => .17f * (1 - .80f * t), new(1.0f, .86f, .82f), 6, null, 13);
        int leaf = 0; foreach (var (branch, many, wide) in ((Vector3[], int, float)[])[(arm, 5, .85f), (low, 5, .72f)]) for (int k = 0; k < many; k++) { float t = .45f + .60f * k / (many - 1); int i = Math.Min(branch.Length - 2, (int)(t * (branch.Length - 1))); var heart = Vector3.Lerp(branch[i], branch[i + 1], t * (branch.Length - 1) - i) + new Vector3(Dice(k, 3) - .5f, .12f, Dice(k, 4) - .5f) * .6f; for (int j = 0; j < 30; j++) Maple(m, heart, wide, leaf++); }
    }
    /// <summary>A leaf with five points, one of a cloud that is flat below.</summary>
    private static void Maple(Maker m, Vector3 heart, float wide, int k)
    {
        float a = Dice(k, 5) * Tau, r = Sqrt(Dice(k, 6)), y = (1 - r * r) * .5f * Dice(k, 7) - .10f * Dice(k, 8); var at = heart + new Vector3(Cos(a) * r, y, Sin(a) * r) * wide; var up = Vector3.Normalize(new Vector3(Cos(a) * r, .9f, Sin(a) * r) + new Vector3(Dice(k, 9) - .5f, 0, Dice(k, 10) - .5f)); var on = Vector3.Normalize(Vector3.Cross(up, new Vector3(Dice(k, 11) - .5f, .1f, Dice(k, 12) - .5f))); var side = Vector3.Cross(up, on); float s = .15f + .08f * Dice(k, 13);
        var tone = Vector3.Lerp(new(1.25f, 1.05f, .8f), new(.80f, .42f, .9f), Dice(k, 14)) * (.8f + .5f * Math.Clamp(y * 2 + .3f, 0, 1)); if (k % 6 == 0) tone = new(1.45f, 2.6f, 1.0f);
        foreach (float turn in (float[])[-1.9f, -.85f, 0, .85f, 1.9f]) { float l = s * (1 - .16f * Abs(turn)); var way = on * Cos(turn) + side * Sin(turn); var wide_ = Vector3.Cross(up, way) * (s * .27f); var middle = at + way * (l * .5f) + up * (l * .06f); m.Quad(Leaf, at, middle + wide_, at + way * l, middle - wide_, up, new(tone, 1), default, new(.05f, .02f), new(.1f, 0), new(.05f, -.02f)); }
    }

    // ---------------------------------------------------------------- the fence

    private static Vector3 On(float a, float r, float y) => new(Sin(a) * r, y, Cos(a) * r);
    private static float Away(float a, float from) => Abs(IEEERemainder(a - from, Tau));
    private static void Fence(Maker m, Maker fine)
    {
        // Whatever lay in the wood, one beside the other, and no two of a length.
        int k = 0; for (float a = 0; a < Tau; a += .052f, k++)
        {
            if (!Fort.Stands(a, .06f)) continue; float tall = .95f + .55f * Dice(k, 20) * Dice(k, 21) + (k % 9 == 4 ? .38f : 0), thick = .034f + .026f * Dice(k, 22), lean = .20f * (Dice(k, 23) - .5f); var from = On(a, Ring + .07f * (Dice(k, 24) - .5f), -.12f); var to = On(a + lean, Ring + .22f * (Dice(k, 25) - .4f), tall); var tone = Vector3.Lerp(new(1.2f, .98f, .72f), new(.60f, .52f, .66f), Dice(k, 26)); if (k % 13 == 6) tone = new(1.7f, 1.6f, 1.4f);
            if (k % 11 == 3) { m.Timber(Stick, from, to, .17f, .022f, Vector3.Cross(Vector3.UnitY, On(a, 1, 0)), tone * 1.1f, .006f); continue; }
            m.Log(Stick, from, to, thick, thick * .62f, On(a + PI / 2, .06f * (Dice(k, 27) - .5f), 0), tone, .12f, 6); if (k % 4 == 1) m.Log(Stick, Vector3.Lerp(from, to, .72f), Vector3.Lerp(from, to, .72f) + On(a + (k % 8 < 4 ? 1.2f : -1.2f), .17f, .22f), thick * .55f, thick * .25f, default, tone, .1f, 5);
        }
        // Three long withies hold it together, and stop at both gaps.
        foreach (var (from, to) in ((float, float)[])[(Half / Ring + .03f, Fort.Gap - Half / Ring - .02f), (Fort.Gap + Half / Ring + .02f, Tau - Half / Ring - .03f)]) for (int row = 0; row < 3; row++) { int r = row; m.Tube(Stick, [.. Enumerable.Range(0, 41).Select(i => { float a = float.Lerp(from, to, i / 40f); return On(a, Ring + .055f * (i % 2 * 2 - 1) * (r % 2 * 2 - 1), .26f + r * .27f + .05f * Maker.Wave(a * 3, r, 7634)); })], t => .021f, new Vector3(.95f, .70f, .50f) * (.85f + .15f * r), 5, null, 20 + row); }
        // The best of what the road has lost: half a wheel, and the paper umbrella without paper.
        var hub = On(1.35f, Ring + .10f, .30f); Vector3 Rim(float t) => hub + On(1.35f + PI / 2, Cos(t) * .62f, Sin(t) * .62f); m.Tube(Stick, [.. Enumerable.Range(0, 15).Select(i => Rim(i * PI / 14))], _ => .045f, new(.70f, .56f, .56f), 6, null, 0, true); for (int i = 1; i < 6; i++) m.Log(Stick, hub, Rim(i * PI / 6), .026f, .022f, default, new(.82f, .66f, .58f), .05f, 5); m.Stone(Stick, hub, new(.20f, .20f, .16f), 1.35f, .2f, new(.75f, .6f, .56f), 9);
        // Strings from the maple to the fence, with rags and acorn shells on them.
        foreach (var (a, seed) in ((float, int)[])[(.62f, 0), (-.62f, 1), (1.75f, 2), (-1.9f, 3)]) { var top = At(a * .6f, Wide(a * .6f, 3.2f), 3.3f); var end = On(a, Ring, 1.18f); Vector3 Hang(float t) => Vector3.Lerp(top, end, t) - new Vector3(0, .38f * 4 * t * (1 - t), 0); fine.Tube(Looks.Hemp, [.. Enumerable.Range(0, 17).Select(i => Hang(i / 16f))], _ => .009f, new(.8f, .7f, .55f), 4); for (int i = 1; i < 10; i++) { var p = Hang(i / 10f); if (i % 3 == 0) { for (int j = 0; j < 3; j++) Acorn(fine, p - new Vector3(0, .05f + .055f * j, 0), .021f, i + j); } else { var way = Vector3.Normalize(Hang(i / 10f + .02f) - p); var tint = ((i + seed) % 4) switch { 0 => new Vector3(1.5f, 1.35f, 1.1f), 1 => new(.24f, .38f, .75f), 2 => new(1.25f, .72f, .20f), _ => new(.42f, .62f, .42f) }; float long_ = .24f + .10f * Dice(i + seed * 9, 28); int g = i; m.Sheet(Rag, (u, v) => p + way * ((u - .5f) * .17f * (1 - .75f * v)) + new Vector3(.04f * Sin(v * 3 + g) * v, -long_ * v, .05f * Sin(v * 2.4f + g * 2) * v), 2, 3, Vector3.UnitZ, (u, v) => new(u * .2f, v * .3f), (_, v) => new(tint * (1.05f - .25f * v), 1)); } } }
        // The flag is higher than everything: a towel with a fish.
        var foot = At(3.3f, .55f, 3.4f); var tip = new Vector3(-.10f, 7.0f, Fort.Trunk.Y - .30f); m.Bamboo(Looks.Bamboo, foot, tip, .030f, new(1.1f, 1.0f, .7f), 7); Vector3 Cloth(float u, float v) => tip + new Vector3(.03f + 1.30f * u, -.10f - .74f * v - .16f * u * u + .03f * Sin(u * 7), .20f * Sin(u * 5.2f + v * .9f) * u); m.Sheet(Flag, Cloth, 14, 5, Vector3.UnitZ, (u, v) => new(u * 1.3f, v * .7f), (u, v) => new(Vector3.One * (.9f + .25f * Sin(u * 5.2f + v * .9f)), 1));
        foreach (int s in (int[])[-1, 1]) foreach (var line in Drawn[0]) m.Tube(Chalk, [.. line.Select(p => Cloth(.52f + p.X * .62f, .5f - p.Y * .62f) + new Vector3(0, 0, .012f * s))], _ => .021f, null, 4);
    }
    private static void Acorn(Maker m, Vector3 at, float r, int k)
    {
        if (m.Coarse) return;
        m.Turned(Nut, at - new Vector3(0, r * 1.5f, 0), [new(0, 0), new(r * .35f, r * .25f), new(r * .86f, r * .95f), new(r * .92f, r * 1.6f)], Vector3.One * (.85f + .4f * Dice(k, 29)), 7); m.Turned(Nut, at, [new(r * 1.12f, 0), new(r * .95f, r * .55f), new(r * .3f, r * .85f), new(0, r * 1.2f)], new(.52f, .56f, .62f), 7);
    }

    // ---------------------------------------------------------------- the gate, and what is inside

    private static void Gate(Maker m, Maker fine)
    {
        foreach (int s in (int[])[-1, 1]) { m.Log(Stick, new(s * (Half + .10f), -.2f, Ring), new(s * (Half + .13f), 1.62f + .16f * s, Ring - .02f), .085f, .070f, new(.03f * s, 0, 0), new(1.0f, .80f, .64f), .12f, 7); m.Lash(Looks.Rope, new(s * (Half + .11f), Fort.Lintel + .04f, Ring), Vector3.Normalize(new Vector3(.5f, 1, 0)), .115f, .014f, 5); }
        m.Log(Stick, new(-Half - .42f, Fort.Lintel + .02f, Ring + .04f), new(Half + .46f, Fort.Lintel + .10f, Ring + .02f), .072f, .058f, new(0, .04f, 0), new(1.15f, .90f, .68f), .12f, 7);
        // Above it a board with everybody who lives here, as far as one can tell: two hands and a paw.
        m.Timber(Stick, new(-.44f, Fort.Lintel + .28f, Ring + .05f), new(.46f, Fort.Lintel + .33f, Ring + .04f), .27f, .026f, Vector3.UnitY, new(1.25f, 1.05f, .82f), .006f); foreach (var (x, size, fingers) in ((float, float, int)[])[(-.27f, 1.1f, 5), (.03f, .74f, 5), (.29f, .7f, 4)]) { var palm = new Vector3(x, Fort.Lintel + .285f, Ring + .075f); m.Stone(Chalk, palm, new Vector3(.066f, .062f, .016f) * size, 0, .1f, null, 9); for (int i = 0; i < fingers; i++) { float a = (i - (fingers - 1) / 2f) * (fingers == 4 ? .52f : .42f); var way = new Vector3(Sin(a), Cos(a), 0); m.Tube(Chalk, [palm + way * .045f * size, palm + way * (fingers == 4 ? .064f : (i == 0 ? .100f : .128f - .012f * Abs(i - 2))) * size], _ => .0105f * size * (fingers == 4 ? 1.3f : 1), null, 6, null, 0, true); } }
        for (int i = 0; i < 5; i++) { var top = new Vector3(-.40f + .20f * i, Fort.Lintel - .02f, Ring + .05f); for (int j = 0; j < 2 + i % 2; j++) Acorn(fine, top - new Vector3(0, .05f + .06f * j, 0), .023f, i * 4 + j); }
    }
    private static void Inside(Maker m, Maker fine)
    {
        // The judge's seat is a tub that stands on its head.
        Things.Put(m, new(Fort.Tub.X, .37f, Fort.Tub.Y), .4f, q => Things.Tub(q, .25f, .36f), PI);
        // The kitchen: a flat stone, leaves for plates, cakes of mud, acorn soup in a bowl with a crack.
        var pot = new Vector3(Fort.Pot.X, 0, Fort.Pot.Y); m.Slab(Looks.Field, pot + new Vector3(0, .10f, 0), new(.86f, .20f, .58f), .5f, new(.95f, .93f, 1.02f), 4, null, 9); foreach (var (x, z, k) in ((float, float, int)[])[(-.24f, .02f, 0), (.02f, -.12f, 1), (.25f, .06f, 2)]) { foreach (float turn in (float[])[-1.9f, -.85f, 0, .85f, 1.9f]) { float a = turn + k * 1.3f; m.Stalk(Leaf, pot + new Vector3(x, .215f, z), pot + new Vector3(x + Sin(a) * .13f, .222f, z + Cos(a) * .13f), .042f, new Vector3(1.1f, .9f + .5f * k, .8f)); } m.Stone(Rotten, pot + new Vector3(x, .235f, z), new(.09f, .045f, .085f), k, .1f, new(1.5f, 1.3f, 1.2f), 9); if (k != 1) Acorn(fine, pot + new Vector3(x, .275f, z), .016f, k); }
        Things.Put(m, pot + new Vector3(.02f, .20f, .17f), 0, q => Things.Bowl(q, Looks.Celadon, .085f, .07f)); m.Tube(Stick, [pot + new Vector3(.04f, .23f, .17f), pot + new Vector3(.20f, .36f, .22f)], _ => .011f, null, 5, null, 0, true);
        // Behind the opening it is as dark as in a real one, and there is straw.
        for (int i = 0; i < 60; i++) { float a = Dice(i, 40) * Tau, r = .5f * Sqrt(Dice(i, 41)), t = Dice(i, 42) * Tau; var p = At(a, r, .03f + .04f * Dice(i, 43)); fine.Stalk(Looks.Straw, p, p + new Vector3(Cos(t) * .22f, .02f, Sin(t) * .22f), .014f, new Vector3(1.05f, .85f, .52f) * (.7f + .5f * Dice(i, 44))); }
        // A row of cones is the army. One has fallen.
        for (int i = 0; i < 7; i++) m.Stone(Bark, new(1.15f + .23f * i, i == 4 ? .05f : .075f, -1.30f + .20f * i), i == 4 ? new(.16f, .09f, .09f) : new(.095f, .16f, .095f), i, .5f, new(1.2f, .92f, .72f), 8);
    }

    // ---------------------------------------------------------------- the accused

    private static readonly House Straw_ = new("fort-doll", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        m.Log(Stick, new(0, -.15f, 0), new(0, 1.32f, 0), .032f, .026f, default, new(.9f, .74f, .6f), .08f, 6); m.Log(Stick, new(-.40f, .94f, 0), new(.42f, 1.00f, .02f), .024f, .020f, default, new(.9f, .74f, .6f), .08f, 6); var gold = new Vector3(1.15f, .92f, .52f);
        // Two bundles, tied at the waist, wide below as a coat is.
        m.Tube(Looks.Straw, [new(0, 1.06f, 0), new(0, .92f, 0), new(0, .70f, 0), new(0, .60f, 0)], t => .10f + .055f * Sin(t * PI) - .02f * t, gold, 9, (a, t) => 1 + .07f * Sin(a * Tau * 5 + t * 3), 4, true); m.Tube(Looks.Straw, [new(0, .62f, 0), new(0, .45f, 0), new(0, .22f, 0)], t => .09f + .15f * t, gold * .92f, 10, (a, t) => 1 + .10f * Sin(a * Tau * 5) * t, 5, true); m.Lash(Looks.Rope, new(0, .61f, 0), Vector3.UnitY, .100f, .013f, 3);
        foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Straw, [new(s * .08f, .98f, 0), new(s * .24f, .965f, .005f), new(s * .39f, .985f, .01f)], t => .062f - .012f * t, gold, 7, null, s + 7, true); m.Lash(Looks.Rope, new(s * .34f, .98f, .01f), Vector3.UnitX, .056f, .009f, 2); for (int i = 0; i < 6; i++) m.Stalk(Looks.Straw, new(s * .38f, .985f, .01f), new(s * .50f, .985f + .07f * (Dice(i, 50) - .5f), .01f + .10f * (Dice(i, 51) - .5f)), .022f, gold); }
        for (int i = 0; i < 26; i++) { float a = i * Tau / 26; m.Stalk(Looks.Straw, On(a, .20f, .27f), On(a, .27f + .04f * Dice(i, 52), .06f + .05f * Dice(i, 53)), .045f, gold * (.75f + .4f * Dice(i, 54))); }
        // A sack for a head. It looks strict, in charcoal.
        m.Stone(Rag, new(0, 1.24f, .01f), new(.27f, .30f, .26f), 0, .05f, new(1.35f, 1.20f, .95f), 14); foreach (int s in (int[])[-1, 1]) { m.Tube(Coal, [new(s * .095f, 1.305f, .118f), new(s * .028f, 1.272f, .142f)], _ => .009f, null, 5, null, 0, true); m.Stone(Coal, new(s * .058f, 1.245f, .132f), new(.026f, .032f, .012f), 0, .1f, null, 8); } m.Tube(Coal, [new(-.045f, 1.165f, .122f), new(0, 1.175f, .130f), new(.048f, 1.160f, .120f)], _ => .0075f, null, 5, null, 0, true);
        // Your hat, or one that is as old. And a sword, because that is what one knows you by.
        Things.Put(m, new(0, 1.335f, 0), .2f, Things.Hat, -PI / 2 - .10f, 0, 1.12f); m.Log(Stick, new(-.14f, .72f, .16f), new(.42f, .42f, -.34f), .019f, .012f, default, new(1.5f, 1.35f, 1.1f), .05f, 6); m.Lash(Looks.Red, new(-.02f, .655f, .055f), Vector3.Normalize(new Vector3(.56f, -.30f, -.50f)), .024f, .007f, 4);
        m.Sheet(Flag, (u, v) => { float a = (u - .5f) * 5.2f, r = .115f + .035f * v; return new(Sin(a) * r, 1.10f - .10f * v + .012f * Sin(a * 3), Cos(a) * r); }, 14, 3, Vector3.UnitZ, (u, v) => new(u, v * .2f), null, (_, _, n) => n);
    }, 1.2f) { Casts = 0b0011 };
    private static readonly House Bar = new("fort-bar", (m, _, _) => { m.Timber(Stick, new(-Half - .22f, .66f, Ring - .10f), new(Half + .26f, .74f, Ring - .10f), .15f, .034f, Vector3.UnitY, new(1.2f, .95f, .70f), .008f); m.Log(Stick, new(-Half - .1f, .30f, Ring - .12f), new(Half + .1f, .98f, Ring - .12f), .034f, .030f, default, new(.8f, .64f, .6f), .1f, 6); }, 5) { Casts = 0b0011 };
    private static readonly House Nuts = new("fort-acorn", (m, _, _) => Acorn(m, default, .034f, 1), .1f) { Casts = 0b0011, Joined = 0 };

    // ---------------------------------------------------------------- the word

    /// <summary>A fish, a moon and a snail, as somebody draws them who is six: lines in a square from -1 to 1, up is up.</summary>
    private static readonly Vector2[][][] Drawn =
    [
        [Curve(26, t => new(-.18f + .62f * Cos(t * Tau * .90f + .32f), .36f * Sin(t * Tau * .90f + .32f))), [new(.41f, .12f), new(.86f, .40f), new(.74f, .02f), new(.88f, -.36f), new(.41f, -.12f)], Curve(8, t => new(-.50f + .045f * Cos(t * Tau), .08f + .045f * Sin(t * Tau))), [new(-.20f, .24f), new(-.10f, .02f), new(-.20f, -.22f)]],
        [[.. Curve(20, t => new(.62f * Cos(.75f + t * 4.8f), .72f * Sin(.75f + t * 4.8f))), .. Curve(14, t => new(.20f + .46f * Cos(5.45f - t * 4.6f), .54f * Sin(5.45f - t * 4.6f)))], Curve(7, t => new(-.33f + .035f * Cos(t * Tau), .16f + .035f * Sin(t * Tau)))],
        [Curve(38, t => { float a = t * 13.5f - .8f, r = .06f + .46f * t; return new(.14f + r * Cos(a), .10f + r * Sin(a)); }), [new(.80f, -.52f), new(.20f, -.48f), new(-.42f, -.50f), new(-.70f, -.34f), new(-.78f, -.02f)], [new(-.78f, -.02f), new(-.96f, .30f)], [new(-.74f, -.06f), new(-.68f, .30f)]],
    ];
    private static Vector2[] Curve(int n, Func<float, Vector2> at) => [.. Enumerable.Range(0, n + 1).Select(i => at(i / (float)n))];
    private static readonly House[] Signs = [.. Enumerable.Range(0, 3).Select(k => new House("fort-sign-" + k, (m, fine, _) => Sign(m, fine, k), .9f))];
    private static void Sign(Maker m, Maker fine, int k)
    {
        // Half a log, stuck into the ground, its flat side to whoever comes from the road.
        float tall = 1.12f + .10f * k; m.Sheet(Bark, (u, v) => { float a = PI / 2 + u * PI, r = .235f + .02f * Maker.Wave(u * 5, v * 3, 7640); return new(Sin(a + PI / 2) * r, -.2f + v * (tall + .2f + .10f * Sin(u * 6 + k)), Min(0, Cos(a + PI / 2)) * r * .62f - .0f); }, 10, 5, -Vector3.UnitZ, (u, v) => new(v * 1.2f, u * .8f), (u, _) => new(Vector3.Lerp(new(1.1f, .95f, .85f), new(.7f, .62f, .85f), u), 1), (_, _, n) => n.Z > 0 ? -n : n);
        m.Sheet(Stick, (u, v) => new((u - .5f) * .47f, -.2f + v * (tall + .2f + .10f * Sin(u * 6 + k)), .012f * Maker.Wave(u * 3, v * 4, 7641)), 6, 8, Vector3.UnitZ, (u, v) => new(v * 1.2f, u * .47f), (u, v) => new(new Vector3(.56f, .46f, .46f) * (.9f + .25f * Maker.Wave(u * 4, v * 6, 7642)), 1));
        foreach (var line in Drawn[k]) m.Tube(Chalk, [.. line.Select(p => new Vector3(p.X * .205f, tall - .32f + p.Y * .215f, .016f))], _ => .0125f, null, 5, null, 0, true);
        for (int i = 0; i < 3; i++) Acorn(fine, new(-.15f + .15f * i, tall - .60f - .05f * (i % 2), .03f), .024f, i + k * 3); fine.Tube(Looks.Hemp, [new(-.235f, tall - .52f, .02f), new(-.15f, tall - .575f, .025f), new(0, tall - .62f, .025f), new(.15f, tall - .575f, .025f), new(.235f, tall - .52f, .02f)], _ => .006f, new(.9f, .8f, .6f), 4);
    }
    private static Matrix4x4[]? _boards;
    internal static Matrix4x4[] Along => _boards ??= [.. Enumerable.Range(0, 3).Select(k => { var l = Astray.Fort; float s = l.Length * (.20f + .27f * k); var on = Astray.On(l, s); var at = Astray.Point(l, s) + Exact.Scale(Exact.Right(on), k == 1 ? -1.25f : 1.25f); at = Ground.On(at); var face = Vector3.Normalize(-on - Exact.Scale(Exact.Right(on), k == 1 ? -.45f : .45f)); return Matrix4x4.CreateRotationZ(.10f * (k - 1.2f)) * Matrix4x4.CreateRotationX(-.08f) * Matrix4x4.CreateRotationY(Atan2(face.X, face.Z)) * Matrix4x4.CreateTranslation(at); })];
    public static void Boards(Canvas canvas) { if (Exact.Far(canvas.Eye, Astray.Fort.To) > 150) return; for (int k = 0; k < 3; k++) if (canvas.Sees(Along[k].Translation, 1.5f, 75)) Signs[k].Draw(canvas, Along[k]); }

    public static IEnumerable<Action> Parts() { yield return () => { while (Walls.Ahead()) { } }; yield return () => { while (Straw_.Ahead()) { } while (Bar.Ahead()) { } while (Nuts.Ahead()) { } while (Cage.Ahead()) { } }; yield return () => { foreach (var s in Signs) while (s.Ahead()) { } }; foreach (var piece in Folk.People.Ahead(("kichi", default, false), ("mei", default, false), ("mei", default, true), ("kichi", default, true))) yield return piece; }

    private static readonly Vector3 CageAt = At(.10f, Wide(.10f, 2.2f) + .20f, 1.86f);
    private static readonly House Cage = new("fort-cage", (m, _, _) =>
    {
        for (int i = 0; i < 9; i++) { var (s, c) = SinCos(i * Tau / 9); m.Tube(Looks.Bamboo, [new(.085f * s, 0, .085f * c), new(.098f * s, .14f, .098f * c), new(.05f * s, .27f, .05f * c), new(0, .31f, 0)], _ => .0045f, new(1.1f, 1, .7f), 5); }
        m.Turned(Looks.Bamboo, default, [new(0, 0), new(.095f, 0), new(.095f, .018f), new(0, .018f)], new(.9f, .8f, .6f), 14); m.Tube(Looks.Rope, [new(0, .30f, 0), new(.005f, .42f, -.08f), new(0, .50f, -.24f)], _ => .004f, null, 5);
    }, .4f) { Throws = false };
    private static readonly Mesh Fly = Solid.Sphere(.011f, 8, 6).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(.62f, 1.15f, .25f)));

    public static void Draw(Canvas canvas, ProjectGame w, Fort? n)
    {
        var f = Fort.Front; var place = Matrix4x4.CreateRotationY(Atan2(f.X, f.Z)) * Matrix4x4.CreateTranslation(Astray.Fort.To with { Y = Fort.Level }); Walls.Draw(canvas, place); if (Vector3.Distance(canvas.Eye, place.Translation) > 60) return;
        if (n?.Barred(w) ?? w.Fact("fort.in") == "" && w.Fact("astray.fort") == "") Bar.Draw(canvas, place); float falls = n == null ? w.Fact("astray.fort") == "not" ? 1 : 0 : float.Lerp(n.FallsBefore, n.Falls, canvas.Blend);
        Straw_.Draw(canvas, Matrix4x4.CreateRotationX(falls * 1.42f) * Matrix4x4.CreateRotationY(falls > 0 ? 2.6f : Atan2(1.0f, 1.45f)) * Matrix4x4.CreateTranslation(Fort.Doll.X, .02f, Fort.Doll.Y) * place, moves: falls is > 0 and < 1);
        // By night a cage of bamboo hangs on the maple, and in it whatever they have caught before they had to go home.
        if (w.Hour is > 17.6f or < 5.4f)
        {
            float late = w.Hour > 12 ? Easing.Smooth(Math.Clamp((w.Hour - 17.6f) / .8f, 0, 1)) : Easing.Smooth(Math.Clamp((5.4f - w.Hour) / .5f, 0, 1)), time = canvas.Time; var cage = Vector3.Transform(CageAt, place); Cage.Draw(canvas, Matrix4x4.CreateRotationZ(.05f * Sin(time * .8f)) * Matrix4x4.CreateTranslation(CageAt) * place, RenderPass.Color, moves: true); float all = 0;
            var flies = new Instance[9]; for (int i = 0; i < flies.Length; i++) { float a = i * 2.4f + time * (.10f + .02f * i), lit = Grain.Smooth(.15f, .75f, .5f + .5f * Sin(time * (1.1f + .13f * i) + i * 2.1f)) * late; all += lit; flies[i] = new(Matrix4x4.CreateScale(.25f + lit) * Matrix4x4.CreateTranslation(CageAt + new Vector3(.055f * Cos(a), .05f + .022f * i, .055f * Sin(a))) * place, Vector4.One); }
            canvas.Scene.Batches.Add(new(Fly, flies) { Id = "fort-flies", Passes = RenderPass.Color }); canvas.Lights.Add(LocalLight.Point(cage + Fort.Front * .16f + new Vector3(0, .10f, 0), new Vector3(.55f, 1, .32f) * (.30f * late + .06f * all), 12, shadows: Vector3.Distance(cage, canvas.Eye) < 16) with { Falloff = 1.2f });
        }
        if (n is { Acorns.Count: > 0 }) Nuts.Many(canvas, [.. n.Acorns.Select(a => new Instance(Matrix4x4.CreateRotationX(a.Turn + (a.Lies > 0 ? 1.5f : canvas.Time * 9)) * Matrix4x4.CreateRotationY(a.Turn * 2) * Matrix4x4.CreateTranslation(canvas.Between(a.Was, a.At)), Vector4.One))], "fort-acorns");
    }
}
