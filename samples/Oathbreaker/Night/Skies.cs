using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What the sky is painted with: a noise for the clouds, the moon's face, and the light that skies and rooms throw on things.</summary>
internal static class Skies
{
    /// <summary>Four tileable noises: broad banks in R, torn edges in G, wisps in B and a warp in A.</summary>
    public static Atlas Clouds(int size)
    {
        var random = new Random(1476);
        var broad = Grain.Fractal(size, 4, 6, random); var a = Grain.Fractal(size, 5, 6, random); var b = Grain.Fractal(size, 6, 6, random); var fine = Grain.Fractal(size, 14, 5, random);
        var pixels = new byte[size * size * 4]; int mask = size - 1;
        float At(float[] n, float x, float y)
        {
            int i = (int)Floor(x), j = (int)Floor(y); float u = x - i, v = y - j;
            float p = n[(j & mask) * size + (i & mask)], q = n[(j & mask) * size + (i + 1 & mask)], r = n[(j + 1 & mask) * size + (i & mask)], s = n[(j + 1 & mask) * size + (i + 1 & mask)];
            return p + (q - p) * u + (r - p + (p - q - r + s) * u) * v;
        }
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x; float pull = size * .11f;
                // Pull one noise along another, twice, which draws threads out of the edges.
                float ux = (At(a, x, y) - .5f) * pull, uy = (At(b, x, y) - .5f) * pull;
                float vx = (At(a, x + ux * 2, y + uy * 2) - .5f) * pull, vy = (At(b, x + ux * 2, y + uy * 2) - .5f) * pull;
                float torn = 1 - Abs(2 * At(broad, x * 2 + vx * 2.2f, y * 2 + vy * 2.2f) - 1), wisp = At(fine, x + vx * .8f, y + vy * .8f);
                pixels[4 * i] = Pack(At(broad, x + ux * .7f, y + uy * .7f)); pixels[4 * i + 1] = Pack(Pow(torn, 1.3f)); pixels[4 * i + 2] = Pack(wisp); pixels[4 * i + 3] = Pack(b[i]);
            }
        });
        return new Atlas(size, size, pixels);
    }

    /// <summary>A full moon: dark seas, bright highlands, craters with rays.</summary>
    public static Atlas Moon(int size)
    {
        var random = new Random(7); var seas = Grain.Fractal(256, 3, 5, random); var rough = Grain.Fractal(256, 16, 4, random);
        var light = new float[size * size];
        float At(float[] n, float u, float v) => n[((int)(v * 256) & 255) * 256 + ((int)(u * 256) & 255)];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size, v = (y + .5f) / size, sea = Smooth(.50f, .66f, At(seas, u * .9f + .13f, v * .9f + .31f) + .10f * (At(rough, u, v) - .5f) + .10f * (.55f - v));
            light[y * size + x] = .94f - .44f * sea + .16f * (At(rough, u * 1.7f, v * 1.7f) - .5f);
        }
        void Crater(float u, float v, float r, float deep, bool rays)
        {
            float reach = rays ? r * 13 : r * 1.7f; int cx = (int)(u * size), cy = (int)(v * size), n = (int)(reach * size) + 1;
            for (int y = Math.Max(0, cy - n); y <= Math.Min(size - 1, cy + n); y++) for (int x = Math.Max(0, cx - n); x <= Math.Min(size - 1, cx + n); x++)
            {
                float dx = (x + .5f) / size - u, dy = (y + .5f) / size - v, d = Sqrt(dx * dx + dy * dy) / r; if (d > reach / r) continue;
                ref float l = ref light[y * size + x];
                if (d < 1) l -= deep * (.55f + .45f * dy / r) * (1 - Pow(d, 6));
                l += deep * .9f * Exp(-Pow((d - 1.05f) / .16f, 2));
                if (rays && d > 1) { float turn = Atan2(dy, dx), streak = Pow(.5f + .5f * Sin(turn * 11 + 2 * Sin(turn * 3 + u * 40)), 3); l += .20f * streak * Exp(-d * .30f) + .12f * Exp(-d * .55f); }
            }
        }
        for (int i = 0; i < 420; i++) Crater(random.NextSingle(), random.NextSingle(), .003f + .020f * Pow(random.NextSingle(), 5), .05f + .10f * random.NextSingle(), false);
        Crater(.44f, .81f, .021f, .16f, true); Crater(.30f, .42f, .016f, .14f, true); Crater(.71f, .33f, .011f, .12f, true); Crater(.62f, .60f, .009f, .10f, true);
        var pixels = new byte[size * size * 4];
        for (int i = 0; i < size * size; i++) { byte p = Pack(light[i]); (pixels[4 * i], pixels[4 * i + 1], pixels[4 * i + 2], pixels[4 * i + 3]) = (p, p, p, 255); }
        return new Atlas(size, size, pixels);
    }

    /// <summary>The light between two maps. Filtering is linear, so this is the map of the light between.</summary>
    public static EnvironmentMap Between(EnvironmentMap a, EnvironmentMap b, float t)
    {
        var map = a.Tinted(Vector3.One); for (int i = 0; i < map.Pixels.Length; i++) map.Pixels[i] = (Half)float.Lerp((float)a.Pixels[i], (float)b.Pixels[i], t);
        return map;
    }

    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
}
