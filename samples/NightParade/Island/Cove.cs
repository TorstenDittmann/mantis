using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The cove on the north side of the island. What the sea has taken from ships comes ashore here. The road goes over the edge of the wood and down to the beach, and there one sees
/// the open water for the first time. The land asks <see cref="Dig"/> after it has made its hills.
/// </summary>
internal static class Cove
{
    /// <summary>The middle of the beach.</summary>
    public static readonly Vector3 Beach = new(-246, 0, -552);
    /// <summary>Where the house stands. The sand below it is level.</summary>
    public static readonly Vector3 House = new(-230.5f, 0, -546.5f);
    private static readonly Lazy<float> Doorstep = new(() => Off(House.X, House.Z));
    // The middle of the water and half its width, from the beach to the open sea.
    private static readonly (float X, float Z, float Wide)[] Way = [(-240, -612, 42), (-262, -690, 60), (-292, -790, 96), (-330, -920, 190)];

    /// <summary>Metres from the edge of the water, less than zero in the cove. Far away it only says that it is far.</summary>
    public static float Off(float x, float z)
    {
        if (z > -380 || z < -1150 || x < -640 || x > 60) return 999;
        var p = new Vector3(x, 0, z); float best = 999;
        for (int i = 0; i + 1 < Way.Length; i++)
        {
            Vector3 a = new(Way[i].X, 0, Way[i].Z), b = new(Way[i + 1].X, 0, Way[i + 1].Z); var d = b - a; float t = Math.Clamp(((x - a.X) * d.X + (z - a.Z) * d.Z) / (d.X * d.X + d.Z * d.Z), 0, 1);
            best = MathF.Min(best, Far(p, a + Scale(d, t)) - Mix(Way[i].Wide, Way[i + 1].Wide, t));
        }
        // Rocks reach out on both sides, but not at the beach.
        float wild = 1 - At(x, z); return best + (2.5f + 22 * wild) * (SeededNoise.Value(new Vector2(x / 34, z / 34), 71) - .5f) + 9 * wild * (SeededNoise.Value(new Vector2(x / 11, z / 11), 72) - .5f);
    }

    /// <summary>How much a point belongs to the beach, from 0 to 1.</summary>
    public static float At(float x, float z) => 1 - Easing.Smooth((Far(new(x, 0, z), Beach) - 44) / 44);

    /// <summary>The land with the cove in it. It only ever takes away.</summary>
    public static float Dig(float x, float z, float high)
    {
        float off = Off(x, z); if (off > 130) return high;
        float flat = Far(new(x, 0, z), House); float up = flat < 11 ? Mix(Doorstep.Value, off, Easing.Smooth((flat - 6) / 5)) : off;
        float beach = off < 0 ? MathF.Max(-8, .12f * off) : .095f * MathF.Min(up, 26) + .40f * MathF.Max(0, up - 26), cliff = off < 0 ? MathF.Max(-10, .45f * off) : .95f * off + 2.6f * Easing.Smooth(off / 4);
        float most = Isle.Sea + Mix(cliff, beach, At(x, z)), over = high - most;
        // Where the two meet there is no corner.
        return over <= -2 ? high : over >= 2 ? most : MathF.Min(high, most) - .5f * (1 - MathF.Abs(over) / 2) * (1 - MathF.Abs(over) / 2);
    }
}
