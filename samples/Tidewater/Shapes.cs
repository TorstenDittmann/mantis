using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>Convex shapes that the simulation and the drawing share.</summary>
internal static class Shapes
{
    /// <summary>Hull of the boat, five meters long. The bow points along X.</summary>
    public static readonly ConvexHull Hull = ConvexHull.FromPoints(
    [
        new(2.7f, .5f, 0), new(1.7f, .48f, .62f), new(1.7f, .48f, -.62f), new(.2f, .42f, .92f), new(.2f, .42f, -.92f),
        new(-2.4f, .42f, .8f), new(-2.4f, .42f, -.8f), new(1.6f, -.36f, 0), new(.2f, -.38f, .52f), new(.2f, -.38f, -.52f),
        new(-2.3f, -.34f, .5f), new(-2.3f, -.34f, -.5f)
    ]);

    /// <summary>An uneven boulder.</summary>
    public static ConvexHull Rock(float radius, int seed)
    {
        // Twenty directions of a dodecahedron, each with its own distance.
        const float a = .577350269f, b = .356822090f, c = .934172359f;
        ReadOnlySpan<Vector3> corners =
        [
            new(a, a, a), new(a, a, -a), new(a, -a, a), new(a, -a, -a), new(-a, a, a), new(-a, a, -a), new(-a, -a, a), new(-a, -a, -a),
            new(0, b, c), new(0, b, -c), new(0, -b, c), new(0, -b, -c), new(b, c, 0), new(b, -c, 0), new(-b, c, 0), new(-b, -c, 0),
            new(c, 0, b), new(c, 0, -b), new(-c, 0, b), new(-c, 0, -b)
        ];
        var points = new Vector3[corners.Length];
        uint state = (uint)seed * 2654435761u + 1;
        for (int i = 0; i < points.Length; i++)
        {
            state = state * 1664525 + 1013904223;
            float length = .78f + .34f * (state >> 16) / 65535f;
            points[i] = corners[i] * radius * length * new Vector3(1.1f, .85f, 1);
        }
        return ConvexHull.FromPoints(points);
    }
}
