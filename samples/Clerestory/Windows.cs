using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Library
{
    private readonly List<Vertex> _panes = [];
    private readonly List<uint> _indices = [];

    // Each swatch gives a range of linear radiances. The hot center of the sun and
    // lamp flames still have color when the manual exposure travels down two stops.
    private static readonly Vector3[] Jewels =
    [
        new(.017f, .057f, 1.67f), new(.013f, .89f, 2.85f), new(.048f, 2.38f, 1.67f),
        new(.67f, .034f, 1.37f), new(2.8f, .013f, .083f), new(5.7f, .27f, .037f),
        new(6.9f, 2.05f, .15f), new(11.8f, 7.5f, 2.76f)
    ];

    private static PbrMaps GlassColors()
    {
        byte[] pixels = new byte[256 * 32 * 4];
        var random = new Random(48);
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 256; x++)
        {
            float m = .78f + .15f * Sin(.55f * x + Cos(y * .4f)) + .14f * random.NextSingle();
            Write(pixels, x + y * 256, Jewels[x / 32] * (m / 12));
        }
        return new(Emissive: new(256, 32, pixels));
    }

    private static void Write(byte[] data, int i, Vector3 linear, float alpha = 1)
    {
        static byte Encode(float v)
        {
            float f = v < .0031308f ? 12.92f * v : 1.055f * Pow(v, 1f / 2.4f) - .055f;
            return (byte)Math.Clamp(Round(255 * f), 0, 255);
        }
        data[4 * i] = Encode(linear.X);
        data[4 * i + 1] = Encode(linear.Y);
        data[4 * i + 2] = Encode(linear.Z);
        data[4 * i + 3] = (byte)(255 * Math.Clamp(alpha, 0, 1));
    }

    private void Pane(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
    {
        uint n = (uint)_panes.Count;
        float u = color / 8f + .004f;
        void Point(Vector3 p, float x, float y) => _panes.Add(new(p, Z, Vector4.One, new(x, y)));
        Point(a, u, .03f);
        Point(b, u + .117f, .03f);
        Point(c, u + .117f, .97f);
        _indices.AddRange([n, n + 1, n + 2]);
        if (d == a || d == b) return; // A triangular pane needs only one face.
        Point(d, u, .97f);
        _indices.AddRange([n, n + 2, n + 3]);
    }

    private void Rose()
    {
        var center = new Vector3(0, 6.84f, Back + .12f);
        Vector3 P(float r, float a) => center + r * (X * Cos(a) + Y * Sin(a));
        Place(_tracery, center, light: 2.33f);
        foreach (float r in new[] { 2.94f, 2.63f, 2.36f, 1.1f, .79f, .38f })
            Arc(_iron, center + .04f * Z, X * r, Y * r, 96, .077f, Lead, depth: .067f);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Tau / 16, b = (i + 1) * Tau / 16, mid = (a + b) / 2;
            Pane(center, P(.38f, a), P(.38f, b), center, 7);
            Pane(P(.38f, a), P(.79f, a), P(.79f, b), P(.38f, b), i % 2 == 0 ? 5 : 6);
            Pane(P(.79f, a), P(1.1f, a), P(1.1f, b), P(.79f, b), 0);
            var apex = P(2.34f, mid);
            var foot = P(1.1f, mid);
            Pane(P(1.08f, a), P(2.4f, a), P(2.4f, b), P(1.08f, b), i % 2 == 0 ? 0 : 3);
            var left = P(1.85f, a) + .013f * Z;
            var right = P(1.85f, b) + .013f * Z;
            apex += .013f * Z;
            foot += .013f * Z;
            Pane(foot, left, apex, right, i % 2 == 0 ? 1 : 4);
            var point = P(i % 2 == 0 ? 1.96f : 1.46f, mid) + .024f * Z;
            Pane(P(.45f, a) + .024f * Z, point, P(.45f, b) + .024f * Z, point, 6);
            // Bicolour lozenges inside the alternating petals. Keep these
            // between the glowing panes and the raised ironwork.
            var tip = P(2.2f, mid) + .029f * Z;
            var root = P(1.65f, mid) + .029f * Z;
            var port = P(1.91f, mid - .059f) + .029f * Z;
            var starboard = P(1.91f, mid + .059f) + .029f * Z;
            Pane(root, port, tip, root, i % 2 == 0 ? 2 : 5);
            Pane(root, tip, starboard, root, i % 2 == 0 ? 0 : 3);
            foreach (var v in new[] { left, right })
            {
                Beam(_iron, foot, v, .046f, Lead);
                Beam(_iron, apex, v, .046f, Lead);
            }
            Beam(_iron, P(.38f, a), P(2.95f, a), .043f, Lead);
            for (int k = 0; k < 4; k++)
            {
                float u = a + (b - a) * k / 4, v = u + (b - a) / 4;
                Pane(P(2.36f, u), P(2.63f, u), P(2.63f, v), P(2.36f, v), (i + k) % 2 == 0 ? 2 : 0);
                Pane(P(2.63f, u), P(2.94f, u), P(2.94f, v), P(2.63f, v), k is 0 or 3 ? 4 : 6);
                Beam(_iron, P(2.36f, u), P(2.94f, u), .04f, Lead);
            }
        }
        _glows.Add((center + .45f * Z, 4.25f));
    }

    private void SideLight(Vector3 wall, int side)
    {
        var center = wall + 6.46f * Y;
        Place(_lancet, center, -side * PI / 2, light: 2);
        var front = center - .16f * side * X;
        const float radius = 1.68f;
        Arc(_stone, front, radius * Z, radius * Y, 28, .23f, Ivory, PI, .34f);
        Arc(_brass, front - .17f * side * X, radius * Z, radius * Y, 28, .052f, Gold, PI, .24f);
        for (int k = 0; k < 24; k++)
        {
            Vector3 Radial(int step) => Cos(step * PI / 24) * Z + Sin(step * PI / 24) * Y;
            var a = Radial(k);
            var b = Radial(k + 1);
            Pane(center, center + 1.4f * a, center + 1.4f * b, center, k % 3 == 1 ? 6 : 0);
            Pane(center + 1.4f * a, center + radius * a, center + radius * b, center + 1.4f * b, k % 2 == 0 ? 2 : 4);
            Beam(_iron, center, center + radius * a, .055f, Lead);
        }
        Arc(_iron, center, 1.4f * Z, 1.4f * Y, 28, .066f, Lead, PI);
        for (int i = -3; i < 3; i++)
        {
            var p = center + i * .56f * Z;
            for (int j = 0; j < 4; j++)
            {
                var q = p - j * .6f * Y;
                int color = i is -3 or 2 ? 0 : j == 0 ? 4 : i is -1 or 0 ? 6 : 1;
                Pane(q, q + .56f * Z, q + .56f * Z - .6f * Y, q - .6f * Y, color);
                // Carry the rose motif around the sides of the gallery.
                var jewel = q + .28f * Z - .3f * Y - .014f * side * X;
                Pane(jewel + .25f * Y, jewel + .19f * Z, jewel - .25f * Y,
                    jewel - .19f * Z, color switch { 0 => 1, 1 => 2, 4 => 5, _ => 4 });
                Beam(_iron, q, q + .56f * Z, .065f, Lead);
            }
            Beam(_iron, p, p - 2.4f * Y, .07f, Lead);
        }
        foreach (int sign in Signs)
            Block(_stone, wall + sign * 2.01f * Z + Y * 6, new(.38f, 4.2f, .72f), 0x83716f);
    }
}
