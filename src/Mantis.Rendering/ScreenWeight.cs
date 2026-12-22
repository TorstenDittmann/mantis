using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Ranks spheres that compete for a few places in a frame, such as lights that ask for a shadow. Both the weight and
/// the fade move continuously with the camera and depend on nothing but the current frame.
/// </summary>
internal static class ScreenWeight
{
    // Something fades in while its score rises from the one that would lose the place to half as much again.
    private const float FadeBand = .35f;

    /// <summary>Strength of a winner whose place goes to the other score when it falls that far.</summary>
    public static float Fade(float score, float other)
    {
        float t = Math.Clamp((1 - other / score) / FadeBand, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Size on screen from 0 to 1, less the further the sphere lies outside the view.</summary>
    public static float Of(Vector3 position, float range, in Matrix4x4 vp, Vector3 eye, out bool seen)
    {
        var x = new Vector4(vp.M11, vp.M21, vp.M31, vp.M41);
        var y = new Vector4(vp.M12, vp.M22, vp.M32, vp.M42);
        var z = new Vector4(vp.M13, vp.M23, vp.M33, vp.M43);
        var w = new Vector4(vp.M14, vp.M24, vp.M34, vp.M44);
        var center = new Vector4(position, 1);
        float r2 = range * range, d2 = Vector3.DistanceSquared(eye, position);
        // The largest distance outside a plane, in units of the range.
        float beside = MathF.Max(MathF.Max(Outside(w + x), Outside(w - x)),
            MathF.Max(Outside(w + y), Outside(w - y)));
        seen = beside <= 1 && Outside(z) <= 1 && Outside(w - z) <= 1;
        // About the sine of the angle between the sphere and the edge of the view. The range keeps it from swinging
        // around as the eye passes it. The exponential fades a turn at the same speed near and far.
        float turned = MathF.Max(beside, 0) * range / MathF.Sqrt(d2 + .25f * r2);
        return MathF.Exp(-2 * MathF.Min(turned, 1)) * r2 / (r2 + d2);

        float Outside(Vector4 plane)
        {
            float length = new Vector3(plane.X, plane.Y, plane.Z).Length();
            return length > 0 ? -Vector4.Dot(center, plane) / (length * range) : -1;
        }
    }
}
