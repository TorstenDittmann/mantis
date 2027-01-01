using System.Collections.Concurrent;
using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Something round that stands in the way: a trunk, a boulder, a post.</summary>
internal readonly record struct Pillar(Vector3 Foot, float Radius, float Height, int Kind)
{
    public const int Trunk = 0, Boulder = 1, Post = 2;
    /// <summary>A number of its own, for looks.</summary>
    public int Seed => (int)MathF.Round(Foot.X * 7.3f) * 31 + (int)MathF.Round(Foot.Z * 5.1f);
}

/// <summary>A turned box. One bumps into its sides and stands on its top. Steps of up to 45 centimetres are climbed.</summary>
internal readonly record struct Block(Vector3 Middle, Vector3 Half, Vector3 Front, Vector4 Color)
{
    public float Top => Middle.Y + Half.Y;
    public float Bottom => Middle.Y - Half.Y;
    /// <summary>A point as metres right of and ahead of the middle.</summary>
    public (float X, float Z) Inside(Vector3 p) => ((p.X - Middle.X) * -Front.Z + (p.Z - Middle.Z) * Front.X, (p.X - Middle.X) * Front.X + (p.Z - Middle.Z) * Front.Z);
}

/// <summary>
/// Where one can stand, for every body. It is the same for every game and never changes, so it is made once, piece by piece,
/// when somebody comes near. The heights are the triangles that the picture shows.
/// </summary>
internal static class Ground
{
    public const float Step = .45f;
    private const int Tile = 32, Chunk = 16;
    private static readonly ConcurrentDictionary<(int, int), float[]> Heights = [];
    private static readonly ConcurrentDictionary<(int, int), (Pillar[] Pillars, Block[] Blocks)> Chunks = [];
    private static readonly Lazy<Dictionary<(int, int), List<Block>>> Sorted = new(Sort);

    private static int Down(float x) => (int)MathF.Floor(x);

    /// <summary>The height at a whole metre.</summary>
    public static float Corner(float x, float z) => Corner((int)x, (int)z);
    private static float Corner(int x, int z)
    {
        var key = (x >> 5, z >> 5);
        return (Heights.TryGetValue(key, out var tile) ? tile : Learn(key))[(z & 31) * Tile + (x & 31)];
    }

    private static float[] Learn((int X, int Z) key)
    {
        var tile = new float[Tile * Tile];
        // Who asks for it here waits for it.
        Backstage.For(0, Tile, k => { for (int i = 0; i < Tile; i++) tile[k * Tile + i] = Isle.Shape(key.X * Tile + i, key.Z * Tile + k); });
        return Heights[key] = tile;
    }

    /// <summary>Whether the heights of a square of 32 metres and of those around it are known, so that a picture can take them without waiting.</summary>
    public static bool Known(int x, int z) { for (int k = -1; k <= 1; k++) for (int i = -1; i <= 1; i++) if (!Heights.ContainsKey((x + i, z + k))) return false; return true; }

    /// <summary>Find them out, on any thread.</summary>
    public static void Learn(int x, int z) { for (int k = -1; k <= 1; k++) for (int i = -1; i <= 1; i++) if (!Heights.ContainsKey((x + i, z + k))) Learn((x + i, z + k)); }

    /// <summary>How high the land is, without anything that stands on it.</summary>
    public static float Height(float x, float z)
    {
        int i = Down(x), k = Down(z);
        float u = x - i, v = z - k, a = Corner(i, k), d = Corner(i + 1, k + 1);
        if (u >= v) { float b = Corner(i + 1, k); return a + u * (b - a) + v * (d - b); }
        float c = Corner(i, k + 1);
        return a + v * (c - a) + u * (d - c);
    }

    /// <summary>A point on the land.</summary>
    public static Vector3 On(Vector3 p, float above = 0) => p with { Y = Height(p.X, p.Z) + above };

    /// <summary>How steep the land is: metres up for each metre forward.</summary>
    public static float Slope(float x, float z) { float a = Height(x + .5f, z) - Height(x - .5f, z), b = Height(x, z + .5f) - Height(x, z - .5f); return MathF.Sqrt(a * a + b * b); }

