using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The road of lanterns: one of stone for each bride, set up at night by the mothers. Seven hands have cut them in forty-nine years, and each keeps something small beside its flame.
/// Whoever comes down from the ridge passes the oldest first. The eighth, a stack of field stones, belongs to the scene of the first morning.
/// Of each one X runs along the road, Z toward it, and Y up from the grass.
/// </summary>
internal static class Seven
{
    private const float Step = 3.7f; private static float Dice(int k) => Maker.Dice(k, 530);
    private static Look Rock(float moss, float bright, bool rough = false) => new(rough ? "fieldstone" : "granite", new Wear(.45f, .45f, moss) { Uneven = .9f, Tint = new(bright, bright * .99f, bright * .95f, 1) }, 1, true);

    /// <summary>How one of them is made. Radii are to the flat of its sides; 0 sides is round, 4 square, 6 as in the temples.</summary>
    private sealed record Cut(Look Stone, int Sides, float Soft, (float Y, float R)[] Foot, float Box, float High, float Gap, (float Y, float R)[] Roof, float Lift, float Lean, float Moss);
    private static readonly Cut[] Cuts =
    [
        // Oyuki's: no mason would do it. Two flat stones, a hollowed one between them, sunk into the ground on one side.
        new(Rock(.85f, .95f, true), 0, 1, [(-.2f, .30f), (.05f, .29f), (.32f, .23f), (.52f, .20f), (.60f, .27f), (.66f, .29f), (.70f, .27f)], .205f, .25f, 1.15f, [(0, .24f), (.02f, .36f), (.09f, .37f), (.17f, .24f), (.22f, .10f), (.24f, 0)], 0, .075f, 1),
        // A temple lantern of a mason who had seen one once.
        new(Rock(.62f, .92f), 6, .86f, [(-.2f, .32f), (.10f, .32f), (.15f, .27f), (.18f, .135f), (.23f, .125f), (.58f, .118f), (.61f, .145f), (.67f, .145f), (.70f, .118f), (1.05f, .125f), (1.09f, .15f), (1.16f, .27f), (1.23f, .28f), (1.26f, .25f)], .185f, .27f, .78f, [(0, .20f), (.015f, .37f), (.05f, .385f), (.13f, .24f), (.21f, .13f), (.23f, .07f), (.25f, .10f), (.29f, .095f), (.37f, .02f), (.38f, 0)], .11f, .03f, .7f),
        // Low and broad, for snow.
        new(Rock(.50f, 1.0f), 0, 1, [(.34f, .12f), (.36f, .27f), (.44f, .29f), (.47f, .26f)], .20f, .22f, .72f, [(0, .24f), (.01f, .50f), (.045f, .52f), (.12f, .38f), (.19f, .16f), (.20f, .06f), (.23f, .075f), (.28f, .055f), (.31f, 0)], 0, .02f, .55f),
        // A square post, set straight into the ground.
        new(Rock(.40f, .88f), 4, .90f, [(-.3f, .125f), (.5f, .118f), (.84f, .114f), (.88f, .13f), (.94f, .20f), (1.0f, .205f), (1.02f, .19f)], .145f, .25f, .90f, [(0, .17f), (.015f, .27f), (.055f, .275f), (.14f, .16f), (.21f, .06f), (.22f, .045f), (.27f, .055f), (.31f, .03f), (.33f, 0)], .035f, -.045f, .45f),
        // The one where two people kneel: hardly more than a box with a lid, by somebody who had no money for a mason and went on until it was good.
        new(Rock(.30f, .82f, true), 4, .74f, [(-.15f, .27f), (.09f, .265f), (.12f, .23f), (.15f, .19f), (.36f, .18f), (.40f, .22f), (.46f, .22f)], .17f, .26f, 1.0f, [(0, .19f), (.02f, .29f), (.08f, .29f), (.16f, .17f), (.23f, .06f), (.25f, 0)], 0, .02f, .3f),
        // Round, on a lotus.
        new(Rock(.20f, 1.02f), 0, 1, [(-.2f, .30f), (.07f, .30f), (.10f, .25f), (.16f, .20f), (.20f, .125f), (.45f, .11f), (.50f, .14f), (.55f, .14f), (.60f, .11f), (.86f, .125f), (.90f, .16f), (.98f, .26f), (1.03f, .265f), (1.05f, .24f)], .165f, .25f, .74f, [(0, .18f), (.015f, .32f), (.05f, .335f), (.15f, .25f), (.24f, .11f), (.26f, .05f), (.30f, .075f), (.35f, .055f), (.40f, 0)], 0, -.015f, .22f),
        // The last, seven years old, clean edges.
        new(Rock(.06f, 1.15f), 4, .95f, [(-.2f, .28f), (.12f, .28f), (.14f, .22f), (.22f, .22f), (.24f, .125f), (.90f, .105f), (.94f, .12f), (1.02f, .22f), (1.09f, .225f), (1.11f, .205f)], .155f, .27f, .86f, [(0, .18f), (.012f, .33f), (.045f, .335f), (.15f, .19f), (.24f, .07f), (.25f, .05f), (.28f, .075f), (.33f, .06f), (.38f, .012f), (.385f, 0)], .075f, .006f, .08f),
    ];

