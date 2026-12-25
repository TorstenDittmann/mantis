using System.Numerics;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.White;

/// <summary>A doll as long as a forearm: a bag of cloth filled with bran, a coat, and a round head without a face, because nobody knew what to give it. It sits at zero and looks along Z.</summary>
internal static class Doll
{
    private static float Dice(int k) => Maker.Dice(k, 1380);
    // The dyes of the valley. Persimmon and dark green are not among them, and nobody here says why.
    private static readonly Vector3[] Dyes = [new(.40f, .030f, .085f), new(.16f, .24f, .42f), new(.80f, .66f, .30f), new(.60f, .34f, .48f), new(.34f, .46f, .58f), new(.86f, .80f, .72f), new(.44f, .16f, .30f), new(.66f, .46f, .50f)];
    public static Vector3 Dye(int k) => Dyes[k % Dyes.Length];

    /// <param name="age">How long it has sat in the rain, from 0 to 1.</param>
    /// <param name="fresh">Whether somebody has brought it a new coat, which lies over the old one.</param>
    public static void Make(Maker m, int k, float age, bool fresh, bool head = true)
    {
        var grey = new Vector3(.34f, .36f, .37f); Vector3 Old(Vector3 c, float a) => Vector3.Lerp(c, grey * (.8f + .4f * Dice(k + 9)), a * .90f); var coat = Dye(k * 5 + 2); var under = Old(coat, age); if (fresh) coat = Dye(k * 3 + 1); else coat = under; var sash = fresh ? Dye(k * 7 + 4) : Old(Dye(k * 7 + 4), age); int cut = k % 4;
        Pattern(m, k, coat, under, sash, fresh ? 1.10f : 1, cut); if (head) Head(m, k, age);
    }

    private static void Pattern(Maker m, int k, Vector3 coat, Vector3 under, Vector3 sash, float wide, int cut)
    {
        (float Y, float R)[] form = [(0, .098f), (.012f, .104f), (.05f, .088f), (.105f, .060f), (.118f, .058f), (.152f, .057f), (.165f, .060f), (.205f, .058f), (.228f, .034f), (.236f, .020f)]; int rows = form.Length - 1;
        Vector3 At(float u, float v) { var (y, r) = form[(int)(v * rows + .5f)]; float a = u * Tau, fold = y < .1f ? 1 + .045f * Sin(a * 7 + k) * (1 - y * 9) : 1; r *= fold * (y < .11f || y > .155f ? wide : 1); return new(Sin(a) * r, y, Cos(a) * r * (y < .02f ? .95f : .80f)); }
        Vector3 Print(float u, float y) { float on = cut switch { 0 => Pow(Max(0, Sin(u * Tau * 6) * Sin(y * 95)), 3), 1 => Abs(Sin(u * Tau * 4.5f)) > .93f ? .7f : 0, 2 => Abs(Sin(y * 60)) > .95f ? .6f : 0, _ => 0 }; return Vector3.Lerp(coat, Vector3.Lerp(coat, new(.90f, .86f, .78f), .8f), on); }
        m.Sheet(Looks.Hemp, At, 18, rows, Vector3.UnitY, (u, v) => new(u * .5f, v * .26f), (u, v) => { float y = form[(int)(v * rows + .5f)].Y; return new(y < .011f ? under * .8f : y is > .11f and < .16f ? sash : Print(u, y), 1); }, (u, _, _) => Vector3.Normalize(new Vector3(Sin(u * Tau), .18f, Cos(u * Tau))));
        // The collar, one side over the other, and the knot of the sash behind.
        foreach (int s in (int[])[-1, 1]) { int l = s; m.Sheet(Looks.Hemp, (u, v) => { float y = .231f - .072f * v, x = l * (.026f - .036f * v) + l * (u - .5f) * .013f, r = float.Lerp(.030f, .058f, Math.Clamp((.234f - y) / .030f, 0, 1)) * wide; return new(x, y, .80f * Sqrt(Max(0, r * r - x * x)) + (l > 0 ? .0045f : .003f)); }, 2, 6, Vector3.UnitZ, (u, v) => new(u * .02f, v * .08f), (_, _) => new(Vector3.Lerp(under, new(.88f, .84f, .76f), .7f), 1)); m.Sheet(Looks.Hemp, (u, v) => new(s * (.004f + .036f * u), .137f + (v - .5f) * .030f * (.4f + u) - .008f * u, -.049f - .014f * Sin(u * PI)), 3, 2, -Vector3.UnitZ, (u, v) => new(u * .04f, v * .03f), (_, _) => new(sash * 1.1f, 1)); }
        foreach (int s in (int[])[-1, 1]) for (int side = -1; side <= 1; side += 2) { int f = side; m.Sheet(Looks.Hemp, (u, v) => new(s * (.040f + .082f * wide * u), .212f - .030f * u - v * (.072f + .022f * u), f * (.004f + .010f * Sin(PI * v)) + .012f * u + .010f), 4, 3, new(0, 0, side), (u, v) => new(u * .08f, v * .09f), (u, v) => new(u > .9f ? under * .85f : Print(u * .2f + .3f, .2f - v * .09f), 1)); }
    }

