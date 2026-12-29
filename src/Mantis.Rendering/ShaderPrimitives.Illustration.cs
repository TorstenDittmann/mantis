using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

public static partial class ShaderPrimitives
{
    /// <summary>Interpolate the cuts and brightnesses before sampling the ramp. Detail is clamped to [0,1].</summary>
    public static float ToneRamp(float x, float detail, Vector3 lowCuts, Vector4 low, Vector3 highCuts, Vector4 high, float width = 0)
    {
        Check(detail, width);
        float d = Math.Clamp(detail, 0, 1);
        return BandedDiffuse(x, Vector3.Lerp(lowCuts, highCuts, d), Vector4.Lerp(low, high, d), width);
    }

    /// <summary>Paper brightness from six cumulative ink amounts packed in two RGB samples, lightest first.</summary>
    public static float TonalHatching(float darkness, Vector3 lightInk, Vector3 darkInk)
    {
        Check(darkness, 0);
        CheckVector(lightInk);
        CheckVector(darkInk);
        float x = 6 * Math.Clamp(darkness, 0, 1);
        Vector3 Weights(Vector3 centers) => Vector3.Max(Vector3.Zero, Vector3.One - Vector3.Abs(new Vector3(x) - centers));
        return 1 - Vector3.Dot(lightInk, Weights(new(1, 2, 3))) - Vector3.Dot(darkInk, Weights(new(4, 5, 6)));
    }

    /// <summary>
    /// A shaped specular mask. Unit normal and directions toward the light and eye. A zero tangent picks a basis.
    /// Shift, rotate (radians), scale, split and square the half vector before testing against 1 − size.
    /// </summary>
    public static float StylisedHighlight(Vector3 n, Vector3 tangent, Vector3 light, Vector3 view, Vector2 shift,
        Vector2 scale, Vector2 split, float angle, float square, float size, float width = 0)
    {
        static void Unit(Vector3 v, [CallerArgumentExpression(nameof(v))] string? name = null)
        {
            if (!(MathF.Abs(v.Length() - 1) < .001f)) throw new ArgumentOutOfRangeException(name);
        }
        Unit(n);
        Unit(light);
        Unit(view);
        CheckVector(tangent);
        if (!Vector2.AllWhereAllBitsSet(Vector2.IsFinite(shift))) throw new ArgumentOutOfRangeException(nameof(shift));
        if (!Vector2.AllWhereAllBitsSet(Vector2.IsFinite(scale))) throw new ArgumentOutOfRangeException(nameof(scale));
        if (!(split.X is >= 0 and <= 1 && split.Y is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(split));
        if (!float.IsFinite(angle)) throw new ArgumentOutOfRangeException(nameof(angle));
        if (!(square is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(square));
        if (!(size is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(size));
        Check(size, width);
        if ((light + view).LengthSquared() < 1e-12f) return 0;
        Vector3 u = tangent - n * Vector3.Dot(n, tangent);
        if (u.LengthSquared() < 1e-12f)
            u = Vector3.Cross(MathF.Abs(n.Y) > .98f ? Vector3.UnitX : Vector3.UnitY, n);
        u = Vector3.Normalize(u);
        Vector3 h = Vector3.Normalize(light + view);
        h = new(Vector3.Dot(h, u), Vector3.Dot(h, Vector3.Cross(n, u)), Vector3.Dot(h, n));
        void Project(Vector2 xy)
        {
            Vector3 p = new(xy, h.Z);
            if (p.LengthSquared() >= 1e-12f) h = Vector3.Normalize(p);
        }
        Project(new Vector2(h.X, h.Y) + shift);
        (float s, float c) = MathF.SinCos(angle);
        h = new(h.X * c - h.Y * s, h.X * s + h.Y * c, h.Z);
        Project(new Vector2(h.X, h.Y) * (Vector2.One - scale));
        Project(new(h.X - (h.X < 0 ? -split.X : split.X), h.Y - (h.Y < 0 ? -split.Y : split.Y)));
        float m = Math.Max(h.X * h.X, h.Y * h.Y);
        Project(new Vector2(h.X, h.Y) * (1 - 4 * square * m * (1 - m)));
        float d = h.Z - (1 - size);
        return width > 0 ? Math.Clamp(.5f + d / width, 0, 1) : d > 0 ? 1 : 0;
    }

    /// <summary>Signed difference of two normalized Gaussian averages, before flow smoothing.</summary>
    public static float XdogSharpen(float narrow, float wide, float amount)
    {
        Check(narrow, 0);
        Check(wide, 0);
        if (!(amount >= 0 && float.IsFinite(amount))) throw new ArgumentOutOfRangeException(nameof(amount));
        return narrow + amount * (narrow - wide);
    }

    /// <summary>Brightness after the soft threshold of the smoothed response.</summary>
    public static float XdogThreshold(float value, float threshold, float sharpness)
    {
        Check(value, 0);
        Check(threshold, 0);
        if (!(sharpness >= 0 && float.IsFinite(sharpness))) throw new ArgumentOutOfRangeException(nameof(sharpness));
        return 1 + MathF.Tanh(sharpness * Math.Min(value - threshold, 0));
    }

    // Matrices from https://bottosson.github.io/posts/oklab/ (MIT, see vgpu-LICENSE.txt).
    /// <summary>Linear sRGB to Oklab. Signed cube roots keep out-of-gamut colors finite.</summary>
    public static Vector3 OklabFromLinear(Vector3 rgb)
    {
        CheckVector(rgb);
        Vector3 r = new(
            MathF.Cbrt(Vector3.Dot(new(.4122214708f, .5363325363f, .0514459929f), rgb)),
            MathF.Cbrt(Vector3.Dot(new(.2119034982f, .6806995451f, .1073969566f), rgb)),
            MathF.Cbrt(Vector3.Dot(new(.0883024619f, .2817188376f, .6299787005f), rgb)));
        return new(Vector3.Dot(new(.2104542553f, .7936177850f, -.0040720468f), r),
            Vector3.Dot(new(1.9779984951f, -2.4285922050f, .4505937099f), r),
            Vector3.Dot(new(.0259040371f, .7827717662f, -.8086757660f), r));
    }

    /// <summary>Oklab to linear sRGB, without gamut clipping.</summary>
    public static Vector3 LinearFromOklab(Vector3 lab)
    {
        CheckVector(lab);
        Vector3 r = new(Vector3.Dot(new(1, .3963377774f, .2158037573f), lab),
            Vector3.Dot(new(1, -.1055613458f, -.0638541728f), lab),
            Vector3.Dot(new(1, -.0894841775f, -1.2914855480f), lab));
        var lms = r * r * r;
        return new(Vector3.Dot(new(4.0767416621f, -3.3077115913f, .2309699292f), lms),
            Vector3.Dot(new(-1.2684380046f, 2.6097574011f, -.3413193965f), lms),
            Vector3.Dot(new(-.0041960863f, -.7034186147f, 1.7076147010f), lms));
    }

    /// <summary>Mix two linear sRGB colors in Oklab. Values outside [0,1] extrapolate.</summary>
    public static Vector3 OklabMix(Vector3 a, Vector3 b, float t) =>
        LinearFromOklab(Vector3.Lerp(OklabFromLinear(a), OklabFromLinear(b), t));

    private static void CheckVector(Vector3 v, [CallerArgumentExpression(nameof(v))] string? name = null)
    {
        if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v))) throw new ArgumentOutOfRangeException(name);
    }
}
