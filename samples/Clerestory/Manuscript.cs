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
            if (border is > 6 and < 14) ink = new(.71f, .249f, .003f);
            if (border is > 14 and < 20) ink = new(.012f, .053f, .175f);
            if (border < 21 && (i + y + 1) % 17 < 5) ink = new(1, .51f, .013f);
            if (y is > 28 and < 228 && i is > 27 and < 228)
            {
                int line = (y - 28) / 18;
                int length = 186 + (line * 37 + x / 256 * 17) % 44;
                int pen = (y - 28) % 18 + (i * 7 % 5) - 2;
                if (pen is > 0 and < 7 && i < length && (i + line * 59) % 36 > 5)
                    ink = line is 0 or 7 ? new(.34f, .003f, .005f) : new(.021f, .01f, .009f);
                if (x < 79 && y < 94)
                {
                    ink = new(.37f, .002f, .005f);
                    if (i is > 42 and < 48 or > 62 and < 68 || y < 36 || Abs(y - 56) < 3)
                        ink = new(1, .52f, .024f);
                }
            }
            // A miniature of the rose on the facing page.
            if (x >= 256 && i is > 39 and < 218 && y is > 44 and < 192)
            {
                float u = i - 128, v = (y - 118) * 1.16f;
                float d = Sqrt(u * u + v * v);
                float a = Atan2(v, u);
                if (d < 81) ink = new(.639f, .209f, .003f);
                if (d < 74) ink = new(.006f, .037f, .274f);
                if (d < 58 && Cos(8 * a) < 0) ink = new(.39f, .005f, .009f);
                if (d is > 58 and < 61 || d < 23 + 33 * Pow(Abs(Cos(a * 4)), 5))
                    ink = new(1, .556f, .029f);
                if (d is > 15 and < 19) ink = new(.324f, .041f, .004f);
            }
            Write(light, y * 512 + x, ink * (.86f + .14f * r.NextSingle()));
        }
        return new(Emissive: new(512, 256, light));
    }

    private void Lectern(Vector4 region)
    {
        var desk = new Vector3(0, 1.81f, -5.75f);
        Place(_lectern, desk, light: 2.24f);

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
            // Raised leather spine and clasps hold each cover against the angled board.
            var catchPoint = desk + .848f * side * X + .096f * Y + .47f * Z;
            Beam(_brass, catchPoint, spine + edge - .055f * Y, .049f, Gold);
            Beam(_wood, catchPoint, spine + .057f * side * X - .11f * Y, .062f, Oak);
            Beam(_brass, catchPoint + .022f * Z, spine + .057f * side * X - .11f * Y + .022f * Z,
                .031f, Gold);
            Beam(_wood, spine + edge - .06f * Y, spine + edge + slope - .06f * Y, .08f, Oak);
            foreach (var end in new[] { Vector3.Zero, slope })
            {
                var inset = end == Vector3.Zero ? slope : -slope;
                Beam(_brass, spine + edge + end + .14f * inset, spine + .86f * edge + end, .064f, Gold);
            }
        }
        var book = new Mesh(leaves.ToArray(), triangles.ToArray())
        {
            Material = new(new(.12f, .064f, .01f, 1), 0, .88f, new(1.82f, 1.1f, .57f), Region: region)
        };
        _scene.Add(book, Unit);
    }
}
