using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

internal static class Sky
{
    private const int Width = 1024, Height = 640;
    public static readonly Mesh Background = Sprite(0, 0, Width, 512);
    public static readonly Mesh Glow = Sprite(0, 512, 128, 128);
    public static readonly Mesh Solid = Sprite(129, 512, 1, 1);
    public const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789/";
    public static readonly Mesh[] Glyphs = Enumerable.Range(0, Alphabet.Length)
        .Select(i => Sprite(144 + i * 8, 514, 5, 7)).ToArray();

    // Fractal mist over the upper atmosphere of an ice giant.
    public static Atlas Paint()
    {
        byte[] rgba = new byte[Width * Height * 4];
        var random = new Random(875);
        var field = new float[256 * 256];
        for (int i = 0; i < field.Length; ++i) field[i] = random.NextSingle();

        float Noise(float u, float v)
        {
            u += 400;
            v += 400;
            int x = (int)u, y = (int)v;
            float a = u - x, b = v - y;
            int r = (y & 255) * 256, s = ((y + 1) & 255) * 256;
            float top = float.Lerp(field[r + (x & 255)], field[r + ((x + 1) & 255)], a);
            float bottom = float.Lerp(field[s + (x & 255)], field[s + ((x + 1) & 255)], a);
            return float.Lerp(top, bottom, b);
        }

        for (int y = 0; y < 512; y++)
            for (int x = 0; x < Width; x++)
            {
                float u = x / 512f, v = y / 512f;
                float f = Noise(u * 5, v * 4) * .45f + Noise(u * 12, v * 12) * .29f
                    + Noise(u * 38, v * 34) * .15f + Noise(u * 90, v * 94) * .08f + Noise(x, y) * .03f;
                float arc = (v + u * .43f + f * .55f - 1.12f);
                float mist = MathF.Exp(-arc * arc * 19) * MathF.Max(0, f * 2.25f - .52f);
                Vector3 color = new Vector3(4, 7, 25) + f * new Vector3(5, 12, 34)
                    + mist * Vector3.Lerp(new(16, 53, 108), new(101, 22, 104), u * .5f);
                // Curved limb, layered clouds and a thin rim of scattered light.
                float d = MathF.Sqrt((u - 1.94f) * (u - 1.94f) + (v - 1.45f) * (v - 1.45f)) - .897f;
                if (d < 0)
                {
                    float bands = Noise(u * 4, v * 47 + u * 18 + f * 4) + f;
                    color = new Vector3(9, 11, 31) + new Vector3(31, 25, 80) * (bands * MathF.Exp(d * 9));
                }
                color += new Vector3(110, 119, 166) * MathF.Exp(-MathF.Abs(d) * 86)
                    + new Vector3(57, 112, 145) * MathF.Exp(-MathF.Abs(d) * 380);
                color *= .77f + .23f * MathF.Sin(v * MathF.PI);
                int offset = (y * Width + x) * 4;
                rgba[offset] = (byte)Math.Min(255, color.X);
                rgba[offset + 1] = (byte)Math.Min(255, color.Y);
                rgba[offset + 2] = (byte)Math.Min(255, color.Z);
                rgba[offset + 3] = 255;
            }

        void Dot(int x, int y, float alpha)
        {
            int i = 4 * (x + Width * y);
            rgba[i] = rgba[i + 1] = rgba[i + 2] = 255;
            rgba[i + 3] = (byte)(255 * alpha);
        }

        Dot(129, 512, 1);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float d = new Vector2(x - 63.5f, y - 63.5f).Length() / 64;
                Dot(x, 512 + y, MathF.Pow(Math.Max(0, 1 - d), 3.2f));
            }

        // Seven 5-bit scanlines per glyph.
        string[] masks = [
            "0E11111F111111", "1E11111E11111E", "0F10101010100F", "1E11111111111E", "1F10101E10101F",
            "1F10101E101010", "0F10101711110F", "1111111F111111", "1F04040404041F", "0702020212120C",
            "11121418141211", "1010101010101F", "111B1515111111", "11191915131311", "0E11111111110E",
            "1E11111E101010", "0E11111115120D", "1E11111E141211", "0F10100E01011E", "1F040404040404",
            "1111111111110E", "11111111110A04", "11111115151B11", "11110A040A1111", "11110A04040404",
            "1F01020408101F", "0E11131519110E", "040C040404040E", "0E11010204081F", "1E01010E01011E",
            "02060A121F0202", "1F10101E01011E", "0E10101E11110E", "1F010204080808", "0E11110E11110E",
            "0E11110F01010E", "01010204081010"
        ];
        for (int i = 0; i < masks.Length; i++)
            for (int y = 0; y < 7; y++)
            {
                int row = Convert.ToInt32(masks[i].Substring(y * 2, 2), 16);
                for (int x = 0; x < 5; x++)
                    if ((row & (16 >> x)) != 0) Dot(144 + i * 8 + x, 514 + y, 1);
            }
        return new Atlas(Width, Height, rgba);
    }

    private static Mesh Sprite(int x, int y, int w, int h)
    {
        Vertex V(int u, int v) => new(new(u - .5f, .5f - v, 0), Vector3.Zero, Vector4.One,
            new((x + .01f + u * (w - .02f)) / Width, (y + .01f + v * (h - .02f)) / Height));
        return new([V(0, 0), V(0, 1), V(1, 1), V(1, 0)], [0, 1, 2, 0, 2, 3]);
    }
}
