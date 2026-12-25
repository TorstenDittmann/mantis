using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Pictures out of noise that repeat without a seam: the clouds, and the fine shape of snow.</summary>
internal static class Weave
{
    /// <summary>Noise from 0 to 1 in several sizes. <paramref name="cells"/> is how many of the largest lie side by side.</summary>
    public static float[] Fractal(int size, int cells, int octaves, int seed, float fade = .55f)
    {
        var sum = new float[size * size]; float gain = 1;
        for (int o = 0; o < octaves && cells < size; o++, cells *= 2, gain *= fade)
        {
            int n = cells, salt = seed * 31 + o; float share = gain;
            Parallel.For(0, size, y =>
            {
                float fy = y * (float)n / size; int j = (int)fy; float v = fy - j; v = v * v * v * (v * (v * 6 - 15) + 10);
                for (int x = 0; x < size; x++)
                {
                    float fx = x * (float)n / size; int i = (int)fx; float u = fx - i; u = u * u * u * (u * (u * 6 - 15) + 10);
                    float a = Hash(i, j, salt), b = Hash((i + 1) % n, j, salt), c = Hash(i, (j + 1) % n, salt), d = Hash((i + 1) % n, (j + 1) % n, salt);
                    sum[y * size + x] += share * (a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v);
                }
            });
        }
        float low = sum.Min(), high = sum.Max(); for (int i = 0; i < sum.Length; i++) sum[i] = (sum[i] - low) / (high - low); return sum;
    }
    private static float Hash(int x, int y, int salt) { uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1442695041); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    private static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
    private static float At(float[] n, int size, float x, float y)
    {
        int i = (int)Floor(x), j = (int)Floor(y), mask = size - 1; float u = x - i, v = y - j;
        float p = n[(j & mask) * size + (i & mask)], q = n[(j & mask) * size + (i + 1 & mask)], r = n[(j + 1 & mask) * size + (i & mask)], s = n[(j + 1 & mask) * size + (i + 1 & mask)]; return p + (q - p) * u + (r - p + (p - q - r + s) * u) * v;
    }

    /// <summary>Broad banks in R, torn edges in G, wisps in B and a warp in A.</summary>
    public static Atlas Clouds(int size)
    {
        var broad = Fractal(size, 4, 7, 1); var a = Fractal(size, 5, 6, 2); var b = Fractal(size, 6, 6, 3); var fine = Fractal(size, 14, 5, 4); var pixels = new byte[size * size * 4]; float pull = size * .11f;
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                float ux = (At(a, size, x, y) - .5f) * pull, uy = (At(b, size, x, y) - .5f) * pull, vx = (At(a, size, x + ux * 2, y + uy * 2) - .5f) * pull, vy = (At(b, size, x + ux * 2, y + uy * 2) - .5f) * pull; int i = (y * size + x) * 4;
                pixels[i] = Pack(At(broad, size, x + ux * .7f, y + uy * .7f)); pixels[i + 1] = Pack(Pow(1 - Abs(2 * At(broad, size, x * 2 + vx * 2.2f, y * 2 + vy * 2.2f) - 1), 1.3f)); pixels[i + 2] = Pack(At(fine, size, x + vx * .8f, y + vy * .8f)); pixels[i + 3] = Pack(b[y * size + x]);
            }
        });
        return new(size, size, pixels);
    }

    /// <summary>The shape of wind-packed snow: its slope in R and G, its height in B, and loose noise in A.</summary>
    public static Atlas Crust(int size)
    {
        // What the wind cuts, and small grains on it.
        var broad = Fractal(size, 6, 4, 11, .5f); var warp = Fractal(size, 5, 4, 12); var grain = Fractal(size, 48, 4, 13, .7f); var loose = Fractal(size, 9, 6, 14, .62f); var high = new float[size * size]; var pixels = new byte[size * size * 4]; int mask = size - 1;
        // Short ridges across the wind, which blows along X: a long flat side that it climbs and a steep lee, broken off wherever the patches end.
        float Ridges(int x, int y, int count, float bend, Func<int, float> patch, float from) { int i = y * size + x; float phase = (float)x / size * count + (warp[i] - .5f) * bend, k = phase - Floor(phase), up = k < .68f ? Smooth(k / .68f) : 1 - Smooth((k - .68f) / .32f); return up * Smooth(Math.Clamp((patch(i) - from) / .16f, 0, 1)); }
        Parallel.For(0, size, y => { for (int x = 0; x < size; x++) { int i = y * size + x; high[i] = .17f * Ridges(x, y, 4, 2.6f, k => broad[k], .46f) + .07f * Ridges(x, y, 9, 4.2f, k => 1 - loose[k], .42f) + .46f * broad[i] + .10f * warp[i] + .08f * grain[i]; } });
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x; float dx = high[y * size + (x + 1 & mask)] - high[y * size + (x - 1 & mask)], dy = high[(y + 1 & mask) * size + x] - high[(y - 1 & mask) * size + x]; float k = size / 128f;
                pixels[i * 4] = Pack(.5f + dx * k); pixels[i * 4 + 1] = Pack(.5f + dy * k); pixels[i * 4 + 2] = Pack(high[i]); pixels[i * 4 + 3] = Pack(loose[i]);
            }
        });
        return new(size, size, pixels); static float Smooth(float t) => t * t * (3 - 2 * t);
    }
}
