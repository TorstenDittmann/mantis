using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Library
{
    // Two facing leaves with gold rules, an illuminated initial and uneven lines of script.
    private static PbrMaps Manuscript()
    {
        byte[] light = new byte[512 * 256 * 4];
        var r = new Random(720);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 512; x++)
        {
            int i = x % 256;
            float border = Min(Min(i, 255 - i), Min(y, 255 - y));
            float gutter = Min(1, .5f + Abs(x - 256) / 58f);
            var ink = new Vector3(.96f, .91f, .78f) * gutter;
            if (border is > 7 and < 11 or > 15 and < 17) ink = new(.68f, .23f, .007f);
            if (y is > 28 and < 228 && i is > 27 and < 228)
            {
                int length = 213 + (y / 14 * 37 + x / 256 * 17) % 30;
                if (y % 14 < 4 && i < length && (i + y / 14) % 31 > 3)
                    ink = y < 42 ? new(.28f, .003f, .005f) : new(.021f, .01f, .009f);
                if (x < 79 && y < 94)
                {
                    ink = new(.37f, .002f, .005f);
                    if (i is > 42 and < 48 or > 62 and < 68 || y < 36 || Abs(y - 56) < 3)
                        ink = new(1, .52f, .024f);
                }
            }
            Write(light, y * 512 + x, ink * (.86f + .14f * r.NextSingle()));
        }
        return new(Emissive: new(512, 256, light));
    }

    private void Lectern(Vector4 region)
    {
        var desk = new Vector3(0, 1.81f, -5.75f);
        Block(_round, desk - .53f * Y, new(.46f, 1.07f, .46f), Oak);
        Block(_gilt, desk - .88f * Y, new(.78f, .18f, .78f), Gold);
        Block(_gilt, desk - .27f * Y, new(.71f, .21f, .71f), Gold);
        for (int i = -2; i <= 2; i++)
        {
            var offset = .23f * (X * Sin(i * .54f) + Z * Cos(i * .54f));
            Block(_gilt, desk + offset - .58f * Y, new(.036f, .48f, .036f), Gold);
        }
        Block(_wood, desk, new(2.04f, .2f, 1.12f), Oak, 3);
        Block(_brass, desk - .087f * Y, new(2.061f, .052f, 1.14f), Gold);
        Block(_wood, desk + .245f * Y - .14f * Z, new(1.38f, .36f, .62f), Oak);
        Block(_wood, desk + .402f * Y - .37f * Z, new(1.45f, .643f, .21f), Oak);

        var spine = desk + .233f * Y + .47f * Z;
        var slope = .69f * Y - .83f * Z;
        List<Vertex> leaves = [];
        List<uint> triangles = [];
        foreach (int side in Signs)
        {
            var edge = .89f * side * X + .167f * Y;
            var normal = Vector3.Normalize(side * Vector3.Cross(edge, slope));
            Vector3 Fold(float u) => spine + edge * u + .052f * Sin(u * PI) * Y;
            for (int k = 0; k <= 12; k++)
            {
                float u = k / 12f;
                uint n = (uint)leaves.Count;
                var p = Fold(u);
                float tex = .5f + .49f * side * u;
                leaves.Add(new(p, normal, Vector4.One, new(tex, 1)));
                leaves.Add(new(p + slope, normal, Vector4.One, new(tex, 0)));
                if (k == 0) continue;
                triangles.AddRange([n - 2, n, n + 1, n - 2, n + 1, n - 1]);
                var q = Fold((k - 1) / 12f);
                Beam(_wood, q - .054f * Y, p - .054f * Y, .11f, Ivory, .102f);
                Beam(_brass, q - .11f * Y, p - .11f * Y, .027f, Gold, .12f);
            }
            Beam(_brass, spine + edge, spine + edge + slope, .047f, Gold);
            Beam(_wood, spine + edge - .06f * Y, spine + edge + slope - .06f * Y, .08f, Oak);
            foreach (var end in new[] { Vector3.Zero, slope })
            {
                var inset = end == Vector3.Zero ? slope : -slope;
                Beam(_brass, spine + edge + end + .14f * inset, spine + .86f * edge + end, .064f, Gold);
            }
        }
        Block(_wood, desk - .15f * Y + .59f * Z, new(.17f, .61f, .023f), 0xb62038, 2);
        Block(_brass, desk - .402f * Y + .595f * Z, new(.18f, .031f, .028f), Gold);
        var book = new Mesh(leaves.ToArray(), triangles.ToArray())
        {
            Material = new(new(.12f, .064f, .01f, 1), 0, .88f, new(1.82f, 1.1f, .57f), Region: region)
        };
        _scene.Add(book, Unit);
    }
}