    /// <summary>The highest floor that somebody with his feet at this height stands on: land, or the top of a block.</summary>
    public static float Floor(Vector3 p)
    {
        float best = Height(p.X, p.Z);
        foreach (var b in Near(p).Blocks)
        {
            if (b.Top <= best || b.Top > p.Y + Step) continue;
            var (x, z) = b.Inside(p);
            if (MathF.Abs(x) <= b.Half.X && MathF.Abs(z) <= b.Half.Z) best = b.Top;
        }
        return best;
    }

    /// <summary>What stands within eight metres.</summary>
    public static IEnumerable<Pillar> Around(Vector3 p)
    {
        int x = Down((p.X - 8) / Chunk), z = Down((p.Z - 8) / Chunk);
        for (int i = 0; i < 2; i++)
            for (int k = 0; k < 2; k++)
                foreach (var pillar in In(x + i, z + k).Pillars) yield return pillar;
    }

    /// <summary>The trees, stones and blocks of one square of 16 metres. A block is listed in every square that it touches.</summary>
    public static (Pillar[] Pillars, Block[] Blocks) In(int x, int z)
    {
        if (Chunks.TryGetValue((x, z), out var made)) return made;
        var blocks = Sorted.Value.TryGetValue((x, z), out var list) ? list.ToArray() : [];
        return Chunks[(x, z)] = (Forest.Plant(x * Chunk, z * Chunk, Chunk), [.. blocks, .. Forest.Logs(x * Chunk, z * Chunk, Chunk)]);
    }
    private static (Pillar[] Pillars, Block[] Blocks) Near(Vector3 p) => In(Down(p.X / Chunk), Down(p.Z / Chunk));

    private static Dictionary<(int, int), List<Block>> Sort()
    {
        var all = new Dictionary<(int, int), List<Block>>();
        foreach (var place in Isle.Places)
            foreach (var b in place.Plan.Blocks)
            {
                float reach = b.Half.X + b.Half.Z + 1;
                for (int x = Down((b.Middle.X - reach) / Chunk); x <= Down((b.Middle.X + reach) / Chunk); x++)
                    for (int z = Down((b.Middle.Z - reach) / Chunk); z <= Down((b.Middle.Z + reach) / Chunk); z++)
                    { if (!all.TryGetValue((x, z), out var list)) all[(x, z)] = list = []; list.Add(b); }
            }
        return all;
    }

    /// <summary>Whether somebody at this place stands in the sea or in the lagoon, too deep to walk.</summary>
    public static bool Deep(Vector3 p)
    {
        float land = Height(p.X, p.Z); return Lagoon.Edge(p.X, p.Z) < 0 && land < Lagoon.Level - .9f && Floor(p) < Lagoon.Level - .9f || land < Isle.Sea - 1.1f && Floor(p) < Isle.Sea - 1.1f;
    }

    /// <summary>Walk: slide along what stands in the way, climb steps, and stop at cliffs and deep water.</summary>
    public static Vector3 Walk(Vector3 from, Vector3 by, float radius)
    {
        var p = from + Flat(by);
        float land = Height(from.X, from.Z);
        // Too steep to climb: only the part of the step along the slope is left.
        float went = Length(Flat(by));
        if (went > 1e-5f && from.Y < land + .3f && Height(p.X, p.Z) > land + went * Isle.Steepest)
        {
            var up = Unit(new(Height(from.X + .6f, from.Z) - Height(from.X - .6f, from.Z), 0, Height(from.X, from.Z + .6f) - Height(from.X, from.Z - .6f)));
            p -= Scale(up, MathF.Max(0, Dot(Flat(by), up)));
            if (Height(p.X, p.Z) > land + went * Isle.Steepest) p = from;
        }
        for (int round = 0; round < 2; round++)
        {
            foreach (var pillar in Around(p))
            {
                float far = Far(p, pillar.Foot), least = pillar.Radius + radius;
                if (far >= least || from.Y > pillar.Foot.Y + pillar.Height) continue;
                var away = far > 1e-4f ? Scale(Flat(p - pillar.Foot), 1 / far) : new Vector3(1, 0, 0);
                p = pillar.Foot + Scale(away, least);
            }
            foreach (var b in Near(p).Blocks)
            {
                if (b.Top <= from.Y + Step || b.Bottom >= from.Y + 1.7f) continue;
                var (x, z) = b.Inside(p);
                float outX = b.Half.X + radius - MathF.Abs(x), outZ = b.Half.Z + radius - MathF.Abs(z);
                if (outX <= 0 || outZ <= 0) continue;
                var right = Right(b.Front);
                p += outX < outZ ? Scale(right, x < 0 ? -outX : outX) : Scale(b.Front, z < 0 ? -outZ : outZ);
            }
        }
        if (Deep(p with { Y = from.Y })) p = from;
        return p with { Y = Floor(p with { Y = from.Y }) };
    }

