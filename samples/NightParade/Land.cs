using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Something round that stands in the way: a trunk, a boulder, a post.</summary>
internal readonly record struct Pillar(Vector3 Foot, float Radius, float Height, int Kind);

/// <summary>
/// The valley of the hunt: a clearing with the litter, a cedar forest, a stream, an old hunters' camp and the den. Nothing
/// here changes during play. What is drawn and what is touched come from the same numbers.
/// </summary>
internal static class Land
{
    public const int Trunk = 0, Boulder = 1, Post = 2;

    /// <summary>The way the beast took. Its signs lie on it.</summary>
    public static readonly Vector3[] Way =
    [
        P(0, 0), P(4, -18), P(-6, -36), P(2, -54), P(14, -59), P(27, -60), P(33, -76), P(22, -94), P(8, -108),
        P(16, -126), P(31, -140), P(21, -164), P(6, -184), P(-2, -204), P(-2, -224)
    ];
    /// <summary>The false trail that it laid, from the ninth point of the way to a dead end.</summary>
    public static readonly Vector3 DeadEnd = P(-12, -117);
    public static readonly Vector3 Camp = P(36, -145), Den = P(-2, -230), Cave = P(-2, -245), Litter = P(0, 0);
    public const float StreamZ = -58, DenRadius = 13;

    public static readonly Terrain Ground = Make();
    public static readonly Pillar[] Pillars = Plant();
    private static readonly Dictionary<(int, int), List<int>> Cells = Sort();

    private static Vector3 P(float x, float z) => new(x, 0, z);
    public static float Height(float x, float z) => Ground.Height(x, z);
    public static Vector3 On(Vector3 p, float above = 0) => p with { Y = Height(p.X, p.Z) + above };

    /// <summary>How far a point lies from the way, and how far along it, in metres.</summary>
    public static (float Off, float Along) Near(Vector3 p)
    {
        float best = 1e9f, along = 0, walked = 0;
        for (int i = 0; i + 1 < Way.Length; i++)
        {
            Vector3 a = Way[i], d = Way[i + 1] - a;
            float l = Length(d), t = Math.Clamp(((p.X - a.X) * d.X + (p.Z - a.Z) * d.Z) / (l * l), 0, 1), off = Far(p, a + Scale(d, t));
            if (off < best) (best, along) = (off, walked + t * l);
            walked += l;
        }
        return (best, along);
    }

    /// <summary>The point this many metres along the way.</summary>
    public static Vector3 At(float along)
    {
        for (int i = 0; i + 1 < Way.Length; i++)
        {
            float l = Length(Way[i + 1] - Way[i]);
            if (along <= l || i + 2 == Way.Length) return Mix(Way[i], Way[i + 1], Math.Clamp(along / l, 0, 1));
            along -= l;
        }
        return Way[^1];
    }

    private static Terrain Make()
    {
        var ground = new Terrain(Shape, 1, 256);
        for (int x = -3; x <= 3; x++)
            for (int z = -9; z <= 1; z++) ground.Load(new(x, z));
        return ground;
    }

    private static float Smooth(float a, float b, float at) => Easing.Smooth((at - a) / (b - a));

    private static float Shape(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        float off = Near(p).Off;
        float hills = (SeededNoise.Value(new Vector2(x / 34, z / 34), 5) - .5f) * 7 + (SeededNoise.Value(new Vector2(x / 9, z / 9), 6) - .5f) * 1.1f;
        float calm = Smooth(9, 22, Far(p, Litter)) * Smooth(14, 24, Far(p, Den)) * (.45f + .55f * Smooth(2, 9, off));
        // The valley climbs to the den and its sides are too steep to walk.
        float h = hills * calm - z * .055f + Smooth(30, 62, off) * 34;
        float bank = MathF.Abs(z - StreamZ - (SeededNoise.Value(new Vector2(x / 14, 3), 8) - .5f) * 5);
        h -= (1 - Smooth(1.8f, 5.5f, bank)) * 1.3f;
        return h;
    }

