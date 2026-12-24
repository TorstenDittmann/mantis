using System.Numerics;

namespace MantisProject;

/// <summary>
/// Turns made of plain arithmetic. Library sine and cosine may differ in the last bit between a desktop and a browser, and
/// one bit is enough for a falling stone to land elsewhere.
/// </summary>
internal static class Exact
{
    public static (float Sin, float Cos) SinCos(double angle)
    {
        angle -= Math.Round(angle / Math.Tau) * Math.Tau;
        // Taylor terms at a quarter of the angle, then two double-angle steps.
        double x = angle / 4, xx = x * x;
        double s = x * (1 - xx / 6 * (1 - xx / 20 * (1 - xx / 42 * (1 - xx / 72 * (1 - xx / 110 * (1 - xx / 156))))));
        double c = 1 - xx / 2 * (1 - xx / 12 * (1 - xx / 30 * (1 - xx / 56 * (1 - xx / 90 * (1 - xx / 132)))));
        for (int i = 0; i < 2; i++) (s, c) = (2 * s * c, c * c - s * s);
        return ((float)s, (float)c);
    }

    /// <summary>The turn about a unit axis.</summary>
    public static Quaternion Turn(Vector3 axis, double angle)
    {
        var (s, c) = SinCos(angle / 2);
        return new(axis.X * s, axis.Y * s, axis.Z * s, c);
    }

    /// <summary>The first turn, then the second.</summary>
    public static Quaternion Then(Quaternion first, Quaternion second)
    {
        Quaternion a = second, b = first;
        return new(a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y, a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
            a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W, a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);
    }

    public static Vector3 Rotate(Quaternion q, Vector3 v)
    {
        float x = 2 * (q.Y * v.Z - q.Z * v.Y), y = 2 * (q.Z * v.X - q.X * v.Z), z = 2 * (q.X * v.Y - q.Y * v.X);
        return new(v.X + q.W * x + (q.Y * z - q.Z * y), v.Y + q.W * y + (q.Z * x - q.X * z), v.Z + q.W * z + (q.X * y - q.Y * x));
    }

    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static float Length(Vector3 v) => MathF.Sqrt(Dot(v, v));
}
