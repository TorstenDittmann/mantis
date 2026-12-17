using System.Numerics;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Library
{
    private static readonly int[] Covers =
        [0x8c3430, 0x9f5c32, 0x416271, 0x616342, 0x214646, 0x873045, 0x40405d, 0xad813e, 0x5f251f];

    private void Shelf(Vector3 origin, Vector3 along, Vector3 face, float width)
    {
        var span = Vector3.Abs(along);
        var front = Vector3.Abs(face);
        Block(_wood, origin + Y * 1.84f, span * width + Y * 3.6f + front * .18f, 0x301e1b);
        for (int i = -1; i <= 1; i++)
        {
            var p = origin + along * (width * .5f * i) + .31f * face;
            Block(_wood, p + Y * 1.8f, span * .135f + Y * 3.6f + front * .61f, Oak);
            Block(_brass, p + Y * 1.8f + .32f * face, span * .021f + Y * 3.52f + front * .033f, Gold);
        }
        for (int j = 0; j <= 7; j++)
        {
            var basePoint = origin + face * .31f + Y * (.22f + j * .469f);
            Block(_wood, basePoint, span * width + Y * .072f + front * .56f, Oak);
            if (j == 7) break;
            float offset = -width / 2 + .08f;
            while (offset < width / 2 - .16f)
            {
                float w = Range(.072f, .135f), height = Range(.274f, .391f);
                offset += w + .009f;
                if (Abs(offset) < .139f) continue;
                var p = basePoint + along * (offset - .5f * w) + face * Range(.014f, .054f) + .039f * Y;
                int color = Covers[_rng.Next(Covers.Length)];
                float light = 1.3f + 3.8f * Exp(-2 * (offset * offset + (p.Y - 2) * (p.Y - 2)));
                Block(_wood, p + Y * (.5f * height), span * w + Y * height + front * .34f, color, light);
                if (_rng.Next(4) != 0)
                    Block(_wood, p + .174f * face + Y * (height * .72f),
                        span * (w * .87f) + Y * Range(.012f, .06f) + front * .009f, Gold, .74f * light);
            }
        }
        Lamp(origin + face * .91f + 2.11f * Y, .79f);
        Beam(_brass, origin + 1.7f * Y + .58f * face, origin + 1.95f * Y + .91f * face, .045f, Gold);
    }

    private void Lamp(Vector3 p, float size)
    {
        var stem = .21f * size * Y;
        for (int i = 0; i < 8; i++)
        {
            Vector3 Rim(int k) => p + size * .145f * (X * Cos(k * PI / 4) + Z * Sin(k * PI / 4));
            var a = Rim(i);
            var b = Rim(i + 1);
            Pane(a + stem, b + stem, b - stem, a - stem, i % 2 == 0 ? 7 : 6);
            Beam(_iron, a - stem, a + stem, .018f * size, Lead);
        }
        foreach (int side in Signs)
            Block(_gilt, p + side * stem, size * new Vector3(.37f, .076f, .37f), Gold);
        _glows.Add((p, 1.15f * size));
    }

    private void ReadingRoom()
    {
        for (int i = -1; i <= 1; i++)
            Shelf(new(i * 3.14f, 0, Back + .02f), X, Z, 3.1f);
        for (int k = 0; k < 4; k++)
        {
            float h = .19f * (k + 1), z = -3.92f - .36f * k, width = 5.36f - k * .25f;
            Block(_stone, new(0, h * .5f - .052f, (Back + z) * .5f), new(width, h + .098f, z - Back), Night);
            Block(_stone, new(0, h - .024f, (Back + z) * .5f), new(width + .086f, .048f, z - Back + .092f), Ivory);
            Block(_brass, new(0, h - .061f, z), new(width, .024f, .046f), Gold);
            Block(_wood, new(0, h - .062f, z - .17f), new(2.57f, .155f, .447f), 0xa41c38, 2);
            foreach (int side in Signs)
            {
                Block(_brass, new(1.18f * side, h - .068f, z - .17f), new(.048f, .177f, .458f), Gold);
                Block(_brass, new((width * .5f - .18f) * side, h - .12f, z), new(.16f, .075f, .046f), Gold);
            }
        }
        foreach (int side in Signs)
        {
            for (int i = -1; i <= 1; i++)
            {
                var p = new Vector3(side * 3.13f, 0, i * Bay + .3f);
                Block(_wood, p + .87f * Y, new(1.33f, .15f, 2.86f), Oak, 2.4f);
                Block(_brass, p + .803f * Y, new(1.34f, .034f, 2.88f), Gold);
                foreach (int q in Signs)
                foreach (int r in Signs)
                {
                    var leg = p + q * .5f * X + r * 1.22f * Z;
                    Block(_round, leg + .4f * Y, new(.151f, .8f, .151f), Oak);
                    Block(_gilt, leg + .15f * Y, new(.222f, .08f, .222f), Gold);
                }
                Block(_gilt, p + 1.19f * Y, new(.06f, .49f, .06f), Gold);
                Lamp(p + 1.62f * Y, 1);
                foreach (int end in Signs)
                {
                    var pile = p + end * .82f * Z;
                    for (int j = 0; j < 4; j++)
                    {
                        float angle = Range(-.36f, .36f);
                        Block(_wood, pile + Y * (.98f + j * .088f), new(.52f, .082f, .33f),
                            Covers[_rng.Next(Covers.Length)], 3, angle);
                        Block(_wood, pile + Y * (.98f + j * .088f), new(.53f, .054f, .34f), Ivory, 1.6f, angle);
                    }
                }
            }
            var stand = new Vector3(1.74f * side, .76f, -5.76f);
            Block(_gilt, stand + .9f * Y, new(.117f, 1.8f, .117f), Gold);
            Block(_gilt, stand + .09f * Y, new(.56f, .18f, .56f), Gold);
            Lamp(stand + 2 * Y, 1.5f);
        }
    }
}
