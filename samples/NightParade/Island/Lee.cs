using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject.Island;

/// <summary>
/// Which squares of the ground belong into the maps of the sun. Light that goes under the ground must come out again before it reaches a place in the shade, and it comes out through a slope
/// that looks away from the sun. A square without such a slope throws no shadow that another square would not throw as well, so it stays out. By day that is nearly all of the land.
/// </summary>
internal static class Lee
{
    private const int Sides = 32;
    // For each direction of the sky how steeply the square falls away from it at most: metres down for one metre along.
    private static readonly ConditionalWeakTable<Mesh, float[]> Falls = [];
    // Two directions of the table lie 11 degrees apart, and what lies between them may be a little steeper.
    private static readonly float Between = 1 / MathF.Cos(MathF.PI / Sides);

    private static float[] Measure(Mesh mesh)
    {
        var falls = new float[Sides]; Array.Fill(falls, float.MinValue); var way = new Vector2[Sides]; for (int k = 0; k < Sides; k++) { var (s, c) = MathF.SinCos(k * MathF.Tau / Sides); way[k] = new(c, s); }
        var at = mesh.Vertices; var corners = mesh.Indices;
        for (int i = 0; i + 2 < corners.Length; i += 3)
        {
            var a = at[(int)corners[i]].Position; var n = Vector3.Cross(at[(int)corners[i + 1]].Position - a, at[(int)corners[i + 2]].Position - a); if (n.Y < 0) n = -n; if (n.Y < 1e-6f) continue;
            // Towards the sun the ground rises by this much, so it falls on the side away from it.
            var slope = new Vector2(n.X, n.Z) / -n.Y; for (int k = 0; k < Sides; k++) falls[k] = MathF.Max(falls[k], Vector2.Dot(slope, way[k]));
        }
        return falls;
    }

    /// <param name="sun">The way to the sun or the moon.</param>
    public static bool Shades(Mesh ground, Vector3 sun)
    {
        float flat = MathF.Sqrt(sun.X * sun.X + sun.Z * sun.Z); if (flat < 1e-4f) return false; if (sun.Y <= .02f) return true;
        var falls = Falls.GetValue(ground, Measure); float at = (MathF.Atan2(sun.Z, sun.X) / MathF.Tau + 1) % 1 * Sides; int k = (int)at % Sides;
        return MathF.Max(falls[k], falls[(k + 1) % Sides]) * Between > sun.Y / flat * .9f;
    }
}