    // ---------------------------------------------------------------- stone

    /// <summary>How far the skin is from the axis in the direction a, for a radius of 1 to the flat side.</summary>
    private static float Out(Cut c, float a)
    {
        if (c.Sides == 0) return 1; float part = Tau / c.Sides, t = a - part * Round(a / part), edge = 1 / Cos(t), round = 1 / Cos(part / 2) * .965f; return float.Lerp(1.03f, Min(edge, round), c.Soft);
    }
    private static float Chipped(int seed, float a, float y, float much) { float w = Maker.Wave(Cos(a) * 2.1f + y * 3.1f + seed * 7, Sin(a) * 2.1f - y * 2.3f, 531) + .5f * Maker.Wave(Cos(a) * 6 + y * 9 + seed * 3, Sin(a) * 6 + y * 8, 532); return 1 + much * w; }
    private static float Turned(Cut c) => c.Sides == 6 ? PI / 6 : 0;

    /// <summary>A body whose outline runs up its height, with sides, soft corners and all that forty winters break away.</summary>
    private static void Body(Maker m, Cut c, int seed, float from, (float Y, float R)[] line, float lift)
    {
        // Points are set close where the outline bends, so that an edge stays an edge.
        var rows = new List<(float Y, float R)>(); for (int i = 0; i < line.Length - 1; i++) { var (y0, r0) = line[i]; var (y1, r1) = line[i + 1]; int n = Math.Clamp((int)(Sqrt((y1 - y0) * (y1 - y0) + (r1 - r0) * (r1 - r0)) / .035f), 2, 14); float soft = Min(.006f, .22f * Sqrt((y1 - y0) * (y1 - y0) + (r1 - r0) * (r1 - r0))) / Max(.001f, Sqrt((y1 - y0) * (y1 - y0) + (r1 - r0) * (r1 - r0))); for (int k = 0; k <= n; k++) { float t = k == 0 ? soft : k == n ? 1 - soft : (float)k / n; rows.Add((float.Lerp(y0, y1, t), float.Lerp(r0, r1, t))); } }
        float much = c.Soft < .8f || c.Sides == 0 && c.Moss > .9f ? .055f : .012f + .018f * c.Moss, widest = line.Max(p => p.R); int around = c.Sides == 0 ? 56 : c.Sides * 14; var length = new float[rows.Count]; for (int i = 1; i < rows.Count; i++) length[i] = length[i - 1] + Vector2.Distance(new(rows[i].Y, rows[i].R), new(rows[i - 1].Y, rows[i - 1].R));
        (float Y, float R) Row(float v) { float f = v * (rows.Count - 1); int i = Math.Clamp((int)f, 0, rows.Count - 2); return (float.Lerp(rows[i].Y, rows[i + 1].Y, f - i), float.Lerp(rows[i].R, rows[i + 1].R, f - i)); }
        m.Sheet(c.Stone, (u, v) =>
        {
            var (y, r) = Row(v); float a = u * Tau, corner = c.Sides == 0 ? 0 : Pow(Abs(Sin(a * c.Sides / 2)), 5), q = r * Out(c, a) * Chipped(seed, a, y, much); return new(Cos(a + Turned(c)) * q, from + y + lift * corner * Pow(r / widest, 3), Sin(a + Turned(c)) * q);
        }, around, rows.Count - 1, Vector3.UnitY, (u, v) => new(u * Tau * Max(.10f, widest * .8f), length[(int)Round(v * (rows.Count - 1))]), (u, v) => { var (y, r) = Row(v); float low = Exp(-Max(0, from + y) * 7); return new(Vector3.One * (1 - .35f * low) * (.92f + .12f * Maker.Wave(u * 9, (from + y) * 5, 533)), 1); }, (u, v, n) => { float a = u * Tau + Turned(c); int i = (int)Round(v * (rows.Count - 1)), j = Math.Max(0, i - 1), k = Math.Min(rows.Count - 1, i + 1); var o = new Vector3(Cos(a) * (rows[k].Y - rows[j].Y), -(rows[k].R - rows[j].R), Sin(a) * (rows[k].Y - rows[j].Y)); o /= Max(1e-5f, o.Length()); float to = Vector3.Dot(n, o); return Abs(to) < .35f ? o : to < 0 ? -n : n; });
    }

