using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// Where everything lies in chapter 1, in metres. North is -Z. The sea is at height zero, the beach begins at z -36, and behind it stands the ice
/// barrier, two hundred feet high. A gully leads up through it. Erebus rises over the right hand end of it.
/// </summary>
internal static class South
{
    /// <summary>The middle of the brig, which lies with her bow to the left, and the place beside her where the boat waits.</summary>
    public static readonly Vector3 Brig = new(10, 0, 172), Launch = new(4, 0, 156);
    public const float Top = 61, Front = -128;
    /// <summary>The way through the ice for a boat, and half its width at each point. Below three metres the oars must come in.</summary>
    public static readonly Vector3[] Lead =
    [
        // Out among the floes, then the channel, a pool, the foot of the berg, and the surf before the beach.
        new(4, 6, 156), new(-3, 6, 142), new(-9, 4.4f, 131), new(-9, 2.4f, 120), new(-4, 2.3f, 107), new(-5, 2.4f, 96), new(-9, 6, 85),
        new(-10, 8.5f, 72), new(-18, 7.5f, 57), new(-22, 6.5f, 41), new(-22, 6.5f, 23), new(-14, 8.5f, 10), new(-2, 10, 3), new(4, 11.5f, -11), new(5, 14, -34),
    ];
    public static readonly Vector3 Landing = new(0, .5f, -40);

    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>The nearest point of the lead: its distance, half the width of the water there, and how far along it is, counted in points.</summary>
    public static (float Far, float Half, float Along) Find(float x, float z)
    {
        var best = (Far: float.MaxValue, Half: 0f, Along: 0f);
        for (int i = 1; i < Lead.Length; i++)
        {
            Vector3 a = Lead[i - 1], b = Lead[i]; float dx = b.X - a.X, dz = b.Z - a.Z, t = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz), 0, 1), ex = a.X + dx * t - x, ez = a.Z + dz * t - z, far = MathF.Sqrt(ex * ex + ez * ez);
            if (far < best.Far) best = (far, a.Y + (b.Y - a.Y) * t, i - 1 + t);
        }
        return best;
    }
    public static Vector3 At(float along) { int i = Math.Clamp((int)along, 0, Lead.Length - 2); var p = Exact.Lerp(Lead[i], Lead[i + 1], Math.Clamp(along - i, 0, 1)); return p with { Y = 0 }; }
    /// <summary>The nearest point of the lead a few metres further on.</summary>
    public static Vector3 Ahead(Vector3 at, float metres)
    {
        float along = Find(at.X, at.Z).Along; while (metres > 0 && along < Lead.Length - 1.001f) { int i = (int)along; Vector3 a = Lead[i], b = Lead[i + 1]; float leg = MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z)), left = (1 - (along - i)) * leg; if (left > metres) { along += metres / leg; metres = 0; } else { metres -= left; along = i + 1; } }
        return At(along);
    }

    // ---- The land

    /// <summary>The foot of the barrier for a place along the coast. Left of the beach the sea reaches it.</summary>
    public static float Edge(float x) => Front + 9 * SeededNoise.Value(x / 47, 3) + 5 * SeededNoise.Value(x / 17, 4) - 7 + 62 * Smooth(-90, -260, x) + 20 * Smooth(120, 420, x);
    /// <summary>Metres along the face of the barrier for a place on the coast. They run on into the gully and out of it again.</summary>
    public static float Along(float x) => Along(x, Edge(x), x < Gully(Front).Middle);
    public static float Along(float x, float z, bool west) => west ? x + Front - z : x - Front + z;
    /// <summary>From 0 far out on the coast to 1 in the gully, where the ice stands out less so that there is a way through.</summary>
    public static float Inner(float x, float z) { float off = MathF.Abs(x - Gully(Front).Middle); return MathF.Max(Smooth(52, 24, off), off < 60 ? Smooth(Front - 2, Front - 26, z) : 0); }
    /// <summary>Half the width of the gully in the barrier, and where its middle is.</summary>
    public static (float Middle, float Half) Gully(float z) => (6 * MathF.Sin(z * .017f) - 1, 15 + 7 * Smooth(-150, -380, z) + 3 * SeededNoise.Value(z / 13, 5));
    public static float Slope(float z) => 2.4f + (Top - 2.4f) * MathF.Pow(Smooth(-108, -424, z), .92f);
    /// <summary>The places in the gully where the wind has taken the snow off the blue ice: how far beside the middle, how far inland, half as wide and half as long.</summary>
    public static readonly (float Off, float Z, float Wide, float Long)[] Bare = [(-5, -158, 4.5f, 13), (6, -192, 5, 11), (6.5f, -228, 6, 17), (-6, -264, 5, 11), (2, -337, 7, 16), (-4, -380, 5, 14)];
    /// <summary>From 0 on snow to 1 on bare ice.</summary>
    public static float Slick(float x, float z)
    {
        if (z is > -140 or < -400) return 0; float middle = Gully(z).Middle, most = 0; foreach (var b in Bare) { float a = (x - middle - b.Off) / b.Wide, c = (z - b.Z) / b.Long, far = MathF.Sqrt(a * a + c * c); if (far < 1.4f) most = MathF.Max(most, Smooth(1.12f, .84f, far + .28f * SeededNoise.Fractal(new Vector2(x / 3.1f, z / 6.5f), 3, 61))); } return most;
    }
    /// <summary>A round hole in the west wall of the gully, polished, as wide as a railway tunnel. The middle of its mouth stands so high above the snow, and its way goes in and away from the sea.</summary>
    public const float HoleZ = -224, HoleHigh = 2.0f, HoleWide = 2.5f; public static readonly Vector3 HoleWay = Vector3.Normalize(new(-.80f, -.03f, -.60f));
    /// <summary>A drift across the gully that a fast sledge leaves with both runners.</summary>
    private static float Kick(float z, float at) => 1.25f * Smooth(at + 11, at + 1, z) * Smooth(at - 2.2f, at, z);
    public static float Height(float x, float z)
    {
        // The beach is a strip of black gravel. To the right the volcano's foot comes down to the sea.
        float beach = -15 + 6 * Smooth(110, 30, z) + 9.6f * Smooth(12, -38, z - 20 * Smooth(-60, -120, x) + 78 * Smooth(-120, -200, x) + 14 * Smooth(70, 200, x)) + 2.2f * Smooth(-44, -112, z), rough = .5f * SeededNoise.Fractal(new Vector2(x, z) / 9, 3, 8), rock = Smooth(130, 520, x) * (70 * SeededNoise.Fractal(new Vector2(x, z) / 160, 4, 9) + 30) * Smooth(30, -120, z);
        float low = beach + rough * Smooth(-4, 1, beach) + rock, edge = Edge(x); var (middle, half) = Gully(z);
        // The snow already rises toward the entrance of the gully, so that there is no step in front of it.
        if (z < -108) low = MathF.Max(low, float.Lerp(low, Slope(z) + .1f, Smooth(half + 14, half + 3, MathF.Abs(x - middle)))); if (z > edge + 13) return low; if (z > edge - 1.5f + (MathF.Max(.3f, float.Lerp(1, .42f, Inner(x, Front)) * (WallShape.Foot(x) - 3 * Inner(x, Front))) - .3f) * Smooth(half + 1, half + 9, MathF.Abs(x - middle))) return low;
        float inside = 1 - Smooth(half - 1, half + 1.5f, MathF.Abs(x - middle)), top = Plateau(x, z);
        // Behind the round hole the land is hollow, else a sheet of snow would stand in it. The wall and its top hide that from every place where one can stand.
        if (x < middle - half - .2f && x > middle - half - 24 && MathF.Abs(z - HoleZ + 5) < 13) return Slope(z) - 9;
        return MathF.Max(low, float.Lerp(top, MathF.Min(top, Slope(z) + Kick(z + .12f * x, -186) + Kick(z - .10f * x, -248) + Kick(z + .05f * x, -346) + .35f * SeededNoise.Fractal(new Vector2(x, z) / 5, 2, 10)), inside));
    }
    /// <summary>The top of the barrier: a plain of wind-packed snow that rises slowly inland.</summary>
    public static float Plateau(float x, float z) => Top + 1.6f * (SeededNoise.Fractal(new Vector2(x, z) / 70, 3, 11) - .5f) + 6 * Smooth(-400, -1400, z);
}
