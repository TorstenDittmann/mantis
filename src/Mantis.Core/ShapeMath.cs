using System.Numerics;

namespace Mantis.Core;

// Shapes and curves are computed in double precision from basic arithmetic and square roots only, then rounded once.
// The desktop and the browser therefore build the same bytes. Math.Sin, Vector3.Dot and their relatives differ between them.
internal readonly record struct Double3(double X, double Y, double Z)
{
    public Double3(Vector3 v) : this(v.X, v.Y, v.Z) { }
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public Vector3 Single => new((float)X, (float)Y, (float)Z);

    public static Double3 operator +(Double3 a, Double3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Double3 operator -(Double3 a, Double3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Double3 operator *(Double3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public static double Dot(Double3 a, Double3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Double3 Cross(Double3 a, Double3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    public Double3 Unit()
    {
        double length = Length;
        return length > 0 ? new(X / length, Y / length, Z / length) : default;
    }
}

internal static class ShapeMath
{
    public static double Sin(double turns) => WaterMath.Sin(turns);
    public static double Cos(double turns) => WaterMath.Sin(turns + .25);

    /// <summary>How far a chord over this many turns of a unit circle lies inside it.</summary>
    public static double Sagitta(double turns) => 1 - Cos(turns / 2);

    /// <summary>The angle between two directions, in turns.</summary>
    public static double Between(Double3 a, Double3 b) =>
        RigidMath.Atan2((float)Double3.Cross(a, b).Length, (float)Double3.Dot(a, b)) / (2 * Math.PI);

    public static void Positive(float value, string name)
    {
        if (!float.IsFinite(value) || value <= 0) throw new ArgumentOutOfRangeException(name, value, "Expected a positive size.");
    }

    public static void Count(int value, int least, string name)
    {
        if (value < least || value > 1024) throw new ArgumentOutOfRangeException(name, value, $"Expected {least} to 1024.");
    }

    /// <summary>A count at a lower level of detail.</summary>
    public static int Steps(int count, double detail, int least) =>
        detail >= 1 ? count : Math.Max(Math.Min(count, least), (int)Math.Floor(count * detail + .5));
}
