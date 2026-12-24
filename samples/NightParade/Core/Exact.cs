using System.Numerics;

namespace MantisProject;

/// <summary>
/// Geometry from plain arithmetic for everything that a tick keeps, so a recording repeats on every machine. Library
/// sines and fused vector helpers may differ in the last bit between a desktop and a browser.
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

    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static float Length(Vector3 v) => MathF.Sqrt(Dot(v, v));
    public static Vector3 Scale(Vector3 v, float s) => new(v.X * s, v.Y * s, v.Z * s);
    public static Vector3 Unit(Vector3 v) => Length(v) is > 1e-6f and var l ? Scale(v, 1 / l) : new(0, 0, -1);
    public static Vector3 Mix(Vector3 a, Vector3 b, float t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
    public static float Mix(float a, float b, float t) => a + (b - a) * t;
    public static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
    /// <summary>The distance over the ground.</summary>
    public static float Far(Vector3 a, Vector3 b) => Length(new(a.X - b.X, 0, a.Z - b.Z));
    /// <summary>To the right of a direction on the ground.</summary>
    public static Vector3 Right(Vector3 ahead) => new(-ahead.Z, 0, ahead.X);
    public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    /// <summary>A curve from a to b that leans toward the point between.</summary>
    public static Vector3 Bend(Vector3 a, Vector3 over, Vector3 b, float t) => Mix(Mix(a, over, t), Mix(over, b, t), t);

    /// <summary>Turn a direction on the ground toward another, by at most this many radians.</summary>
    public static Vector3 Turn(Vector3 from, Vector3 to, float most)
    {
        float cross = from.X * to.Z - from.Z * to.X, dot = from.X * to.X + from.Z * to.Z;
        var (sin, cos) = SinCos(most);
        if (dot >= cos) return to;
        if (cross < 0) sin = -sin;
        return Unit(new(from.X * cos - from.Z * sin, 0, from.X * sin + from.Z * cos));
    }

    /// <summary>The closest points of two segments, as shares of each, and the distance between them.</summary>
    public static (float S, float T, float Distance) Closest(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 u = b - a, v = d - c, w = a - c;
        float uu = Dot(u, u), uv = Dot(u, v), vv = Dot(v, v), uw = Dot(u, w), vw = Dot(v, w), det = uu * vv - uv * uv;
        float s = det > 1e-7f ? Math.Clamp((uv * vw - vv * uw) / det, 0, 1) : 0;
        float t = vv > 1e-9f ? Math.Clamp((uv * s + vw) / vv, 0, 1) : 0;
        s = uu > 1e-9f ? Math.Clamp((uv * t - uw) / uu, 0, 1) : 0;
        return (s, t, Length(Mix(a, b, s) - Mix(c, d, t)));
    }
}
