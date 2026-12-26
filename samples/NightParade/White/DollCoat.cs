using System.Numerics;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.White;

/// <summary>
/// The coat of a doll that one sees from near: cloth that is wrapped round a bag of bran, one side over the other, held by a sash that somebody has tied. The pleats come out from under the sash and open toward the hem,
/// the sleeves are bags that hang from the arms, and the bow sits behind. Everything is laid on one body, so that collar, sash and seams follow it. It sits at zero and looks along Z, as <see cref="Doll"/>.
/// </summary>
internal static class DollCoat
{
    private const float Low = .114f, High = .157f, Top = .236f;
    private static readonly (float Y, float R, float Deep)[] Form = [(0, .092f, .92f), (.010f, .103f, .90f), (.035f, .099f, .86f), (.075f, .077f, .82f), (.112f, .060f, .84f), (.135f, .057f, .86f), (.160f, .060f, .82f), (.190f, .061f, .74f), (.212f, .052f, .70f), (.227f, .032f, .80f), (.236f, .020f, .95f)];
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private static (float R, float Deep) Round(float y)
    {
        int i = 0; while (i < Form.Length - 2 && y > Form[i + 1].Y) i++; var (a, b) = (Form[i], Form[i + 1]); float t = Math.Clamp((y - a.Y) / (b.Y - a.Y), 0, 1), s = .5f * t + .5f * Ease(t); return (float.Lerp(a.R, b.R, s), float.Lerp(a.Deep, b.Deep, s));
    }
    /// <summary>A fold of cloth: a round back and a narrow valley.</summary>
    private static float Pleat(float x) => Pow(Abs(Sin(x)), .55f);
    private static float Bump(float x, float middle, float wide) { x = (x - middle) / wide; return Exp(-x * x); }

    /// <summary>How far the cloth stands off the bag at an angle, 0 in front, and a height.</summary>
    private static float Lies(float a, float y, int k)
    {
        float f = k * 1.7f, below = Ease((Low + .004f - y) / .07f), above = Ease((y - High) / .012f) * Ease((.212f - y) / .03f), hem = Ease((.05f - y) / .05f);
        // Gathered under the sash, wide at the hem, and never twice the same.
        float down = (.0045f * Bump(y, Low - .004f, .022f) * Pleat(a * 9 + f + 1.2f * Sin(a * 2 + f)) + .0135f * below * (.45f + .55f * hem) * Pleat(a * 4.5f + f + .9f * Sin(a * 2 + f) + 5 * (Low - y))) * (.35f + .65f * Ease((Abs(IEEERemainder(a, Tau)) - .25f) / .7f));
        // Above it the cloth has been pulled up a little and hangs over.
        float up = above * (.0050f * Bump(y, High + .008f, .010f) + .0028f * Pleat(a * 6 + f + 30 * (y - High)));
        // One side lies over the other, from the collar slantwise down to the hem.
        float edge = .10f + 2.6f * (.150f - y) * (y < .150f ? 1 : 2.2f), side = IEEERemainder(a - edge, Tau); return down + up + (side is < 0 and > -1.4f ? .0036f * Ease(-side / .045f) * (1 - Ease((-side - .9f) / .5f)) : 0);
    }
    private static Vector3 Skin(float a, float y, int k, float off = 0) { var (r, deep) = Round(y); r += Lies(a, y, k) + off; return new(Sin(a) * r, y, Cos(a) * r * deep); }

