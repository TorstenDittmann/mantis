using System.Numerics;
using Mantis.Core;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The lie of the land: a stony ridge that climbs to the foot of a cliff, and a summit with a cairn above it. -Z leads up. The
/// scanned cliff stands at the origin, and everything falls away into the clouds. A pure function of the position.
/// </summary>
internal static class Peak
{
    /// <summary>Height of the foot of the cliff. The walk starts near zero.</summary>
    public const float Foot = 9;
    /// <summary>Where the lowest rock of the scan stands, a little below the ground.</summary>
    public const float Rock = Foot - .35f;
    /// <summary>The ground on top.</summary>
    public const float Crest = Rock + 10.15f;
    public const float Clouds = -13;
    public static readonly Vector2 Start = new(1.5f, 50), Cairn = new(2.6f, -25), Outlook = new(3.2f, -8.5f);

    private static readonly TerrainNoise Swell = new(71, 0, new TerrainLayer(19, 1.15f, 2));
    private static readonly TerrainNoise Bumps = new(72, 0, new TerrainLayer(3.1f, .27f, 3));
    private static readonly TerrainNoise Crags = new(73, 0, new TerrainLayer(15, 3.4f, 4, Ridged: true));
    private static readonly TerrainNoise Drifts = new(74, 0, new TerrainLayer(9, 1, 3));

    /// <summary>The way that the least stones lie on.</summary>
    public static readonly Vector2[] Way = [Start, new(-1.5f, 41), new(-3.4f, 32), new(.6f, 23), new(3.4f, 14.5f), new(.9f, 6), new(.3f, 2.2f)];

    private static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Where the cliff ends and the summit begins.</summary>
    public static float Edge(float x)
    {
        float aside = -3.4f - .06f * Max(0, Abs(x) - 5) * Abs(x) * .3f;
        return float.Lerp(Wall.Back(x), Max(aside, -30), Smooth(4, 4.9f, Abs(x)));
    }

    public static float Aside(float x, float z)
    {
        float best = float.MaxValue;
        var p = new Vector2(x, z);
        for (int i = 1; i < Way.Length; i++)
        {
            Vector2 a = Way[i - 1], ab = Way[i] - a;
            float t = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
            best = MathF.Min(best, Vector2.DistanceSquared(p, a + ab * t));
        }
        return Sqrt(best);
    }

    public static float Height(float x, float z)
    {
        float edge = Edge(x), ax = Abs(x);
        float bumps = Bumps.Height(x, z), swell = Swell.Height(x, z), crags = Crags.Height(x, z);
        // Below: a slope to the foot of the wall, almost level in front of it.
        float slope = .185f * Max(0, z - 3.5f);
        float calm = Smooth(.4f, 2.4f, Aside(x, z));
        float below = Foot - slope + (swell + crags * .10f * calm) * Smooth(2, 9, z) + bumps * float.Lerp(.55f, 1.15f, calm) * Smooth(.5f, 3, z);
        below -= .012f * Pow(Max(0, ax - 9), 2) + Max(0, z - 56) * .55f + crags * .5f * Smooth(10, 22, ax);
        // Above: snow and broken rock up to the cairn.
        float dome = 1.9f * Smooth(-3, -22, z), rim = Smooth(edge - 2.2f, edge - 4.5f, z);
        float above = Crest + dome + (swell * .45f + bumps * .8f + crags * .16f) * rim;
        above -= .055f * Pow(Max(0, ax - 9), 2) + .035f * Pow(Max(0, -33 - z), 2);
        // Inside the shell of the scan the ground stays below its rock, except on top, where snow covers both.
        if (ax < 4.9f && z < edge + .3f && Wall.Above(x, z) is { } top)
            return Rock + top > Crest - .5f ? MathF.Max(above, Rock + top + .02f) : MathF.Max(below, Rock + top - .4f);
        return z < edge ? above : z > edge + .45f ? below : float.Lerp(above, below, (z - edge) / .45f);
    }

    public static readonly TerrainMaterials Ground = new(
        new TerrainMaterial("scree"),
        new TerrainMaterial("stones", Mask: (x, z) => Math.Clamp(.12f + Drifts.Height(x + 60, z) * 1.5f, 0, 1) * Smooth(.3f, 1.5f, Aside(x, z))),
        new TerrainMaterial("bedrock", Slope: TerrainBand.Above(1.0f, .5f)),
        new TerrainMaterial("snow", Slope: TerrainBand.Below(1.0f, .4f), Mask: Snow));

    /// <summary>Drifts below the wall, closed snow on top.</summary>
    public static float Snow(float x, float z) => z < Edge(x) + .3f
        ? Math.Clamp(.72f + Drifts.Height(x, z) * .55f, 0, 1)
        : Math.Clamp(-.12f + Drifts.Height(x, z) * .95f + .35f * Smooth(30, 3, z), 0, 1);

    /// <summary>A random number from 0 to 1 for a place.</summary>
    public static float Pick(Vector3 p, int seed)
    {
        uint h = (uint)((int)Floor(p.X * 64) * 374761393 + (int)Floor(p.Z * 64) * 668265263 + seed * 974634777);
        h = (h ^ h >> 13) * 1274126177;
        return ((h ^ h >> 16) & 0xffffff) / 16777216f;
    }

    private static float Free(Vector3 p, float room) =>
        p.Z < 3.2f && p.Z > Edge(p.X) - .8f || Vector2.Distance(new(p.X, p.Z), Cairn) < 1.8f || Vector2.Distance(new(p.X, p.Z), Outlook) < 1.6f && room > .3f ? 0
        : p.Z > 0 ? Smooth(room * .7f, room * 1.3f, Aside(p.X, p.Z)) : Smooth(room * .6f, room * 1.4f, Math.Abs(p.X - 1.6f) - .2f);

    /// <summary>Boulders beside the way, large enough to stop a walker.</summary>
    public static readonly TerrainScatter Boulders = new(41, 3.4f, (p, slope) => slope > 1.4f ? 0 : .5f * Free(p, 1.7f) * (p.Z < 0 ? .45f : 1)) { Jitter = 1, MinScale = .5f, MaxScale = 1.5f };
    public static readonly TerrainScatter Stones = new(42, 1.15f, (p, slope) => slope > 1.5f ? 0 : .5f * Free(p, .75f) * (p.Z < 0 ? .3f : 1)) { Jitter = 1, MinScale = .10f, MaxScale = .42f };
    /// <summary>Rubble that a boot steps over.</summary>
    public static readonly TerrainScatter Pebbles = new(43, .27f, (p, slope) => slope > 1.5f ? 0 : p.Z < Edge(p.X) + .3f ? .08f : .6f) { Jitter = 1, MinScale = .018f, MaxScale = .075f };
}
