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
            Place(_pilaster, p + .327f * face, Atan2(face.X, face.Z), light: 1.68f);
        }
        for (int j = 0; j <= 7; j++)
        {
            var basePoint = origin + face * .31f + Y * (.22f + j * .469f);
            Block(_wood, basePoint, span * width + Y * .072f + front * .56f, Oak);
            if (j == 7)
            {
                Block(_wood, basePoint + .054f * Y, span * width + Y * .122f + front * .704f, Oak, 1.82f);
                Block(_brass, basePoint + .139f * Y, span * width + Y * .042f + front * .749f, Gold);
                break;
            }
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
                Block(_wood, p + .173f * face + Y * (height * .147f),
                    span * (w * .918f) + Y * .015f + front * .013f, Gold, .46f * light);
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
        }
        Place(_lantern, p, scale: size, light: 2.78f);
        _glows.Add((p, 1.15f * size));
    }

    private void ReadingRoom()
    {
        for (int i = -1; i <= 1; i++)
            Shelf(new(i * 3.14f, 0, Back + .02f), X, Z, 3.1f);
        Place(_dais, new(0, .76f, -5.75f), light: 1.88f);
        for (int k = 0; k < 4; k++)
        {
            float h = .19f * (k + 1), z = -3.92f - .36f * k, width = 5.36f - k * .25f;
            Block(_stone, new(0, h * .5f - .052f, (Back + z) * .5f), new(width, h + .098f, z - Back), Night);
            Block(_stone, new(0, h - .024f, (Back + z) * .5f), new(width + .086f, .048f, z - Back + .092f), Ivory);
            Block(_brass, new(0, h - .061f, z), new(width, .024f, .046f), Gold);
            Block(_wood, new(0, h - .062f, z - .17f), new(2.57f, .155f, .447f), 0xa41c38, 2);
            for (int j = -5; j <= 5; j++)
            {
                var stitch = new Vector3(.194f * j, h - .051f, z + .056f);
                Beam(_brass, stitch - .067f * X, stitch + .043f * Y, .017f, Gold);
                Beam(_brass, stitch - .067f * X, stitch - .043f * Y, .017f, Gold);
                Beam(_brass, stitch + .067f * X, stitch + .043f * Y, .017f, Gold);
                Beam(_brass, stitch + .067f * X, stitch - .043f * Y, .017f, Gold);
            }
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
                Place(_desk, p, light: 1.96f);
                Lamp(p + 1.62f * Y, 1);
                foreach (int end in Signs)
                {
                    var pile = p + end * .82f * Z;
                    for (int j = 0; j < 4; j++)
                    {
                        float angle = Range(-.36f, .36f);
                        var book = pile + Y * (.997f + j * .089f);
                        int leather = Covers[_rng.Next(Covers.Length)];
                        Place(_binding, book, angle, light: 1.8f);
                        foreach (int cover in Signs)
                            Block(_wood, book + .034f * cover * Y, new(.514f, .016f, .328f), leather, 3, angle);
                    }
                }
            }
            var stand = new Vector3(1.74f * side, .76f, -5.76f);
            Place(_stand, stand, light: 2.39f);
            Lamp(stand + 2 * Y, 1.5f);
        }
    }
}