    /// <summary>The house of the flame: a wall as thick as a thumb with a window to the road and one to the wood.</summary>
    private static void Box(Maker m, Cut c, int seed, float from)
    {
        const float thick = .038f; float half = c.Gap / 2, sill = .035f, head = .03f;
        Vector3 At(float a, float y, float r) { float q = r * Out(c, a - Turned(c)) * Chipped(seed + 40, a, y, .010f + .02f * c.Moss); return new(Cos(a) * q, from + y, Sin(a) * q); }
        void Wall(float a0, float a1, float y0, float y1, bool jambs)
        {
            int n = Math.Max(3, (int)((a1 - a0) / .11f)); foreach (bool inner in (bool[])[false, true]) { float r = inner ? c.Box - thick : c.Box; m.Sheet(c.Stone, (u, v) => At(float.Lerp(a0, a1, u), float.Lerp(y0, y1, v), r), n, 5, new Vector3(Cos((a0 + a1) / 2), 0, Sin((a0 + a1) / 2)) * (inner ? -1 : 1), (u, v) => new(float.Lerp(a0, a1, u) * c.Box, float.Lerp(y0, y1, v)), (_, _) => inner ? new(.30f, .25f, .20f, 1) : new(1, 1, 1, 1), (u, _, p) => { float a = float.Lerp(a0, a1, u); var o = new Vector3(Cos(a), 0, Sin(a)) * (inner ? -1 : 1); return Vector3.Dot(p, o) < 0 ? -p : p; }); }
            if (jambs) foreach (float a in (float[])[a0, a1]) m.Sheet(c.Stone, (u, v) => At(a, float.Lerp(y0, y1, v), c.Box - thick * u), 2, 5, new(-Sin(a) * (a == a0 ? -1 : 1), 0, Cos(a) * (a == a0 ? -1 : 1)), (u, v) => new(u * thick, v * (y1 - y0)), (u, _) => new(Vector3.One * (.95f - .5f * u), 1)); else foreach (float y in (float[])[y0, y1]) m.Sheet(c.Stone, (u, v) => At(float.Lerp(a0, a1, u), y, c.Box - thick * v), n, 2, y == y0 ? -Vector3.UnitY : Vector3.UnitY, (u, v) => new(u * (a1 - a0) * c.Box, v * thick), (_, v) => new(Vector3.One * (.95f - .5f * v), 1));
        }
        foreach (float window in (float[])[PI / 2, -PI / 2]) { Wall(window - half, window + half, -.004f, sill, false); Wall(window - half, window + half, c.High - head, c.High + .012f, false); Wall(window + half, window + PI - half, -.004f, c.High + .012f, true); }
        m.Turned(c.Stone, new(0, from - .002f, 0), [new(0, .006f), new(c.Box * .96f, .006f), new(c.Box * .98f, 0)], new(.4f, .33f, .27f), 24); m.Turned(c.Stone, new(0, from + c.High - .012f, 0), [new(0, 0), new(c.Box * .96f, 0), new(c.Box * .96f, .01f)], new(.10f, .08f, .07f), 24);
        // On its closed sides a moon and a crescent, cut a finger deep. The flame has blackened the head of the window.
        foreach (int s in (int[])[-1, 1]) { float r = c.Box * 1.012f * (c.Sides == 6 ? 1.03f : 1); m.Sheet(Looks.Sooty, (u, v) => { float a = u * Tau, q = v * .036f; float z = Cos(a) * q, y = Sin(a) * q; if (s < 0) z = Max(z, -.004f + .024f * (y * y) / (.036f * .036f)); return new(s * (r + .001f), from + c.High * .52f + y, z); }, 24, 1, new(s, 0, 0), (u, v) => new(u * .1f, v * .1f), (_, _) => new(.10f, .09f, .08f, 1)); }
    }

