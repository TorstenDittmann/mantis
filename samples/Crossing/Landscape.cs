using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static System.MathF;

namespace MantisProject;

// The stone crossing, limestone banks and Normandy bocage. Distances are in metres.
internal sealed partial class Landscape
{
    private const float Water = -1.4f;
    private const int Leaf = 1, River = 2, Lamp = 3, Wet = 4, Wood = 6;
    private readonly Random _rng = new(194406);
    private float Range(float lo, float hi) => float.Lerp(lo, hi, _rng.NextSingle());
    private float Offset(float amount) => Range(-amount, amount);
    private int Pick(int[] palette) => palette[_rng.Next(palette.Length)];

    private static readonly int[] Paving = [0x9d917f, 0x958b7e, 0x8e8578, 0x8b8279, 0x9a9387, 0x99968c, 0x807c74, 0x8c887e];
    private static readonly int[] Limestone = [0x928776, 0x867f72, 0x9c9482, 0xb2a58c, 0xa19a83, 0x9c9078];
    private static readonly int[] Caps = [0xb7ad95, 0xaba18c, 0xc1b79d, 0xb1a693, 0xbdb199];
    private static readonly int[] Moss = [0x586333, 0x717834, 0x63682f, 0x878b40, 0x47502b];
    private static readonly int[] Autumn = [0xc68b37, 0xe1b956, 0xb46823, 0xa7aa46, 0xdd9143];

    public void Build(Shapes s)
    {
        Fields(s);
        Bridge(s);
        Riverbanks(s);
        Trees(s);
        Meadows(s);
    }

    public void Animate(Shapes s, float seconds)
    {
        // Each leaf completes a whole number of wind cycles over the 32-second loop.
        for (int i = 0; i < 44; i++)
        {
            float cycle = (seconds * (3 + i % 3) / 32f + .618034f * i) % 1;
            float t = cycle * Tau;
            float x = 6.7f - 13 * cycle + 1.1f * Sin(t * 2 + i);
            float z = 8 + i * 17 % 25 + 1.7f * Cos(t + i) - cycle * 3;
            float y = 7 - 8.5f * cycle + .28f * Sin(t * 6 + i * 5);
            float size = Min(1, Min(cycle, 1 - cycle) * 14);
            if (size > .01f)
                s.Box(x, y, z, .09f * size, .013f * size, .05f * size, Autumn[i % Autumn.Length], t * 3, t * 4 + i, t * 2);
        }
    }

