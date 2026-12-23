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

    /// <summary>A place where the stream drops over an edge: the lip, the way it flows, how far down and half its width.</summary>
    public readonly record struct Fall(Vector3 Lip, Vector2 Way, float Drop, float Half);
    private static readonly List<Fall> Drops = [];
    /// <summary>The falls of the stream from the top of the hill to the valley.</summary>
    public static IReadOnlyList<Fall> Falls => Drops;
    private const float Freeboard = .2f;
    private static readonly TerrainPath Bed = Course();
    /// <summary>Boulders in the pools, which the current parts around.</summary>
    public static readonly Vector3[] Stones = Boulders();
    public static readonly River Stream = new(Bed, speed: 3, freeboard: Freeboard, Stones) { Margin = .9f };

    // The stream rests in a pool on every terrace and falls from its edge to the next.
    private static TerrainPath Course()
    {
        const float space = .42f;
        var points = new Vector3[317];
        var widths = new float[points.Length];
        float low = float.PositiveInfinity;
        for (int i = 0; i < points.Length; i++)
        {
            float z = -62 + i * space, x = 11.5f + 3.1f * MathF.Sin(z * .115f) + 1.4f * MathF.Sin(z * .27f + 1);
            points[i] = new(x, low = MathF.Min(low, Raw(x, z)), z);
        }
        Array.Fill(widths, 3.5f);
        for (int i = 1; i < points.Length - 1; i++)
        {
            int end = i;
            while (end < points.Length - 1 && points[end].Y - points[end + 1].Y > .3f * space) end++;
            float drop = points[i].Y - points[end].Y;
            if (end - i < 2 || drop < .7f) continue;
            var way = Vector2.Normalize(new(points[i + 1].X - points[i - 1].X, points[i + 1].Z - points[i - 1].Z));
            Drops.Add(new(points[i] - new Vector3(0, Freeboard, 0), way, drop, 1.25f));
            for (int k = i + 1; k <= end; k++) points[k].Y = points[end].Y;
            // Narrow over the edge, wide in the pool that the fall has dug.
            for (int k = Math.Max(0, i - 7); k < Math.Min(points.Length, i + 16); k++)
            {
                float from = (k - i) * space;
                widths[k] = from < .5f ? float.Lerp(2.75f, 3.5f, Smooth(-from / 2.4f)) : float.Lerp(2.75f, 4.1f, Smooth((from - .5f) / 1.6f) * Smooth((6.5f - from) / 3));
                if (from > 3.5f) widths[k] = MathF.Max(widths[k], 3.5f);
            }
            i = end;
        }
        return new(points, widths, shoulder: 1.7f, depth: .8f);
    }

    private static Vector3[] Boulders()
    {
        var random = new Random(23);
        List<Vector3> stones = [];
        foreach (var p in Bed.Points)
        {
            if (MathF.Abs(p.Z - BridgeZ) < 2.2f || p.Z < -44 || p.Z > 50 || random.Next(9) != 0) continue;
            if (Drops.Any(d => Vector2.Distance(new(d.Lip.X, d.Lip.Z), new(p.X, p.Z)) < 1.5f || p.Z > d.Lip.Z && p.Z < d.Lip.Z + 3)) continue;
            float size = .2f + .24f * random.NextSingle(), side = (random.Next(2) * 2 - 1) * (.45f + .7f * random.NextSingle());
            Vector2 at = new(p.X + side, p.Z);
            if (stones.All(s => Vector2.Distance(new(s.X, s.Y), at) > 1.8f)) stones.Add(new(at, size));
        }
        return [.. stones];
    }

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    private static float Raw(float x, float z)
    {
        float bend = Bends.Height(x, z);
        // Each terrace is almost level and ends in a short steep bank.
        float climb = (30 - z) / 8.4f + bend * .42f - .0009f * x * x, floor = MathF.Floor(climb), part = climb - floor;
        float ground = Step * (floor + .1f * part + .9f * Smooth((part - .82f) / .18f));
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

    /// <summary>Where the bank of a terrace runs, or null where the ground has none.</summary>
    public static (Vector2 At, float Low, float High)? Bank(int terrace, float x)
    {
        float z = 0;
        for (int i = 0; i < 14; i++) z = 30 - 8.4f * (terrace + .91f + .0009f * x * x - .42f * Bends.Height(x, z));
        if (MathF.Abs(z) > Half - 5) return null;
        // The flat place around the tree moves some of them.
        float best = 0, middle = z;
        for (float t = -2.4f; t <= 2.4f; t += .3f)
            if (Height(x, z + t - .6f) - Height(x, z + t + .6f) - .05f * MathF.Abs(t) is var steep && steep > best) (best, middle) = (steep, z + t);
        z = middle;
        float low = Height(x, z + 1.05f), high = Height(x, z - 1.05f);
        return high - low is > .8f and < 5 ? (new(x, z), low, high) : null;
    }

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
