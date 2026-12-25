using System.Numerics;
using System.Runtime.CompilerServices;

namespace MantisProject;

/// <summary>A stroke of lightning: when, where on the map, how bright, a number for its shape, and whether clouds hide it.</summary>
public readonly record struct Stroke(int At, Vector2 Place, float Power, int Shape, bool Hidden);

/// <summary>The last strokes. Thunder of the farthest one is still on its way when the oldest leaves.</summary>
[InlineArray(Storm.Kept)]
public struct Strokes { private Stroke _first; }

/// <summary>When lightning strikes and when its thunder arrives.</summary>
public static class Storm
{
    public const int Kept = 14;
    private const int Window = 105;
    /// <summary>Ticks that a stroke glows.</summary>
    public const int Glow = 44;
    /// <summary>Meters that sound travels in a second.</summary>
    public const float Sound = 343;

    /// <summary>The next stroke of the weather itself, if one falls on this tick. busy says how many of the possible ones fall.</summary>
    public static (float Far, float Bearing, float Power, bool Hidden)? Due(int clock, float busy)
    {
        int w = clock / Window;
        if (Plan.Chance(w, 811) > busy || clock != w * Window + (int)(90 * Plan.Chance(w, 812))) return null;
        bool hidden = Plan.Chance(w, 816) < .36f;
        float c = Plan.Chance(w, 813);
        // Most of them fall ahead, where the captain looks. A few come very close.
        return (hidden ? 900 + 2600 * c : 380 + 2700 * c * c, 2.3f * (Plan.Chance(w, 814) - .5f), .65f + .5f * Plan.Chance(w, 815), hidden);
    }

    /// <summary>Whether the thunder arrives between two ticks. Sound needs three seconds for a kilometer.</summary>
    public static bool Arrives(in Stroke stroke, int clock, Vector2 before, Vector2 now) => stroke.Power > 0
        && stroke.At + Vector2.Distance(stroke.Place, now) / Sound * 60 <= clock && stroke.At + Vector2.Distance(stroke.Place, before) / Sound * 60 > clock - 1;

    /// <summary>A flash and two weaker ones after it. More of them would flicker too much for some eyes.</summary>
    public static float Pulse(float age) => age is < 0 or >= Glow ? 0
        : (Fade(age / 2.2f) + (age >= 9 ? .75f * Fade((age - 9) / 3.2f) : 0) + (age >= 23 ? .35f * Fade((age - 23) / 5) : 0)) * Math.Min(1, (Glow - age) / 8);

    private static float Fade(float x) => 1 / (1 + x + x * x * .7f + x * x * x * .4f);
}
