using System.Numerics;

namespace MantisProject;

/// <summary>
/// The land of chapters 3 to 14, in metres, with Lake's camp at the origin and the mountains to the north (-Z). Height zero is the camp, which lies
/// 12,000 feet above the sea. Each chapter moves the origin to where it plays, so that numbers stay small. A plain first version: City makes the mountains.
/// </summary>
internal static class Range
{
    private const float Foot = .3048f;
    /// <summary>The camp lies this high above the sea.</summary>
    public const float Sea = 12000 * Foot;
    /// <summary>The pass between two peaks, 23,570 feet above the sea.</summary>
    public static readonly Vector3 Gap = new(2400, 23570 * Foot - Sea, -21000);
    /// <summary>The city stands on a plateau 20,000 feet above the sea.</summary>
    public const float Plateau = 20000 * Foot - Sea;
    /// <summary>Where the plane lands on the far side: a smooth snowfield above the city.</summary>
    public static readonly Vector3 Landing = new(3000, Plateau + 260, -29000);
    /// <summary>The peaks rise more than 34,000 feet above the sea.</summary>
    public const float Peaks = 34000 * Foot - Sea;

    private static float Hash(int x, int z) { uint h = (uint)(x * 374761393 + z * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    private static float Noise(float x, float z)
    {
        int ix = (int)MathF.Floor(x), iz = (int)MathF.Floor(z); float u = x - ix, v = z - iz; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        float a = Hash(ix, iz), b = Hash(ix + 1, iz), c = Hash(ix, iz + 1), d = Hash(ix + 1, iz + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>Height of the land over the camp.</summary>
    public static float Height(float x, float z)
    {
        float ridge = 0, size = 1, much = .5f; for (int i = 0; i < 6; i++) { ridge += much * (1 - MathF.Abs(2 * Noise(x / 5200 * size + 7.3f * i, z / 5200 * size) - 1)); size *= 2.03f; much *= .5f; }
        // From the camp the foothills rise to a wall of peaks, and behind it lies the plateau.
        float wall = Smooth(-7000, Gap.Z, z) * (1 - Smooth(Gap.Z, -27500, z)), behind = Smooth(Gap.Z + 1500, -27000, z), foothills = Smooth(-900, -9000, z) * 700 * ridge;
        float peaks = wall * (Peaks * (.35f + .85f * ridge)), low = float.Lerp(foothills, Plateau + 260 * Smooth(-30600, -28600, z) + 12 * ridge, behind), height = MathF.Max(low, low * (1 - wall) + peaks);
        // The gap is cut through the wall.
        float gap = 1 - Smooth(350, 1500, MathF.Abs(x - Gap.X)); height = float.Lerp(height, MathF.Min(height, MathF.Max(low, Gap.Y - 150 - MathF.Abs(z - Gap.Z) * .18f)), gap * wall > 0 ? gap : 0);
        return height + (z > -3000 ? 3 * Noise(x / 60, z / 60) * Smooth(0, 160, MathF.Sqrt(x * x + z * z)) : 0);
    }
}
