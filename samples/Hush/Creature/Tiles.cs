using Mantis.Rendering;
using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>Repeating patches for skin and linen, made when the game starts.</summary>
internal static class Tiles
{
    /// <summary>Dead skin: slopes of pores and creases in RG, veins in B and blotches in A.</summary>
    public static Atlas Skin(int size, int seed)
    {
        var random = new Random(seed); var height = new float[size * size]; int M(int i) => i & size - 1;
        // Cells of two sizes with dry creases between them.
        foreach (var (count, deep) in ((int, float)[])[(900, .55f), (5200, .45f)])
        {
            int grid = (int)Sqrt(count); var points = new Vector2[grid * grid]; for (int i = 0; i < points.Length; i++) points[i] = new((i % grid + random.NextSingle()) / grid * size, (i / grid + random.NextSingle()) / grid * size);
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    int cx = x * grid / size, cy = y * grid / size; float a = 1e9f, b = 1e9f;
                    for (int v = -2; v <= 2; v++) for (int u = -2; u <= 2; u++)
                    {
                        int gx = cx + u, gy = cy + v; var p = points[(gy + grid) % grid * grid + (gx + grid) % grid] + new Vector2(Floor(gx / (float)grid) * size, Floor(gy / (float)grid) * size); float d = Vector2.Distance(p, new(x + .5f, y + .5f)); if (d < a) (a, b) = (d, a); else if (d < b) b = d;
                    }
                    float gap = (b - a) * grid / size; height[y * size + x] += deep * Math.Clamp(gap * 3.2f, 0, 1);
                }
            });
        }
        var bend = Fractal(size, 5, 4, random); var path = Fractal(size, 4, 3, random); var fine = Fractal(size, 9, 3, random); var blot = Fractal(size, 6, 5, random); var pixels = new byte[size * size * 4];
        for (int i = 0; i < height.Length; i++) height[i] += .5f * bend[i];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            int o = y * size + x; int wx = M(x + (int)((bend[o] - .5f) * size * .12f)), wy = M(y + (int)((blot[o] - .5f) * size * .12f)); float vein = Max(Line(path[wy * size + wx] - .5f, .012f), .65f * Line(fine[wy * size + wx] - .5f, .017f));
            float sx = (height[y * size + M(x + 1)] - height[y * size + M(x - 1)]) * 1.1f, sy = (height[M(y + 1) * size + x] - height[M(y - 1) * size + x]) * 1.1f;
            pixels[o * 4] = Pack(.5f + .5f * sx); pixels[o * 4 + 1] = Pack(.5f + .5f * sy); pixels[o * 4 + 2] = Pack(vein); pixels[o * 4 + 3] = Pack(blot[o]);
        }
        return new(size, size, pixels); static float Line(float d, float w) => Exp(-d * d / (w * w));
    }

    /// <summary>Plain weave with uneven yarn: slopes in RG, how high the thread lies in B and grime in A. 32 threads each way.</summary>
    public static Atlas Weave(int size, int seed)
    {
        const int Threads = 32; var random = new Random(seed); var grime = Fractal(size, 5, 5, random); var slub = Fractal(size, 11, 3, random); float[] warp = Yarn(), weft = Yarn(); float[] Yarn() => [.. Enumerable.Range(0, Threads).Select(_ => .74f + .34f * random.NextSingle())];
        var height = new float[size * size]; var pixels = new byte[size * size * 4]; int M(int i) => i & size - 1;
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * Threads, v = (y + .5f) / size * Threads; int i = (int)u, j = (int)v; float fu = u - i - .5f, fv = v - j - .5f, w = slub[y * size + x]; bool over = (i + j) % 2 == 0;
                float a = Thread(fu, fv, warp[i] * (.8f + .4f * w), over), b = Thread(fv, fu, weft[j] * (.8f + .4f * w), !over); height[y * size + x] = Max(a, b);
            }
        });
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            int o = y * size + x; float sx = (height[y * size + M(x + 1)] - height[y * size + M(x - 1)]) * 1.5f, sy = (height[M(y + 1) * size + x] - height[M(y - 1) * size + x]) * 1.5f;
            pixels[o * 4] = Pack(.5f + .5f * sx); pixels[o * 4 + 1] = Pack(.5f + .5f * sy); pixels[o * 4 + 2] = Pack(height[o]); pixels[o * 4 + 3] = Pack(grime[o]);
        }
        return new(size, size, pixels);
        static float Thread(float across, float along, float width, bool over) { float d = Abs(across) / (width * .52f); if (d >= 1) return 0; return Sqrt(1 - d * d) * .55f + (over ? .45f : .10f) * Cos(along * PI) * (over ? 1 : -1) + (over ? 0 : .10f); }
    }
    private static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);

    /// <summary>Tileable value noise, normalised to fill 0 to 1.</summary>
    public static float[] Fractal(int size, int cells, int octaves, Random random)
    {
        var sum = new float[size * size]; float gain = 1;
        for (int o = 0; o < octaves; o++, cells *= 2, gain *= .55f)
        {
            int n = cells; var grid = new float[n * n]; for (int i = 0; i < grid.Length; i++) grid[i] = random.NextSingle();
            float g = gain;
            Parallel.For(0, size, y =>
            {
                float fy = y * (float)n / size; int j = (int)fy; float v = fy - j; v = v * v * (3 - 2 * v);
                for (int x = 0; x < size; x++)
                {
                    float fx = x * (float)n / size; int i = (int)fx; float u = fx - i; u = u * u * (3 - 2 * u);
                    float a = grid[j % n * n + i % n], b = grid[j % n * n + (i + 1) % n], c = grid[(j + 1) % n * n + i % n], d = grid[(j + 1) % n * n + (i + 1) % n];
                    sum[y * size + x] += g * (a + (b - a) * u + (c - a + (a - b - c + d) * u) * v);
                }
            });
        }
        float low = sum.Min(), high = sum.Max();
        for (int i = 0; i < sum.Length; i++) sum[i] = (sum[i] - low) / (high - low);
        return sum;
    }
}
