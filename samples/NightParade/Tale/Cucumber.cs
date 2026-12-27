using System.Numerics;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Tale;

/// <summary>A cucumber as it grew: dark at the stem and pale at the tip, with stripes, small warts and the dry flower still on it. Its length lies along Z.</summary>
internal static class Cucumber
{
    private static readonly Look Rind = new("ash", default) { Plain = new(new(1, 1, 1, 1), 0, .42f, default) }, Flesh = new("ash", default) { Plain = new(new(1, 1, 1, 1), 0, .30f, default) };
    private static readonly Vector3 Dark = new(.022f, .072f, .016f), Light = new(.16f, .27f, .07f), Tip = new(.36f, .42f, .17f);

    /// <param name="eaten">What is missing at the tip, as a share of the length. Two rows of small teeth were there.</param>
    public static void Grow(Maker m, float l, int seed, float eaten = 0)
    {
        float bend = (.05f + .10f * Maker.Dice(seed, 721)) * l, end = 1 - eaten; float Thick(float t) => .0165f * Pow(Sin(PI * Math.Clamp(t * .94f + .03f, .02f, .98f)), .36f) * (.88f + .20f * t);
        Vector3 Middle(float t) => new(bend * Sin(t * PI), 0, (t - .5f) * l);
        (Vector3 P, Vector3 N) On(float t, float a) { var n = new Vector3(Cos(a), Sin(a), 0); return (Middle(t) + n * Thick(t) * (1 + .045f * Cos(a * 5 + seed) + .03f * Sin(t * 21 + a * 2 + seed)), n); }
        Vector3 Tone(float t, float a) { float stripe = Math.Clamp(.5f + .9f * Cos(a * 10 + seed + .5f * Sin(t * 13)), 0, 1) * Math.Clamp((t - .25f) * 1.6f, 0, 1); return Vector3.Lerp(Vector3.Lerp(Dark, Light, stripe * .8f), Tip, Pow(Math.Clamp((t - .70f) / .30f, 0, 1), 1.6f)) * (.85f + .3f * Maker.Wave(t * 14, a * 2, 722)); }
        m.Sheet(Rind, (u, v) => On(u * end, v * Tau).P, 16, 10, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Tone(u * end, v * Tau), 1), (u, v, n) => Vector3.Dot(n, On(u * end, v * Tau).N) < 0 ? -n : n);
        for (int i = 0; i < 12; i++) { float t = .06f + .86f * Maker.Dice(i + seed * 100, 723); if (t > end - .01f) continue; float a = (i % 5 + .5f * (i % 2)) * Tau / 5 + .3f * Maker.Dice(i + seed * 100, 724); var (p, n) = On(t, a); m.Stalk(Rind, p - n * .0008f, p + n * (.0024f + .0014f * Maker.Dice(i, 725)), .0022f, Tone(t, a) * 1.5f + new Vector3(.03f, .035f, .02f)); }
        // The stem was cut with a knife. At the other end the flower has dried, or something has eaten.
        m.Tube(Rind, [Middle(.004f), Middle(0) + new Vector3(.001f, .001f, -.012f)], _ => .0036f, new(.10f, .15f, .05f), 8, null, 0, true);
        if (eaten <= 0) { for (int i = 0; i < 7; i++) { float a = i * Tau / 7; var p = Middle(1) - new Vector3(0, 0, .001f); m.Stalk(Rind, p, p + new Vector3(Cos(a) * .005f, Sin(a) * .005f, .008f + .003f * Maker.Dice(i + seed, 726)), .0011f, new(.20f, .11f, .04f), new(0, .001f, 0)); } return; }
        float Bite(float a, float v) => (.55f * Sin(a + seed) + .22f * Abs(Sin(a * 4 + seed))) * .010f * v;
        m.Sheet(Flesh, (u, v) => { float a = v * Tau; var (p, _) = On(end, a); var q = Vector3.Lerp(Middle(end), p, u * .995f); return q + new Vector3(0, 0, Bite(a, u) - .005f * (1 - u) - .002f * Sin(u * 17 + a * 3)); }, 12, 30, Vector3.UnitZ, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(new(.48f, .55f, .30f), new(.24f, .36f, .11f), Pow(u, 6)) * (u < .5f && Sin(v * Tau * 9) > .55f ? .72f : 1), 1), (u, v, n) => n.Z < 0 ? -n : n);
    }
}
