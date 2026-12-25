using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The valley of the hunt: a clearing with the litter, a cedar forest, a stream, an old hunters' camp and the den. Nothing
/// here changes during play. What is drawn and what is touched come from the same numbers.
/// </summary>
internal static class Valley
{
    /// <summary>The way the beast took. Its signs lie on it.</summary>
    public static readonly Vector3[] Way =
    [
        P(0, 0), P(4, -18), P(-6, -36), P(2, -54), P(14, -59), P(27, -60), P(33, -76), P(22, -94), P(8, -108),
        P(16, -126), P(31, -140), P(21, -164), P(6, -184), P(-2, -204), P(-2, -224)
    ];
    /// <summary>The false trail that it laid, from the ninth point of the way to a dead end.</summary>
    public static readonly Vector3 DeadEnd = P(-12, -117);
    public static readonly Vector3 Camp = P(36, -145), Den = P(-2, -230), Cave = P(-2, -245), Litter = P(0, 0);
    /// <summary>One old cedar stands inside the ring of the den. The dog hangs in it, where it can be seen from everywhere.</summary>
    public static readonly Vector3 Gallows = Den + new Vector3(8.4f, 0, -10.2f);
    public const float StreamZ = -58, DenRadius = 13;

    /// <summary>The boulders round the den, the posts of the camp and the tree at the dead end.</summary>
    public static readonly Pillar[] Stones = Set();

    private static Vector3 P(float x, float z) => new(x, 0, z);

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

    private static float Smooth(float a, float b, float at) => Easing.Smooth((at - a) / (b - a));

    /// <summary>Where the middle of the stream runs, and how far a point is from its water.</summary>
    public static float Stream(float x) => StreamZ + (SeededNoise.Value(new Vector2(x / 14, 3), 8) - .5f) * 5;
    public static float Water(float x, float z) => x is > Sink and < Spring ? MathF.Max(0, MathF.Abs(z - Stream(x)) - 1.7f - Wide(x)) : 99;
    /// <summary>How much wider than usual the stream is on each side.</summary>
    public static float Wide(float x) => 1.5f * (SeededNoise.Value(new Vector2(x / 7, 9), 17) - .45f) * (1 - Smooth(7, 2, MathF.Abs(x - Ledge))) + 1.5f * Smooth(5, 1, MathF.Abs(x - Ledge + 4));
    /// <summary>The stream comes out of a gorge in the east, falls over a ledge, crosses the way and goes under a heap of rocks in the west.</summary>
    public const float Sink = -58, Ledge = 47, Spring = 100;
    /// <summary>How high the water stands.</summary>
    public static float Level(float x) => 1.75f + .016f * x + (x > Ledge ? 5.5f + .03f * (x - Ledge) : 0);

    public static float Shape(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        float off = Near(p).Off;
        float hills = (SeededNoise.Value(new Vector2(x / 34, z / 34), 5) - .5f) * 7 + (SeededNoise.Value(new Vector2(x / 9, z / 9), 6) - .5f) * 1.1f;
        float calm = Smooth(9, 22, Far(p, Litter)) * Smooth(14, 24, Far(p, Den)) * (.45f + .55f * Smooth(2, 9, off));
        // The valley climbs to the den and its sides are too steep to walk.
        float h = hills * calm - z * .055f + Smooth(30, 62, off) * 34;
        float bank = MathF.Abs(z - Stream(x));
        if (x is > Sink - 12 and < Spring + 12 && bank < 34)
        {
            // Far from the way it has cut a gorge into the rock that nobody climbs. Nobody gets past its ends either.
            float water = Level(x), here = MathF.Min(Smooth(Sink - 12, Sink - 3, x), Smooth(Spring + 12, Spring, x)), rough = SeededNoise.Value(new Vector2(x / 3.1f, z / 3.1f), 14) - .5f;
            // Now it is narrow and quick, now wide.
            bank -= Wide(x);
            float cut = MathF.Min(h, water + .5f + MathF.Max(0, bank - 2.6f + rough * 1.6f) * Mix(1.35f, 2.3f, Smooth(20, 34, off)));
            cut = MathF.Max(cut, water + .35f * (1 - Smooth(4, 8, bank)) - .2f - 3 * Smooth(4, 10, bank));
            cut = Mix(water - .42f + .16f * rough, cut, Smooth(1.2f, 2.9f, bank));
            h = Mix(h, cut, here);
        }
        return h;
    }

