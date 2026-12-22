using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Small repeating textures made from noise. RGB is sRGB color. For alpha see Art/ground.glsl.</summary>
internal static class GroundTextures
{
    private const int Size = 256;

    public static TextureMap Turf { get; } = Make((x, y) =>
    {
        // Short blades: noise that is stretched in a direction which itself wanders.
        float lean = Noise(x, y, 4, 1) * 3;
        float blade = Noise(x + lean / 24, y, 64, 2) * .6f + Noise(x, y + lean / 24, 32, 3) * .4f;
        float height = Clamp(blade * 1.5f - .25f);
        return (Vector3.Lerp(new(.24f, .33f, .13f), new(.5f, .56f, .25f), height * .8f + Noise(x, y, 8, 4) * .2f), height);
    });

    public static TextureMap Stone { get; } = Make((x, y) =>
    {
        var (near, second, id) = Pebbles(x, y, 9);
        float gap = Clamp((second - near) * 3.2f), rough = Fractal(x, y, 16, 5);
        // Broken layers: ridges of noise at several sizes.
        float crag = 0, size = .3f;
        for (int i = 0, cells = 5; i < 5; i++, cells *= 2, size *= .85f) crag += size * (1 - Abs(2 * Noise(x, y, cells, 60 + i) - 1));
        return (Vector3.Lerp(new(.27f, .25f, .22f), new(.68f, .65f, .6f), gap * (.45f + .35f * id + .3f * (rough - .5f))), Clamp(crag * 1.4f - .3f));
    });

    public static TextureMap Earth { get; } = Make((x, y) =>
    {
        var (near, second, id) = Pebbles(x, y, 14);
        float grain = Fractal(x, y, 8, 6), stone = id > .72f ? Clamp((second - near) * 4 - .5f) : 0;
        var soil = Vector3.Lerp(new(.33f, .25f, .17f), new(.62f, .5f, .36f), grain);
        return (Vector3.Lerp(soil, new(.64f, .58f, .5f), stone * .8f), Clamp(grain * .5f + stone * .5f));
    });

    private static TextureMap Make(Func<float, float, (Vector3 Color, float Height)> texel)
    {
        var pixels = new byte[Size * Size * 4];
        for (int y = 0, at = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var (color, height) = texel((x + .5f) / Size, (y + .5f) / Size);
                foreach (float v in (ReadOnlySpan<float>)[color.X, color.Y, color.Z, height]) pixels[at++] = (byte)(Clamp(v) * 255 + .5f);
            }
        return new(new Atlas(Size, Size, pixels), Anisotropy: 8);
    }

    private static float Clamp(float v) => Math.Clamp(v, 0, 1);

    private static float Hash(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 974634777);
        h = (h ^ h >> 13) * 1274126177;
        return ((h ^ h >> 16) & 0xffffff) / 16777216f;
    }

    // Value noise with a whole number of cells, so the opposite edges match.
    private static float Noise(float x, float y, int cells, int seed)
    {
        x = (x - Floor(x)) * cells;
        y = (y - Floor(y)) * cells;
        int ix = (int)x, iy = (int)y;
        float fx = x - ix, fy = y - iy;
        fx *= fx * (3 - 2 * fx);
        fy *= fy * (3 - 2 * fy);
        float At(int dx, int dy) => Hash((ix + dx) % cells, (iy + dy) % cells, seed);
        return float.Lerp(float.Lerp(At(0, 0), At(1, 0), fx), float.Lerp(At(0, 1), At(1, 1), fx), fy);
    }

    private static float Fractal(float x, float y, int cells, int seed) =>
        Noise(x, y, cells, seed) * .5f + Noise(x, y, cells * 2, seed + 20) * .3f + Noise(x, y, cells * 4, seed + 40) * .2f;

    // Distances to the nearest two of a jittered grid of points, and a random number for the nearest.
    private static (float Near, float Second, float Id) Pebbles(float x, float y, int cells)
    {
        x *= cells;
        y *= cells;
        float near = 9, second = 9, id = 0;
        for (int j = (int)y - 1; j <= (int)y + 1; j++)
            for (int i = (int)x - 1; i <= (int)x + 1; i++)
            {
                int a = (i + cells) % cells, b = (j + cells) % cells;
                float d = Vector2.Distance(new(x, y), new(i + .1f + .8f * Hash(a, b, 7), j + .1f + .8f * Hash(a, b, 8)));
                if (d < near) (second, near, id) = (near, d, Hash(a, b, 9));
                else second = Min(second, d);
            }
        return (near, second, id);
    }
}
