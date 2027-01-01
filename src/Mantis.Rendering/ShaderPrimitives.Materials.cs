using System.Numerics;

namespace Mantis.Rendering;

public static partial class ShaderPrimitives
{
    /// <summary>Blackbody color at unit luminance, fitted over 700 to 20,000 kelvin in linear Rec. 709.</summary>
    public static Vector3 BlackbodyColor(float kelvin)
    {
        if (!(kelvin > 0 && float.IsFinite(kelvin))) throw new ArgumentOutOfRangeException(nameof(kelvin));
        float u = 1000 / Math.Clamp(kelvin, 700, 20000);
        float r = .655894f + u * (1.34422f + u * (9.5436f + u * (-14.415f + u * (11.3349f + u * (-5.14356f + .992025f * u)))));
        float g = .964125f + u * (.72932f + u * (-4.62897f + u * (5.01236f + u * (-2.4297f + .479234f * u))));
        float b = 2.43773f + u * (-12.4403f + u * (24.9247f + u * (-25.2037f + u * (12.7431f - 2.55854f * u))));
        return Vector3.Max(new(r, g, b), Vector3.Zero);
    }

    /// <summary>Blackbody radiance relative to unit luminance at the reference temperature in kelvin.</summary>
    public static Vector3 BlackbodyColor(float kelvin, float reference)
    {
        if (!(reference > 0 && float.IsFinite(reference))) throw new ArgumentOutOfRangeException(nameof(reference));
        static float Stops(float k)
        {
            float u = 1000 / Math.Clamp(k, 250, 20000);
            float p = 25.6924464f * u;
            return 37.3067f + u * (-1.16775f + u * (2.73713f - .371935f * u)) - p * 1.44269504f - MathF.Log2(1 - MathF.Exp(-p));
        }
        return BlackbodyColor(kelvin) * float.Exp2(Stops(kelvin) - Stops(reference));
    }

    /// <summary>Position in opening UV and depth units, face UV and face (back, left, right, floor, ceiling = 0..4).</summary>
    public readonly record struct InteriorHit(Vector3 Position, Vector2 Uv, int Face);

    /// <summary>Trace from the lower-left based opening UV, with slope in UV per unit of inward depth.</summary>
    public static InteriorHit InteriorMapping(Vector2 entry, Vector2 slope, float depth = 1)
    {
        if (!(Vector2.GreaterThanOrEqualAll(entry, Vector2.Zero) && Vector2.LessThanOrEqualAll(entry, Vector2.One)))
            throw new ArgumentOutOfRangeException(nameof(entry));
        if (!Vector2.AllWhereAllBitsSet(Vector2.IsFinite(slope))) throw new ArgumentOutOfRangeException(nameof(slope));
        if (!(depth > 0 && float.IsFinite(depth))) throw new ArgumentOutOfRangeException(nameof(depth));

        float Limit(float start, float rate) => rate == 0 ? depth : ((rate > 0 ? 1 : 0) - start) / rate;
        float x = Limit(entry.X, slope.X), y = Limit(entry.Y, slope.Y);
        float z = Math.Min(depth, Math.Min(x, y));
        Vector2 xy = Vector2.Clamp(entry + z * slope, Vector2.Zero, Vector2.One);
        Vector3 p = new(xy, z);
        if (z == depth) return new(p, xy, 0);
        if (z == x) return new(p, new(z / depth, xy.Y), slope.X > 0 ? 2 : 1);
        return new(p, new(xy.X, z / depth), slope.Y > 0 ? 4 : 3);
    }

    /// <summary>Reflectance of a transparent film over a dielectric. Thickness is in nanometres.</summary>
    public static Vector3 ThinFilmFresnel(float cosine, float thickness, float film, float baseIndex) =>
        ThinFilmFresnel(cosine, thickness, film, new(baseIndex), Vector3.Zero);

