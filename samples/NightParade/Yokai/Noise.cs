using System.Numerics;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>Noise for shapes and pictures. It never reaches the rules.</summary>
internal static class Noise
{
    private static float Corner(int x, int y, int z, float u, float v, float w)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683); h = (h ^ h >> 13) * 1274126177; h = (h ^ h >> 16) & 15;
        float a = h < 8 ? u : v, b = h < 4 ? v : h is 12 or 14 ? u : w; return ((h & 1) == 0 ? a : -a) + ((h & 2) == 0 ? b : -b);
    }
    /// <summary>Smooth noise from 0 to 1 with a period of about one unit.</summary>
    public static float At(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z, i = u * u * u * (u * (u * 6 - 15) + 10), j = v * v * v * (v * (v * 6 - 15) + 10), k = w * w * w * (w * (w * 6 - 15) + 10);
        static float L(float a, float b, float t) => a + (b - a) * t;
        return .5f + .62f * L(L(L(Corner(x, y, z, u, v, w), Corner(x + 1, y, z, u - 1, v, w), i), L(Corner(x, y + 1, z, u, v - 1, w), Corner(x + 1, y + 1, z, u - 1, v - 1, w), i), j), L(L(Corner(x, y, z + 1, u, v, w - 1), Corner(x + 1, y, z + 1, u - 1, v, w - 1), i), L(Corner(x, y + 1, z + 1, u, v - 1, w - 1), Corner(x + 1, y + 1, z + 1, u - 1, v - 1, w - 1), i), j), k);
    }
    public static float Cloud(Vector3 p, int octaves = 3) { float sum = 0, much = .5f, all = 0; for (int i = 0; i < octaves; i++) { sum += much * At(p); all += much; much *= .5f; p = p * 2.03f + new Vector3(7.1f, 3.3f, 5.7f); } return sum / all; }
    /// <summary>Soft folds between sharp creases: 0 in a crease and 1 on a fold.</summary>
    public static float Folds(Vector3 p) => Math.Min(1, Abs(2 * At(p) - 1) * 2.6f) * .65f + Math.Min(1, Abs(2 * At(p * 2.1f + new Vector3(3.7f, 9.1f, 1.3f)) - 1) * 2.6f) * .35f;
    public static float Dice(int x, int y, int seed) { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1440662683); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; h *= 2246822519; return (h ^ h >> 13) / 4294967295f; }
}
