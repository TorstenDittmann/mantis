using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>One stone: where it lies, how it is turned and how large it is. The seed picks its cut and its tone.</summary>
internal readonly record struct Stone(Vector3 Center, Vector3 Size, Quaternion Turn, int Seed);

/// <summary>What stands still: the broken walls stone by stone, the mound of rubble and the stones that stick out of it.</summary>
internal static class Masonry
{
    public const float Inner = 4.5f, Thick = .9f, Course = .5f;
    private const uint Salt = 1911;

    /// <summary>The walls. Every stone is in the collision mesh too, so each broken edge can be stood on or held.</summary>
    public static IReadOnlyList<Stone> Walls { get; } = Raise();
    /// <summary>Stones that stick out of the mound.</summary>
    public static IReadOnlyList<Stone> Boulders { get; } = Scatter();

    private readonly record struct Hole(float From, float To, float Bottom, float Top);

    private static float Noise(float x, int seed) => SeededNoise.Value(x, (uint)seed + Salt);
    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static List<Stone> Raise()
    {
        List<Stone> stones = [];
        const float middle = Inner + Thick / 2, end = Inner + Thick;
        // The north wall is full height on the left. On the right a loose part of it leans over the gap, see Tower.
        Lay(stones, true, -middle, -end, end, x => x < -1.7f ? 17.5f - 1.6f * Noise(x * .8f, 1) - .5f * (x + 5) : 9.6f - (x > 3.6f ? 1.5f * Noise(x, 2) : 0),
            [new(-.6f, .6f, 5.5f, 7.5f), new(-3.7f, -2.7f, 13.5f, 15.5f)], 10);
        Lay(stones, false, -middle, -Inner, end, z => 17.4f - 1.3f * (z + 4.5f) + 1.6f * Noise(z * .9f, 3),
            [new(-1.9f, -.8f, 8, 10.5f), new(.9f, 2, 9.5f, 11.5f), new(-3.4f, -2.4f, 13.5f, 15), new(1, 2.1f, 1.5f, 4)], 20);
        Lay(stones, true, middle, -Inner, end, x => x < -1.1f ? 9.8f - 1.1f * (x + 4.5f) + 1.2f * Noise(x * 1.1f, 4) : x < 0 ? 5 - 3.6f * (x + 1.1f) : 1.1f * Noise(x * .7f, 5) - (x > 1.8f && x < 4.2f ? 2 : 0), [], 30);
        Lay(stones, false, middle, -Inner, Inner, z => z < -.9f ? 7.4f - .7f * (z + 4.5f) + Noise(z, 6) : z < .6f ? 4 - 1.8f * (z + .9f) : 1.4f * Noise(z * .8f, 7), [], 40);
        return stones;
    }

    // Courses of stones with staggered joints. A stone stays if the wall is still that high at its place.
    private static void Lay(List<Stone> stones, bool alongX, float plane, float from, float to, Func<float, float> top, Hole[] holes, int seed)
    {
        for (int c = 0; c < 40; c++)
        {
            float y = c * Course;
            List<float> joints = [from];
            for (float at = from + (c % 2 == 0 ? .55f : 1.05f); at < to - .3f; at += .8f + .4f * SeededNoise.At(c, (int)(at * 10), seed, Salt)) joints.Add(at);
            joints.Add(to);
            for (int i = 0; i + 1 < joints.Count; i++)
            {
                float a = joints[i], b = joints[i + 1], middle = (a + b) / 2;
                if (y + Course > top(middle)) continue;
                foreach (var hole in holes)
                {
                    if (y < hole.Bottom || y >= hole.Top || b <= hole.From || a >= hole.To) continue;
                    // The rest of a stone at the side of a window.
                    if (a < hole.From - .15f) b = hole.From;
                    else if (b > hole.To + .15f) a = hole.To;
                    else b = a;
                }
                if (b - a < .15f) continue;
                int id = seed * 1000 + c * 40 + i;
                float shift = .05f * SeededNoise.At(id, 1, 0, Salt) - .025f;
                var center = alongX ? new Vector3((a + b) / 2, y + Course / 2, plane + shift) : new Vector3(plane + shift, y + Course / 2, (a + b) / 2);
                stones.Add(new(center, alongX ? new(b - a, Course, Thick) : new(Thick, Course, b - a), Quaternion.Identity, id));
            }
        }
    }

    /// <summary>Height of the mound. Everything that fell in lies against the north-west corner.</summary>
    public static float Mound(float x, float z)
    {
        float dx = x + 2.7f, dz = z + 2.9f, d = MathF.Sqrt(dx * dx + dz * dz);
        float heap = 2.75f * Smooth(1.08f - d / 8.2f);
        // A second, lower heap spills out through the gap to the south-east.
        float ex = x - 3.4f, ez = z - 4.2f, e = MathF.Sqrt(ex * ex + ez * ez);
        heap += .5f * Smooth(1 - e / 5);
        float rough = SeededNoise.Fractal(new Vector2(x, z) * .9f, 3, 61) - .5f, lumps = SeededNoise.Value(new Vector2(x, z) * 2.1f, 62) - .5f;
        float share = Smooth(heap * 1.5f), calm = Smooth((d - .5f) / 1.5f);
        return heap + share * calm * (.5f * rough + .16f * lumps) - .06f;
    }