    private void Bridge(Shapes s)
    {
        // Three segmental arches. The voussoirs follow the tangent to each arch.
        s.Box(0, -.145f, 19, 8.55f, .23f, 16, 0x625a4b);
        for (int span = 0; span < 3; span++)
        {
            float center = 14 + 5 * span;
            for (int k = -8; k <= 8; k++)
            {
                float t = k * PI / 17;
                float z = center + 2.2f * Sin(t);
                float height = 1.8f - 1.35f * Cos(t);
                s.Box(0, -height * .5f - .16f, z, 8.5f, height - .19f,
                    .46f * Cos(t) + .055f, 0x716c5f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float angle = Atan2(1.35f * Sin(t), 2.2f * Cos(t));
                    s.Box(side * 4.26f, -height, z, k == 0 ? .26f : .17f,
                        k == 0 ? .44f : .32f, .27f + .14f * Cos(t), Pick(Caps), pitch: angle);
                }
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 4;
            for (int k = 0; k <= 3; k++)
            {
                float z = 11.5f + 5 * k;
                if (side == -1) s.Box(0, -1.2f, z, 8.54f, 2, .84f, 0x756f61);
                for (int course = 0; course < 5; course++)
                {
                    s.Box(side * 4.23f, -.27f - course * .29f, z, .94f, .283f,
                        1.06f, course < 3 ? Pick(Limestone) : 0x67674f);
                    s.Box(side * 4.66f, -.27f - course * .29f, z, .74f, .283f,
                        .74f, Pick(Limestone), PI * .25f);
                }
                s.Box(side * 4.37f, -.09f, z, 1.12f, .17f, 1.18f, Pick(Caps));
                s.Box(side * 4.64f, -.1f, z, .87f, .16f, .87f, Pick(Caps), PI * .25f);
            }

            // Raised kerb and chamfered, rain-darkened parapet courses.
            s.Box(x, .28f, 19, .46f, .65f, 16, 0x625d52);
            s.Box(side * 3.41f, .02f, 19, .66f, .09f, 16, 0x787166);
            for (int course = 0; course < 3; course++)
            {
                for (float z = 11; z < 26.99f; )
                {
                    float length = Min(Range(.45f, .86f), 27 - z);
                    s.Box(x, .103f + .206f * course, z + length / 2, Range(.52f, .56f), .2f,
                        length - .009f, Pick(Limestone), yaw: Offset(.009f));
                    z += length;
                }
            }
            for (int i = 0; i < 25; i++)
            {
                float z = 11.32f + i * .64f;
                s.Box(x, .688f + Offset(.007f), z, .664f, .148f, .627f, Pick(Caps), material: Wet);
                s.Box(side * 3.41f, .068f, z, .646f, .057f, .625f, Pick(Paving), material: Wet);
                s.Box(side * 3.085f, .042f, z, .095f, .127f, .625f, Pick(Caps));
                if (_rng.Next(3) == 0)
                {
                    // Tufts creeping over the inner edge and down a mortar joint.
                    for (int j = 0; j < 7; j++)
                        s.Box(side * 3.675f + Offset(.042f), .767f - .042f * j,
                            z + Offset(.09f), .135f, .065f, Range(.075f, .19f), Pick(Moss), material: Leaf);
                }
            }
            for (int end = -1; end <= 1; end += 2)
            {
                float z = 19 + 7.65f * end;
                s.Box(x, .47f, z, .69f, 1.06f, .85f, Pick(Limestone));
                s.Box(x, .964f, z, .74f, .123f, .91f, Pick(Caps));
                Lantern(s, x, z);
            }
        }

        // The running surface is one mesh. Two quads per cobble give the wet face
        // and the visible lip without drawing four hidden sides and a bottom.
        s.Box(0, -.082f, 25, 7.8f, .122f, 28, 0x756e62, material: Wet);
        var pavement = new GeometryPatch();
        for (int row = 0; row < 100; row++)
        {
            float z = 11 + row * .28f;
            float edge = row < 57 ? 3.06f : 3.67f + .13f * Sin(row);
            for (float x = -edge; x < edge - .04f; )
            {
                float w = Min(Range(.4f, .64f), edge - x);
                float y = Range(-.003f, .003f);
                float depth = .268f + Offset(.005f);
                int tint = Pick(Paving);
                if (Abs(Abs(x + w / 2) - .96f) < .21f) tint -= 0x0e0d0a;
                Vector3 a = new(x + .006f, y, z), b = new(x + .006f, y, z + depth);
                Vector3 c = new(x + w - .006f, y, z + depth), d = new(x + w - .006f, y, z);
                pavement.Quad(a, b, c, d, tint);
                pavement.Quad(b, b - .03f * Vector3.UnitY, c - .03f * Vector3.UnitY, c, 0x92897b);
                x += w;
            }
        }
        s.Add(pavement.Finish(), Identity, material: Wet);
        // Fallen leaves accumulate by the kerb.
        for (int i = 0; i < 126; i++)
        {
            float edge = i % 4 == 0 ? Range(.55f, 2.9f) : Range(2.72f, 3);
            s.Box(i % 2 == 0 ? edge : -edge, .01f, Range(11, 37), .106f, .012f, .069f,
                Pick(Autumn), Range(0, PI));
        }
    }

    private static void Lantern(Shapes s, float x, float z)
    {
        const int metal = 0x293737, bronze = 0x64573b;
        s.Box(x, 1.065f, z, .38f, .088f, .38f, metal);
        s.Box(x, 1.21f, z, .2f, .27f, .2f, metal);
        s.Box(x, 1.85f, z, .083f, 1.24f, .083f, metal);
        foreach (float h in new[] { 1.33f, 1.45f, 2.28f, 2.37f })
            s.Box(x, h, z, .143f, .048f, .143f, bronze);
        s.Box(x, 2.45f, z, .29f, .09f, .29f, metal);
        s.Box(x, 2.68f, z, .235f, .391f, .235f, 0xffc26d, material: Lamp);
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                s.Beam(new(x + i * .116f, 2.47f, z + j * .116f),
                    new(x + i * .155f, 2.91f, z + j * .155f), .031f, .031f, metal);
        s.Box(x, 2.898f, z, .41f, .065f, .41f, metal);
        s.Box(x, 2.961f, z, .31f, .069f, .31f, metal);
        s.Box(x, 3.028f, z, .195f, .08f, .195f, bronze);
        s.Box(x, 3.12f, z, .067f, .14f, .067f, metal);
    }

    private sealed class GeometryPatch
    {
        private readonly List<Vertex> _vertices = [];
        private readonly List<uint> _indices = [];

        public void Block(Vector3 center, Vector3 size, int color)
        {
            uint start = (uint)_vertices.Count;
            var tint = new Vector4((color >> 16) / 255f, (color >> 8 & 255) / 255f, (color & 255) / 255f, 1);
            foreach (var v in Geometry.Cube.Vertices)
                _vertices.Add(v with { Position = center + v.Position * size, Color = tint });
            foreach (uint i in Geometry.Cube.Indices) _indices.Add(start + i);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
        {
            uint start = (uint)_vertices.Count;
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            var tint = new Vector4((color >> 16) / 255f, (color >> 8 & 255) / 255f, (color & 255) / 255f, 1);
            _vertices.Add(new(a, normal, tint, Vector2.Zero));
            _vertices.Add(new(b, normal, tint, Vector2.Zero));
            _vertices.Add(new(c, normal, tint, Vector2.Zero));
            _vertices.Add(new(d, normal, tint, Vector2.Zero));
            _indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
        }

        public Mesh Finish() => new(_vertices.ToArray(), _indices.ToArray());
    }
}
