using System.Numerics;

namespace MantisProject.Tale;

/// <summary>The painted map: which piece of the world its picture shows.</summary>
internal static class Chart
{
    /// <summary>Pixels along each side, and metres in one of them.</summary>
    public const int Size = 960;
    public const float Metre = 2.6f;
    public static readonly Vector2 Corner = new(Isle.Middle.X - Size * Metre / 2, Isle.Middle.Z - Size * Metre / 2);
    /// <summary>A point of the world on the picture, from 0 to 1.</summary>
    public static Vector2 On(Vector3 p) => (new Vector2(p.X, p.Z) - Corner) / (Size * Metre);
}
