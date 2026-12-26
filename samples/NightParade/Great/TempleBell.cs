using System.Numerics;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>
/// The bell of the drowned temple. What makes a bell of this land: a foot like a horse's hoof, crossed bands, rows of blunt knobs in four fields, two round places for the beam, letters between them, and a ring of two dragons' necks.
/// It is green as bronze that lay in water, moss sits in the letters, and where it has been dragged over stone it is bright.
/// Its mouth is at 0 and 1.30 m wide on each side of the middle, and without its ring it is 1.52 m high.
/// </summary>
internal static class TempleBell
{
    private static float Dice(int k) => Maker.Dice(k, 2610); private static float Soft(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); } private static float Hill(float x, float w) => Exp(-x * x / (w * w));
    private static readonly Look Patina = new("granite", new Wear(.35f, 0, 0, .8f) { Uneven = .6f }), Bronze = new("castiron", new Wear(.45f, .35f, 0, .55f) { Uneven = 1, Relief = 1.2f, Tint = new(1.9f, 1.9f, 1.9f, .85f) }), Hollow = new("castiron", new Wear(.3f, .1f, 0, .9f) { Both = true, Uneven = 1, Tint = new(.55f, .70f, .62f, .8f) }), Weed = new("washi", new Wear(.3f, 0, 0, .8f) { Both = true, Uneven = .6f, Tint = new(.050f, .095f, .035f, .2f), Thin = new(.10f, .22f, .05f) }), Shell = new("granite", new Wear(.4f, .5f, .3f) { Uneven = 1, Tint = new(1.0f, .98f, .88f, 1) });
    private static readonly Vector2[] Outline = [new(1.300f, 0), new(1.325f, .045f), new(1.300f, .095f), new(1.265f, .13f), new(1.235f, .30f), new(1.205f, .60f), new(1.180f, .86f), new(1.135f, 1.08f), new(1.03f, 1.27f), new(.80f, 1.41f), new(.45f, 1.49f), new(.012f, 1.52f)];
    /// <summary>Along its side from the foot (0) to the middle of the crown (1).</summary>
    private static Vector2 Side(float t) { float at = Math.Clamp(t, 0, 1) * (Outline.Length - 1); int i = Math.Min(Outline.Length - 2, (int)at); float f = at - i; Vector2 a = Outline[Math.Max(0, i - 1)], b = Outline[i], c = Outline[i + 1], d = Outline[Math.Min(Outline.Length - 1, i + 2)]; return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * (f * f) + (3 * b - a - 3 * c + d) * (f * f * f)); }
    private static float Radius(float y) { for (int i = 1; i < Outline.Length; i++) if (Outline[i].Y >= y) return float.Lerp(Outline[i - 1].X, Outline[i].X, (y - Outline[i - 1].Y) / Max(.001f, Outline[i].Y - Outline[i - 1].Y)); return 0; }
    private const float Quarter = PI / 2;
    /// <summary>The flat bands that go round it, and how far they stand out: from, to.</summary>
    private static readonly (float From, float To, float Out)[] Bands = [(.185f, .255f, .030f), (.505f, .575f, .026f), (.640f, .700f, .026f), (1.030f, 1.105f, .032f)];
    /// <summary>Verdigris in large patches that run down, deep green where water stood, brown gold where hands and ropes went.</summary>
    private static Vector4 Green(float a, float y, bool raised)
    {
        float big = .5f + .5f * Maker.Wave(a * 1.7f, y * 2.3f, 2611), runs = .5f + .5f * Maker.Wave(a * 7, y * .9f, 2614); var c = Vector3.Lerp(new(.30f, .50f, .44f), new(.62f, 1.25f, 1.02f), Soft(big * 1.6f - .3f)); c = Vector3.Lerp(c, new(1.15f, 2.05f, 1.65f), .8f * Soft(runs * 3.2f - 1.5f)); if (raised) c = Vector3.Lerp(c * 1.25f, new(1.55f, 1.10f, .52f), .55f * Soft(1.9f - big * 2.6f));
        return new(Vector3.Lerp(c, new(.26f, .40f, .12f), .85f * Soft((.14f - y) * 7)), 1);
    }
    private static Vector3 On(float a, float y, float up) { float r = Radius(y) + up; return new(Cos(a) * r, y, Sin(a) * r); }

    public static void Build(Maker m, Maker fine)
    {
        // The wall: a row of corners only where it bends or a band begins and ends.
        var rows = new List<(Vector2 P, bool Raised)>(); for (int i = 0; i < Outline.Length; i++) { if (i > 0 && !m.Coarse && !m.Across) foreach (var (from, to, out_) in Bands) if (from > Outline[i - 1].Y && from <= Outline[i].Y) { rows.Add((new(Radius(from - .012f), from - .012f), false)); rows.Add((new(Radius(from) + out_, from), true)); rows.Add((new(Radius(to) + out_, to), true)); rows.Add((new(Radius(to + .012f), to + .012f), false)); } if (rows.Count == 0 || Outline[i].Y > rows[^1].P.Y) rows.Add((Outline[i], false)); }
        int round = m.Coarse ? 24 : 56; m.Sheet(Patina, (u, v) => { var (p, _) = Row(v); float a = u * Tau; return new(Cos(a) * p.X, p.Y, Sin(a) * p.X); }, round, rows.Count - 1, Vector3.UnitY, (u, v) => new(Row(v).P.Y * 2.2f, u * 7.6f), (u, v) => { var (p, raised) = Row(v); return Green(u * Tau, p.Y, raised); }, (u, _, n) => n.X * Cos(u * Tau) + n.Z * Sin(u * Tau) + .3f * n.Y < 0 ? -n : n);
        (Vector2 P, bool Raised) Row(float v) { float at = Math.Clamp(v, 0, 1) * (rows.Count - 1); int i = Math.Min(rows.Count - 2, (int)at); return (Vector2.Lerp(rows[i].P, rows[i + 1].P, at - i), rows[(int)Round(at)].Raised); }
        // Its foot is a hand thick, and within it is black and drips.
        m.Sheet(Bronze, (u, v) => { float a = u * Tau, r = float.Lerp(1.302f, 1.155f, v); return new(Cos(a) * r, .03f * Soft(v * 4 - 3), Sin(a) * r); }, round, 2, -Vector3.UnitY, (u, v) => new(u * 7.6f, v * .15f), (u, _) => new(new Vector3(1.1f, 1.05f, .62f) * (.7f + .5f * Maker.Wave(u * 20, 1, 2615)), 1)); m.Sheet(Hollow, (u, v) => { float a = u * Tau; var s = Side(.13f + .87f * v); float r = Max(.01f, s.X - .11f); return new(Cos(a) * r, Min(1.41f, s.Y - .10f), Sin(a) * r); }, m.Coarse ? 16 : 32, 7, -Vector3.UnitY, (u, v) => new(u * 7, v * 2.2f), (u, v) => new(new Vector3(.50f, .62f, .52f) * (1.1f - .75f * v), 1)); if (m.Coarse) { Ring(6); return; }
        // Four upright bands, that cross the others.
        for (int q = 0; q < 4; q++) { float a0 = q * Quarter; m.Sheet(Patina, (u, v) => { float x = (u - .5f) * 2, y = float.Lerp(.215f, 1.07f, v); return On(a0 + Math.Clamp(x * 1.6f, -1, 1) * .095f, y, Abs(x) > .9f ? -.004f : .036f); }, 5, 6, new(Cos(a0), 0, Sin(a0)), (u, v) => new(v * 1.9f, u * .3f), (u, v) => Green(a0 + u * .2f, v, true)); }
        // Four fields of four times three knobs, as large as fists.
        for (int q = 0; q < 4; q++) for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++)
        {
            int k = q * 20 + i * 4 + j + 300; if (k % 37 == 5) continue; float a = q * Quarter + Quarter * (.5f + (i - 1.5f) * .185f), y = .765f + j * .108f; var out_ = new Vector3(Cos(a), .10f, Sin(a)); var at = On(a, y, -.01f); var t = Dice(k) < .35f ? new Vector3(1.7f, 1.25f, .62f) : new Vector3(.80f, 1.40f, 1.12f) * (.7f + .6f * Dice(k + 100)); m.Tube(Patina, [at, at + out_ * .050f, at + out_ * .092f, at + out_ * .112f], x => x < .1f ? .050f : x < .5f ? .036f : x < .8f ? .040f : .008f, t, 7);
        }
        // The two places for the beam: a flower with eight leaves, worn flat in the middle.
        foreach (int s in (int[])[0, 1]) { float a0 = s * PI + Quarter, y0 = .385f; m.Sheet(Bronze, (u, v) => { float a = u * Tau, r = .215f * v * (v > .9f ? .86f + .14f * Cos(a * 8) : 1); return On(a0 + Cos(a) * r / 1.22f, y0 + Sin(a) * r * .62f, v > .95f ? -.004f : v > .6f ? .048f : v > .4f ? .022f : .040f); }, 32, 5, new(Cos(a0), 0, Sin(a0)), (u, v) => new(v * .2f, u * 1.1f), (u, v) => new(v < .5f ? new(2.9f, 1.95f, .85f) : new Vector3(.75f, 1.35f, 1.05f), 1)); }
        // Letters in the lower fields, as high as a hand. Moss has grown in half of them.
        for (int q = 0; q < 4; q++) for (int c = 0; c < 5; c++) for (int l = 0; l < 2; l++)
        {
            float a = q * Quarter + Quarter * (.5f + (c - 2) * .145f), y = .435f - l * .115f; if (q % 2 == 0 && c == 2) continue; int k = q * 27 + c * 3 + l + 700; var tint = Dice(k) < .5f ? new Vector3(.34f, .52f, .14f) : new Vector3(1.5f, 1.1f, .52f); int strokes = 3 + (int)(Dice(k + 200) * 2.9f); for (int i = 0; i < strokes; i++) { bool flat = i % 2 == 0; float x = .030f * (Dice(k * 7 + i) - .5f), up = y + .070f * (Dice(k * 7 + i + 2000) - .5f); fine.Tube(Bronze, flat ? [On(a + (x - .036f) / 1.22f, up, .004f), On(a + (x + .036f) / 1.22f, up + .006f, .004f)] : [On(a + x / 1.22f, up + .040f, .004f), On(a + (x - .008f) / 1.22f, up - .040f, .004f)], _ => .0105f, tint, 4); }
        }
        // Where stone has bitten it, it is bright.
        for (int i = 0; i < 9; i++) { float a = Dice(i) * Tau, y = .12f + .95f * Dice(i + 40), turn = 1.6f * (Dice(i + 80) - .5f), l = .22f + .40f * Dice(i + 120); fine.Tube(Bronze, [.. Enumerable.Range(0, 5).Select(k => { float t = (k / 4f - .5f) * l; return On(a + Cos(turn) * t / 1.2f, Math.Clamp(y + Sin(turn) * t, .1f, 1.2f), .004f); })], t => .016f * Sin(PI * Math.Clamp(t, .06f, .94f)), new Vector3(4.2f, 2.9f, 1.35f), 4); }
        Ring(9);
        // Shells at the foot, and weed that hangs from it.
        for (int i = 0; i < 26; i++) { float a = Dice(i + 3900) * Tau, y = .03f + .60f * Pow(Dice(i + 3960), 3.2f); fine.Stone(Shell, On(a, y, .012f), new Vector3(.058f, .044f, .058f) * (.6f + .8f * Dice(i + 4100)), a, .2f, new Vector3(1.0f, .95f, .82f) * (.6f + .5f * Dice(i + 4200)), 6); }
        for (int i = 0; i < 16; i++) { float a = Dice(i + 4300) * Tau, w = .06f + .05f * Dice(i + 4340), l = .16f + .26f * Dice(i + 4380); m.Sheet(Weed, (u, v) => { float b = a + (u - .5f) * w * (1.2f - v) + .03f * Sin(v * 6 + i); return On(b, .12f, .02f + .02f * Sin(v * 5)) + new Vector3(0, -l * v * .6f, 0); }, 1, 4, new(Cos(a), 0, Sin(a)), (u, v) => new(v * l, u * .1f)); }

        // The ring: two necks that meet, and between them the jewel.
        void Ring(int sides)
        {
            foreach (int s in (int[])[-1, 1]) { m.Tube(Patina, [new(s * .36f, 1.42f, 0), new(s * .43f, 1.60f, 0), new(s * .37f, 1.78f, 0), new(s * .19f, 1.90f, 0), new(0, 1.93f, 0)], t => .112f - .024f * t, new Vector3(.80f, 1.40f, 1.10f), sides); if (m.Coarse) continue; m.Stone(Bronze, new(s * .38f, 1.505f, 0), new(.17f, .10f, .15f), 0, .08f, new Vector3(1.4f, 1.05f, .55f), sides); foreach (int e in (int[])[-1, 1]) m.Tube(Bronze, [new(s * .40f, 1.60f, e * .09f), new(s * .31f, 1.70f, e * .17f), new(s * .19f, 1.73f, e * .19f)], t => .032f * (1.1f - t), new Vector3(1.4f, 1.05f, .55f), 5); }
            m.Stone(Bronze, new(0, 2.05f, 0), new(.13f, .15f, .13f), 0, .05f, new Vector3(2.4f, 1.7f, .8f), sides);
        }
    }
}