    private static Pillar[] Plant()
    {
        var all = new List<Pillar>();
        void Add(float x, float z, float r, float h, int kind) => all.Add(new(On(P(x, z)), r, h, kind));
        // The ring of boulders round the den opens to the south, where the way comes in.
        for (int i = 0; i < 26; i++)
        {
            var (s, c) = SinCos(i * Math.Tau / 26);
            var p = Den + Scale(new Vector3(s, 0, c), DenRadius + 1.6f + SeededNoise.At(i, 3));
            if (c > .93f || (c < -.86f)) continue;
            Add(p.X, p.Z, 1.5f + SeededNoise.At(i, 4) * .7f, 2.4f + 2.6f * SeededNoise.At(i, 5), Boulder);
        }
        Add(Den.X - 5.2f, Den.Z - 3, 1.1f, 1.7f, Boulder); Add(Den.X + 6, Den.Z + 2, 1, 1.5f, Boulder);
        Add(Cave.X - 4.4f, Cave.Z + 1, 2.4f, 6, Boulder); Add(Cave.X + 4.4f, Cave.Z + 1, 2.4f, 6, Boulder); Add(Cave.X, Cave.Z - 5, 4, 7, Boulder);
        Add(DeadEnd.X - 1.4f, DeadEnd.Z - .8f, .8f, 24, Trunk);
        Add(Camp.X + 2.5f, Camp.Z - 1.5f, .12f, 2, Post); Add(Camp.X - .5f, Camp.Z - 2.6f, .12f, 2, Post);
        for (int i = -15; i <= 17; i++)
            for (int k = -46; k <= 7; k++)
            {
                float x = (i + SeededNoise.At(i, k, 1) * .86f) * 5.2f, z = (k + SeededNoise.At(i, k, 2) * .86f) * 5.2f;
                var p = P(x, z);
                var (off, _) = Near(p);
                if (off > 52 || off < 1.9f || Far(p, Litter) < 12 || Far(p, Den) < DenRadius + 4 || Far(p, Camp) < 5 || Far(p, Cave) < 9) continue;
                if (MathF.Abs(z - StreamZ) < 4 || Far(p, DeadEnd) < 3.6f || SegmentFar(p, Way[8], DeadEnd) < 1.8f) continue;
                if (SeededNoise.At(i, k, 3) < .1f) continue;
                bool stone = SeededNoise.At(i, k, 4) > .93f;
                if (stone) Add(x, z, .7f + SeededNoise.At(i, k, 5) * .6f, .8f + SeededNoise.At(i, k, 6), Boulder);
                else Add(x, z, .2f + SeededNoise.At(i, k, 5) * .32f, 15 + SeededNoise.At(i, k, 6) * 9, Trunk);
            }
        return [.. all];
    }

    private static float SegmentFar(Vector3 p, Vector3 a, Vector3 b)
    {
        var d = b - a;
        float t = Math.Clamp(((p.X - a.X) * d.X + (p.Z - a.Z) * d.Z) / Dot(d, d), 0, 1);
        return Far(p, a + Scale(d, t));
    }

    private static (int, int) Cell(float x, float z) => ((int)MathF.Floor(x / 8), (int)MathF.Floor(z / 8));

    private static Dictionary<(int, int), List<int>> Sort()
    {
        var cells = new Dictionary<(int, int), List<int>>();
        for (int i = 0; i < Pillars.Length; i++)
        {
            var c = Cell(Pillars[i].Foot.X, Pillars[i].Foot.Z);
            if (!cells.TryGetValue(c, out var list)) cells[c] = list = [];
            list.Add(i);
        }
        return cells;
    }

    /// <summary>Everything that stands within a reach of up to eight metres.</summary>
    public static IEnumerable<Pillar> Around(Vector3 p)
    {
        var (x, z) = Cell(p.X, p.Z);
        for (int i = -1; i <= 1; i++)
            for (int k = -1; k <= 1; k++)
                if (Cells.TryGetValue((x + i, z + k), out var list))
                    foreach (int n in list) yield return Pillars[n];
    }

    /// <summary>Move over the ground, slide along what stands in the way, and stay in the valley.</summary>
    public static Vector3 Walk(Vector3 from, Vector3 by, float radius)
    {
        var p = from + Flat(by);
        for (int round = 0; round < 2; round++)
            foreach (var pillar in Around(p))
            {
                float far = Far(p, pillar.Foot), least = pillar.Radius + radius;
                if (far >= least) continue;
                var away = far > 1e-4f ? Scale(Flat(p - pillar.Foot), 1 / far) : new Vector3(1, 0, 0);
                p = pillar.Foot + Scale(away, least);
            }
        // The slopes are the walls of the valley.
        if (Near(p).Off > 40 && Near(p).Off > Near(from).Off) p = from;
        return On(p);
    }

    /// <summary>Whether a trunk or a boulder hides one point from another.</summary>
    public static bool Hidden(Vector3 a, Vector3 b)
    {
        float far = Far(a, b);
        for (float s = 2; s < far; s += 4)
        {
            var at = Mix(a, b, s / far);
            foreach (var pillar in Around(at))
                if (SegmentFar(pillar.Foot, a, b) < pillar.Radius * .8f && pillar.Foot.Y + pillar.Height > at.Y) return true;
        }
        return false;
    }
}
