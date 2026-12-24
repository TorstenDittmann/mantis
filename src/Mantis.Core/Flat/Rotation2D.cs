using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// A turn in the plane, kept as its cosine and sine. With Y down, as in images and tile editors, a positive angle turns
/// clockwise on screen. The conversions use plain arithmetic, so every runtime gets the same bits.
/// </summary>
public readonly record struct Rotation2D(float Cos, float Sin)
{
    /// <summary>No turn.</summary>
    public static readonly Rotation2D Identity = new(1, 0);

    /// <summary>The turn by an angle in radians, exact to about one part in a million.</summary>
    public static Rotation2D FromAngle(float radians)
    {
        if (!float.IsFinite(radians)) throw new ArgumentOutOfRangeException(nameof(radians));
        return Turn(radians);
    }

    private static Rotation2D Turn(double radians)
    {
        // Doubles leave room for large angles. The quarter turns are exact.
        double quarters = Math.Floor(radians / (Math.PI / 2) + .5), x = radians - quarters * (Math.PI / 2), square = x * x;
        double sin = x * (1 - square / 6 * (1 - square / 20 * (1 - square / 42 * (1 - square / 72))));
        double cos = 1 - square / 2 * (1 - square / 12 * (1 - square / 30 * (1 - square / 56 * (1 - square / 90))));
        return ((long)quarters & 3) switch
        {
            0 => new((float)cos, (float)sin),
            1 => new((float)-sin, (float)cos),
            2 => new((float)-cos, (float)-sin),
            _ => new((float)sin, (float)-cos)
        };
    }

    /// <summary>The turn by an angle in degrees, as tile editors write it.</summary>
    public static Rotation2D FromDegrees(float degrees) =>
        float.IsFinite(degrees) ? Turn(degrees * (Math.PI / 180)) : throw new ArgumentOutOfRangeException(nameof(degrees));

    /// <summary>The angle in radians, from -π to π, exact to about one part in a hundred thousand.</summary>
    public float Angle
    {
        get
        {
            double x = Math.Abs((double)Cos), y = Math.Abs((double)Sin);
            if (x == 0 && y == 0) return 0;
            double t = Math.Min(x, y) / Math.Max(x, y), extra = 0;
            // Bring the ratio below tan(π/8), where the series converges quickly.
            if (t > .41421356237309503) (t, extra) = ((t - 1) / (t + 1), Math.PI / 4);
            double s = t * t;
            double angle = extra + t * (1 - s * (1d / 3 - s * (1d / 5 - s * (1d / 7 - s * (1d / 9 - s / 11)))));
            if (y > x) angle = Math.PI / 2 - angle;
            if (Cos < 0) angle = Math.PI - angle;
            return (float)(Sin < 0 ? -angle : angle);
        }
    }

    /// <summary>Turn a vector.</summary>
    public Vector2 Apply(Vector2 v) => new(Cos * v.X - Sin * v.Y, Sin * v.X + Cos * v.Y);

    /// <summary>Turn a vector back.</summary>
    public Vector2 Undo(Vector2 v) => new(Cos * v.X + Sin * v.Y, Cos * v.Y - Sin * v.X);

    /// <summary>This turn after another one.</summary>
    public Rotation2D After(Rotation2D first) => new(Cos * first.Cos - Sin * first.Sin, Sin * first.Cos + Cos * first.Sin);

    internal Rotation2D Normalized()
    {
        float length = MathF.Sqrt(Cos * Cos + Sin * Sin);
        return length > 0 ? new(Cos / length, Sin / length) : Identity;
    }

    // One step of a spin, normalized. It stays accurate while the solver limits the angle per step.
    internal Rotation2D Turned(float angle) => new Rotation2D(Cos - angle * Sin, Sin + angle * Cos).Normalized();
}

// Scalar vector arithmetic. SIMD helpers may add in another order on another runtime, and replays compare bits.
internal static class Math2D
{
    public static float Dot(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;
    public static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    public static Vector2 Scale(Vector2 v, float s) => new(v.X * s, v.Y * s);
    /// <summary>The velocity of a point at an arm from the center of a spin.</summary>
    public static Vector2 Spin(float w, Vector2 arm) => new(-w * arm.Y, w * arm.X);
    public static float Length(Vector2 v) => MathF.Sqrt(v.X * v.X + v.Y * v.Y);
    public static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);
}
