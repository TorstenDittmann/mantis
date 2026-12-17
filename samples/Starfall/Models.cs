using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Folded plates, mirrored at the keel. Baked facet colors also work on the unlit 2D camera.</summary>
internal static class Models
{
    public static readonly Mesh Fighter = Build(0);
    public static readonly Mesh Raider = Build(1);
    public static readonly Mesh Crown = Build(2);

    public static Vector4 Ink(int rgb, float alpha = 1) =>
        new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

    private static Mesh Build(int kind)
    {
        List<Vertex> vertices = [];
        foreach (int side in new[] { -1, 1 })
        {
            void Triangle(Vector3 a, Vector3 b, Vector3 c, int rgb)
            {
                void Point(Vector3 p) => vertices.Add(new(p with { X = side * p.X }, Vector3.Zero,
                    Ink(rgb), new(129.5f / 1024, 512.5f / 640)));
                Point(a);
                Point(b);
                Point(c);
            }

            // Diamond cross-section. North, starboard, south, port and ridge.
            void Plate(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 ridge,
                int highlight, int outer, int lower, int inner)
            {
                Triangle(a, b, ridge, highlight);
                Triangle(b, c, ridge, outer);
                Triangle(c, d, ridge, lower);
                Triangle(d, a, ridge, inner);
            }

            const int Pearl = 0xf1fcff, Mist = 0xa2cdf9, InkBlue = 0x202452, Indigo = 0x4548ab;
            const int Cyan = 0x37faff, Coral = 0xff5068, Blush = 0xffb088, Rose = 0xce2361, Wine = 0x6e1749;
            if (kind == 0)
            {
                Plate(new(7, 18, 0), new(51, -22, -3), new(14, -12, 0), new(4, -10, 0), new(21, -5, 5),
                    Pearl, Mist, Indigo, 0x6789e0);
                Triangle(new(7, 14, 4), new(52, -23, -2), new(39, -19, 2), 0x03bdec);
                Plate(new(31, 7, 2), new(37, -13, 1), new(32, -21, 2), new(26, -12, 1), new(31, -9, 7),
                    Pearl, 0x6577b6, Indigo, Cyan);
                Plate(new(14, 2, 3), new(21, -15, 3), new(18, -26, 1), new(6, -18, 3), new(14, -13, 8),
                    Mist, Indigo, InkBlue, Pearl);
                Plate(new(0, 43, 3), new(8, 6, 7), new(12, -20, 5), new(0, -15, 10), new(0, 2, 17),
                    side < 0 ? Pearl : Mist, 0x5c80cd, Indigo, Pearl);
                Triangle(new(0, 23, 13), new(7, -5, 16), new(0, -12, 19), InkBlue);
                Triangle(new(0, 18, 15), new(4, -3, 18), new(0, -6, 20), side < 0 ? Cyan : 0x039ae2);
                Triangle(new(0, -11, 20), new(7, -7, 18), new(0, -16, 16), 0xffb822);
            }
            else if (kind == 1)
            {
                Plate(new(17, 17, 1), new(37, 7, -1), new(32, -23, 2), new(8, 0, 4), new(25, 2, 7),
                    Blush, Coral, Rose, Wine);
                Triangle(new(35, 3, 3), new(33, -26, 2), new(29, -15, 5), 0xff984d);
                Plate(new(0, 20, 2), new(20, 8, 5), new(7, -17, 4), new(0, -20, 3), new(0, 2, 12),
                    Coral, Rose, 0xf57650, Blush);
                Triangle(new(0, 10, 13), new(24, 5, 10), new(0, -12, 14), InkBlue);
                Triangle(new(0, 3, 15), new(17, 4, 13), new(0, -5, 15), 0xffdb69);
            }
            else
            {
                const int Gold = 0xffbe56, Lilac = 0xb891ff;
                for (int j = 0; j < 3; j++)
                {
                    var p = new Vector3(35 + j * 36, 8 + j * 9, -j * 12);
                    Plate(p + new Vector3(5, 30, 0), p + new Vector3(53, 46, -8),
                        p + new Vector3(34, -49, 0), p + new Vector3(-15, -27, 2), p + new Vector3(30, -2, 20),
                        Lilac, Indigo, InkBlue, 0x7446ba);
                    Triangle(p + new Vector3(53, 46, -6), p + new Vector3(34, -49, 3), p + new Vector3(43, 12, 9), Gold);
                    Triangle(p + new Vector3(30, -2, 22), p + new Vector3(33, -41, 3), p + new Vector3(-8, -26, 7), Rose);
                }
                Plate(new(0, 61, 15), new(68, 20, 6), new(37, -30, 16), new(0, -59, 16), new(0, 6, 28),
                    0xffd073, 0xdd4562, Wine, Coral);
                Triangle(new(0, 41, 29), new(54, 8, 26), new(0, -42, 29), InkBlue);
                Triangle(new(0, 25, 30), new(37, 5, 30), new(0, -19, 31), Coral);
                Triangle(new(0, 14, 32), new(21, 4, 32), new(0, -10, 32), 0xfff6ba);
            }
        }
        return new Mesh(vertices.ToArray(), Enumerable.Range(0, vertices.Count).Select(i => (uint)i).ToArray());
    }
}