    private static float Fire(int i) => Cuts[i].Foot[^1].Y + .012f;

    private static void One(Maker m, Maker fine, int i)
    {
        var c = Cuts[i]; float box = c.Foot[^1].Y; var lean = Matrix4x4.CreateRotationZ(c.Lean) * Matrix4x4.CreateRotationX(c.Lean * .6f) * m.At; var keep = m.At; m.At = lean; var fineKeep = fine.At; fine.At = lean;
        Body(m, c, i, 0, [(c.Foot[0].Y, .0f), .. c.Foot, (box + .004f, 0)], 0); Box(m, c, i, box); Body(m, c, i + 20, box + c.High, [(-.004f, 0), .. c.Roof], c.Lift);
        if (i == 2) for (int k = 0; k < 3; k++) { float a = k * Tau / 3 + PI / 6; m.Tube(c.Stone, [new(Cos(a) * .20f, .40f, Sin(a) * .20f), new(Cos(a) * .27f, .30f, Sin(a) * .27f), new(Cos(a) * .285f, .15f, Sin(a) * .285f), new(Cos(a) * .25f, -.08f, Sin(a) * .25f)], t => .075f - .018f * t, null, 14, (t, q) => 1 + .05f * Sin(q * 3 + t * 9), 0, true, 1); }
        // The dish with oil, and beside it what the mother has put there.
        float y = box + .010f; fine.Turned(Looks.Jar, new(0, y, -.015f), [new(0, .004f), new(.028f, .004f), new(.048f, .018f), new(.050f, .022f), new(.045f, .021f), new(.024f, .010f), new(0, .009f)], null, 20); fine.Tube(Looks.Hemp, [new(.010f, y + .014f, -.012f), new(.034f, y + .020f, -.008f), new(.045f, y + .029f, -.006f)], _ => .0022f, new(.35f, .3f, .24f), 6); Put(fine, new(-.045f, y, .070f), .4f, q => Small(q, i)); fine.At = fineKeep; m.At = keep;
        Ground_(m, fine, i, c);
    }

