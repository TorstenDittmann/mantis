using System.Numerics;
using Mantis.Rendering;

namespace Mantis.LockedGate.View;

// All sprites share one immutable sheet. Each painter uses local top-left pixel coordinates.
internal sealed partial class PixelArt
{
    private const int Size = 512;
    private readonly byte[] _pixels = new byte[Size * Size * 4];
    private readonly Random _random = new(131);
    private int _x, _y;

    public Atlas Atlas => new(Size, Size, _pixels);
    public Mesh Sky { get; }
    public Mesh Island { get; }
    public Mesh Player { get; }
    public Mesh Key { get; }
    public Mesh Lock { get; }
    public Mesh Light { get; }
    public Mesh Spark { get; }
    public Mesh[] Bars { get; }
    public Dictionary<string, Mesh> Labels { get; } = [];

    public PixelArt()
    {
        Pixel(0, 0, 0xffffff);
        Sky = Sprite(0, 1, 512, 240, DrawSky);
        Island = Sprite(0, 241, 256, 208, DrawIsland);
        Player = Sprite(256, 241, 36, 36, DrawPlayer);
        Key = Sprite(292, 241, 36, 36, DrawKey);
        Lock = Sprite(328, 241, 16, 16, DrawLock);
        Light = Sprite(344, 241, 64, 64, () =>
        {
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float t = Math.Max(0, 1 - MathF.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 32);
                    Pixel(x, y, 0xffffff, (byte)(255 * t * t));
                }
        });
        Spark = Sprite(408, 241, 7, 7, () =>
        {
            Rect(0, 3, 7, 1, 0xffffff);
            Rect(3, 0, 1, 7, 0xffffff);
            Rect(2, 2, 3, 3, 0xffffff);
        });
        Bars = new Mesh[8];
        for (int i = 0; i < Bars.Length; i++)
            Bars[i] = Sprite(256 + i * 24, 306, 24, 32, () => DrawBars(i));
        int labelY = 344;
        foreach (string label in new[] { "NEED KEY", "OPENING", "MOVE CLOSER", "WALL", "OPEN", "KEY FOUND", "GATE CLEARED", "USE KEY" })
        {
            Labels.Add(label, Sprite(256, labelY, 20 + 6 * label.Length, 16, () => DrawLabel(label)));
            labelY += 16;
        }
    }

    private Mesh Sprite(int x, int y, int w, int h, Action paint)
    {
        (_x, _y) = (x, y);
        paint();
        Vertex Corner(int i, int j) => new(new(i - w * .5f, h * .5f - j, 0), Vector3.Zero,
            Vector4.One, new((x + i) / (float)Size, (y + j) / (float)Size));
        return new([Corner(0, 0), Corner(0, h), Corner(w, h), Corner(w, 0)], [0, 1, 2, 0, 2, 3]);
    }

    private void Pixel(int x, int y, int rgb, byte alpha = 255)
    {
        int at = ((_y + y) * Size + _x + x) * 4;
        _pixels[at] = (byte)(rgb >> 16);
        _pixels[at + 1] = (byte)(rgb >> 8);
        _pixels[at + 2] = (byte)rgb;
        _pixels[at + 3] = alpha;
    }

    private void Rect(int x, int y, int w, int h, int rgb)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                Pixel(i, j, rgb);
    }

    private void Oval(int x, int y, int rx, int ry, int rgb, byte alpha = 255)
    {
        for (int j = -ry; j <= ry; j++)
            for (int i = -rx; i <= rx; i++)
                if (i * i * ry * ry + j * j * rx * rx <= rx * rx * ry * ry)
                    Pixel(x + i, y + j, rgb, alpha);
    }

    private static int Mix(int a, int b, float t)
    {
        int Channel(int shift) => (int)(((a >> shift) & 255) * (1 - t) + ((b >> shift) & 255) * t) << shift;
        return Channel(16) | Channel(8) | Channel(0);
    }

    private void DrawSky()
    {
        const int moonX = 119, moonY = 46;
        for (int y = 0; y < 240; y++)
        {
            int band = y < 120 ? Mix(0x0b1032, 0x605289, y / 120f) : Mix(0x605289, 0x131d45, (y - 120) / 120f);
            for (int x = 0; x < Size; x++)
            {
                float distance = MathF.Sqrt((x - moonX) * (x - moonX) + (y - moonY) * (y - moonY));
                int color = Mix(band, 0xa9e4f9, .52f * MathF.Exp(-distance / 32));
                if (distance <= 12 && (x - moonX - 5) * (x - moonX - 5) + (y - moonY + 3) * (y - moonY + 3) > 107)
                    color = 0xfff1c9;
                Pixel(x, y, color);
            }
        }
        for (int i = 0; i < 300; i++)
        {
            int x = _random.Next(2, 510), y = _random.Next(2, 107);
            if (Math.Abs(x - moonX) < 14 && Math.Abs(y - moonY) < 13)
                continue;
            if (i % 19 == 0)
            {
                Rect(x - 1, y, 3, 1, 0x837eaa);
                Rect(x, y - 2, 1, 5, 0x837eaa);
            }
            Pixel(x, y, i % 5 == 0 ? 0xffe2bb : 0x8788b1);
        }

        for (int layer = 0; layer < 3; layer++)
        {
            int color = layer switch { 0 => 0x3a3a69, 1 => 0x252d58, _ => 0x111b3c };
            int h = 103 + layer * 44;
            int Ridge(int x) => h + (int)(10 * Math.Sin(x * .031 + layer) + 6 * Math.Cos(x * .07) + 2 * Math.Sin(x * .25));
            for (int x = 0; x < Size; x++)
            {
                int top = Ridge(x);
                for (int y = top; y < 240; y++)
                    Pixel(x, y, Mix(color, layer == 2 ? 0x090f25 : 0x615785, Math.Clamp((y - top) / 55f, 0, .95f)));
            }
            for (int i = 0; i < 72; i++)
            {
                int x = _random.Next(16, 496), y = Ridge(x);
                int height = _random.Next(6, 17 + layer * 12);
                for (int j = 0; j < height; j++)
                {
                    int span = (j + j % 5) / 5;
                    Rect(x - span, y - height + j, span * 2 + 1, 1, color);
                }
            }
        }
        // A crumbled aqueduct on the opposite cliff.
        for (int i = 0; i < 3; i++)
        {
            int x = 387 + 15 * i, y = 63 + i * i * 6;
            Rect(x, y, 11, 131 - y, 0x302e5c);
            Rect(x - 1, y + 4, 13, 3, 0x393766);
            Rect(x, y - 3, 3, 6, 0x302e5c);
            Rect(x + 8, y - 3, 3, 6, 0x302e5c);
            Rect(x + 5, y + 14, 2, 5, 0xffbb85);
        }
        Rect(384, 111, 47, 7, 0x302e5c);
        for (int i = 0; i < 93; i++)
            Rect(381 - i / 4, 127 + i, Math.Min(125, 50 + i), 1, Mix(0x302e5c, 0x0b142e, i / 93f));
        for (int i = 0; i < 10; i++)
        {
            int x = 382 + i * 7;
            int height = _random.Next(8, 36);
            for (int j = 0; j < height; j++)
                Rect(x - j / 6, 195 - height + j, j / 3 + 1, 1, 0x111b3c);
        }
        for (int i = 0; i < 45; i++)
            Rect(_random.Next(0, 473), _random.Next(101, 158), _random.Next(5, 39), 1, 0x4b4775);
    }
}
