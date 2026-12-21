using System.Numerics;

namespace MantisProject;

/// <summary>
/// Trigonometry from additions and multiplications only. Library sine and cosine may differ in the last bit
/// between .NET on a desktop and in WebAssembly, and one bit in a cannonball's path grows into another collapse.
/// </summary>
internal static class Exact
{
    public static (double Sin, double Cos) SinCos(double angle)
    {
        angle -= Math.Round(angle / Math.Tau) * Math.Tau;
        // Taylor terms at a quarter of the angle (at most π/4), then two double-angle steps.
        double x = angle / 4, xx = x * x;
        double s = x * (1 - xx / 6 * (1 - xx / 20 * (1 - xx / 42 * (1 - xx / 72 * (1 - xx / 110 * (1 - xx / 156))))));
        double c = 1 - xx / 2 * (1 - xx / 12 * (1 - xx / 30 * (1 - xx / 56 * (1 - xx / 90 * (1 - xx / 132)))));
        for (int i = 0; i < 2; i++) (s, c) = (2 * s * c, c * c - s * s);
        return (s, c);
    }

    /// <summary>Turn about Z, counter-clockwise when seen from the cannon.</summary>
    public static Quaternion Roll(double angle)
    {
        var (s, c) = SinCos(angle / 2);
        return new(0, 0, (float)s, (float)c);
    }

    /// <summary>Yaw right of -Z and pitch up, as player commands define them.</summary>
    public static Vector3 Direction(double yaw, double pitch)
    {
        var (sy, cy) = SinCos(yaw);
        var (sp, cp) = SinCos(pitch);
        return new((float)(sy * cp), (float)sp, (float)(-cy * cp));
    }
}
