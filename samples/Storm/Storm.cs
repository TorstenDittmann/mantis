using System.Numerics;

namespace MantisProject;

/// <summary>A stroke of lightning: when, where on the map, how bright, and a number for its shape.</summary>
public readonly record struct Stroke(int At, Vector2 Place, float Power, int Shape);

/// <summary>When lightning strikes. It depends only on the clock, so sound and picture agree in every replay.</summary>
public static class Storm
{
    private const int Window = 170;
    /// <summary>Ticks that a stroke glows.</summary>
    public const int Glow = 34;
    /// <summary>Meters that sound travels in a second.</summary>
    public const float Sound = 343;

    public static Stroke? In(int window)
    {
        if (window < 0 || Plan.Chance(window, 811) > .66f) return null;
        int at = window * Window + (int)(120 * Plan.Chance(window, 812));
        // The ship makes about 11 meters a second. Strokes fall around the place where she is by then.
        float x = at / 60f * 10.5f, far = 700 + 3300 * Plan.Chance(window, 813), side = 2.4f * (Plan.Chance(window, 814) - .5f);
        return new(at, new(x + far * Sea.Cos(side), far * Sea.Sin(side)), .5f + .6f * Plan.Chance(window, 815), window * 7 + 3);
    }

    public static Stroke? Latest(int clock)
    {
        for (int w = clock / Window; w >= clock / Window - 1; w--)
            if (In(w) is { } s && s.At <= clock && clock - s.At < Glow) return s;
        return null;
    }

    /// <summary>The stroke whose thunder arrives at a place on this tick. Sound needs three seconds for a kilometer.</summary>
    public static Stroke? Heard(int clock, Vector2 at)
    {
        for (int w = clock / Window; w >= clock / Window - 7; w--)
            if (In(w) is { } s && s.At + (int)(Vector2.Distance(s.Place, at) / Sound * 60) == clock) return s;
        return null;
    }

    /// <summary>Three fading pulses.</summary>
    public static float Pulse(float age) => age is < 0 or >= Glow ? 0
        : Fade(age / 2) + (age >= 6 ? .75f * Fade((age - 6) / 2.5f) : 0) + (age >= 14 ? .5f * Fade((age - 14) / 4) : 0);

    private static float Fade(float x) => 1 / (1 + x + x * x * .7f + x * x * x * .4f);
}
