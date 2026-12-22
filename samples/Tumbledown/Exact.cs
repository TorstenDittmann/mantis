using System.Numerics;

namespace MantisProject;

/// <summary>
/// Geometry from plain arithmetic. Library sine and cosine may differ in the last bit between .NET on a desktop and in
/// WebAssembly. So may Vector3.Lerp and Vector3.Transform, which use fused multiply-add where the processor has it.
/// One bit in a cannonball's path grows into another collapse.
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

    /// <summary>The turn about Z that raises +X by this sine, up to a quarter turn.</summary>
    public static Quaternion Rise(double sine)
    {
        double half = Math.Sqrt((1 + Math.Sqrt(1 - sine * sine)) / 2);
        return new(0, 0, (float)(sine / (2 * half)), (float)half);
    }

    public static Vector3 Rotate(Vector3 v, Quaternion q)
    {
        float x = 2 * (q.Y * v.Z - q.Z * v.Y), y = 2 * (q.Z * v.X - q.X * v.Z), z = 2 * (q.X * v.Y - q.Y * v.X);
        return new(v.X + q.W * x + (q.Y * z - q.Z * y), v.Y + q.W * y + (q.Z * x - q.X * z), v.Z + q.W * z + (q.X * y - q.Y * x));
    }

    /// <summary>Yaw right of -Z and pitch up, as player commands define them.</summary>
    public static Vector3 Direction(double yaw, double pitch)
    {
        var (sy, cy) = SinCos(yaw);
        var (sp, cp) = SinCos(pitch);
        return new((float)(sy * cp), (float)sp, (float)(-cy * cp));
    }
}