    /// <summary>A top, a thimble, a dried persimmon, a fish hook, half a letter, a shoe of a baby, a comb broken in two.</summary>
    private static void Small(Maker m, int i)
    {
        switch (i)
        {
            case 0: m.Turned(Looks.Hinoki, new(0, .016f, 0), [new(0, -.016f), new(.004f, -.012f), new(.017f, .002f), new(.018f, .006f), new(.014f, .009f), new(.003f, .010f), new(.0026f, .026f), new(0, .027f)], new(.75f, .5f, .38f), 18, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f)); m.Tube(Looks.Red, [.. Enumerable.Range(0, 21).Select(k => { float a = k * Tau / 20; return new Vector3(.0f + Cos(a) * .0172f * .5f - .004f, .0165f + Cos(a) * .0172f * -.8f + .004f, Sin(a) * .0172f); })], _ => .0009f, null, 5); break;
            case 1: m.Turned(Looks.Brass, new(0, 0, 0), [new(.0105f, 0), new(.0112f, .001f), new(.0095f, .014f), new(.007f, .0195f), new(0, .021f)], new(.6f, .5f, .4f), 18); m.Tube(Looks.Thread, [new(.012f, .002f, .004f), new(.03f, .0015f, .012f), new(.045f, .0015f, .002f), new(.038f, .0015f, -.012f), new(.05f, .0015f, -.02f)], _ => .0009f, null, 5); break;
            case 2: m.Turned(Looks.Fruit, new(0, 0, 0), [new(0, 0), new(.018f, .002f), new(.024f, .011f), new(.019f, .022f), new(.006f, .025f), new(0, .024f)], new(.30f, .16f, .12f), 18, null, .16f); for (int k = 0; k < 4; k++) m.Stone(Looks.Straw, new(Cos(k * 1.57f) * .007f, .026f, Sin(k * 1.57f) * .007f), new(.012f, .002f, .007f), -k * 1.57f, .3f, new(.4f, .3f, .2f), 8); break;
            case 3: m.Tube(Looks.Iron, [new(-.026f, .0022f, .004f), new(.004f, .0022f, .002f), new(.018f, .0022f, -.004f), new(.020f, .0022f, -.015f), new(.010f, .0022f, -.021f), new(.001f, .0022f, -.015f)], t => .0017f * (1 - .5f * t), new(1.3f, .8f, .55f), 6, null, 0, true); m.Tube(Looks.Hemp, [new(-.026f, .002f, .004f), new(-.035f, .0015f, .012f), new(-.022f, .0015f, .020f), new(-.004f, .0015f, .016f), new(.010f, .0015f, .024f)], _ => .0008f, null, 5); break;
            case 4: m.Sheet(Looks.Sheet, (u, v) => { float x = (u - .5f) * .062f, z = (v - .5f) * .088f; if (u > .97f) x += .003f * Maker.Wave(v * 11, 2, 534); return new(x, .0015f + .006f * Pow(Abs(Sin(v * PI * 3)), 2) + .004f * u, z); }, 14, 24, Vector3.UnitY, (u, v) => new(u * .06f, v * .09f), (_, _) => new(.92f, .82f, .64f, 1)); for (int k = 0; k < 3; k++) Brushed.Scrawl(m, new(.018f - k * .017f, .0088f, -.036f), new(0, 0, .010f), new Vector3(-.010f, 0, .010f), 900 + k * 7, 4); break;
            case 5: Put(m, new(.008f, 0, 0), .3f, q => Sandal(q, .072f)); m.Tube(Looks.Dyed, [new(-.002f, .006f, .012f), new(.008f, .016f, -.004f), new(.020f, .006f, .012f)], _ => .0032f, null, 7); break;
            default: foreach (int s in (int[])[-1, 1]) Put(m, new(s * .021f, 0, s * .007f), .5f * s, q => { q.Box(Looks.Comb, new(.034f, .004f, .012f), new Vector3(0, .003f, -.008f), null, .0015f); for (int k = 0; k < 9; k++) if (k != 6) q.Box(Looks.Comb, new(.0016f, .0026f, .016f), new Vector3(-.0150f + k * .0037f, .003f, .005f), null, .0004f); }); break;
        }
    }

    private static readonly Look Green = new("fieldstone", new Wear(.2f, 0, 1) { Uneven = .8f, Tint = new(.34f, .44f, .20f, .25f) }, 1, true);
    /// <summary>What the years have laid round it: moss, needles, and bare earth where somebody kneels.</summary>
    private static void Ground_(Maker m, Maker fine, int i, Cut c)
    {
        var bare = i switch { 0 => new[] { .0f }, 4 => [-.36f, .38f], 1 or 2 => [], _ => [.05f] }; float wide = .55f + .35f * c.Moss, foot = c.Foot.Where(p => p.Y < .2f).Select(p => p.R).DefaultIfEmpty(.12f).Max() * .8f + (i == 2 ? .2f : 0);
        if (c.Moss > .15f) m.Sheet(Green, (u, v) => { float a = u * Tau, r = float.Lerp(foot * .5f, wide * (1 + .25f * Maker.Wave(Cos(a) * 2 + i * 5, Sin(a) * 2, 535)), v), x = Cos(a) * r * 1.15f, z = Sin(a) * r, high = .035f * c.Moss * (1 - v * v) + .016f * Maker.Wave(x * 13, z * 13 + i, 536) * (1 - v) + .009f * Maker.Wave(x * 42, z * 42, 537) * (1 - v * v) + .016f; foreach (float k in bare) high -= .09f * Exp(-Pow((x - k) / .22f, 4) - Pow((z - .56f) / .20f, 4)); return new(x, Land(i, x, z) + high + .004f - .06f * Pow(v, 6), z); }, 72, 22, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * wide, Sin(u * Tau) * v * wide), (u, v) => new(Vector3.One * (.75f + .35f * Maker.Wave(u * 13, v * 6, 538)), 1));
        // Two hollows of the knees, smooth as a bowl.
        foreach (float k in bare) m.Sheet(Looks.Doma, (u, v) => { float a = u * Tau, r = v * .25f, x = k + Cos(a) * r * 1.05f, z = .58f + Sin(a) * r * .78f; float knees = 0; foreach (int s in (int[])[-1, 1]) knees += Exp(-Pow((x - k - s * .085f) / .058f, 2) - Pow((z - .55f) / .09f, 2)); return new(x, Land(i, x, z) + .013f * (1 - v * v) - .016f * knees - .03f * Pow(v, 8), z); }, 48, 14, Vector3.UnitY, (u, v) => new(k + Cos(u * Tau) * v * .25f, Sin(u * Tau) * v * .2f), (_, v) => new(Vector3.One * (.52f + .2f * v), 1));
        if (i == 0) Put(fine, new(.02f, Land(i, .02f, .60f) + .012f, .60f), .2f, q => Seat(q)); // Granny Suma still comes.
        if (i == 6)
        {
            // A fresh cloth round its neck, red, and rice cakes on a leaf.
            float y = .86f; fine.Sheet(Looks.Dyed, (u, v) => { float a = u * Tau, r = .118f + v * (.075f + .012f * Sin(a * 9)) * (.7f + .5f * Max(0, Sin(a))); float q = Out(c, a) * .5f + .5f; return new(Cos(a) * r * q, y + .055f - v * (.12f + .13f * Pow(Max(0, Sin(a)), 2)), Sin(a) * r * q); }, 72, 12, Vector3.UnitY, (u, v) => new(u * .9f, v * .25f), (_, _) => new(1.25f, 1.1f, 1.1f, 1), (u, _, n) => { float a = u * Tau; return Vector3.Dot(n, new(Cos(a), .4f, Sin(a))) < 0 ? -n : n; }); fine.Cord(Looks.Dyed, .006f, new(-.03f, y + .055f, .125f), new(0, y + .045f, .140f), new(.05f, y - .02f, .165f)); for (int k = 0; k < 3; k++) fine.Stone(Looks.Cake, new(-.26f + k * .058f, Land(i, -.24f, .34f) + (k == 1 ? .055f : .022f), .34f + (k == 1 ? 0 : .01f)), new(.052f, .036f, .052f), k, .1f, null, 14);
        }
        for (int k = 0; k < 46; k++) { float a = Dice(i * 60 + k) * Tau, r = foot + .06f + .75f * Dice(i * 60 + k + 700), x = Cos(a) * r, z = Sin(a) * r, l = .03f + .03f * Dice(k), t = Dice(k + 90) * Tau; if (bare.Any(b => Abs(x - b) < .24f && Abs(z - .58f) < .2f)) continue; float y = Land(i, x, z) + .012f + .03f * c.Moss * Max(0, 1 - r / wide); fine.Stalk(Looks.Straw, new(x, y, z), new(x + Cos(t) * l, y + .002f, z + Sin(t) * l), .0016f, new Vector3(.60f, .32f, .16f) * (.5f + .6f * Dice(k + 50))); }
        // Grass where nobody mows.
        for (int k = 0; k < 60; k++) { float a = Dice(i * 80 + k + 1500) * Tau, r = foot + .05f + .55f * Sqrt(Dice(i * 80 + k + 1900)), x = Cos(a) * r, z = Sin(a) * r; if (z > .15f && Abs(x) < .7f) continue; float high = .10f + .20f * Dice(k + 2300), t = Dice(k + 2500) * Tau; fine.Stalk(Looks.Straw, new(x, Land(i, x, z) - .01f, z), new(x + Cos(t) * high * .5f, Land(i, x, z) + high, z + Sin(t) * high * .5f), .0052f, new Vector3(.42f, .46f, .16f) * (.5f + .6f * Dice(k + 2700)), new(0, .02f, 0)); }
    }

    // ---------------------------------------------------------------- where they stand

    private static readonly Lazy<(Vector3 At, float Turn)[]> Spots = new(() =>
    {
        var bed = Isle.Beds.First(); var (eighth, on) = Tale.Wake.Eighth.Value; var spots = new (Vector3, float)[8]; int i = Enumerable.Range(1, bed.Count - 2).MinBy(k => Flat2(bed[k] - Isle.Of("lanterns").At).Length()); int way = Vector3.Dot(bed[i + 1] - bed[i], on) > 0 ? -1 : 1;
        Vector3 Path(float far) { int k = i; while (true) { int next = Math.Clamp(k + way, 0, bed.Count - 1); if (next == k) return bed[k]; float l = Flat2(bed[next] - bed[k]).Length(); if (far <= l) return Vector3.Lerp(bed[k], bed[next], far / l); far -= l; k = next; } }
        for (int k = 0; k < 8; k++)
        {
            // The last place is for one that nobody has built, on the other side.
            float far = k == 7 ? 13 : (7 - k) * Step; var a = Path(far - .8f < 0 ? 0 : far - .8f); var b = Path(far + .8f); var to = Vector3.Normalize(new Vector3(a.X - b.X, 0, a.Z - b.Z)); var side = new Vector3(-to.Z, 0, to.X) * (k == 7 ? -1 : 1); var p = Path(far) + side * (k == 7 ? 6.5f : 3.35f + .25f * Dice(k + 3)); spots[k] = (Ground.On(p), Atan2(-side.X, -side.Z) + .16f * (Dice(k + 9) - .5f));
        }
        return spots;
    });
    private static Vector2 Flat2(Vector3 v) => new(v.X, v.Z);
    private static Matrix4x4 Place(int i) { var (at, turn) = Spots.Value[i]; return Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); }
    /// <summary>How the land runs round one of them.</summary>
    private static float Land(int i, float x, float z) { var (at, turn) = Spots.Value[i]; var (s, c) = SinCos(turn); return Ground.Height(at.X + x * c + z * s, at.Z - x * s + z * c) - at.Y; }
    /// <summary>The flame of one of them, for sounds and scenes. 0 is the oldest.</summary>
    public static Vector3 Flame(int i) => Vector3.Transform(new Vector3(.045f, Fire(i) + .040f, -.006f), Place(i));

    /// <summary>Round their feet somebody pulls out what grows, and before their windows too.</summary>
    public static bool Tended(Vector3 p)
    {
        var place = Isle.Of("lanterns").At; if (Abs(p.X - place.X) > 45 || Abs(p.Z - place.Z) > 45) return false;
        for (int i = 0; i < 7; i++) { var (at, turn) = Spots.Value[i]; float x = p.X - at.X - Sin(turn) * .45f, z = p.Z - at.Z - Cos(turn) * .45f; if (x * x + z * z < 1.15f) return true; }
        return false;
    }
    public static void Solids(Plan plan) { for (int i = 0; i < 7; i++) { var (at, turn) = Spots.Value[i]; plan.Box(at, new(.5f, 1.4f, .5f), turn, new(1, 1, 1, 0)); } }

    private static readonly House[] Built = [.. Enumerable.Range(0, 7).Select(i => new House("lantern-of-stone-" + i, (m, fine, _) => One(m, fine, i), 2) { Plain = 26, Casts = 0b0111 })];
    private static float Sky(float hour) => hour is > 17 or < 8.4f ? 1 : 0;

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var middle = Spots.Value[3].At; if (Vector3.Distance(canvas.Eye, middle) > 260) return; string how = game.Fact("hunt.ape"); float glow = Math.Clamp(Homestead.Glow(canvas) * 1.6f, .15f, 1); bool burns = Sky(game.Hour) > 0 && !(how == "settled" && game.Hour is > 6.5f and < 17); int lamps = 0;
        foreach (int i in Enumerable.Range(0, 7).OrderBy(i => Vector3.DistanceSquared(Spots.Value[i].At, canvas.Eye)))
        {
            Built[i].Draw(canvas, Place(i)); if (!burns) continue; var at = Flame(i); float far = Vector3.Distance(canvas.Eye, at); if (far > 200) continue;
            // They tremble when somebody carries a bound name past them.
            float fear = how == "bound" ? Exp(-far * far / 9) : 0, t = canvas.Time + i * 5.1f, beat = 1 + (.07f + .5f * fear) * Sin(t * 9.3f) * Sin(t * 3.1f + i) + (.04f + .3f * fear) * Sin(t * 23); beat = Max(.12f, beat);
            canvas.Glow(Matrix4x4.CreateScale(.0062f, .019f * beat, .0062f) * Matrix4x4.CreateRotationZ(.12f * Sin(t * 2.3f)) * Matrix4x4.CreateTranslation(at + new Vector3(0, .012f, 0))); if (lamps++ < 6 && far < 70) canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .055f, 0), new Vector3(1, .55f, .22f) * .55f * glow * beat, 5.2f) with { Scatter = .35f, Falloff = 1.4f });
        }
        // After the ape was killed an eighth burns at night on the other side, large, and nobody has built it. Whoever goes there finds grass.
        if (how != "killed" || game.Hour is > 4.5f and < 20) return; var spot = Spots.Value[7]; float near = Vector3.Distance(canvas.Eye, spot.At); if (near is < 13 or > 90) return;
        var place = Matrix4x4.CreateScale(1.75f) * Matrix4x4.CreateRotationY(spot.Turn) * Matrix4x4.CreateTranslation(spot.At); Built[1].Draw(canvas, place); var fire = Vector3.Transform(new Vector3(.045f, Fire(1) + .05f, 0), place); canvas.Glow(Matrix4x4.CreateScale(.012f, .036f, .012f) * Matrix4x4.CreateTranslation(fire)); canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .06f, 0), new Vector3(1, .42f, .20f) * .34f * glow, 7) with { Scatter = .45f, Falloff = 1.4f });
    }
}
