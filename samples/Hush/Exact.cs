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

    /// <summary>The angle of a direction. Halving the angle twice leaves a slope that a short series is exact enough for.</summary>
    public static double Atan2(double y, double x)
    {
        double wide = Math.Abs(x), high = Math.Abs(y);
        if (wide == 0 && high == 0) return 0;
        double t = Math.Min(wide, high) / Math.Max(wide, high);
        for (int i = 0; i < 2; i++) t /= 1 + Math.Sqrt(1 + t * t);
        double square = t * t, sum = 0;
        for (int n = 19; n >= 1; n -= 2) sum = 1.0 / n - square * sum;
        double angle = 4 * t * sum;
        if (high > wide) angle = Math.PI / 2 - angle;
        if (x < 0) angle = Math.PI - angle;
        return y < 0 ? -angle : angle;
    }

    public static double Asin(double v) => Atan2(v, Math.Sqrt(Math.Max(0, 1 - v * v)));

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

    public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
    public static float Clamp(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    public static float Smooth(float t) { t = Clamp(t); return t * t * (3 - 2 * t); }

    /// <summary>A vector of length one, or the other one if there is nothing left of it.</summary>
    public static Vector3 Unit(Vector3 v, Vector3 otherwise) => Length(v) is var l && l > 1e-4f ? Scale(v, 1 / l) : otherwise;

    /// <summary>What of a vector lies in the plane across a normal.</summary>
    public static Vector3 Along(Vector3 v, Vector3 normal) => v - Scale(normal, Dot(v, normal));

    /// <summary>The short turn that takes one direction to another. Opposite directions turn about <paramref name="axis"/>.</summary>
    public static Quaternion Arc(Vector3 from, Vector3 to, Vector3 axis)
    {
        float d = Dot(from, to);
        if (d < -.9995f) return new(axis.X, axis.Y, axis.Z, 0);
        var c = Cross(from, to);
        float w = 1 + d, n = 1 / MathF.Sqrt(Dot(c, c) + w * w);
        return new(c.X * n, c.Y * n, c.Z * n, w * n);
    }
}
