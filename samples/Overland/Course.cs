using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// The ground: hills with a track from a quarry to a yard. Mounds on alternating sides twist the truck, a dry riverbed
/// is strewn with stones, and the track climbs a hill before it ends.
/// </summary>
internal static class Course
{
    public const float Cell = .5f, TrackWidth = 4.6f;
    private static readonly TerrainNoise Hills = new(2608, 3, new(85, 7, 3), new(13, .5f, 2));
    private static readonly TerrainNoise Bumps = new(304, 0, new TerrainLayer(3.4f, .13f, 2));

    private static readonly Vector2[] Way =
    [
        new(0, -8), new(0, 12), new(4, 34), new(16, 54), new(38, 64), new(62, 62), new(82, 48), new(98, 30), new(120, 24), new(142, 34), new(152, 54), new(152, 76)
    ];

    // The hill that the track climbs after the river.
    private static float Land(float x, float z)
    {
        float dx = x - 104, dz = z - 26, away = Math.Clamp(1 - (dx * dx + dz * dz) / (34 * 34), 0, 1);
        return Hills.Height(x, z) + 9 * away * away * (3 - 2 * away);
    }

    public static readonly TerrainPath Track = TerrainPath.Follow(Land, Way, TrackWidth, shoulder: 5, smoothing: 7);

    private static readonly TerrainPath River = TerrainPath.Follow((x, z) => Track.Shape(x, z, Land(x, z)),
        [new(50, 130), new(46, 96), new(49, 64), new(54, 34), new(46, 0), new(50, -40)], width: 7, shoulder: 4, depth: 1.1f, smoothing: 10);

    // Left and right in turn, a little closer together than the axles.
    private static readonly (Vector2 At, float Height)[] Mounds = [.. Enumerable.Range(0, 9).Select(i => (At(31 + i * 2.1f, i % 2 == 0 ? 1.1f : -1.1f), .34f))];
    private const float MoundRadius = 1.5f;

    public static float Height(float x, float z)
    {
        float y = River.Shape(x, z, Track.Shape(x, z, Land(x, z))) + Bumps.Height(x, z);
        foreach (var (at, height) in Mounds)
        {
            float dx = x - at.X, dz = z - at.Y, near = 1 - (dx * dx + dz * dz) / (MoundRadius * MoundRadius);
            if (near > 0) y += height * near * near * (3 - 2 * near);
        }
        return y;
    }

    /// <summary>A point beside the track, that many units along it and to its left.</summary>
    public static Vector2 At(float along, float left = 0)
    {
        var (at, ahead) = Follow(along);
        return at + new Vector2(ahead.Y, -ahead.X) * left;
    }

    /// <summary>A point on the track and the direction in which it goes on.</summary>
    public static (Vector2 At, Vector2 Ahead) Follow(float along)
    {
        var points = Track.Points;
        for (int i = 1; ; i++)
        {
            Vector2 a = new(points[i - 1].X, points[i - 1].Z), d = new Vector2(points[i].X, points[i].Z) - a;
            float length = MathF.Sqrt(d.X * d.X + d.Y * d.Y);
            if (along <= length || i == points.Count - 1) return (a + d * (MathF.Min(along, length) / length), d / length);
            along -= length;
        }
    }

    public static readonly float Length = Measure();

    private static float Measure()
    {
        float length = 0;
        for (int i = 1; i < Track.Points.Count; i++)
        {
            float x = Track.Points[i].X - Track.Points[i - 1].X, z = Track.Points[i].Z - Track.Points[i - 1].Z;
            length += MathF.Sqrt(x * x + z * z);
        }
        return length;
    }

    /// <summary>How far along the track a position is.</summary>
    public static float Along(Vector2 p)
    {
        float best = float.PositiveInfinity, at = 0, passed = 0;
        for (int i = 1; i < Track.Points.Count; i++)
        {
            Vector2 a = new(Track.Points[i - 1].X, Track.Points[i - 1].Z), d = new Vector2(Track.Points[i].X, Track.Points[i].Z) - a;
            float length = MathF.Sqrt(d.X * d.X + d.Y * d.Y), t = Math.Clamp((d.X * (p.X - a.X) + d.Y * (p.Y - a.Y)) / (length * length), 0, 1);
            var gap = p - a - d * t;
            float distance = gap.X * gap.X + gap.Y * gap.Y;
            if (distance < best) (best, at) = (distance, passed + t * length);
            passed += length;
        }
        return at;
    }

    /// <summary>Where the gates stand along the track.</summary>
    public static readonly float[] Gates = [26, 55, 78, 104, 142, 176];

    /// <summary>Where the shed of the yard stands, beside the end of the track.</summary>
    public static Vector2 Shed => At(Length - 7, 8);

    /// <summary>Grass, rock where it is steep, gravel in the riverbed and dirt on the track.</summary>
    public static readonly TerrainMaterials Materials = new(
        new TerrainMaterial("grass"),
        new TerrainMaterial("rock", Slope: TerrainBand.Above(.8f, .3f)),
        new TerrainMaterial("gravel", Mask: River.Coverage),
        // The river has washed the track away.
        new TerrainMaterial("dirt", Mask: (x, z) => Track.Coverage(x, z) * (1 - River.Coverage(x, z)))) { ParallelMasks = true };

    private static readonly TerrainNoise Groves = new(91, 0, new TerrainLayer(36, 1, 2));

    // Nothing grows on the track or in the river.
    private static float Room(Vector3 at, float slope) =>
        slope > .75f || Vector2.Distance(new(at.X, at.Z), Shed) < 8 ? 0 : Math.Clamp(1 - 2 * MathF.Max(Track.Coverage(at.X, at.Z), River.Coverage(at.X, at.Z)), 0, 1);

    public static readonly TerrainScatter Grass = new(1, .75f, (p, slope) => Room(p, slope) * .8f) { MinScale = .6f, MaxScale = 1.3f };
    /// <summary>Trees stop the truck, so the game adds their trunks as bodies.</summary>
    public static readonly TerrainScatter Pines = new(3, 4, (p, slope) => Room(p, slope) > .99f ? Math.Clamp(Groves.Height(p.X, p.Z) * 3 - .1f, 0, .75f) : 0)
        { Jitter = .6f, MinScale = .8f, MaxScale = 1.7f };

    /// <summary>Loose stones in the riverbed, across the track.</summary>
    public static IEnumerable<(Vector2 At, float Size, float Turn)> Stones()
    {
        // The river crosses here.
        float ford = Along(new(49, 64));
        for (int i = 0; i < 26; i++)
        {
            int a = i * 7919 % 101, b = i * 6101 % 103, c = i * 4513 % 97;
            yield return (At(ford - 3.4f + a * .068f, b * .058f - 3), .09f + c * .0014f, c * .06f);
        }
    }
}
