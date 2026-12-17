using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal static class Daylight
{
    public static EnvironmentMap Sky()
    {
        const int width = 128, height = 64;
        var sky = new Vector3[width * height];
        var window = Vector3.Normalize(new Vector3(1, .45f, .86f));
        for (int v = 0; v < height; v++)
        for (int u = 0; u < width; u++)
        {
            float a = ((u + .5f) / width - .5f) * Tau, b = (.5f - (v + .5f) / height) * PI;
            var n = new Vector3(Cos(b) * Cos(a), Sin(b), Cos(b) * Sin(a));
            var light = Vector3.Lerp(new(.163f, .237f, .35f), new(.263f, .378f, .62f), n.Y);
            if (n.Y < 0) light = new(.12f, .072f, .043f);
            sky[v * width + u] = light + new Vector3(3.45f, 2.51f, 1.61f) * Pow(Max(0, Vector3.Dot(n, window)), 53);
        }
        return EnvironmentMap.Bake(width, height, sky, size: 16, samples: 40);
    }

    // Each paving stone has a worn lip and pits, with tangent normals from height differences.
    public static PbrMaps Stone(bool paving)
    {
        int n = paving ? 128 : 256;
        var rng = new Random(paving ? 1403 : 123);
        byte[] color = new byte[n * n * 4], normal = new byte[color.Length];
        float[] height = new float[n * n];
        for (int j = 0; j < n; j++)
        for (int i = 0; i < n; i++)
        {
            float x = (i + .5f) / n, y = (j + .5f) / n;
            float grain = rng.NextSingle(), pit = grain > .982f ? (paving ? .21f : .092f) : 0;
            float edge = Min(Min(x, 1 - x), Min(y, 1 - y));
            float wear = .41f * Sin(42 * x + 5 * Cos(8 * y)) + .29f * Cos(19 * y + 13 * x) + .3f * grain;
            float lip = paving ? Math.Clamp(1 - edge * 17 + .13f * wear, 0, 1) : 0;
            float dye = .87f + wear * .082f + .047f * grain - pit - .23f * lip;
            int k = j * n + i;
            height[k] = .18f * wear + .08f * grain - pit - 2.45f * lip * lip;
            color[k * 4] = color[k * 4 + 1] = color[k * 4 + 2] = (byte)Min(255, 255 * dye);
            color[k * 4 + 3] = 255;
        }
        for (int k = 0; k < height.Length; k++)
        {
            float dx = k % n == 0 || k % n == n - 1 ? 0 : height[k - 1] - height[k + 1];
            float dy = k < n || k >= height.Length - n ? 0 : height[k - n] - height[k + n];
            var p = 127.5f * (Vector3.Normalize(new(dx, dy, 1)) + Vector3.One);
            (normal[k * 4], normal[k * 4 + 1], normal[k * 4 + 2], normal[k * 4 + 3]) = ((byte)p.X, (byte)p.Y, (byte)p.Z, 255);
        }
        return new(new(n, n, color), new(n, n, normal));
    }
}
