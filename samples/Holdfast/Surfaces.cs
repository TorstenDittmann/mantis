using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Repeating surfaces made from noise when the game starts: color, normals and roughness. Their color multiplies that of the mesh.</summary>
internal static class Surfaces
{
    private const int Size = 256;

    /// <summary>Weathered limestone with pits, stains and tool marks.</summary>
    public static SurfaceMaps Stone { get; } = Make(2.2f, (x, y) =>
    {
        float broad = Fractal(x, y, 3, 1), grain = Fractal(x, y, 24, 2), marks = Noise(x + broad * .06f, y, 40, 3);
        // Shallow flakes where the frost has worked.
        float hole = Rise(.6f, .74f, Fractal(x, y, 7, 4));
        float height = .55f * broad + .3f * grain + .12f * marks - .28f * hole;
        float tone = .72f + .34f * broad + .16f * (grain - .5f) - .12f * hole;
        return (new Vector3(tone, tone * (.985f - .03f * broad), tone * (.95f - .08f * broad)), height, .82f + .14f * grain, 1 - .25f * hole);
    });

    /// <summary>Old boards: long fibers along V, with knots.</summary>
    public static SurfaceMaps Wood { get; } = Make(1.2f, (x, y) =>
    {
        // The grain bends around a knot. Both the grain and its slope meet at tile edges.
        float dx = x - .39f, dy = y - .52f, radius = Sqrt(dx * dx + .34f * dy * dy);
        float knot = Rise(.038f, .022f, radius), bend = dx * Rise(.14f, 0, radius);
        float across = x - bend + .013f * Noise(x, y, 4, 11);
        float fiber = Noise(across * 9, y, 4, 12), fine = Noise(across * 15, y, 8, 13);
        float split = Rise(.84f, .98f, Noise(across * 7, y, 3, 14));
        float height = .32f * fiber + .12f * fine - .23f * split - .09f * knot;
        float tone = .52f + .33f * fiber + .1f * fine - .18f * split - .24f * knot + .11f * Fractal(x, y, 4, 15);
        return (new Vector3(tone, tone * .97f, tone * .94f), height, .7f + .2f * fine, 1 - .32f * split);
    });

    /// <summary>Mortar dust, crumbs and small stones.</summary>
    public static SurfaceMaps Rubble { get; } = Make(2f, (x, y) =>
    {
        var big = SeededNoise.Cells(new Vector2(x, y) * 9, 21, .95f, 9);
        var small = SeededNoise.Cells(new Vector2(x, y) * 26, 22, .95f, 26);
        float grain = Fractal(x, y, 20, 23), a = Rise(.02f, .28f, big.Second - big.Nearest) * Rise(.35f, .5f, big.Id), b = Rise(.02f, .3f, small.Second - small.Nearest) * Rise(.3f, .5f, small.Id);
        float height = .4f * a + .35f * b + .25f * grain, tone = .52f + .22f * a * (.6f + .8f * big.Id) + .16f * b + .22f * (grain - .3f);
        return (new Vector3(tone, tone * (.95f - .03f * grain), tone * (.86f + .06f * a)), height, .92f, .55f + .45f * Max(a, b));
    });

    /// <summary>Trodden earth with a few pebbles.</summary>
    public static SurfaceMaps Earth { get; } = Make(1.8f, (x, y) =>
    {
        var pebble = SeededNoise.Cells(new Vector2(x, y) * 34, 41, .95f, 34);
        float broad = Fractal(x, y, 5, 42), grain = Fractal(x, y, 40, 43), stone = pebble.Id > .8f ? Rise(.4f, .25f, pebble.Nearest) : 0;
        float tone = .62f + .3f * broad + .3f * (grain - .5f) + .2f * stone;
        return (new Vector3(tone, tone * .97f, tone * .9f), .5f * broad + .4f * grain + .5f * stone, .95f, .8f + .2f * grain);
    });

    /// <summary>Cast metal with worn high spots.</summary>
    public static SurfaceMaps Metal { get; } = Make(1.6f, (x, y) =>
    {
        float broad = Fractal(x, y, 4, 31), grain = Fractal(x, y, 32, 32), rust = Rise(.5f, .68f, broad * .7f + grain * .3f);
        var tone = Vector3.Lerp(new(.98f, .95f, .9f), new(.72f, .5f, .36f), rust);
        return (tone * (.85f + .25f * grain), .3f * grain + .25f * rust, .42f + .4f * rust + .1f * grain, 1);
    });

    private static SurfaceMaps Make(float depth, Func<float, float, (Vector3 Color, float Height, float Rough, float Open)> texel)
    {
        byte[] color = new byte[Size * Size * 4], normal = new byte[color.Length], orm = new byte[color.Length];
        var heights = new float[Size * Size];
        static byte Byte(float v) => (byte)(Math.Clamp(v, 0, 1) * 255 + .5f);
        for (int y = 0, i = 0; y < Size; y++)
            for (int x = 0; x < Size; x++, i++)
            {
                var (c, height, rough, open) = texel((x + .5f) / Size, (y + .5f) / Size);
                heights[i] = height;
                (color[4 * i], color[4 * i + 1], color[4 * i + 2], color[4 * i + 3]) = (Byte(Sqrt(c.X)), Byte(Sqrt(c.Y)), Byte(Sqrt(c.Z)), 255);
                (orm[4 * i], orm[4 * i + 1], orm[4 * i + 2], orm[4 * i + 3]) = (Byte(open), Byte(rough), 255, 255);
            }
        float At(int x, int y) => heights[(y + Size) % Size * Size + (x + Size) % Size];
        for (int y = 0, i = 0; y < Size; y++)
            for (int x = 0; x < Size; x++, i++)
            {
                var n = Vector3.Normalize(new((At(x - 1, y) - At(x + 1, y)) * depth, (At(x, y + 1) - At(x, y - 1)) * depth, 1));
                (normal[4 * i], normal[4 * i + 1], normal[4 * i + 2], normal[4 * i + 3]) = (Byte(n.X * .5f + .5f), Byte(n.Y * .5f + .5f), Byte(n.Z * .5f + .5f), 255);
            }
        var rest = new TextureMap(new Atlas(Size, Size, orm), 1, Anisotropy: 8);
        return new(new TextureMap(new Atlas(Size, Size, color), 1, Anisotropy: 8), new TextureMap(new Atlas(Size, Size, normal), 1, Anisotropy: 8), rest, rest);
    }

    private static float Rise(float from, float to, float v)
    {
        float t = Math.Clamp((v - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static float Noise(float x, float y, int cells, uint seed) => SeededNoise.Value(new Vector2(x, y) * cells, seed, cells);

    // The stain, pit and corrosion thresholds above expect a unit interval.
    private static float Fractal(float x, float y, int cells, uint seed) => .5f + .5f * SeededNoise.Fractal(new Vector2(x, y) * cells, 4, seed, .5f, cells);
}
