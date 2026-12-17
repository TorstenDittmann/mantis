using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

// Work in sRGB for the painted swatches. Only albedo and emission undergo color conversion in the shader.
internal static class Finishes
{
    private const int Width = 512, Height = 256;
    private static readonly byte[] Grain = NoiseTable();
    private readonly record struct Sample(Vector3 Base, float Height, float AO, float Finish,
        float Metal = 0, Vector3 Glow = default);

    public static PbrAtlas MakeAtlas() => PbrAtlas.Pack(Bake(Copper), Bake(Marble), Bake(Walnut));

    private static PbrMaps Bake(Func<Vector3, Sample> pattern)
    {
        static Atlas Image() => new(Width, Height, new byte[Width * Height * 4]);
        var albedo = Image();
        var normal = Image();
        var orm = Image();
        var emission = Image();
        float[] relief = new float[Width * Height];
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            int i = x + y * Width;
            var s = pattern(Studio.Point((x + .5f) / Width, (y + .5f) / Height));
            relief[i] = s.Height;
            Write(albedo, i, s.Base);
            Write(orm, i, new(s.AO, s.Finish, s.Metal));
            Write(emission, i, s.Glow);
        }
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            int i = x + y * Width;
            float du = relief[y * Width + (x + Width - 1) % Width] - relief[y * Width + (x + 1) % Width];
            float dv = relief[Math.Max(0, y - 1) * Width + x] - relief[Math.Min(Height - 1, y + 1) * Width + x];
            var n = Vector3.Normalize(new(du, dv, 1));
            Write(normal, i, (n + Vector3.One) * .5f);
        }
        return new(albedo, normal, orm, emission);
    }

    private static void Write(Atlas image, int i, Vector3 v)
    {
        static byte Byte(float f) => (byte)Clamp(Round(255 * f), 0, 255);
        image.Pixels[i * 4] = Byte(v.X);
        image.Pixels[i * 4 + 1] = Byte(v.Y);
        image.Pixels[i * 4 + 2] = Byte(v.Z);
        image.Pixels[i * 4 + 3] = 255;
    }

    private static byte[] NoiseTable()
    {
        byte[] grain = new byte[256 * 256];
        new Random(1773).NextBytes(grain);
        return grain;
    }

    private static float Fade(float v) => v * v * (3 - 2 * v);
    private static float Ramp(float a, float b, float v) => Fade(Clamp((v - a) / (b - a), 0, 1));
    private static float Noise(float x, float y)
    {
        static float At(int i, int j) => Grain[(i & 255) + (j & 255) * 256] / 255f;
        int i = (int)Floor(x), j = (int)Floor(y);
        float t = Fade(x - i);
        return float.Lerp(float.Lerp(At(i, j), At(i + 1, j), t),
            float.Lerp(At(i, j + 1), At(i + 1, j + 1), t), Fade(y - j));
    }

    private static float Cloud(float x, float y) =>
        .48f * Noise(x, y) + .28f * Noise(2.1f * x, y * 2.1f) +
        .16f * Noise(x * 4.3f, y * 4.3f) + .08f * Noise(8.7f * x, 8.7f * y);

    private static Sample Copper(Vector3 n)
    {
        float x = n.X + .18f * n.Z, y = n.Y + .21f * n.X;
        float stain = Cloud(x * 4 + 37, y * 5);
        float scratches = Noise(x * 4, y * 75);
        float pits = Noise(x * 63, y * 63);
        float oxide = Ramp(.58f, .75f, stain + .16f * (pits - .5f));
        var metal = new Vector3(.99f, .54f, .294f) * (.83f + .13f * scratches + .11f * pits);
        var patina = Vector3.Lerp(new(.082f, .216f, .195f), new(.225f, .74f, .64f), pits);
        var color = Vector3.Lerp(metal, patina, oxide);

        // An authored warm rim and two soft studio strips on the copper. This is a static
        // emissive pattern. All three columns share it, separate from the moving sun.
        var r = 2 * n.Z * n - Vector3.UnitZ;
        float strip = Ramp(.48f, .82f, -r.X) * Ramp(-.16f, .48f, r.Y);
        float edge = Ramp(.85f, .99f, r.X) * Ramp(-.42f, .18f, r.Y);
        float rim = Pow(1 - Abs(n.Z), 3);
        float fill = .26f + .30f * Ramp(-.16f, .78f, n.Y) + .58f * strip + .46f * edge + .36f * rim;
        var glow = metal * (fill * (1 - oxide)) + new Vector3(.15f, .10f, .067f) * rim;
        return new(color, -.206f * oxide + .03f * scratches + .043f * pits,
            .99f - .5f * oxide, .86f + .14f * scratches, 1 - oxide, glow);
    }

    private static Sample Marble(Vector3 n)
    {
        float x = n.X - .33f * n.Z, y = n.Y + n.X * .54f;
        float clouds = Cloud(x * 2.6f + 8, y * 3.4f);
        float warp = Cloud(x * 6, y * 8) - .5f;
        float flecks = Noise(x * 55, y * 55);
        float ridge = Abs(Sin(y * 5.3f + 5 * clouds + warp * 1.5f));
        float vein = 1 - Ramp(.01f, .21f, ridge);
        float smoke = (1 - Ramp(.04f, .67f, ridge)) * .38f + .28f * clouds;
        float branch = 1 - Ramp(.0f, .075f, Abs(Sin(x * 4 - y * 5 + 6 * clouds)));
        var stone = Vector3.Lerp(new(.93f, .938f, .906f), new(.18f, .281f, .327f),
            smoke + vein * (.53f + .15f * flecks));
        stone = Vector3.Lerp(stone, new(.66f, .435f, .19f), branch * .8f);
        return new(stone, .042f * clouds - .068f * vein + .013f * flecks, 1 - .24f * vein, .91f + .09f * flecks);
    }

    private static Sample Walnut(Vector3 n)
    {
        float x = n.X, y = n.Y + .23f * x + .38f * n.Z;
        float burl = Sqrt(.21f * (x - .31f) * (x - .31f) + (y - .44f) * (y - .44f));
        float knots = Exp(-6 * burl);
        float warp = Cloud(x * 2, y * 3);
        float growth = y + .13f * warp + .17f * knots;
        float bands = .5f + .5f * Cos(74 * growth + Noise(3 * x, 5 * growth));
        float fibres = Noise(x * 6, growth * 96);
        float shade = .39f * Noise(x * 1.3f, growth * 28) + .29f * fibres + .27f * bands +
            .21f * warp - .45f * knots;
        var wood = Vector3.Lerp(new(.258f, .085f, .042f), new(.957f, .606f, .275f), Ramp(.02f, 1, shade));
        return new(wood, .079f * bands + .058f * fibres + .096f * knots,
            .69f + .31f * fibres, .84f + .16f * bands);
    }

    private static float Clamp(float v, float low, float high) => Math.Clamp(v, low, high);
}
