using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>
/// CPU counterparts of the vGPU functions in project shaders. Width is the full span of one
/// pixel in the input coordinate. Zero samples a point. Colors are linear RGB.
/// Adapted from https://vgpu.sh/primitives under the MIT license (vgpu-LICENSE.txt).
/// </summary>
public static partial class ShaderPrimitives
{
    /// <summary>
    /// Map the normal-light dot product to four brightnesses. Cuts must increase within [0,1].
    /// Repeat the last brightness for fewer bands. A point on a cut takes the following tone.
    /// </summary>
    public static float BandedDiffuse(float x, Vector3 cuts, Vector4 tones, float width = 0)
    {
        Check(x, width);
        if (!(0 <= cuts.X && cuts.X < cuts.Y && cuts.Y < cuts.Z && cuts.Z <= 1))
            throw new ArgumentOutOfRangeException(nameof(cuts));
        if (!(Vector4.GreaterThanOrEqualAll(tones, Vector4.Zero) && Vector4.LessThanOrEqualAll(tones, Vector4.One)))
            throw new ArgumentOutOfRangeException(nameof(tones));
        x = Math.Clamp(x, 0, 1);
        if (width == 0) return x < cuts.X ? tones.X : x < cuts.Y ? tones.Y : x < cuts.Z ? tones.Z : tones.W;

        // Fraction of the pixel to the left of each cut.
        Vector3 left = Vector3.Clamp((cuts - new Vector3(x)) / width + new Vector3(.5f), Vector3.Zero, Vector3.One);
        return Vector4.Dot(tones, new(left.X, left.Y - left.X, left.Z - left.Y, 1 - left.Z));
    }

    /// <summary>Gooch shading from the signed normal-light dot product. The result is unclipped.</summary>
    public static Vector3 WarmCoolTone(float nDotL, Vector3 baseColor) =>
        WarmCoolTone(nDotL, baseColor, new(.55f, .3f, .25f, .5f));

    /// <summary>Settings give added blue, added yellow, then base color weights on the cool and warm sides.</summary>
    public static Vector3 WarmCoolTone(float nDotL, Vector3 baseColor, Vector4 settings)
    {
        if (!float.IsFinite(nDotL)) throw new ArgumentOutOfRangeException(nameof(nDotL));
        if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(baseColor)))
            throw new ArgumentOutOfRangeException(nameof(baseColor));
        if (!Vector4.AllWhereAllBitsSet(Vector4.IsFinite(settings)))
            throw new ArgumentOutOfRangeException(nameof(settings));
        Vector3 cool = Vector3.UnitZ * settings.X + settings.Z * baseColor;
        Vector3 warm = new Vector3(settings.Y, settings.Y, 0) + settings.W * baseColor;
        return Vector3.Lerp(cool, warm, .5f + .5f * nDotL);
    }

    /// <summary>Quantize a gradient to 2–256 levels including zero and one. Midpoints round up.</summary>
    public static float SteppedGradient(float value, int levels = 6, float width = 0)
    {
        Check(value, width);
        if (levels is < 2 or > 256) throw new ArgumentOutOfRangeException(nameof(levels));
        int n = levels - 1;
        if (width * n <= 1)
        {
            // Compare directly with the nearest cut. At a midpoint adding half a tiny
            // width to the input may round straight back to the midpoint.
            float lower = Math.Min(MathF.Floor(Math.Clamp(value, 0, 1) * n), n - 1);
            float distance = value - (lower + .5f) / n;
            float coverage = width > 0 ? Math.Clamp(.5f + distance / width, 0, 1) : distance >= 0 ? 1 : 0;
            return (lower + coverage) / n;
        }
        float Index(float x) => MathF.Floor(Math.Clamp(x, 0, 1) * n + .5f);
        float first = Index(value - width * .5f), last = Index(value + width * .5f);
        if (first == last) return first / n;
        float midpoint = (first + last) * .5f / n;
        return float.Lerp(first, last, Math.Clamp(.5f + (value - midpoint) / width, 0, 1)) / n;
    }

    /// <summary>
    /// Ink coverage of repeating stripes. Phase and width are in cycles, duty is the ink
    /// fraction of each cycle. Contrast fades to zero between four and two pixels per cycle.
    /// </summary>
    public static float StripeMask(float phase, float duty = .5f, float width = 0)
    {
        Check(phase, width);
        if (!(0 <= duty && duty <= 1)) throw new ArgumentOutOfRangeException(nameof(duty));
        if (width >= .5f || duty is 0 or 1) return duty;
        float x = phase - MathF.Floor(phase);
        if (width == 0) return x < duty ? 1 : 0;
        float r = width * .5f;
        float Overlap(float start) => MathF.Max(0, MathF.Min(r, start + duty) - MathF.Max(-r, start));
        float area = Overlap(-1 - x) + Overlap(-x) + Overlap(1 - x);
        float t = Math.Clamp((width - .25f) * 4, 0, 1);
        return float.Lerp(Math.Clamp(area / width, 0, 1), duty, t * t * (3 - 2 * t));
    }

    private static void Check(float value, float width, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(name);
        if (!float.IsFinite(width) || width < 0) throw new ArgumentOutOfRangeException(nameof(width));
    }
}