    /// <summary>
    /// Two-interface Airy reflectance in linear RGB. Light enters from air at the given cosine.
    /// Film is the refractive index. Eta and kappa give the complex base index at 650, 550 and 450 nm.
    /// Keep film times thickness below 2000 nm for the 32 wavelength samples.
    /// </summary>
    public static Vector3 ThinFilmFresnel(float cosine, float thickness, float film, Vector3 eta, Vector3 kappa)
    {
        if (!float.IsFinite(cosine)) throw new ArgumentOutOfRangeException(nameof(cosine));
        if (!(thickness >= 0 && float.IsFinite(thickness))) throw new ArgumentOutOfRangeException(nameof(thickness));
        if (!(film > 0 && float.IsFinite(film))) throw new ArgumentOutOfRangeException(nameof(film));
        if (!Vector3.GreaterThanAll(eta, Vector3.Zero) || !Vector3.AllWhereAllBitsSet(Vector3.IsFinite(eta)))
            throw new ArgumentOutOfRangeException(nameof(eta));
        if (!Vector3.GreaterThanOrEqualAll(kappa, Vector3.Zero) || !Vector3.AllWhereAllBitsSet(Vector3.IsFinite(kappa)))
            throw new ArgumentOutOfRangeException(nameof(kappa));

        double c1 = Math.Clamp(cosine, 0, 1), sin2 = 1 - c1 * c1;
        if (c1 == 0 || sin2 >= film * film) return Vector3.One;
        double c2 = Math.Sqrt(1 - sin2 / (film * film));
        double rs = (c1 - film * c2) / (c1 + film * c2);
        double rp = (film * c1 - c2) / (film * c1 + c2);
        double path = 4 * Math.PI * film * thickness * c2;
        static double Index(Vector3 v, float nm)
        {
            float t = Math.Clamp((nm - 450) / 100, 0, 2);
            return t < 1 ? float.Lerp(v.Z, v.Y, t) : float.Lerp(v.Y, v.X, t - 1);
        }
        static float Power(double front, Complex back)
        {
            Complex r = (front + back) / (1 + front * back);
            return (float)(r.Real * r.Real + r.Imaginary * r.Imaginary);
        }
        Vector3 color = default, white = default;
        foreach (var (nm, weight) in Spectrum.Samples)
        {
            Complex n = new(Index(eta, nm), Index(kappa, nm));
            Complex nc = Complex.Sqrt(n * n - sin2);
            Complex s = (film * c2 - nc) / (film * c2 + nc);
            Complex p = (n * n * c2 - film * nc) / (n * n * c2 + film * nc);
            Complex phase = Complex.FromPolarCoordinates(1, path / nm);
            color += weight * (.5f * (Power(rs, s * phase) + Power(rp, p * phase)));
            white += weight;
        }
        return color / white;
    }

    // CIE 1931 fit of Wyman, Sloan and Shirley (2013), converted to linear sRGB.
    // Copyright (c) 2013 JournalOfComputerGraphicsTechniques (MIT, see vgpu-LICENSE.txt).
    private static class Spectrum
    {
        internal static readonly (float, Vector3)[] Samples = Enumerable.Range(0, 32)
            .Select(i => 380 + (i + .5f) * 12.5f).Select(nm => (nm, Weight(nm))).ToArray();

        private static Vector3 Weight(float nm)
        {
            float Lobe(float center, float below, float above)
            {
                float t = (nm - center) * (nm < center ? below : above);
                return MathF.Exp(-.5f * t * t);
            }
            float x = .362f * Lobe(442, .0624f, .0374f) + 1.056f * Lobe(599.8f, .0264f, .0323f) - .065f * Lobe(501.1f, .049f, .0382f);
            float y = .821f * Lobe(568.8f, .0213f, .0247f) + .286f * Lobe(530.9f, .0613f, .0322f);
            float z = 1.217f * Lobe(437, .0845f, .0278f) + .681f * Lobe(459, .0385f, .0725f);
            return new(3.2404542f * x - 1.5371385f * y - .4985314f * z,
                -.969266f * x + 1.8760108f * y + .041556f * z, .0556434f * x - .2040259f * y + 1.0572252f * z);
        }
    }
}
