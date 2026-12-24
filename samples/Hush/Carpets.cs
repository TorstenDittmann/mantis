using System.Numerics;

namespace MantisProject;

/// <summary>Carpets swallow half of every step, so they are worth a detour.</summary>
internal static class Carpets
{
    /// <summary>The corners on the floor, the height, and the color as sRGB.</summary>
    public static readonly (Vector2 Min, Vector2 Max, float Y, int Tone)[] All =
    [
        (new(-1.1f, 2.05f), new(1.1f, 6.7f), 0, 0x5e1418), (new(-4.6f, -2.9f), new(-2.4f, 1.2f), 0, 0x3c2418),
        (new(-11.9f, -4.9f), new(-7.9f, -1.3f), 0, 0x3a1a1e), (new(-12.6f, 2.6f), new(-6.7f, 5.6f), 0, 0x24303a),
        (new(10.1f, .9f), new(13.1f, 4.6f), 0, 0x4a1c1a), (new(-12.6f, -5.2f), new(-8.4f, -1.0f), House.Upper, 0x2c3a34),
        (new(-10.9f, 3.4f), new(-8.1f, 5.6f), House.Upper, 0x4a3a2c), (new(7.2f, -5.4f), new(11.0f, -2.2f), House.Upper, 0x481418),
        (new(8.0f, 3.5f), new(11.2f, 6.2f), House.Upper, 0x22342a), (new(-4.55f, .2f), new(-3.65f, 5.2f), House.Upper, 0x5e1418), (new(3.65f, .2f), new(4.55f, 5.2f), House.Upper, 0x5e1418),
    ];

    /// <summary>The runner on the great stair and on both flights.</summary>
    public static bool On(Vector3 feet)
    {
        if (feet.Y is > .05f and < House.Upper - .05f && MathF.Abs(feet.X) < 5) return MathF.Abs(feet.X) < 1.1f || feet.Z > House.StairTop && MathF.Abs(MathF.Abs(feet.X) - 4.13f) < .5f;
        foreach (var (min, max, y, _) in All)
            if (MathF.Abs(feet.Y - y) < .1f && feet.X > min.X && feet.X < max.X && feet.Z > min.Y && feet.Z < max.Y) return true;
        return false;
    }
}
