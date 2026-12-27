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

    /// <summary>Cloth that many autumns of rain have gone through: dark at the hem, green where the water stays.</summary>
    private static readonly Look Sodden = new("canvas", new Wear(.85f, .25f, .55f) { Both = true });
    private static readonly Vector3 Moss = new(.115f, .165f, .040f);
    private static float Rough(float x, float y, int k) { float f = x - Floor(x), g = y - Floor(y); int i = (int)Floor(x), j = (int)Floor(y); float At(int a, int b) => Dice(Math.Abs(a * 57 + b * 131 + k * 17) % 9000 + 700); f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g); return float.Lerp(float.Lerp(At(i, j), At(i + 1, j), f), float.Lerp(At(i, j + 1), At(i + 1, j + 1), f), g); }
    /// <summary>What the rain has done to a colour at a place: it ran down in streaks, and moss came where it stood.</summary>
    private static Vector3 Rained(Vector3 c, float u, float y, float age, int k, bool lies)
    {
        float run = Pow(Rough(u * 23, y * 7, k), 2) * age; c = Vector3.Lerp(c, c * new Vector3(.36f, .37f, .34f), Math.Clamp(run * 1.5f, 0, .85f)); c = Vector3.Lerp(c, new Vector3(.62f, .62f, .56f), .30f * age * Pow(Rough(u * 31 + 7, y * 5, k + 3), 4));
        float green = Math.Clamp((Rough(u * 9, y * 26, k + 5) + (lies ? .30f : -.12f) - 1.25f + age * .85f) * 3.2f, 0, .92f); return Vector3.Lerp(c, Moss * (.75f + .6f * Rough(u * 40, y * 90, k)), green);
    }
    /// <summary>Small cushions of moss, where a shoulder or a lap holds the water.</summary>
    private static void Cushions(Maker m, int k, float age, bool head)
    {
        int n = (int)((age - .58f) * 13); for (int i = 0; i < n; i++)
        {
            float a = Tau * Dice(k * 9 + i + 40), size = .009f + .013f * Dice(k * 9 + i + 90); var at = head ? new Vector3(Sin(a) * .024f, Neck + .036f + .047f, Cos(a) * .024f - .008f) : i % 3 == 0 ? new((Dice(k + i * 7) - .5f) * .10f, .088f, .062f) : new((i % 2 * 2 - 1) * (.040f + .05f * Dice(k + i * 5)), .203f, .012f * (Dice(k + i * 3) - .5f));
            m.Turned(Sodden, at - new Vector3(0, .004f, 0), [new(size, 0), new(size * .92f, size * .30f), new(size * .55f, size * .56f), new(0, size * .64f)], Moss * (.9f + .8f * Dice(k + i * 11)), 7);
        }
    }

    /// <param name="age">How long it has sat in the rain, from 0 to 1.</param>
    /// <param name="fresh">Whether somebody has brought it a new coat, which lies over the old one.</param>
    /// <param name="fine">0 for the many on a bridge, 1 for one that goes by, 2 for one that sits in the hand.</param>
    public static void Make(Maker m, int k, float age, bool fresh, bool head = true, int fine = 0)
    {
        var grey = new Vector3(.34f, .36f, .37f); Vector3 Old(Vector3 c, float a) => Vector3.Lerp(c, grey * (.8f + .4f * Dice(k + 9)), a * .90f); var coat = Dye(k * 5 + 2); var under = Old(coat, age); if (fresh) coat = Dye(k * 3 + 1); else coat = under; var sash = fresh ? Dye(k * 7 + 4) : Old(Dye(k * 7 + 4), age); int cut = k % 4;
        if (fine > 0) { float old = fresh ? age * .3f : age; DollCoat.Make(m, k, coat, sash, old, old > .45f ? Sodden : Looks.Hemp, (c, u, y, lies) => Rained(c, u, y, old, k, lies), fine); }
        else Pattern(m, k, coat, under, sash, fresh ? 1.10f : 1, cut, fresh ? age * .3f : age); if (age > .58f && !fresh && fine == 0) Cushions(m, k, age, false); if (head) Head(m, k, age, fine: fine > 0);
    }
    /// <summary>Where a head was: the cloth that was tied round it, and the bran that comes out.</summary>
    public static void Stump(Maker m, float age)
    {
        var bran = new Vector3(.52f, .38f, .20f) * (1 - .35f * age); var cloth = new Vector3(.50f, .47f, .39f); m.Turned(Sodden, new(0, .226f, .002f), [new(.021f, 0), new(.013f, .009f), new(.015f, .014f), new(.027f, .025f), new(.029f, .032f), new(.021f, .028f)], cloth, 11);
        m.Turned(Looks.Hemp, new(0, .250f, .002f), [new(.021f, 0), new(.012f, .006f), new(0, .008f)], bran, 9); m.Turned(Looks.Hemp, new(.022f, .094f, .060f), [new(.034f, -.012f), new(.026f, .002f), new(.012f, .009f), new(0, .011f)], bran * 1.1f, 11); m.Turned(Looks.Hemp, new(-.018f, .092f, .072f), [new(.018f, -.010f), new(.010f, .003f), new(0, .005f)], bran, 8);
    }

    private static void Pattern(Maker m, int k, Vector3 coat, Vector3 under, Vector3 sash, float wide, int cut, float age)
    {
        var cloth = age > .45f ? Sodden : Looks.Hemp;
        (float Y, float R)[] form = [(0, .098f), (.012f, .104f), (.05f, .088f), (.105f, .060f), (.118f, .058f), (.152f, .057f), (.165f, .060f), (.205f, .058f), (.228f, .034f), (.236f, .020f)]; int rows = form.Length - 1;
        Vector3 At(float u, float v) { var (y, r) = form[(int)(v * rows + .5f)]; float a = u * Tau, fold = y < .1f ? 1 + .045f * Sin(a * 7 + k) * (1 - y * 9) : 1; r *= fold * (y < .11f || y > .155f ? wide : 1); return new(Sin(a) * r, y, Cos(a) * r * (y < .02f ? .95f : .80f)); }
        Vector3 Print(float u, float y) { float on = cut switch { 0 => Pow(Max(0, Sin(u * Tau * 6) * Sin(y * 95)), 3), 1 => Abs(Sin(u * Tau * 4.5f)) > .93f ? .7f : 0, 2 => Abs(Sin(y * 60)) > .95f ? .6f : 0, _ => 0 }; return Vector3.Lerp(coat, Vector3.Lerp(coat, new(.90f, .86f, .78f), .8f), on); }
        m.Sheet(cloth, At, 24, rows, Vector3.UnitY, (u, v) => new(u * .5f, v * .26f), (u, v) => { float y = form[(int)(v * rows + .5f)].Y; return new(Rained(y < .011f ? under * .8f : y is > .11f and < .16f ? sash : Print(u, y), u, y, age, k, y is > .20f or (> .04f and < .10f)), 1); }, (u, _, _) => Vector3.Normalize(new Vector3(Sin(u * Tau), .18f, Cos(u * Tau))));
        // The collar, one side over the other, and the knot of the sash behind.
        foreach (int s in (int[])[-1, 1]) { int l = s; m.Sheet(Looks.Hemp, (u, v) => { float y = .231f - .072f * v, x = l * (.026f - .036f * v) + l * (u - .5f) * .013f, r = float.Lerp(.030f, .058f, Math.Clamp((.234f - y) / .030f, 0, 1)) * wide; return new(x, y, .80f * Sqrt(Max(0, r * r - x * x)) + (l > 0 ? .0045f : .003f)); }, 2, 6, Vector3.UnitZ, (u, v) => new(u * .02f, v * .08f), (u, v) => new(Rained(Vector3.Lerp(under, new(.88f, .84f, .76f), .7f * (1 - .5f * age)), l * .1f + u * .1f, .23f - v * .07f, age, k, false), 1)); m.Sheet(Looks.Hemp, (u, v) => new(s * (.004f + .036f * u), .137f + (v - .5f) * .030f * (.4f + u) - .008f * u, -.049f - .014f * Sin(u * PI)), 3, 2, -Vector3.UnitZ, (u, v) => new(u * .04f, v * .03f), (_, _) => new(sash * 1.1f, 1)); }
        foreach (int s in (int[])[-1, 1]) for (int side = -1; side <= 1; side += 2) { int f = side; m.Sheet(cloth, (u, v) => new(s * (.040f + .082f * wide * u), .212f - .030f * u - v * (.072f + .022f * u), f * (.004f + .010f * Sin(PI * v)) + .012f * u + .010f), 4, 3, new(0, 0, side), (u, v) => new(u * .08f, v * .09f), (u, v) => new(Rained(u > .9f ? under * .85f : Print(u * .2f + .3f, .2f - v * .09f), s * .2f + u * .4f, .21f - v * .09f, age, k + f, v < .2f), 1)); }
    }

    public const float Neck = .236f;
    public static void Head(Maker m, int k, float age, bool face = false, bool fine = false)
    {
        var cloth = age > .45f ? Sodden : Looks.Hemp;
        var c = new Vector3(0, Neck + .036f, .002f); float r = .044f + .003f * Dice(k + 2); var skin = Vector3.Lerp(new(.98f, .93f, .84f), new(.55f, .52f, .44f), age * .9f); var hair = Vector3.Lerp(new(.030f, .026f, .024f), new(.16f, .15f, .13f), age);
        Vector3 On(float a, float b, float q) => c + new Vector3(Sin(a) * Sin(b) * q * .96f, Cos(b) * q * 1.06f, Cos(a) * Sin(b) * q); m.Sheet(cloth, (u, v) => On(u * Tau, v * PI, r), fine ? 26 : 22, fine ? 14 : 12, Vector3.UnitY, (u, v) => new(u * .2f, v * .12f), (u, v) => new(Skin(u * Tau, v * PI), 1), (u, v, _) => new(Sin(u * Tau) * Sin(v * PI), Cos(v * PI), Cos(u * Tau) * Sin(v * PI)));
        // The black of the hair ran down with the rain.
        Vector3 Skin(float a, float b) { float v = b / PI, u = a / Tau; u -= Floor(u); var tone = skin * (v > .86f ? .6f : 1); tone = Vector3.Lerp(tone, hair * 1.6f, Math.Clamp(age * 1.25f * Pow(Rough(u * 26, v * 2, k + 60), 2.4f) * Exp(-Max(0, v - .38f) * 3.2f), 0, .8f)); tone *= 1 - .42f * age * Pow(Rough(u * 7, v * 8, k + 80), 2); return Vector3.Lerp(tone, Moss, Math.Clamp((Rough(u * 8, v * 9, k + 33) - 1.42f + age * .72f) * 3, 0, .7f)); }
        if (face)
        {
            // Somebody once gave it a face, with a brush and in one go. That was before the rain.
            float Stroke(float a, float b, float x, float y, float wide, float bend) { float along = (a - x) / wide; return Abs(along) > 1 ? 0 : Exp(-Pow((b - y - bend * (1 - along * along)) / .030f, 2)) * (1 - .5f * along * along); }
            float Run(float a, float b, float x, float y, float thin, float down) => b < y ? 0 : Exp(-Pow((a - x - .03f * Sin((b - y) * 9 + x * 5)) / thin, 2)) * Exp(-(b - y) / down);
            float Ink(float a, float b) => Math.Clamp(.95f * Stroke(a, b, -.36f, 1.50f, .17f, .07f) + .55f * Stroke(a, b, .35f, 1.51f, .16f, .07f) + .75f * Run(a, b, -.40f, 1.55f, .042f, .55f) + .45f * Run(a, b, -.29f, 1.56f, .025f, .30f) + .85f * Run(a, b, .33f, 1.53f, .060f, .70f) + .40f * Run(a, b, .43f, 1.55f, .022f, .35f) + .5f * Stroke(a, b, .02f, 2.02f, .13f, .035f) + .35f * Run(a, b, .08f, 2.04f, .03f, .25f), 0, .92f);
            (float A, float B) Of(float u, float v) => ((u - .5f) * 1.7f, 1.10f + v * 1.35f); m.Sheet(cloth, (u, v) => { var (a, b) = Of(u, v); return On(a, b, r + .0009f); }, 48, 40, Vector3.UnitZ, (u, v) => new(u * .06f, v * .06f), (u, v) => { var (a, b) = Of(u, v); return new(Vector3.Lerp(Skin(a, b), new(.030f, .028f, .034f), Ink(a, b)), 1); }, (u, v, _) => { var (a, b) = Of(u, v); return new(Sin(a) * Sin(b), Cos(b), Cos(a) * Sin(b)); });
        }
        // Hair of black thread, cut straight over the place where the eyes would be. Some have it to the shoulder.
        bool long_ = k % 3 == 0; float Down(float a) => float.Lerp(1.18f, long_ ? 2.35f : 1.95f, .5f - .5f * Cos(Math.Clamp((Abs(IEEERemainder(a, Tau)) - .75f) / .5f, 0, 1) * PI));
        // From near one sees the threads: they lie from a seam on the crown outward, and end uneven where the scissors went round.
        if (fine)
        {
            float Lock(float a) => .5f + .5f * Sin(a * 23 + 2.2f * Sin(a * 5 + k)); Vector3 Thread(float u, float v) { float a = u * Tau, end = Down(a) + .035f * Rough(u * 40, 1, k + 11); float at = v < .8f ? v / .8f : 1; return On(a, at * end, v < .8f ? r + .0062f + .0022f * Lock(a) * Min(1, at * 3) + .0014f * at : r + .002f); }
            m.Sheet(cloth, Thread, 69, 7, Vector3.UnitY, (u, v) => new(u * .5f, v * .1f), (u, v) => { float a = u * Tau; var tone = hair * (.55f + .75f * Lock(a)) * (.75f + .5f * Dice((int)(u * 92) + k)); return new(Vector3.Lerp(tone, Moss, Math.Clamp((Rough(u * 11, v * 5, k + 21) - 1.35f + age * .6f) * 3, 0, .7f) * (1 - v * .7f)) * (v > .93f ? .5f : 1), 1); }, (u, v, n) => { float a = u * Tau, b = v * Down(a); return Vector3.Dot(n, new(Sin(a) * Sin(b), Cos(b), Cos(a) * Sin(b))) < 0 ? -n : n; });
        }
        else m.Sheet(cloth, (u, v) => { float a = u * Tau; return On(a, v * Down(a), r + .0055f + .0012f * Sin(a * 17)); }, 26, 6, Vector3.UnitY, (u, v) => new(u * .3f, v * .1f), (u, v) => new(Vector3.Lerp(hair * (.7f + .6f * Dice((int)(u * 26) + k)), Moss, Math.Clamp((Rough(u * 11, v * 5, k + 21) - 1.22f + age * .75f) * 3, 0, .9f) * (1 - v * .7f)), 1), (u, v, _) => { float a = u * Tau, b = v * Down(a); return new(Sin(a) * Sin(b), Cos(b), Cos(a) * Sin(b)); });
        if (k % 5 == 1) m.Turned(Looks.Hemp, c + new Vector3(0, r * 1.02f, -.006f), [new(.010f, 0), new(.017f, .010f), new(.010f, .022f), new(0, .024f)], hair, 8); if (age > .7f) Cushions(m, k, age, true);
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
