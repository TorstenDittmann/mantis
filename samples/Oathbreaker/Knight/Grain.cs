using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>One tile of used steel: slopes of scratches, pits and grinding in RG, scratch depth in B and grime in A.</summary>
internal static class Grain
{
    public static Atlas Bake(int size, int seed)
    {
        var random = new Random(seed); var depth = new float[size * size]; var cut = new float[size * size];
        int At(int x, int y) => (y & size - 1) * size + (x & size - 1);
        // Fine grinding marks in patches of one direction, then stray scratches of every length.
        void Scratch(float x, float y, float angle, float length, float width, float deep, float curl)
        {
            int steps = (int)(length * 1.6f);
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)Math.Max(1, steps - 1), k = deep * Sin(PI * Math.Clamp(t * 1.04f, 0, 1));
                x += Cos(angle) * length / steps; y += Sin(angle) * length / steps; angle += curl / steps;
                int r = (int)Ceiling(width + 1);
                for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++)
                {
                    float px = Floor(x) + u, py = Floor(y) + v, dx = px + .5f - x, dy = py + .5f - y;
                    float d = Abs(dx * Sin(angle) - dy * Cos(angle)), along = Abs(dx * Cos(angle) + dy * Sin(angle));
                    if (along > 1) continue;
                    float w = k * Math.Clamp(1.2f - d / width, 0, 1); int a = At((int)px, (int)py);
                    if (w > cut[a]) cut[a] = w;
                }
            }
        }
        float unit = size / 1024f;
        for (int patch = 0; patch < 70; patch++)
        {
            float cx = random.NextSingle() * size, cy = random.NextSingle() * size, angle = random.NextSingle() * Tau;
            for (int i = 0; i < 46; i++)
                Scratch(cx + (random.NextSingle() - .5f) * 260 * unit, cy + (random.NextSingle() - .5f) * 260 * unit, angle + (random.NextSingle() - .5f) * .22f,
                    (60 + 170 * random.NextSingle()) * unit, .75f, .10f + .16f * random.NextSingle(), (random.NextSingle() - .5f) * .1f);
        }
        for (int i = 0; i < 260; i++)
            Scratch(random.NextSingle() * size, random.NextSingle() * size, random.NextSingle() * Tau, (18 + 210 * Pow(random.NextSingle(), 3)) * unit, .8f + .5f * random.NextSingle(), .25f + .5f * random.NextSingle(), (random.NextSingle() - .5f) * .5f);
        for (int i = 0; i < 16; i++)
            Scratch(random.NextSingle() * size, random.NextSingle() * size, random.NextSingle() * Tau, (90 + 180 * random.NextSingle()) * unit, 1.5f + random.NextSingle(), 1, (random.NextSingle() - .5f) * .25f);
        for (int i = 0; i < size * size; i++) depth[i] = -cut[i];
        // Corrosion pits, in clusters.
        for (int i = 0; i < 1500; i++)
        {
            float x = random.NextSingle() * size, y = random.NextSingle() * size, r = (.9f + 2.6f * Pow(random.NextSingle(), 4)) * unit + .5f;
            int n = (int)Ceiling(r + 1);
            for (int v = -n; v <= n; v++) for (int u = -n; u <= n; u++)
            {
                float d = Sqrt(u * u + v * v) / r; if (d < 1.3f) depth[At((int)x + u, (int)y + v)] -= .55f * Math.Clamp(1.3f - d, 0, 1);
            }
        }
        var grime = Fractal(size, 6, 5, random);
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float sx = (depth[At(x + 1, y)] - depth[At(x - 1, y)]) * .5f, sy = (depth[At(x, y + 1)] - depth[At(x, y - 1)]) * .5f;
            int a = At(x, y) * 4;
            pixels[a] = Pack(.5f + .5f * sx); pixels[a + 1] = Pack(.5f + .5f * sy); pixels[a + 2] = Pack(cut[a / 4]); pixels[a + 3] = Pack(grime[a / 4]);
        }
        return new Atlas(size, size, pixels);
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