    /// <summary>The mound as triangles, split along alternating diagonals like a scan would not be.</summary>
    public static (Vector3[] Points, int[] Corners) MoundMesh()
    {
        const int across = 44, deep = 50;
        const float cell = .32f, left = -4.7f, back = -4.7f;
        var points = new Vector3[(across + 1) * (deep + 1)];
        var corners = new List<int>();
        for (int j = 0; j <= deep; j++)
            for (int i = 0; i <= across; i++)
            {
                float x = left + (i + .7f * (SeededNoise.At(i, j, 1, Salt) - .5f)) * cell, z = back + (j + .7f * (SeededNoise.At(i, j, 2, Salt) - .5f)) * cell;
                points[j * (across + 1) + i] = new(x, Mound(x, z), z);
                if (i == across || j == deep) continue;
                int a = j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                corners.AddRange(SeededNoise.At(i, j, 3, Salt) < .5f ? [a, c, b, b, c, d] : [a, c, d, a, d, b]);
            }
        return (points, [.. corners]);
    }

    public const float Meadow = 46;

    /// <summary>Height of the land around the tower. It rises into hills far away.</summary>
    public static float Ground(float x, float z)
    {
        float r = MathF.Sqrt(x * x + z * z), far = Smooth((r - 45) / 260), near = Smooth((r - 9) / 20);
        return -.02f + far * (12 + 70 * SeededNoise.Fractal(new Vector2(x, z) * .011f, 5, 91)) + near * 1.1f * (SeededNoise.Fractal(new Vector2(x, z) * .12f, 3, 92) - .5f);
    }

    /// <summary>The meadow that can be walked on, as triangles.</summary>
    public static (Vector3[] Points, int[] Corners) MeadowMesh()
    {
        const int cells = 76;
        const float cell = 2 * Meadow / cells;
        var points = new Vector3[(cells + 1) * (cells + 1)];
        var corners = new List<int>();
        for (int j = 0; j <= cells; j++)
            for (int i = 0; i <= cells; i++)
            {
                float x = i * cell - Meadow, z = j * cell - Meadow;
                points[j * (cells + 1) + i] = new(x, Ground(x, z), z);
                if (i == cells || j == cells) continue;
                int a = j * (cells + 1) + i, c = a + cells + 1;
                corners.AddRange([a, c, a + 1, a + 1, c, c + 1]);
            }
        return (points, [.. corners]);
    }

    /// <summary>The way up the mound that stays free of large stones.</summary>
    private static bool OnTrail(float x, float z, float room)
    {
        ReadOnlySpan<Vector2> trail = [new(3.6f, 8), new(2.2f, 3.4f), new(-.6f, .2f), new(-2.4f, -2.8f), new(-1.4f, -3.6f)];
        for (int i = 0; i + 1 < trail.Length; i++)
        {
            float ax = trail[i].X, ay = trail[i].Y, dx = trail[i + 1].X - ax, dy = trail[i + 1].Y - ay;
            float t = Math.Clamp(((x - ax) * dx + (z - ay) * dy) / (dx * dx + dy * dy), 0, 1), ox = x - ax - t * dx, oy = z - ay - t * dy;
            if (ox * ox + oy * oy < room * room) return true;
        }
        return false;
    }

    private static List<Stone> Scatter()
    {
        List<Stone> stones = [];
        var random = new SeededRandom(77);
        for (int i = 0; i < 900 && stones.Count < 130; i++)
        {
            float x = random.Range(-4.4f, 8.5f), z = random.Range(-4.4f, 9.5f), size = random.Range(.35f, 1.1f);
            // Outside the tower they thin out.
            float spill = MathF.Max(0, MathF.Max(x, z) - 4.5f);
            if (OnTrail(x, z, .75f + size / 2) || random.Value() < spill * .2f) continue;
            var turn = Then(Turn(new(1, 0, 0), random.Range(-.7f, .7f)), Then(Turn(new(0, 0, 1), random.Range(-.7f, .7f)), Turn(new(0, 1, 0), random.Range(0, 6.2f))));
            stones.Add(new(new(x, Mound(x, z) + size * .08f, z), new(size, size * random.Range(.45f, .7f), size * random.Range(.6f, .95f)), turn, 5000 + i));
        }
        return stones;
    }

    /// <summary>All stones of a list as one collision mesh.</summary>
    public static TriangleMesh Collider(IEnumerable<Stone> stones)
    {
        List<Vector3> points = [];
        List<int> corners = [];
        foreach (var stone in stones)
        {
            int first = points.Count;
            for (int i = 0; i < 8; i++)
            {
                var half = new Vector3((i & 1) == 0 ? -.5f : .5f, (i & 2) == 0 ? -.5f : .5f, (i & 4) == 0 ? -.5f : .5f);
                points.Add(stone.Center + Rotate(stone.Turn, half * stone.Size));
            }
            foreach (int c in (ReadOnlySpan<int>)[0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3, 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6]) corners.Add(first + c);
        }
        return new([.. points], [.. corners]);
    }
}
