using System.Numerics;

namespace MantisProject;

/// <summary>
/// Geometry from plain arithmetic for everything that steers a body. Library sine and cosine may differ in the last
/// bit between .NET on a desktop and in WebAssembly, and so may vector helpers that use fused multiply-add. One bit in
/// a falling board grows into another resting place.
/// </summary>
internal static class Exact
{
    public static (float Sin, float Cos) SinCos(double angle)
    {
        angle -= Math.Round(angle / Math.Tau) * Math.Tau;
        // Taylor terms at a quarter of the angle (at most π/4), then two double-angle steps.
        double x = angle / 4, xx = x * x;
        double s = x * (1 - xx / 6 * (1 - xx / 20 * (1 - xx / 42 * (1 - xx / 72 * (1 - xx / 110 * (1 - xx / 156))))));
        double c = 1 - xx / 2 * (1 - xx / 12 * (1 - xx / 30 * (1 - xx / 56 * (1 - xx / 90 * (1 - xx / 132)))));
        for (int i = 0; i < 2; i++) (s, c) = (2 * s * c, c * c - s * s);
        return ((float)s, (float)c);
    }

    /// <summary>A turn about one axis, counter-clockwise when the axis points at the viewer.</summary>
    public static Quaternion Turn(Vector3 axis, double angle)
    {
        var (s, c) = SinCos(angle / 2);
        return new(axis.X * s, axis.Y * s, axis.Z * s, c);
    }

    /// <summary>First <paramref name="b"/>, then <paramref name="a"/>.</summary>
    public static Quaternion Mul(Quaternion a, Quaternion b) => new(
        a.W * b.X + a.X * b.W + (a.Y * b.Z - a.Z * b.Y), a.W * b.Y + a.Y * b.W + (a.Z * b.X - a.X * b.Z),
        a.W * b.Z + a.Z * b.W + (a.X * b.Y - a.Y * b.X), a.W * b.W - (a.X * b.X + a.Y * b.Y + a.Z * b.Z));

    public static Quaternion Back(Quaternion q) => new(-q.X, -q.Y, -q.Z, q.W);

    public static Vector3 Rotate(Vector3 v, Quaternion q)
    {
        float x = 2 * (q.Y * v.Z - q.Z * v.Y), y = 2 * (q.Z * v.X - q.X * v.Z), z = 2 * (q.X * v.Y - q.Y * v.X);
        return new(v.X + q.W * x + (q.Y * z - q.Z * y), v.Y + q.W * y + (q.Z * x - q.X * z), v.Z + q.W * z + (q.X * y - q.Y * x));
    }

    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static float Length(Vector3 v) => MathF.Sqrt(Dot(v, v));
    public static Vector3 Shorten(Vector3 v, float most) => Length(v) is var l && l > most ? Scale(v, most / l) : v;
    public static Vector3 Scale(Vector3 v, float s) => new(v.X * s, v.Y * s, v.Z * s);
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);

    /// <summary>The short way from one orientation to another, normalized.</summary>
    public static Quaternion Lerp(Quaternion a, Quaternion b, float t)
    {
        float s = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0 ? -t : t, k = 1 - t;
        var q = new Quaternion(a.X * k + b.X * s, a.Y * k + b.Y * s, a.Z * k + b.Z * s, a.W * k + b.W * s);
        float n = 1 / MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        return new(q.X * n, q.Y * n, q.Z * n, q.W * n);
    }

    /// <summary>Yaw right of -Z and pitch up, as player commands define them.</summary>
    public static Vector3 Direction(double yaw, double pitch)
    {
        var (sy, cy) = SinCos(yaw);
        var (sp, cp) = SinCos(pitch);
        return new(sy * cp, sp, -cy * cp);
    }
}
