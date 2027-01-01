using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// The lie of the land. A trail leads north from the trailhead through dense forest into a clearing, climbs a wooded
/// slope and ends at a cairn on a mountain ridge. -Z is north. Everything here is a pure function of the position, so a
/// tile that comes back has the same ground and the same trees.
/// </summary>
internal static class Valley
{
    /// <summary>Ground is resident up to this distance from the traveller.</summary>
    public const float Radius = 224;
    /// <summary>The plants of a tile are placed this far before they come into reach, on worker threads.</summary>
    public const float Ahead = 16;
    /// <summary>Usual distance between two trees. The one number to change when the forest costs too much.</summary>
    public const float TreeSpacing = 3.2f;
    public const float Crest = 50;
    public static readonly Vector2 Clearing = new(24, -158);
    public const float ClearingSize = 34;

    private static readonly TerrainNoise Hills = new(313, 5, new(84, 7, 3), new(13, .7f, 2));
    private static readonly TerrainNoise Crags = new(47, 0, new TerrainLayer(52, 9, 4, Ridged: true));
    private static readonly TerrainNoise Peaks = new(9, 0, new TerrainLayer(1150, 300, 6, Ridged: true));
    private static readonly TerrainNoise Groves = new(77, 0, new TerrainLayer(31, 1, 2));
    private static readonly TerrainNoise Edges = new(78, 0, new TerrainLayer(17, 6, 2));

    /// <summary>The line of the trail from the trailhead to the cairn.</summary>
    public static readonly Vector2[] Walk =
    [
        new(0, 0), new(-5, -18), new(3, -36), new(17, -52), new(20, -72), new(7, -90), new(4, -108), new(14, -126), new(22, -146), new(30, -166),
        new(46, -184), new(64, -190), new(82, -197), new(94, -206), new(90, -216), new(68, -223), new(44, -231), new(22, -240), new(14, -254), new(-2, -263), new(-22, -265), new(-42, -262)
    ];
    /// <summary>The trail, worn into the slope.</summary>
    public static readonly TerrainPath Trail = TerrainPath.Follow(Wild, Walk, width: 1.8f, shoulder: 2.2f, smoothing: 44);

    public static readonly TerrainMaterials Ground = new(
        new TerrainMaterial("needles"),
        new TerrainMaterial("moss", Mask: (x, z) => Math.Clamp(1.15f - Shade(x, z) * 1.3f + Groves.Height(x * 2.3f, z * 2.3f) * .35f, 0, 1)),
        new TerrainMaterial("rock", Slope: TerrainBand.Above(1.05f, .35f)),
        new TerrainMaterial("trail", Mask: (x, z) => Trail.Coverage(x, z) * .95f)) { ParallelMasks = true };

    public static float Height(float x, float z) => Trail.Shape(x, z, Wild(x, z));

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    /// <summary>Distance south of the crest of the ridge.</summary>
    private static float South(float x, float z) => z + 264 + 1.2f * Hills.Height(x * .7f, 500);

    private static float Wild(float x, float z)
    {
        float south = South(x, z), side = south > 0 ? Smooth(1 - south / 118) : Smooth(1 + south / 96);
        // The valley behind the ridge lies lower than this one.
        float height = Hills.Height(x, z) * (1 - .6f * side) + side * Crest + (side - 1) * (south < 0 ? 26 : 0);
        height += Crags.Height(x, z) * side * side * .8f;
        // The floor of the clearing is almost flat.
        float open = Smooth(1.5f - Vector2.Distance(new(x, z), Clearing) / ClearingSize);
        height += (9 + Hills.Height(x, z) * .12f - height) * open * .85f;
        // Mountains stand around, too far away to reach.
        float far = Smooth((Vector2.Distance(new(x, z), new(0, -150)) - 460) / 1500);
        return far == 0 ? height : height + far * MathF.Max(0, 40 + Peaks.Height(x, z));
    }

    /// <summary>1 in closed forest, 0 in the open: in the clearing and above the trees.</summary>
    public static float Shade(float x, float z)
    {
        // A gradient component is at most one. Interpolating the four dots and scaling
        // by 1.5 bounds each octave by 3, so |Edges| <= 9 and |Hills| <= 50.75.
        // Outside these margins both smooth steps have already saturated.
        float distance = Vector2.Distance(new(x, z), Clearing);
        bool forest = distance > ClearingSize + 13;
        bool below = MathF.Abs(z + 264) > 120;
        if (forest && below) return 1;
        float noise = Edges.Height(x, z);
        float edge = forest ? 1 : Smooth((distance + noise - ClearingSize) / 7 + .5f);
        if (below || edge == 0) return edge;
        return edge * Smooth((MathF.Abs(South(x, z)) - 27 + noise * .8f) / 22);
    }

    public static float Room(float x, float z, float from) => Trail.Nearest(x, z, out float distance, out _) ? Math.Clamp((distance - from) * 2, 0, 1) : 1;