    /// <param name="fine">How finely it is cut: 2 for one that sits in the hand, 1 for one that goes by.</param>
    public static void Make(Maker m, int k, Vector3 coat, Vector3 sash, float age, Look cloth, Func<Vector3, float, float, bool, Vector3> worn, int fine = 1)
    {
        int cut = k % 4; var pale = Vector3.Lerp(new Vector3(.90f, .86f, .78f), new(.52f, .50f, .44f), age); var lining = Vector3.Lerp(coat * .45f, new Vector3(.30f, .05f, .04f), .35f);
        // Cotton from the valley: small flowers, stripes, or bars. The colour is weaker where it was folded.
        Vector3 Print(float u, float y)
        {
            float on = 0, lines = fine > 1 ? 13 : 8; if (cut == 0) { float x = u * (fine > 1 ? 26 : 12), z = y * (fine > 1 ? 62 : 25); int j = (int)Floor(z); x += j % 2 * .5f; float dx = x - Floor(x) - .5f, dz = z - j - .5f, far = Sqrt(dx * dx + dz * dz), petals = .27f + .07f * Cos(5 * Atan2(dz, dx) + j); on = far < .075f ? .2f : far < petals ? .95f : 0; }
            else if (cut == 1) on = Pow(Max(0, Cos(u * Tau * lines)), fine > 1 ? 14 : 5) * .8f + Pow(Max(0, Cos(u * Tau * lines + .7f)), 40) * (fine > 1 ? .6f : 0); else if (cut == 2) on = Pow(Max(0, Cos(y * (fine > 1 ? 190 : 125))), fine > 1 ? 12 : 4) * .7f * (.4f + .6f * Max(0, Sign(Sin(u * Tau * 9 + Floor(y * 30) * 1.9f)))); return Vector3.Lerp(coat, Vector3.Lerp(coat, pale, .82f), on);
        }
        int round = fine > 1 ? 102 : 50, rows = fine > 1 ? 39 : 17; float Up(float v) => v < .12f ? v / .12f * .012f : .012f + (v - .12f) / .88f * (Top - .012f);
        m.Sheet(cloth, (u, v) => Skin(u * Tau + PI, Up(v), k), round, rows, Vector3.UnitY, (u, v) => new(u * .55f, v * .26f), (u, v) =>
        {
            float a = u * Tau + PI, y = Up(v), deep = Lies(a, y, k), edge = Abs(IEEERemainder(a - .10f - 2.6f * (.150f - y), Tau)); var c = y < .010f ? lining : Print(u, y); c *= .46f + .54f * Math.Clamp(deep / .0085f + (y > High ? .45f : 0), 0, 1); if (y < High && edge < .022f) c *= .55f;
            // Between the collars one sees what is worn below.
            if (y > .160f) { float open = PI - (PI + .16f) * Pow(Min(1, .30f + .70f * Pow(Max(0, .2345f - y) / .076f, .8f)), .85f), inside = Ease((open - Abs(IEEERemainder(a, Tau))) / .10f); c = Vector3.Lerp(c, pale * (.62f + .25f * Ease((y - .16f) / .06f)), inside); } return new(worn(c, u, y, y is > .20f or (> .04f and < .10f)), 1);
        }, (u, v, n) => { float a = u * Tau + PI; return Vector3.Dot(n, new(Sin(a), .2f, Cos(a))) < 0 ? -n : n; });

        // The sash: one band wound twice, with creases where it is pulled to the knot.
        float Wound(float a, float t) => .0046f + .0016f * Pleat(t * 7.5f + .5f * Sin(a * 2 + k)) + .0020f * Ease((.5f - Abs(t - .5f)) / .12f) + .0030f * Bump(Abs(IEEERemainder(a, Tau)), PI, .5f);
        Vector3 Band(float a, float t) { float y = Low - .001f + (High - Low + .002f) * t + .0030f * Sin(a + k); var (r, deep) = Round(y); r = Max(r, .0565f) + (t is <= 0 or >= 1 ? -.002f : Wound(a, t)); return new(Sin(a) * r, y, Cos(a) * r * deep); }
        m.Sheet(cloth, (u, v) => Band(u * Tau, v), fine > 1 ? 72 : 30, fine > 1 ? 21 : 9, Vector3.UnitY, (u, v) => new(u * .36f, v * .045f), (u, v) => new(worn(sash * (.70f + .30f * Pleat(v * 7.5f + .5f * Sin(u * Tau * 2 + k))) * (v is > .46f and < .54f ? .7f : 1), u, Low + v * .04f, false), 1), (u, v, n) => Vector3.Dot(n, new(Sin(u * Tau), 0, Cos(u * Tau))) < 0 ? -n : n);
        // A thin cord over it, tied in front.
        m.Tube(Looks.Hemp, [.. Enumerable.Range(0, 25).Select(i => { var p = Band(i * Tau / 24, .5f); return p + Vector3.Normalize(new(p.X, 0, p.Z)) * .0012f; })], _ => .0014f, worn(pale, .3f, .13f, false), 5, null, 0, false); var knot = Band(.02f, .5f) + new Vector3(0, 0, .0025f); m.Stone(Looks.Hemp, knot, new(.0050f, .0044f, .0034f), 0, .1f, worn(pale, .3f, .13f, false), 8);

        Bow(m, k, sash, cloth, worn, fine); Collar(m, k, coat, pale, cloth, worn, fine); foreach (int s in (int[])[-1, 1]) Sleeve(m, k, s, Print, lining, cloth, worn, fine);
    }

