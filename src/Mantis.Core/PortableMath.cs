using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Blends and transforms that round the same way on the desktop and in the browser. <c>float.Lerp</c>, <c>Vector3.Lerp</c> and
/// <c>Vector3.Transform</c> with a matrix use a fused multiply-add where the processor has one, so their last bits differ
/// between machines. Use these for anything that a tick keeps. In <c>Draw</c> either kind is fine.
/// </summary>
public static class PortableMath
{
    /// <summary>The value a fraction of the way from a to b. Gives a at 0. At 1 it can miss b by a rounding error.</summary>
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => new(Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t));

    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => new(Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t), Lerp(a.Z, b.Z, t));

    /// <summary>Move a point by a matrix.</summary>
    public static Vector3 Transform(Vector3 point, in Matrix4x4 matrix) => new(
        point.X * matrix.M11 + point.Y * matrix.M21 + point.Z * matrix.M31 + matrix.M41,
        point.X * matrix.M12 + point.Y * matrix.M22 + point.Z * matrix.M32 + matrix.M42,
        point.X * matrix.M13 + point.Y * matrix.M23 + point.Z * matrix.M33 + matrix.M43);

    /// <summary>Turn a direction by a matrix, without its translation.</summary>
    public static Vector3 TransformNormal(Vector3 direction, in Matrix4x4 matrix) => new(
        direction.X * matrix.M11 + direction.Y * matrix.M21 + direction.Z * matrix.M31,
        direction.X * matrix.M12 + direction.Y * matrix.M22 + direction.Z * matrix.M32,
        direction.X * matrix.M13 + direction.Y * matrix.M23 + direction.Z * matrix.M33);
}
