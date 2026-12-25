using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// A dune sea, the bed of a dried-up lake and a pass in the snow, one behind the other along +Z. Everything here is a function of the
/// position in basic arithmetic, so every machine finds the same ground.
/// </summary>
internal static class Land
{
    /// <summary>The terrain stays loaded this far around the truck, and the fine grid of loose ground this far.</summary>
    public const float Radius = 230, Fine = 26;
    public const float Camp = 640;
    private const float Period = 64, Lee = .28f;

    private static readonly TerrainNoise Bend = new(5580, 0, new TerrainLayer(170, 26, 2)), Rolls = new(5581, 0, new TerrainLayer(31, .55f, 2), new TerrainLayer(9, .1f, 1));
    private static readonly TerrainNoise Bed = new(5582, 0, new TerrainLayer(24, .34f, 3)), Slope = new(5583, 0, new TerrainLayer(48, 2.6f, 3), new TerrainLayer(11, .35f, 2));
    private static readonly TerrainNoise Crags = new(5584, 0, new TerrainLayer(70, 16, 5, Ridged: true)), Drifts = new(5585, 0, new TerrainLayer(26, 1, 2));
    private static readonly TerrainNoise Peaks = new(5586, 0, new TerrainLayer(1250, 420, 6, Ridged: true)), Edge = new(5587, 0, new TerrainLayer(40, 14, 3));

    /// <summary>The way that the poles mark: the low saddles of the dunes, the firm bars of the lake and the line up the pass.</summary>
    public static readonly Vector2[] Way =
    [
        new(0, 0), new(4, 40), new(-10, 88), new(-24, 132), new(-8, 182), new(14, 226), new(16, 268), new(0, 312), new(-18, 352), new(-12, 400),
        new(6, 440), new(22, 480), new(10, 522), new(-8, 560), new(-4, 600), new(2, Camp)
    ];

    /// <summary>The poles, by their place in <see cref="Way"/>.</summary>
    public static readonly int[] Poles = [2, 4, 6, 8, 10, 12, 14];

    public static readonly IReadOnlyList<LooseMaterial> Materials =
    [
        new("sand") { Repose = .62f, Firmness = 650_000, Packing = .08f, Grip = .6f, PackedGrip = .8f, Churn = .035f },
        new("mud") { Repose = .28f, Cohesion = .16f, Flow = .2f, Firmness = 420_000, Packing = .12f, Grip = .5f, PackedGrip = .58f, Churn = .04f },
        new("snow") { Repose = .85f, Cohesion = .3f, Flow = .6f, Firmness = 330_000, Packing = .6f, Grip = .7f, PackedGrip = .9f, Churn = .035f }
    ];

    public static readonly TerrainMaterials Ground = new(
        new TerrainMaterial("sand"),
        new TerrainMaterial("mud", Mask: (x, z) => Lake(x, z)),
        new TerrainMaterial("snow", Mask: (x, z) => Smooth((Border(x, z) - 418) / 26)),
        new TerrainMaterial("rock", Slope: TerrainBand.Above(.95f, .3f), Mask: (x, z) => Smooth((Border(x, z) - 392) / 18)));

    public static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);
    private static float Border(float x, float z) => z + Edge.Height(x, z);
    private static float Lake(float x, float z) => Smooth((Border(x, z) - 272) / 14) * (1 - Smooth((Border(x, z) - 412) / 14));

    /// <summary>Where the way runs at a distance along +Z.</summary>
    public static float Center(float z)
    {
        int i = 0;
        while (i < Way.Length - 2 && Way[i + 1].Y < z) i++;
        return PortableMath.Lerp(Way[i].X, Way[i + 1].X, Smooth((z - Way[i].Y) / (Way[i + 1].Y - Way[i].Y)));
    }

    public static float Height(float x, float z)
    {
        float aside = MathF.Abs(x - Center(z));
        float dunes = 1 - Smooth((z - 236) / 44), climb = Smooth((z - 418) / 172);
        float height = Rolls.Height(x, z) * dunes;
        if (dunes > 0)
        {
            // The wind blows along +Z: a long rise, a sharp crest and a face as steep as sand can lie. The crests sag where the way crosses them.
            float p = z + 22 + Bend.Height(x, z * .4f) + x * .16f, at = p / Period;
            int number = (int)MathF.Floor(at);
            float f = at - number;
            float tall = 5.6f + 3.4f * SeededNoise.Value(new Vector2(x * .013f + number * 7.3f, number), 91) + 2.4f * Smooth((aside - 16) / 40);
            float rise = f < 1 - Lee ? Rise(f / (1 - Lee)) : Fall((1 - f) / Lee);
            height += dunes * tall * rise * Smooth((z + 40) / 40);
        }
        float lake = Smooth((z - 250) / 40) * (1 - Smooth((z - 408) / 30));
        height += Bed.Height(x, z) * lake;
        if (z > 380)
        {
            // Up the pass between two ridges, and down into the hollow of the camp.
            float walls = Smooth((aside - 26) / 70) * Smooth((z - 395) / 90);
            height += climb * 27 - 5 * Smooth((z - 596) / 40) + Slope.Height(x, z) * climb * (1 - .8f * Smooth((z - 606) / 24));
            height += walls * (24 + Crags.Height(x, z));
        }
        // Mountains stand far away on both sides and beyond the pass, and the dunes go on behind.
        float far = Smooth((new Vector2(x * .8f, z - 300).Length() - 760) / 2300);
        return far == 0 ? height : height + far * MathF.Max(0, 60 + .62f * Peaks.Height(x, z)) * (.35f + .65f * Smooth((z + 900) / 900));
    }

    // Out of the trough in a bow, up the back of the dune and ever flatter towards the crest.
    private static float Rise(float t)
    {
        if (t < .2f) return 3.25f * t * t;
        float s = (t - .2f) / .8f;
        return .13f + s * (1.04f + s * (.13f - .3f * s));
    }

    // Straight down from the crest, with a bow at the foot.
    private static float Fall(float t) => t < .4f ? t * t * 1.5625f : 1 - (1 - t) * 1.25f;

    public static int Material(float x, float z) => Border(x, z) is var b && b < 279 ? 0 : b < 420 ? 1 : 2;

    /// <summary>How much of the ground is loose. Firm bars cross the lake, and the wind blew parts of the pass clear.</summary>
    public static float Depth(float x, float z)
    {
        float border = Border(x, z);
        if (border < 279) return 2.5f;
        float drift = Drifts.Height(x, z);
        if (border < 420) return Math.Clamp(.34f + drift * .5f, .06f, .7f);
        float aside = MathF.Abs(x - Center(z));
        return Math.Clamp((.46f + drift * .6f) * (1 - Smooth((aside - 34) / 14)), 0, .85f);
    }

    /// <summary>Boulders of the lake and the pass: place, size and turn.</summary>
    public static IEnumerable<(Vector2 At, float Size, float Turn, int Kind)> Boulders()
    {
        for (int i = 0; i < 90; i++)
        {
            float z = 286 + 350 * SeededNoise.At(i, 1), side = SeededNoise.At(i, 2) < .5f ? -1 : 1, away = 9 + 34 * SeededNoise.At(i, 3) * SeededNoise.At(i, 4);
            float size = .35f + 1.9f * SeededNoise.At(i, 5) * SeededNoise.At(i, 6);
            if (z < 420) size *= .6f;
            yield return (new(Center(z) + side * (away + size), z), size, SeededNoise.At(i, 7) * 6, (int)(SeededNoise.At(i, 8) * 3));
        }
    }
}
