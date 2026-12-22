using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// Measurements of the gorge and of the viaduct in the last level. Its arches stand because their wedges press on each
/// other, and each pier stands because the arches on both sides push it equally. Take one arch away and its neighbor
/// pushes the pier over.
/// </summary>
internal static class Viaduct
{
    public const int Spans = 4, Wedges = 9, Courses = 7;
    public const float Inner = 3, Outer = 3.9f, PierWidth = 2.4f, Depth = 2, Course = 1;
    public const float Pitch = 2 * Inner + PierWidth, Springing = Courses * Course, Deck = Springing + Outer;
    /// <summary>The hillside's foot, the bluff's edge and height, the gap between viaduct and cliffs, and the hill's height.</summary>
    public const float Back = -36, Front = 26.5f, Bluff = 6.4f, Shoulder = 5, Hill = 10;
    public const float SlabHeight = .45f, End = Spans * Pitch / 2, Road = Deck + SlabHeight;
    /// <summary>A stone that starts above this height and ends below it is down.</summary>
    public const float Line = Springing;
    public static readonly Vector3 WedgeCenter = new(0, (Inner + Outer) / 2, 0);

    public static readonly ConvexHull Wedge = MakeWedge();
    public static readonly ConvexHull SpireHull = ConvexHull.FromPoints(
        [new(-1, 0, -1), new(1, 0, -1), new(1, 0, 1), new(-1, 0, 1), new(0, 2.4f, 0)]);

    public static float ArchX(int span) => (span - (Spans - 1) / 2f) * Pitch;
    public static float PierX(int pier) => (pier - (Spans - 2) / 2f) * Pitch;

    private static ConvexHull MakeWedge()
    {
        // The sector's straight-sided wedge, centered on the +Y axis and moved to its own origin.
        var (s, c) = Exact.SinCos(Math.PI / Wedges / 2);
        Span<Vector3> points = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float r = (i & 1) == 0 ? Inner : Outer, side = (i & 2) == 0 ? -1 : 1, z = (i & 4) == 0 ? -Depth / 2 : Depth / 2;
            points[i] = new Vector3(side * r * (float)s, r * (float)c, z) - WedgeCenter;
        }
        return ConvexHull.FromPoints(points);
    }
}