    /// <summary>Distance from the trail at any range, for large things that must not reach onto it.</summary>
    private static float Aside(Vector3 p)
    {
        float best = float.MaxValue;
        foreach (var point in Trail.Points) best = MathF.Min(best, Vector2.DistanceSquared(new(p.X, p.Z), new(point.X, point.Z)));
        return MathF.Sqrt(best);
    }

    /// <summary>The pile of stones at the end of the trail.</summary>
    public static readonly Vector3 Cairn = new(-44.5f, Height(-44.5f, -263.2f), -263.2f);

    // ---- Trees

    public const int Kinds = 4;

    /// <summary>
    /// The trees of one kind: 0 tall, 1 wide, 2 bare below, 3 young. All kinds share one grid of places and each place
    /// belongs to one kind, so no two trees stand in each other.
    /// </summary>
    public static TerrainScatter Trees(int kind) => new(3, TreeSpacing, (p, slope) => Kind(p) == kind ? Density(p, slope) : 0)
        { Jitter = .75f, MinScale = kind == 3 ? .55f : .78f, MaxScale = kind == 3 ? 1.15f : 1.22f };

    private static float Density(Vector3 p, float slope)
    {
        if (slope > 1.15f || Room(p.X, p.Z, 1.5f) == 0) return 0;
        float shade = Shade(p.X, p.Z);
        return shade * Math.Clamp(.8f + Groves.Height(p.X, p.Z) * .35f, .35f, .97f);
    }

    private static int Kind(Vector3 p)
    {
        // Young trees grow where there is light.
        float shade = Shade(p.X, p.Z), pick = Pick(p, 1);
        if (pick < .16f + .7f * (1 - shade)) return 3;
        pick = Pick(p, 2);
        return pick < .4f ? 0 : pick < .66f ? 1 : 2;
    }

    /// <summary>A random number from 0 to 1 for a place.</summary>
    public static float Pick(Vector3 p, int seed)
    {
        uint h = (uint)((int)MathF.Floor(p.X * 64) * 374761393 + (int)MathF.Floor(p.Z * 64) * 668265263 + seed * 974634777);
        h = (h ^ h >> 13) * 1274126177;
        return ((h ^ h >> 16) & 0xffffff) / 16777216f;
    }

    /// <summary>Half the width of a trunk at scale 1, by kind.</summary>
    public static readonly float[] Trunk = [.24f, .24f, .2f, .09f];

    // ---- Everything lower

    public static readonly TerrainScatter Ferns = new(11, 1.15f, (p, slope) => slope > .9f ? 0 :
        Room(p.X, p.Z, .95f) * Shade(p.X, p.Z) * Math.Clamp(Groves.Height(p.X * 1.7f + 90, p.Z * 1.7f) * 1.5f + .4f, .04f, .85f)) { MinScale = .7f, MaxScale = 1.6f };
    /// <summary>Tall grass of the clearing. It thins out below the trees.</summary>
    public static readonly TerrainScatter Meadow = new(12, .36f, (p, slope) => slope > .9f ? 0 :
        Room(p.X, p.Z, .5f) * (1 - Shade(p.X, p.Z)) * (p.Y > 30 ? .28f : .92f)) { Jitter = 1, MinScale = .55f, MaxScale = 1.3f };
    /// <summary>Short tufts along the trail and on the forest floor.</summary>
    public static readonly TerrainScatter Tufts = new(13, .8f, (p, slope) => slope > 1 ? 0 :
        Room(p.X, p.Z, .55f) * Math.Clamp(.18f - Groves.Height(p.X * 2 + 40, p.Z * 2) * .5f, .03f, .6f)) { Jitter = 1, MinScale = .3f, MaxScale = .65f };
    public static readonly TerrainScatter Flowers = new(14, .9f, (p, slope) => slope > .8f ? 0 :
        Room(p.X, p.Z, .7f) * (1 - Shade(p.X, p.Z)) * Math.Clamp(Groves.Height(p.X * 3, p.Z * 3 + 70) * 1.4f, 0, .7f)) { Jitter = 1, MinScale = .7f, MaxScale = 1.3f };

    /// <summary>Mossy stones, more of them towards the ridge.</summary>
    public static TerrainScatter Stones(int kind) => new(21, 6.5f, (p, slope) => (int)(Pick(p, 3) * 3) != kind ? 0 :
        Aside(p) < 2.4f || Vector2.Distance(new(p.X, p.Z), Walk[^1]) < 7 ? 0 : p.Y > 34 ? .42f : .13f) { Jitter = 1, MinScale = .35f, MaxScale = 1.5f };
    public static readonly TerrainScatter Logs = new(22, 11, (p, slope) => slope > .5f || Aside(p) < 4.2f ? 0 : Shade(p.X, p.Z) * .3f) { Jitter = 1, MinScale = 1.1f, MaxScale = 2.4f };
    public static readonly TerrainScatter Stumps = new(23, 9, (p, slope) => slope > .7f || Aside(p) < 2 ? 0 : Shade(p.X, p.Z) * .18f) { Jitter = 1, MinScale = .7f, MaxScale = 1.3f };
}
