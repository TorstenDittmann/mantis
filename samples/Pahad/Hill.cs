using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// The ground: a hillside that climbs to the north in terraces, a stream that steps down them from a waterfall, and the
/// three rings of land that the mist gives up one after the other. North is -Z.
/// </summary>
internal static class Hill
{
    public const float Step = 1.9f, Half = 72;
    /// <summary>The old pipal tree in the middle of the village.</summary>
    public static readonly Vector2 Heart = new(-3, 4);
    /// <summary>The only way over the stream.</summary>
    public const float BridgeZ = 9;
    private static readonly TerrainNoise Bends = new(311, 0, new(38, 2.6f, 2), new(11, .5f, 2)), Bumps = new(97, 0, new TerrainLayer(7, .12f, 2));

    // Open land around the tree, then up the hill and over the stream, then the rest.
    private static readonly (Vector2 At, float Radius)[][] Rings =
    [
        [(new(-3, 5), 16.5f)],
        [(new(-3, 5), 16.5f), (new(-11, -8), 17), (new(20, 6), 14)],
        [(new(-3, 5), 16.5f), (new(-11, -8), 18), (new(20, 6), 16), (new(6, -20), 21), (new(-24, 6), 15), (new(24, -14), 15), (new(2, 22), 17)],
    ];
    public const int Lands = 3;

    private static readonly TerrainPath Bed = TerrainPath.Follow(Raw, Course(), width: 3.4f, shoulder: 2.1f, depth: .85f, smoothing: 1.6f, downhill: true);
    public static readonly River Stream = new(Bed, speed: 2.4f, freeboard: .22f) { Margin = 1.2f };

    private static Vector2[] Course()
    {
        var points = new Vector2[44];
        for (int i = 0; i < points.Length; i++)
        {
            float z = -62 + i * 3.1f;
            points[i] = new(11.5f + 3.1f * MathF.Sin(z * .115f) + 1.4f * MathF.Sin(z * .27f + 1), z);
        }
        return points;
    }

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    private static float Raw(float x, float z)
    {
        float bend = Bends.Height(x, z);
        // Each terrace is almost level and ends in a short steep bank.
        float climb = (30 - z) / 8.4f + bend * .42f - .0009f * x * x, floor = MathF.Floor(climb), part = climb - floor;
        float ground = Step * (floor + .1f * part + .9f * Smooth((part - .78f) / .22f));
        ground = MathF.Max(ground, -4 + .4f * ground) + Bumps.Height(x, z);
        // The flat place below the tree.
        float near = Smooth(1 - (Vector2.Distance(new(x, z), Heart) - 6.5f) / 4);
        ground += (6.15f - ground) * near;
        // The cliff that the water falls from, and the valley on the other three sides.
        ground += 11 * Smooth((-46 - z + bend) / 3.2f) + 6 * Smooth((-56 - z) / 12);
        float away = MathF.Max(MathF.Abs(x) - 42 - bend, 0), below = MathF.Max(z - 40 + bend, 0);
        return ground - .022f * away * away - .03f * below * below;
    }

    private static readonly float[] Grid = Sample();
    private const int Cells = 576;
    private const float Cell = 2 * Half / Cells;

    private static float[] Sample()
    {
        var grid = new float[(Cells + 1) * (Cells + 1)];
        for (int z = 0; z <= Cells; z++)
            for (int x = 0; x <= Cells; x++)
            {
                float px = x * Cell - Half, pz = z * Cell - Half;
                grid[z * (Cells + 1) + x] = Bed.Shape(px, pz, Raw(px, pz));
            }
        return grid;
    }

    public static float Height(float x, float z)
    {
        float u = Math.Clamp((x + Half) / Cell, 0, Cells - .001f), v = Math.Clamp((z + Half) / Cell, 0, Cells - .001f);
        int i = (int)u, j = (int)v, at = j * (Cells + 1) + i;
        (u, v) = (u - i, v - j);
        float a = Grid[at] + (Grid[at + 1] - Grid[at]) * u, b = Grid[at + Cells + 1] + (Grid[at + Cells + 2] - Grid[at + Cells + 1]) * u;
        return a + (b - a) * v;
    }

    public static float Height(Vector2 at) => Height(at.X, at.Y);
    public static Vector3 On(Vector2 at, float lift = 0) => new(at.X, Height(at) + lift, at.Y);

    public static Vector3 Normal(float x, float z)
    {
        const float d = .3f;
        return Vector3.Normalize(new(Height(x - d, z) - Height(x + d, z), 2 * d, Height(x, z - d) - Height(x, z + d)));
    }

    /// <summary>Distance to the middle of the stream, or something large far from it.</summary>
    public static float ToStream(float x, float z) => MathF.Abs(x - StreamX(z));

    private static readonly float[] Middles = [.. Enumerable.Range(0, 289).Select(i => Crossing(i * .5f - Half))];
    private static float Crossing(float z)
    {
        var points = Bed.Points;
        for (int i = 1; i < points.Count; i++)
            if (points[i].Z >= z) return float.Lerp(points[i - 1].X, points[i].X, Math.Clamp((z - points[i - 1].Z) / (points[i].Z - points[i - 1].Z), 0, 1));
        return points[^1].X;
    }

    public static float StreamX(float z)
    {
        float at = Math.Clamp((z + Half) * 2, 0, Middles.Length - 1.001f);
        int i = (int)at;
        return float.Lerp(Middles[i], Middles[i + 1], at - i);
    }

    /// <summary>How far a place lies inside the open land, in meters. Negative in the mist.</summary>
    public static float Inside(int lands, Vector2 at)
    {
        float best = float.NegativeInfinity;
        foreach (var (middle, radius) in Rings[Math.Clamp(lands, 1, Lands) - 1]) best = MathF.Max(best, radius - Vector2.Distance(at, middle));
        return best;
    }

    /// <summary>Where a ray first meets the ground.</summary>
    public static Vector2? Cast(Vector3 from, Vector3 way)
    {
        float last = 0;
        for (float t = 2; t < 260; t += .6f)
        {
            var p = from + way * t;
            if (MathF.Abs(p.X) > Half || MathF.Abs(p.Z) > Half || p.Y > Height(p.X, p.Z))
            {
                last = t;
                continue;
            }
            float low = last, high = t;
            for (int i = 0; i < 12; i++)
            {
                float middle = (low + high) / 2;
                p = from + way * middle;
                if (p.Y > Height(p.X, p.Z)) low = middle;
                else high = middle;
            }
            p = from + way * high;
            return new(MathF.Round(p.X * 16) / 16, MathF.Round(p.Z * 16) / 16);
        }
        return null;
    }
}
