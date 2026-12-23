using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Images for wood, stone and worn paint, made once at startup. They repeat without a seam.</summary>
internal static class Paint
{
    private const int Size = 256;

    /// <summary>Four planks, each with its own grain, gaps between them and nails at the ends.</summary>
    public static readonly SurfaceMaps Wood = Make((u, v) =>
    {
        int plank = (int)(v * 4);
        float across = v * 4 - plank, gap = Min(Smooth(across / .05f), Smooth((1 - across) / .05f));
        float grain = Fine(u * 3 + plank * .37f, v * 64, 3, 64, 5), wide = Fine(u * 2, v * 16, 2, 16, 9);
        float split = Smooth((Fine(u * 4, v * 90, 4, 90, 21) - .8f) / .1f);
        float tone = (.5f + .3f * wide + .28f * (grain - .5f) + .12f * (Harbour.Chance(plank, 77) - .5f)) * (1 - .5f * split);
        return (new Vector3(tone, tone * .97f, tone * .93f) * (.25f + .75f * gap), .22f * gap + .05f * grain - .08f * split, .72f + .2f * grain);
    });

    /// <summary>Courses of rough blocks.</summary>
    public static readonly SurfaceMaps Stone = Make((u, v) =>
    {
        int row = (int)(v * 4);
        float x = u * 3 + (row % 2) * .5f, y = v * 4 - row, cell = x - Floor(x);
        float edge = Min(Min(Smooth(cell / .05f), Smooth((1 - cell) / .05f)), Min(Smooth(y / .07f), Smooth((1 - y) / .07f)));
        float rough = Fine(u * 12, v * 12, 12, 12, 31) * .6f + Fine(u * 40, v * 40, 40, 40, 32) * .4f;
        float tone = (.42f + .36f * rough + .16f * (Harbour.Chance((int)Floor(x) % 3, row + 40) - .5f)) * (.45f + .55f * edge);
        return (new Vector3(tone, tone * .985f, tone * .95f), .3f * edge + .16f * rough, .7f + .25f * rough);
    });

    /// <summary>Broken rock without any courses.</summary>
    public static readonly SurfaceMaps Rock = Make((u, v) =>
    {
        float a = Fine(u * 5, v * 7, 5, 7, 51), b = Fine(u * 14, v * 18, 14, 18, 52), c = Fine(u * 48, v * 48, 48, 48, 53);
        float ridge = 1 - Abs(2 * a - 1), height = .5f * ridge + .32f * b + .14f * c;
        float tone = .28f + .5f * height;
        return (new Vector3(tone, tone * .98f, tone * .94f), height * .9f, .66f + .3f * b);
    });

    /// <summary>Paint with scratches and patches of rust. The color multiplies the paint.</summary>
    public static readonly SurfaceMaps Worn = Make((u, v) =>
    {
        float patch = Smooth((Fine(u * 6, v * 6, 6, 6, 71) * .6f + Fine(u * 22, v * 22, 22, 22, 72) * .4f - .6f) / .1f), fine = Fine(u * 60, v * 60, 60, 60, 73);
        var paint = new Vector3(.86f + .14f * fine);
        return (Vector3.Lerp(paint, new(.5f, .3f, .2f), patch * .75f), .06f * fine - .1f * patch, .42f + .45f * patch + .1f * fine);
    });

    private static float Smooth(float x) => Math.Clamp(x, 0, 1) is var t ? t * t * (3 - 2 * t) : 0;

    // Noise that repeats after whole numbers of cells.
    private static float Fine(float x, float y, int wide, int high, int seed)
    {
        int i = (int)Floor(x), j = (int)Floor(y);
        float u = Smooth(x - i), v = Smooth(y - j);
        float At(int a, int b) => Harbour.Chance((a % wide + wide) % wide + 131 * seed, (b % high + high) % high);
        return float.Lerp(float.Lerp(At(i, j), At(i + 1, j), u), float.Lerp(At(i, j + 1), At(i + 1, j + 1), u), v);
    }

    private static SurfaceMaps Make(Func<float, float, (Vector3 Color, float Height, float Rough)> look)
    {
        var texels = new (Vector3 Color, float Height, float Rough)[Size * Size];
        for (int i = 0; i < texels.Length; i++) texels[i] = look((i % Size + .5f) / Size, (i / Size + .5f) / Size);
        byte[] color = new byte[Size * Size * 4], normal = new byte[color.Length], rough = new byte[color.Length];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int at = y * Size + x;
                float H(int a, int b) => texels[(b + Size) % Size * Size + (a + Size) % Size].Height;
                var n = Vector3.Normalize(new((H(x - 1, y) - H(x + 1, y)) * 3.2f, (H(x, y + 1) - H(x, y - 1)) * 3.2f, 1));
                Put(color, at, texels[at].Color);
                Put(normal, at, n * .5f + new Vector3(.5f));
                Put(rough, at, new(1, texels[at].Rough, 0));
            }
        return new(new(new Atlas(Size, Size, color), Anisotropy: 8), new(new Atlas(Size, Size, normal), Anisotropy: 4), new(new Atlas(Size, Size, rough)));

        static void Put(byte[] image, int at, Vector3 value)
        {
            for (int c = 0; c < 3; c++) image[4 * at + c] = (byte)(Math.Clamp(value[c], 0, 1) * 255 + .5f);
            image[4 * at + 3] = 255;
        }
    }
}
