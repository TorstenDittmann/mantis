using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

// Local texture coordinates cover each dressed stone, timber, and wall. Height gradients
// furnish the tangent normal. The same pits that collect rain lower roughness and occlusion.
internal static class Patterns
{
    private const int Size = 128;
    private static readonly byte[] Grain = Table();
    private readonly record struct Texel(Vector3 Color, float Height, float Roughness, float AO);

    public static PbrAtlas Pack() => PbrAtlas.Pack(
        Map((u, v) => Stone(u, v, 17)), Map((u, v) => Stone(v, u, 31)), Map(Oak), Map(Plaster), Map(Metal), Halo(), LeadedGlass(), Chimney());

    private static PbrMaps Map(Func<float, float, Texel> pattern)
    {
        const int count = Size * Size;
        byte[] color = new byte[4 * count], normal = new byte[4 * count], orm = new byte[4 * count];
        var relief = new float[count];
        for (int i = 0; i < count; i++)
        {
            var texel = pattern((i % Size + .5f) / Size, (i / Size + .5f) / Size);
            relief[i] = texel.Height;
            Write(color, i, texel.Color);
            Write(orm, i, new(texel.AO, texel.Roughness, 1));
        }
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int i = y * Size + x;
            float du = relief[x == 0 ? i : i - 1] - relief[x == Size - 1 ? i : i + 1];
            float dv = relief[y == 0 ? i : i - Size] - relief[y == Size - 1 ? i : i + Size];
            Write(normal, i, .5f * (Vector3.One + Vector3.Normalize(new(du, dv, 1))));
        }
        return new(new(Size, Size, color), new(Size, Size, normal), new(Size, Size, orm));
    }

    private static byte[] Table()
    {
        byte[] table = new byte[65536];
        new Random(4993).NextBytes(table);
        return table;
    }

    private static void Write(byte[] data, int i, Vector3 c)
    {
        static byte Byte(float n) => (byte)Math.Clamp(Round(255 * n), 0, 255);
        data[i * 4] = Byte(c.X);
        data[i * 4 + 1] = Byte(c.Y);
        data[i * 4 + 2] = Byte(c.Z);
        data[i * 4 + 3] = 255;
    }

    private static float Ease(float t) => t * t * (3 - 2 * t);
    private static float Smooth(float a, float b, float v) => Ease(Math.Clamp((v - a) / (b - a), 0, 1));
    private static float Noise(float x, float y)
    {
        static float At(int i, int j) => Grain[(i & 255) + 256 * (j & 255)] / 255f;
        int i = (int)Floor(x), j = (int)Floor(y);
        float u = Ease(x - i), v = Ease(y - j);
        return float.Lerp(float.Lerp(At(i, j), At(i + 1, j), u),
            float.Lerp(At(i, j + 1), At(i + 1, j + 1), u), v);
    }

    private static float Cloud(float x, float y) =>
        .5f * Noise(x, y) + .27f * Noise(x * 2.14f, y * 2.14f) + .15f * Noise(x * 4, y * 4) + .08f * Noise(x * 8, y * 8);

    private static Texel Stone(float u, float v, float seed)
    {
        float s = u * 8 + seed, t = v * 6;
        float worn = Cloud(s, t), grit = Noise(u * 97, v * 99), chips = Noise(s * 4, t * 4);
        float edge = Min(Min(u, 1 - u), Min(v, 1 - v));
        float bevel = Smooth(-.025f, .108f, edge + .064f * (chips - .5f));
        float pit = Smooth(.79f, .96f, chips);
        float wet = Smooth(.27f, .69f, Noise(s * .29f, t * .37f));
        float shade = (.54f + .35f * worn + .16f * grit - .19f * pit) * (.61f + .39f * bevel);
        var baseColor = Vector3.Lerp(new(.85f, .924f, 1), new(1, .942f, .77f), worn);
        return new(baseColor * shade, 2.85f * bevel + .81f * worn + .081f * grit - .19f * pit,
            .78f - .52f * wet + .13f * grit, .43f + .57f * bevel - .28f * pit);
    }

    private static Texel Oak(float u, float v)
    {
        float twist = Exp(-12 * Sqrt(Pow(u - .43f, 2) + Pow((v - .57f) * 3, 2)));
        float s = u + .032f * Cloud(u * 4, v * 6) + .12f * twist;
        float grain = Noise(s * 67, v * 5), ring = Cos(s * 98) * .5f + .5f;
        float shade = .59f + .28f * grain + .14f * ring - .22f * twist;
        return new(new(shade), grain * .23f + .124f * ring, .56f + .21f * grain, .78f + .21f * grain);
    }

    private static Texel Plaster(float u, float v)
    {
        float grain = Noise(u * 83, v * 83), mottled = Cloud(u * 7, v * 9);
        return new(new(.58f + .042f * grain + .26f * mottled), .027f * grain + .11f * mottled, .86f, .87f);
    }

    private static Texel Metal(float u, float v)
    {
        float tarnish = Cloud(u * 7, v * 9), striations = Noise(u * 8, v * 95);
        return new(Vector3.Lerp(new(.98f, .94f, .87f), new(.32f, .61f, .7f), Smooth(.52f, .84f, tarnish)),
            .036f * striations + .25f * tarnish, .25f + .17f * striations + .12f * tarnish, 1);
    }

    private static PbrMaps LeadedGlass()
    {
        byte[] light = new byte[Size * Size * 4];
        for (int i = 0; i < Size * Size; i++)
        {
            float u = (i % Size + .5f) / Size, v = (i / Size + .5f) / Size;
            float edge = Min(Min(u, 1 - u), Min(v, 1 - v));
            float diamond = Abs(Abs(u - .5f) + Abs(v - .5f) - .5f);
            float lead = Smooth(.007f, .023f, diamond) * Smooth(0, .039f, edge);
            float warmth = (.51f + .39f * v + .16f * Cloud(u * 5, v * 5)) * (.39f + .61f * lead);
            Write(light, i, new(warmth, warmth * warmth, warmth * .84f));
        }
        return new(Emissive: new(Size, Size, light));
    }

    private static PbrMaps Chimney()
    {
        byte[] light = new byte[Size * Size * 4];
        for (int i = 0; i < Size * Size; i++)
        {
            float u = (i % Size + .5f) / Size, v = (i / Size + .5f) / Size;
            float flame = Exp(-5 * Pow(v - .56f, 2) - 1.6f * Pow(u - .5f, 2));
            // Soot accumulates where the rising flame touches the brass rim.
            float soot = Smooth(.64f, .92f, 1 - v) * (.52f + .32f * Cloud(9 * u, 5 * v));
            float frost = (.78f + .34f * Cloud(u * 13, v * 21)) * (1 - soot);
            Write(light, i, new Vector3(.59f + .4f * flame, .25f + .73f * flame, flame * flame) * frost);
        }
        return new(Emissive: new(Size, Size, light));
    }

    private static PbrMaps Halo()
    {
        byte[] light = new byte[128 * 128 * 4];
        for (int i = 0; i < 128 * 128; i++)
        {
            float x = (i % 128 - 63.5f) / 63.5f, y = (i / 128 - 63.5f) / 63.5f;
            light[4 * i + 3] = (byte)(255 * Pow(Max(0, 1 - Sqrt(x * x + y * y)), 4));
        }
        return new(BaseColor: new(128, 128, light));
    }
}