    /// <summary>Stones that stand in the stream, a few together and then none for a while. The ford stays free.</summary>
    public static IEnumerable<(Vector3 At, float Radius)> Rocks()
    {
        for (int i = 0; i < 46; i++)
        {
            float x = 41 - i * 2.05f + (SeededNoise.At(i, 1, 93) - .5f) * 1.6f; if (SeededNoise.At(i, 5, 93) < .42f) continue;
            float side = SeededNoise.At(i, 2, 93) * 2 - 1, r = .34f + .62f * SeededNoise.At(i, 3, 93) * SeededNoise.At(i, 4, 93); var at = P(x, Stream(x) + side * (1.5f + Wide(x)));
            if (Near(at).Off > 1.5f + r) yield return (at, r);
        }
    }

    private static Pillar[] Set()
    {
        var all = new List<Pillar>();
        void Add(float x, float z, float r, float h, int kind) => all.Add(new(P(x, z) with { Y = Shape(x, z) }, r, h, kind));
        Add(Gallows.X, Gallows.Z, .42f, 22, Pillar.Trunk);
        // The ring of boulders round the den opens to the south, where the way comes in.
        for (int i = 0; i < 26; i++)
        {
            var (s, c) = SinCos(i * Math.Tau / 26);
            var p = Den + Scale(new Vector3(s, 0, c), DenRadius + 1.6f + SeededNoise.At(i, 3));
            if (c > .93f || (c < -.86f)) continue;
            Add(p.X, p.Z, 1.5f + SeededNoise.At(i, 4) * .7f, 2.4f + 2.6f * SeededNoise.At(i, 5), Pillar.Boulder);
        }
        Add(Den.X - 5.2f, Den.Z - 3, 1.1f, 1.7f, Pillar.Boulder); Add(Den.X + 6, Den.Z + 2, 1, 1.5f, Pillar.Boulder);
        Add(Cave.X - 4.4f, Cave.Z + 1, 2.4f, 6, Pillar.Boulder); Add(Cave.X + 4.4f, Cave.Z + 1, 2.4f, 6, Pillar.Boulder); Add(Cave.X, Cave.Z - 5, 4, 7, Pillar.Boulder);
        // The heap under which the stream disappears.
        foreach (var (x, z, r, tall) in ((float, float, float, float)[])[(-57, 0, 2.4f, 3.4f), (-54.5f, -2.6f, 1.6f, 2.2f), (-54, 2.4f, 1.8f, 2.6f), (-51.5f, .6f, 1.1f, 1.3f), (-60, 1.5f, 2.8f, 5),
                     // Beside the ledge.
                     (46.8f, -3.7f, 1.7f, 2.5f), (47.2f, 3.9f, 1.9f, 3.1f), (44.6f, -4.3f, 1.1f, 1.4f), (43.4f, 4.6f, 1.2f, 1.3f), (45.6f, 1.1f, .6f, .9f), (49.6f, -2.9f, 1.3f, 2.2f), (45.4f, 2.5f, .7f, .8f)]) Add(x, Stream(x) + z, r, tall, Pillar.Boulder);
        // Those that the water has to go round.
        foreach (var (at, r) in Rocks()) all.Add(new(at with { Y = Shape(at.X, at.Z) }, r, MathF.Max(.3f, Level(at.X) - Shape(at.X, at.Z) + .12f + r * .8f), Pillar.Boulder));
        Add(DeadEnd.X - 1.4f, DeadEnd.Z - .8f, .8f, 24, Pillar.Trunk);
        Add(Camp.X + 2.5f, Camp.Z - 1.5f, .12f, 2, Pillar.Post); Add(Camp.X - .5f, Camp.Z - 2.6f, .12f, 2, Pillar.Post);
        return [.. all];
    }

    /// <summary>Whether a tree may stand here. The way, the clearing, the camp and the den stay open.</summary>
    public static bool Open(Vector3 p)
    {
        float off = Near(p).Off;
        return off < 1.9f || Far(p, Litter) < 12 || Far(p, Den) < DenRadius + 4 || Far(p, Camp) < 5 || Far(p, Cave) < 9
            || off < 60 && MathF.Abs(p.Z - StreamZ) < 4 || Far(p, DeadEnd) < 3.6f || Hounds.Flocks.Clear(p) || Hounds.Trail.Aside(p) < 1.9f || Ground.SegmentFar(p, Way[8], DeadEnd) < 1.8f;
    }
}