    /// <summary>A ribbon along a line, with its width across and a roll at both edges.</summary>
    private static void Ribbon(Maker m, Look cloth, Func<float, Vector3> along, Func<float, Vector3> across, Func<float, float> wide, Func<float, float, Vector3> tone, int steps, float creases)
    {
        Vector3 At(float u, float v)
        {
            float x = u - .5f; var c = along(v); var way = Vector3.Normalize(along(Min(1, v + .01f)) - along(Max(0, v - .01f))); var side = Vector3.Normalize(across(v)); var out_ = Vector3.Normalize(Vector3.Cross(way, side)); return c + side * (x * wide(v)) + out_ * (.0011f * Sin(u * creases) * Min(1, wide(v) / .02f) - .0022f * x * x * 4);
        }
        m.Sheet(cloth, At, 6, steps, Vector3.UnitZ, (u, v) => new(u * .03f, v * .10f), (u, v) => new(tone(u, v), 1));
    }

    /// <summary>The bow behind: two loops of one ribbon, a knot, and two ends that have been cut with scissors that were too large.</summary>
    private static void Bow(Maker m, int k, Vector3 sash, Look cloth, Func<Vector3, float, float, bool, Vector3> worn, int fine)
    {
        float lean = .22f * (Maker.Dice(k, 5210) - .5f), droop = .010f + .012f * Maker.Dice(k, 5211); var at = new Vector3(0, .138f, -Round(.136f).R * .86f - .0095f); Vector3 Turn(Vector3 p) => at + Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, lean));
        Vector3 Tone(float u, float v, float dark) => worn(sash * (.72f + .28f * Pleat(u * 6.5f)) * dark, u + v * .3f, .13f, false); int steps = fine > 1 ? 33 : 12;
        foreach (int s in (int[])[-1, 1])
        {
            float grow = s > 0 ? 1 : .88f; int l = s;
            // Out from the knot, round, and back again below. The ribbon stands on its edge and opens toward the end.
            Ribbon(m, cloth, v => { float a = v * Tau, out_ = .5f - .5f * Cos(a); return Turn(new(l * grow * .052f * Pow(out_, .8f), -droop * out_ * out_ + .002f, -.004f - .0135f * Sin(a) * (.35f + .65f * out_))); }, v => new(l * -.30f * Sin(v * Tau), 1, .10f), v => .012f + .021f * grow * Pow(Sin(v * PI), .7f), (u, v) => Tone(u, v, v is > .28f and < .72f ? 1 : .80f), steps * 2, 13);
            float end = s > 0 ? .088f : .074f; Ribbon(m, cloth, v => Turn(new(l * (.004f + .020f * v + .004f * Sin(v * 5)), -.006f - end * v, -.006f - .020f * Sin(Min(1, v * 1.4f) * PI * .5f) - .006f * Sin(v * 7 + k))), v => new(1, l * -.25f, .25f * Sin(v * 4 + k)), v => .012f + .013f * Ease(v * 2.2f), (u, v) => Tone(u, v, v > .97f ? .7f : 1), steps, 12);
        }
        // The knot, wrapped once more from above.
        m.Sheet(cloth, (u, v) => { float a = u * Tau, t = v * 2 - 1, r = .0098f * (1 - .20f * t * t) + .0010f * Pleat(a * 2 + v * 3); return Turn(new(t * .0088f, r * 1.15f * Sin(a), -.010f - r * .85f * Cos(a))); }, 14, 5, -Vector3.UnitZ, (u, v) => new(u * .05f, v * .02f), (u, v) => new(Tone(v, u, .92f), 1), (u, v, n) => Vector3.Dot(n, new(0, Sin(u * Tau), -Cos(u * Tau))) < 0 ? -n : n);
    }

    /// <summary>The white under-collar and the collar of the coat, from the nape round to the sash, the left side over the right.</summary>
    private static void Collar(Maker m, int k, Vector3 coat, Vector3 pale, Look cloth, Func<Vector3, float, float, bool, Vector3> worn, int fine)
    {
        for (int layer = 0; layer < 2; layer++) foreach (int s in (int[])[1, -1])
        {
            int l = s, inner = layer; float off = .0026f + .0022f * (1 - layer) + (s < 0 ? .0024f : 0), wide = layer == 0 ? .0145f : .0105f;
            Vector3 Path(float v) { float a = l * float.Lerp(PI, -.16f, Pow(v, .85f)), y = .2345f - .0035f * Sin(v * PI) - .076f * Pow(Max(0, v - .30f) / .70f, 1.25f) + inner * .0052f * (1 - .3f * v); var p = Skin(a, y, k, off); if (v < .34f) p += new Vector3(0, .0035f * (1 - v / .34f), 0); return p; }
            Vector3 Out(float v) { var p = Path(v); return Vector3.Normalize(new(p.X, .5f * (1 - v) * .06f, p.Z)); }
            m.Sheet(cloth, (u, v) => { var c = Path(v); var way = Vector3.Normalize(Path(Min(1, v + .012f)) - Path(Max(0, v - .012f))); var out_ = Out(v); var side = Vector3.Normalize(Vector3.Cross(out_, way)); float x = u * 2 - 1; return c + side * (x * wide * .5f) + out_ * (.0030f * Sqrt(Max(0, 1 - x * x)) - .0010f); }, fine > 1 ? 5 : 3, fine > 1 ? 42 : 15, Vector3.UnitZ, (u, v) => new(u * .02f, v * .16f), (u, v) => new(worn((inner == 0 ? coat * .80f : pale) * (u is < .1f or > .9f ? .72f : 1), u * .1f + v * .4f, .2f, false), 1), (u, v, n) => Vector3.Dot(n, Out(v)) < 0 ? -n : n);
        }
    }

    /// <summary>An arm in a sleeve: a bag open at the end and closed below, which hangs from the arm by its own weight and has a pale lining.</summary>
    private static void Sleeve(Maker m, int k, int s, Func<float, float, Vector3> print, Vector3 lining, Look cloth, Func<Vector3, float, float, bool, Vector3> worn, int fine)
    {
        float lift = .010f * (Maker.Dice(k * 2 + s, 5230) - .5f); Vector3 Arm(float v) => new(s * (.040f + .078f * v), .205f - .034f * v - .020f * v * v + lift * v, .004f + .024f * v * v);
        // Around a cross section: the arm above, the pocket below.
        Vector3 At(float u, float v, float thin)
        {
            float a = u * Tau, hang = .010f + .050f * Ease(v * 1.25f), up = Cos(a), side = Sin(a); float y = up > 0 ? up * .0135f : up * hang, z = side * float.Lerp(.0165f, .0125f, v) * (up > 0 ? 1 : 1 - .55f * up * up); float f = Max(0, -up); z += .0042f * f * Sin(v * 11 + k + up * 3) * Ease(v * 3); y += .0022f * f * Sin(v * 17 + k * 2);
            return Arm(v) + new Vector3(s * f * -.010f * (1 - v), y * thin, z * thin);
        }
        int round = fine > 1 ? 33 : 14, rows = fine > 1 ? 27 : 10;
        m.Sheet(cloth, (u, v) => At(u, v, 1), round, rows, new(0, 0, 1), (u, v) => new(u * .15f, v * .09f), (u, v) => { float fold = .5f + .5f * Sin(v * 11 + k + Cos(u * Tau) * 3); return new(worn((v > .955f ? lining * 1.2f : print(u * .28f + .1f, v * .085f)) * (.74f + .26f * fold), s * .2f + u * .3f, .2f - v * .05f, false), 1); }, (u, v, n) => Vector3.Dot(n, new(0, Cos(u * Tau), Sin(u * Tau))) < 0 ? -n : n);
        // One looks into it, and there is a stump of cloth and nothing else.
        m.Sheet(cloth, (u, v) => At(u, 1 - .30f * v, .95f - .25f * v), round, 3, new(-s, 0, 0), (u, v) => new(u * .15f, v * .03f), (u, v) => new(lining * (1 - .85f * v), 1), (u, v, n) => Vector3.Dot(n, new(0, Cos(u * Tau), Sin(u * Tau))) > 0 ? -n : n);
        m.Sheet(cloth, (u, v) => { float a = u * Tau, t = v * PI / 2; return Arm(.93f + .13f * Sin(t)) + new Vector3(0, Cos(a) * .0092f * Cos(t), Sin(a) * .0092f * Cos(t)); }, 10, 5, new(s, 0, 0), (u, v) => new(u * .05f, v * .02f), (_, _) => new(worn(new Vector3(.86f, .80f, .70f), .4f, .2f, false), 1), (u, v, n) => Vector3.Dot(n, new(s * Sin(v * PI / 2), Cos(u * Tau) * Cos(v * PI / 2), Sin(u * Tau) * Cos(v * PI / 2))) < 0 ? -n : n);
    }
}