    /// <summary>Whether somebody this wide can stand here without touching anything. Between two walls that are too close <see cref="Walk"/> is pushed to and fro and may end where it began.</summary>
    public static bool Free(Vector3 p, float radius)
    {
        foreach (var pillar in Around(p)) if (p.Y <= pillar.Foot.Y + pillar.Height && Far(p, pillar.Foot) < pillar.Radius + radius) return false;
        foreach (var b in Near(p).Blocks) { if (b.Top <= p.Y + Step || b.Bottom >= p.Y + 1.7f) continue; var (x, z) = b.Inside(p); if (b.Half.X + radius > MathF.Abs(x) && b.Half.Z + radius > MathF.Abs(z)) return false; }
        return true;
    }

    /// <summary>Whether a trunk, a stone or a wall hides one point from another.</summary>
    public static bool Hidden(Vector3 a, Vector3 b)
    {
        float far = Far(a, b);
        for (float s = 2; s < far; s += 4)
        {
            var at = Mix(a, b, s / far);
            foreach (var pillar in Around(at))
                if (SegmentFar(pillar.Foot, a, b) < pillar.Radius * .8f && pillar.Foot.Y + pillar.Height > at.Y) return true;
            foreach (var w in Near(at).Blocks)
            {
                var (x, z) = w.Inside(at);
                if (MathF.Abs(x) < w.Half.X + 1.5f && MathF.Abs(z) < w.Half.Z + 1.5f && w.Top > at.Y && w.Bottom < at.Y && MathF.Min(w.Half.X, w.Half.Z) < 1) return true;
            }
        }
        return false;
    }

    /// <summary>Whether a wall that is higher than the eyes stands between them and a point. What lies lower, what hangs above and what is as thin as a post does not count.</summary>
    public static bool Walled(Vector3 eyes, Vector3 to)
    {
        float far = Far(eyes, to); var last = (int.MinValue, 0);
        for (float s = 0; s <= far; s += Chunk / 4f)
        {
            var at = Mix(eyes, to, far < .01f ? 0 : s / far); var chunk = (Down(at.X / Chunk), Down(at.Z / Chunk)); if (chunk == last) continue; last = chunk;
            foreach (var b in In(chunk.Item1, chunk.Item2).Blocks)
            {
                if (b.Top < eyes.Y + .2f || b.Bottom > eyes.Y || MathF.Max(b.Half.X, b.Half.Z) < .35f) continue; var (x0, z0) = b.Inside(eyes); var (x1, z1) = b.Inside(to); float from = 0, until = 1;
                bool Slab(float p, float q, float half) { float d = q - p; if (MathF.Abs(d) < 1e-5f) return MathF.Abs(p) < half; float u = (-half - p) / d, v = (half - p) / d; from = MathF.Max(from, MathF.Min(u, v)); until = MathF.Min(until, MathF.Max(u, v)); return from < until; }
                if (!Slab(x0, x1, b.Half.X) || !Slab(z0, z1, b.Half.Z) || from <= 0) continue; float y = eyes.Y + (to.Y - eyes.Y) * (from + until) / 2; if (y < b.Top && y > b.Bottom) return true;
            }
        }
        return false;
    }

    public static float SegmentFar(Vector3 p, Vector3 a, Vector3 b)
    {
        var d = b - a;
        float t = Math.Clamp(((p.X - a.X) * d.X + (p.Z - a.Z) * d.Z) / MathF.Max(1e-6f, d.X * d.X + d.Z * d.Z), 0, 1);
        return Far(p, a + Scale(d, t));
    }
}
