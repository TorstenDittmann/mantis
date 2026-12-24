using System.Numerics;
using Mantis.Core;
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
        for (int i = 0, cells = 5; i < 5; i++, cells *= 2, size *= .85f) crag += size * (1 - Abs(2 * Noise(x, y, cells, 60 + (uint)i) - 1));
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

    // Value noise with a whole number of cells, so the opposite edges match.
    private static float Noise(float x, float y, int cells, uint seed) => SeededNoise.Value(new Vector2(x, y) * cells, seed, cells);

    private static float Fractal(float x, float y, int cells, uint seed) =>
        Noise(x, y, cells, seed) * .5f + Noise(x, y, cells * 2, seed + 20) * .3f + Noise(x, y, cells * 4, seed + 40) * .2f;

    private static CellNoise Pebbles(float x, float y, int cells) => SeededNoise.Cells(new Vector2(x, y) * cells, 7, .8f, cells);
}