    public const float Neck = .236f;
    public static void Head(Maker m, int k, float age)
    {
        var c = new Vector3(0, Neck + .036f, .002f); float r = .044f + .003f * Dice(k + 2); var skin = Vector3.Lerp(new(.98f, .93f, .84f), new(.55f, .52f, .44f), age * .9f); var hair = Vector3.Lerp(new(.030f, .026f, .024f), new(.16f, .15f, .13f), age);
        Vector3 On(float a, float b, float q) => c + new Vector3(Sin(a) * Sin(b) * q * .96f, Cos(b) * q * 1.06f, Cos(a) * Sin(b) * q); m.Sheet(Looks.Hemp, (u, v) => On(u * Tau, v * PI, r), 14, 9, Vector3.UnitY, (u, v) => new(u * .2f, v * .12f), (_, v) => new(skin * (v > .86f ? .6f : 1), 1), (u, v, _) => new(Sin(u * Tau) * Sin(v * PI), Cos(v * PI), Cos(u * Tau) * Sin(v * PI)));
        // Hair of black thread, cut straight over the place where the eyes would be. Some have it to the shoulder.
        bool long_ = k % 3 == 0; float Down(float a) => float.Lerp(1.18f, long_ ? 2.35f : 1.95f, .5f - .5f * Cos(Math.Clamp((Abs(IEEERemainder(a, Tau)) - .75f) / .5f, 0, 1) * PI)); m.Sheet(Looks.Hemp, (u, v) => { float a = u * Tau; return On(a, v * Down(a), r + .0055f + .0012f * Sin(a * 17)); }, 26, 6, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (u, v) => new(hair * (.7f + .6f * Dice((int)(u * 26) + k)), 1), (u, v, _) => { float a = u * Tau, b = v * Down(a); return new(Sin(a) * Sin(b), Cos(b), Cos(a) * Sin(b)); });
        if (k % 5 == 1) m.Turned(Looks.Hemp, c + new Vector3(0, r * 1.02f, -.006f), [new(.010f, 0), new(.017f, .010f), new(.010f, .022f), new(0, .024f)], hair, 8);
    }

    /// <summary>A small coat with wide sleeves, open in front, as large as somebody of two years. On a doll it is a tent, except on one.</summary>
    public static void Coat(Maker m)
    {
        var blue = new Vector3(.20f, .36f, .62f); var white = new Vector3(.92f, .90f, .84f); Vector3 Tone(float u, float y) => Vector3.Lerp(blue, white, Pow(Max(0, Sin(u * 38) * Sin(y * 84)), 6) * .9f); (float Y, float R)[] form = [(-.012f, .125f), (.03f, .112f), (.10f, .080f), (.17f, .074f), (.215f, .068f), (.236f, .040f), (.246f, .034f)]; int rows = form.Length - 1;
        foreach (int s in (int[])[1, -1]) m.Sheet(Looks.Hemp, (u, v) => { var (y, r) = form[(int)(v * rows + .5f)]; float a = .32f + u * (Tau - .64f); r += s * .002f; r *= 1 + .035f * Sin(a * 6) * (1 - v); return new(Sin(a) * r, y, Cos(a) * r * .84f); }, 24, rows, Vector3.UnitY, (u, v) => new(u * .5f, v * .26f), (u, v) => new(u is < .05f or > .95f || v < .1f || v > .9f ? white : Tone(u, v * .25f) * (s > 0 ? 1 : .6f), 1), (u, _, _) => { float a = .32f + u * (Tau - .64f); return Vector3.Normalize(new Vector3(Sin(a), .15f, Cos(a)) * s); });
        foreach (int s in (int[])[-1, 1]) for (int side = -1; side <= 1; side += 2) { int f = side; m.Sheet(Looks.Hemp, (u, v) => new(s * (.052f + .108f * u), .222f - .050f * u - v * (.090f + .030f * u), f * (.008f + .013f * Sin(PI * v)) + .016f * u + .010f), 7, 5, new(0, 0, side), (u, v) => new(u * .11f, v * .11f), (u, v) => new(u > .9f ? white : Tone(u * .3f, v * .1f), 1)); }
    }
    /// <summary>The same, folded as one folds something that is given away.</summary>
    public static void Folded(Maker m)
    {
        var blue = new Vector3(.20f, .36f, .62f); m.Box(Looks.Hemp, new(.200f, .018f, .150f), new Vector3(0, .009f, 0), blue * .9f, .007f); m.Box(Looks.Hemp, new(.194f, .016f, .146f), new Vector3(.001f, .026f, .001f), blue, .007f, .03f); m.Box(Looks.Hemp, new(.180f, .010f, .070f), new Vector3(.002f, .038f, -.032f), blue * 1.1f, .004f, .02f); m.Box(Looks.Hemp, new(.030f, .004f, .148f), new Vector3(.004f, .0445f, 0), new(.92f, .90f, .84f), .0015f);
    }
}
