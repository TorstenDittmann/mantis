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
    private static readonly Look Bronze = new("castiron", new Wear(.45f, .35f, 0, .55f) { Uneven = 1, Relief = 1.2f, Tint = new(1.9f, 1.9f, 1.9f, .85f) }), Hollow = new("castiron", new Wear(.3f, .1f, 0, .9f) { Both = true, Uneven = 1, Tint = new(.55f, .70f, .62f, .8f) }), Weed = new("washi", new Wear(.3f, 0, 0, .8f) { Both = true, Uneven = .6f, Tint = new(.050f, .095f, .035f, .2f), Thin = new(.10f, .22f, .05f) }), Shell = new("granite", new Wear(.4f, .5f, .3f) { Uneven = 1, Tint = new(1.0f, .98f, .88f, 1) });
    private static readonly Vector2[] Outline = [new(1.300f, 0), new(1.325f, .045f), new(1.300f, .095f), new(1.265f, .13f), new(1.235f, .30f), new(1.205f, .60f), new(1.180f, .86f), new(1.135f, 1.08f), new(1.03f, 1.27f), new(.80f, 1.41f), new(.45f, 1.49f), new(.012f, 1.52f)];
    /// <summary>Along its side from the foot (0) to the middle of the crown (1).</summary>
    private static Vector2 Side(float t) { float at = Math.Clamp(t, 0, 1) * (Outline.Length - 1); int i = Math.Min(Outline.Length - 2, (int)at); float f = at - i; Vector2 a = Outline[Math.Max(0, i - 1)], b = Outline[i], c = Outline[i + 1], d = Outline[Math.Min(Outline.Length - 1, i + 2)]; return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * (f * f) + (3 * b - a - 3 * c + d) * (f * f * f)); }
    private static float Radius(float y) { for (int i = 1; i < Outline.Length; i++) if (Outline[i].Y >= y) return float.Lerp(Outline[i - 1].X, Outline[i].X, (y - Outline[i - 1].Y) / Max(.001f, Outline[i].Y - Outline[i - 1].Y)); return 0; }
    private const float Quarter = PI / 2;
    /// <summary>How far round one is from the nearest of the four upright bands, in metres.</summary>
    private static float Upright(float a) { float k = a / Quarter; return Abs(k - Round(k)) * Quarter * 1.22f; }
    private static float Raised(float a, float y)
    {
        float band = 0, u = Upright(a); if (y is > .19f and < 1.06f) { band += .016f * (Hill(u - .085f, .013f) + Hill(u - .062f, .010f)) + .007f * Soft((.075f - u) / .02f); }
        foreach (float at in (float[])[.20f, .235f, .52f, .555f, .645f, .68f, 1.045f, 1.08f]) band += .014f * Hill(y - at, .010f); if (y is > .55f and < .65f) band += .006f; return band;
    }
    /// <summary>Bright lines where something has dragged it, and once has bitten it.</summary>
    private static readonly (float A, float Y, float Turn, float Long)[] Scars = [.. Enumerable.Range(0, 34).Select(i => (Dice(i) * Tau, .05f + 1.15f * Dice(i + 40), (i % 3 == 0 ? 1.2f : .25f) * (Dice(i + 80) - .5f) + (i % 4 == 0 ? .9f : 0), .10f + .42f * Dice(i + 120) * Dice(i + 160)))];
    private static float Scar(float a, float y) { float s = 0; foreach (var (sa, sy, turn, l) in Scars) { float dx = (float)Math.IEEERemainder(a - sa, Tau) * 1.2f, dy = y - sy; if (Abs(dx) > .5f || Abs(dy) > .5f) continue; var (sn, cs) = SinCos(turn); float along = dx * cs + dy * sn, off = dy * cs - dx * sn; s = Max(s, Soft((l * .5f - Abs(along)) / .05f) * Hill(off + .012f * Sin(along * 9), .0075f)); } return s; }
    private static Vector4 Green(float a, float y, float raised)
    {
        float big = .5f + .5f * Maker.Wave(a * 1.7f, y * 2.3f, 2611), mid = .5f + .5f * Maker.Wave(a * 6, y * 6, 2612), fine = .5f + .5f * Maker.Wave(a * 25, y * 22, 2613), runs = .5f + .5f * Maker.Wave(a * 17, y * 1.2f, 2614); var c = Vector3.Lerp(new(.42f, .62f, .46f), new(.62f, 1.10f, .88f), Soft(big * 1.2f)); c = Vector3.Lerp(c, new(.95f, 1.75f, 1.45f), .75f * Soft((.55f * mid + .45f * runs - .50f) * 5)); c = Vector3.Lerp(c, new(.20f, .17f, .10f), .75f * Soft((.62f - mid) * 2.2f - .55f) * (1 - Soft(raised * 60))); c *= .72f + .5f * fine;
        // What stands out has been rubbed until it is brown and gold.
        c = Vector3.Lerp(c, new(1.05f, .74f, .36f), .55f * Soft(raised * 75 - .45f) * mid); c = Vector3.Lerp(c, new(.24f, .36f, .10f), .8f * Soft((.16f - y) * 5) * Soft(runs * 2 - .7f)); c = Vector3.Lerp(c, new(4.2f, 2.9f, 1.35f), .85f * Scar(a, y)); return new(c, 1);
    }

    public static void Build(Maker m, Maker fine)
    {
        int round = m.Coarse ? 72 : 420, high = m.Coarse ? 22 : 150; m.Sheet(Bronze, (u, v) => { float a = u * Tau; var s = Side(v); float r = s.X + (s.Y < 1.2f ? Raised(a, s.Y) - .004f * Scar(a, s.Y) : 0); return new(Cos(a) * r, s.Y, Sin(a) * r); }, round, high, Vector3.UnitY, (u, v) => new(u * 7.6f, v * 2.2f), (u, v) => { var s = Side(v); float a = u * Tau; return Green(a, s.Y, s.Y < 1.2f ? Raised(a, s.Y) : 0); });
        // Its foot is a hand thick, and within it is black and drips.
        m.Sheet(Bronze, (u, v) => { float a = u * Tau, r = float.Lerp(1.302f, 1.155f, v); return new(Cos(a) * r, -.012f * Sin(v * PI) + .03f * Soft(v * 4 - 3), Sin(a) * r); }, m.Coarse ? 40 : 160, 6, -Vector3.UnitY, (u, v) => new(u * 7.6f, v * .15f), (u, v) => new(new Vector3(.75f, 1.0f, .78f) * (.8f + .5f * Dice((int)(u * 90) + 60)), 1)); m.Sheet(Hollow, (u, v) => { float a = u * Tau; var s = Side(.13f + .87f * v); float r = Max(.01f, s.X - .11f + .008f * Sin(s.Y * 40)); return new(Cos(a) * r, Min(1.41f, s.Y - .10f), Sin(a) * r); }, 72, 26, -Vector3.UnitY, (u, v) => new(u * 7, v * 2.2f), (u, v) => new(new Vector3(.50f, .62f, .52f) * (1.1f - .75f * v), 1));
        // Four fields of five times four knobs, each in a small cup.
        for (int q = 0; q < 4; q++) for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++)
        {
            int k = q * 20 + i * 4 + j + 300; if (k % 37 == 5) continue; float a = q * Quarter + Quarter * (.5f + (i - 2) * .158f), y = .735f + j * .083f, r = Radius(y); var out_ = new Vector3(Cos(a), .10f, Sin(a)); var at = new Vector3(Cos(a) * r, y, Sin(a) * r); var t = Dice(k) < .3f ? new Vector3(1.5f, 1.15f, .62f) : new Vector3(.75f, 1.15f, .92f) * (.7f + .5f * Dice(k + 100)); m.Stone(Bronze, at + out_ * .010f, new(.064f, .064f, .064f), a, .02f, t * .65f, m.Coarse ? 6 : 12); m.Log(Bronze, at, at + out_ * .062f, .027f, .024f, default, t, 0, m.Coarse ? 6 : 12); m.Stone(Bronze, at + out_ * .062f, new(.036f, .036f, .036f), a, .02f, t, m.Coarse ? 6 : 12);
        }
        // The two places for the beam: a flower with eight leaves, worn flat in the middle.
        foreach (int s in (int[])[0, 1]) { float a0 = s * PI + Quarter, y0 = .385f; Vector3 On(float x, float y, float up) { float a = a0 + x / 1.22f, r = Radius(y0 + y) + up; return new(Cos(a) * r, y0 + y, Sin(a) * r); } m.Sheet(Bronze, (u, v) => { float a = u * Tau, r = .175f * v, leaf = .5f + .5f * Cos(a * 8); return On(Cos(a) * r, Sin(a) * r, .034f * Soft((1 - v) * 7) - .012f * Hill(v - .52f, .06f) + .010f * leaf * Soft((v - .55f) * 6) * Soft((1 - v) * 8) - .010f * Hill(v, .4f)); }, 96, 22, new(Cos(a0), 0, Sin(a0)), (u, v) => new(u * 1.1f, v * .2f), (u, v) => new(Vector3.Lerp(new(2.6f, 1.8f, .85f), new(.62f, .95f, .72f), Soft(v * 1.9f - .35f)), 1)); }
        // Letters in the lower fields, cast with it, column after column. Moss has grown in most of them.
        if (!m.Coarse) for (int q = 0; q < 4; q++) for (int c = 0; c < 9; c++) for (int l = 0; l < 3; l++)
        {
            float a = q * Quarter + Quarter * (.5f + (c - 4) * .088f); if (Abs(c - 4) < 0) continue; float y = .455f - l * .078f; int k = q * 27 + c * 3 + l + 700; bool moss = Dice(k) < .55f; var tint = moss ? new Vector3(.30f, .46f, .12f) : new Vector3(.95f, .78f, .42f); int strokes = 4 + (int)(Dice(k + 200) * 3.9f); for (int i = 0; i < strokes; i++) { bool flat = i % 2 == 0; float x = .022f * (Dice(k * 7 + i) - .5f), up = y + .050f * (Dice(k * 7 + i + 2000) - .5f), h = flat ? .021f : .024f; Vector3 On(float px, float py) { float b = a + px / 1.22f, r = Radius(py) + .003f; return new(Cos(b) * r, py, Sin(b) * r); } fine.Tube(Bronze, flat ? [On(x - h, up), On(x + h, up + .003f)] : [On(x, up + h), On(x + .004f, up), On(x - .006f, up - h)], _ => .0062f, tint, 5); }
        }
        // The ring: two necks that meet, and between them the jewel.
        foreach (int s in (int[])[-1, 1]) { m.Tube(Bronze, [new(s * .36f, 1.46f, 0), new(s * .40f, 1.60f, 0), new(s * .34f, 1.76f, 0), new(s * .18f, 1.87f, 0), new(0, 1.90f, 0)], t => .088f - .018f * t, new(.70f, 1.05f, .82f), 14, (t, a) => 1 + .10f * Abs(Sin(t * 16)) * (Cos(a) > .2f ? 1 : .2f)); m.Stone(Bronze, new(s * .37f, 1.505f, 0), new(.15f, .085f, .13f), 0, .08f, new(.80f, 1.0f, .72f), 18); foreach (int e in (int[])[-1, 1]) { fine.Stone(Bronze, new(s * .47f, 1.555f, e * .072f), new(.026f, .026f, .026f), 0, .02f, new(2.4f, 1.8f, .9f), 10); m.Tube(Bronze, [new(s * .38f, 1.60f, e * .07f), new(s * .31f, 1.68f, e * .13f), new(s * .22f, 1.71f, e * .15f)], t => .020f * (1.1f - t), new(.9f, 1.1f, .7f), 6); } } m.Stone(Bronze, new(0, 2.0f, 0), new(.10f, .12f, .10f), 0, .05f, new(1.5f, 1.2f, .7f), 16);
        // Shells at the foot, and weed that hangs from it.
        for (int i = 0; i < 90; i++) { float a = Dice(i + 3900) * Tau, y = .03f + .75f * Pow(Dice(i + 3960), 3.2f); float r = Radius(y); fine.Stone(Shell, new(Cos(a) * (r + .012f), y, Sin(a) * (r + .012f)), new Vector3(.030f, .022f, .030f) * (.6f + .8f * Dice(i + 4100)), a, .2f, new Vector3(1.0f, .95f, .82f) * (.6f + .5f * Dice(i + 4200)), 7); }
        for (int i = 0; i < 26; i++) { float a = Dice(i + 4300) * Tau, w = .02f + .03f * Dice(i + 4340), l = .10f + .22f * Dice(i + 4380); m.Sheet(Weed, (u, v) => { float b = a + (u - .5f) * w * (1.2f - v) + .03f * Sin(v * 6 + i), r = Radius(.10f) + .02f + .02f * Sin(v * 5); return new(Cos(b) * r, .12f - l * v * .6f, Sin(b) * r); }, 2, 6, new(Cos(a), 0, Sin(a)), (u, v) => new(u * .1f, v * l)); }
    }
}
