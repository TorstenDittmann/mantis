using System.Numerics;

namespace MantisProject;

/// <summary>
/// The map. The ship leaves the open sea at the origin and sails along X to North Haven, which lies in the lee of its
/// island behind two breakwaters.
/// </summary>
public static class Harbour
{
    public const float Gate = 4150, GateHalf = 110;
    /// <summary>Where the ship comes to rest.</summary>
    public static readonly Vector2 Berth = new(4600, 40);

    /// <summary>The middle lines of the breakwaters, from the harbour mouth to the island.</summary>
    public static readonly Vector2[] North = [new(4150, -120), new(4180, -260), new(4300, -480), new(4530, -700), new(4910, -860)];
    public static readonly Vector2[] South = [new(4130, 120), new(4140, 260), new(4230, 470), new(4440, 690), new(4870, 880)];

    /// <summary>The advised course, as Z over X.</summary>
    public static float Route(float x) =>
        150 * (Sea.Smooth(520, 900, x) - Sea.Smooth(1550, 1950, x)) - 120 * (Sea.Smooth(1950, 2300, x) - Sea.Smooth(2700, 3300, x));

    /// <summary>Meters into the land, below zero over water.</summary>
    public static float Land(Vector2 at)
    {
        float z = at.Y, shore = 4870 + 120 * Sea.Sin(z * .0031f + .6f) + 55 * Sea.Sin(z * .0083f + 2) + 24 * Sea.Sin(z * .021f) + .00018f * z * z;
        float d = (at.X - shore) * .82f;
        return MathF.Max(d, MathF.Max(Wall(North, at), Wall(South, at)));
    }

    /// <summary>Meters into a breakwater at the waterline.</summary>
    public static float Wall(Vector2[] line, Vector2 at)
    {
        float best = float.MaxValue;
        for (int i = 1; i < line.Length; i++)
        {
            Vector2 a = line[i - 1], b = line[i], along = b - a;
            float t = Math.Clamp(Vector2.Dot(at - a, along) / along.LengthSquared(), 0, 1);
            best = MathF.Min(best, Vector2.Distance(at, a + along * t));
        }
        return 17 - best;
    }
}
