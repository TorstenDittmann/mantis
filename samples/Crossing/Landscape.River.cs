using System.Numerics;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal sealed partial class Landscape
{
    private static readonly int[] Pasture = [0x889043, 0x74823c, 0x889845, 0x7f9144, 0x919a51];
    private static readonly int[] Rock = [0x80776b, 0x686961, 0x646049, 0x596158, 0x625941];
    private static readonly int[] Crop = [0xc49d4a, 0xd4b863, 0xab983e, 0x8b9a53, 0x778445, 0x646f38];

    // Flat in the village and beside the water. Roll the fields up to wooded ridges beyond.
    private static float Ground(float x, float z)
    {
        float valley = z < 12 ? 12 - z : z - 27;
        float outskirts = Max(Abs(x) - 32, Abs(z + 13) - 62);
        float hills = Math.Clamp(Min(valley, outskirts) * .012f, 0, 1);
        return -.08f + hills * (13 + 4 * Sin(x * .052f + z * .031f) +
            5 * Cos(z * .062f - x * .038f) + 3 * Cos(z * .128f + x * .04f));
    }

    private void Fields(Shapes s)
    {
        var terrain = new GeometryPatch();
        for (int side = -1; side <= 1; side += 2)
        {
            float edge = side == -1 ? 12 : 27;
            for (int row = 0; row < 30; row++)
                for (int col = -30; col < 30; col++)
                {
                    float x = col * 8, z = edge + row * side * 8;
                    var a = Point(x, z);
                    var b = Point(x, z + side * 8);
                    var c = Point(x + 8, z + side * 8);
                    var d = Point(x + 8, z);
                    bool near = row < 2 || (Abs(x + 4) < 32 && z > -70 && z < 50);
                    int color = near ? Pick(Pasture) : Crop[(row / 3 * 7 + (col + 30) / 5 * 17) % Crop.Length];
                    if (side == -1) terrain.Quad(b, a, d, c, color);
                    else terrain.Quad(a, b, c, d, color);
                    if (!near && row < 19 && Abs(col) <= 16)
                    {
                        if (row % 3 == 0) Boundary(s, a, d);
                        if (col % 5 == 0) Boundary(s, a, b);
                    }
                }
        }
        s.Add(terrain.Finish(), Identity);
        s.Box(0, -.076f, 44, 7.95f, .077f, 34, 0xa18155);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int n = 0; n < 12; n++)
            {
                float x = side * 5.38f, z = 29.5f + n * 2.35f;
                s.Box(x, .53f, z, .17f, 1.24f, .17f, 0x604532, roll: Offset(.065f), material: Wood);
                foreach (float y in new[] { .41f, .91f })
                    s.Box(x + .085f * side, y + Offset(.03f), z + 1.17f,
                        .09f, .139f, 2.36f, 0x8a6542, pitch: Offset(.042f), material: Wood);
            }
            for (int i = 0; i < 65; i++)
            {
                float x = Range(9, 57) * side, z = Range(32, 57);
                s.Box(x, Ground(x, z) + .23f, z, 4.1f, .46f, .51f,
                    Pick(Crop), roll: Offset(.053f), material: Leaf);
            }
        }

        static Vector3 Point(float x, float z) => new(x, Ground(x, z), z);

        void Boundary(Shapes shapes, Vector3 a, Vector3 b)
        {
            // A hedgerow defines each field and follows the rising land.
            var mid = Vector3.Lerp(a, b, .5f) + new Vector3(0, .62f, 0);
            shapes.Beam(a, mid, 1.84f, 2.25f, Pick(Moss), Leaf);
            shapes.Beam(mid, b, 1.77f, 2.31f, Pick(Moss), Leaf);
        }
    }

    private void Riverbanks(Shapes s)
    {
        s.Box(0, Water - .08f, 19.5f, 480, .16f, 18, 0x397a7e, material: River);
        for (int side = -1; side <= 1; side += 2)
        {
            float edge = side == -1 ? 12 : 27;
            s.Box(0, -1.1f, edge + side * 1.1f, 480, 1.94f, 2.2f, 0x6d6349);
            for (int i = -56; i <= 56; i++)
            {
                float x = 1.34f * i;
                if (Abs(x) < 4.5f) continue;
                float depth = Range(.35f, 1.06f) + .21f * Cos(i * .43f);
                float z = edge - side * (depth - .86f);
                s.Box(x, -.89f, z, 1.39f, 1.48f, 1.73f, 0x67553d);
                s.Box(x, -.128f + Offset(.034f), z, 1.41f, .26f, 1.77f, Pick(Pasture));
                s.Box(x + Offset(.15f), -.29f, z - side * .78f, 1.18f, .44f, .38f, Pick(Moss), material: Leaf);

                float shore = edge - side * (depth + .23f);
                s.Box(x, -1.28f, shore, 1.44f, .78f, Range(.82f, 1.64f), Pick(Rock), Offset(.12f));
                if (Abs(x) > 38) continue;
                for (int j = 0; j < 3; j++)
                {
                    float h = Range(.16f, .76f);
                    s.Box(x + Offset(.52f), Water + h * .5f - .08f, shore - side * Range(.26f, 1),
                        Range(.42f, .86f), h, Range(.43f, .88f), Pick(Rock),
                        Offset(.42f), Offset(.24f), Offset(.21f));
                }
                if (_rng.Next(3) == 0) continue;
                for (int j = 0; j < 6; j++)
                {
                    float x0 = x + Offset(.33f), z0 = shore - side * Range(.84f, 1.22f);
                    float h = Range(.45f, 1.31f);
                    var tip = new Vector3(x0 + Offset(.15f), Water + h, z0);
                    s.Beam(new(x0, Water - .15f, z0), tip,
                        .045f, .043f, j % 2 == 0 ? 0x93a544 : 0xb9ae58, Leaf);
                    if (j == 0) s.Box(tip.X, tip.Y, tip.Z, .078f, .24f, .075f, 0x735334);
                }
            }
        }

        // Quiet mooring at the southern bank, out of the path of the travelling camera.
        var previous = s.Transform;
        s.Transform = CreateRotationY(.14f) * CreateTranslation(-7.8f, Water, 24.35f) * previous;
        for (int side = -1; side <= 1; side += 2)
        {
            s.Box(1.51f * side, .22f, .86f, .16f, 1.24f, .16f, 0x4b3829, material: Wood);
            s.Box(1.51f * side, .69f, .86f, .175f, .08f, .175f, 0xa38453);
            s.Beam(new(1.51f * side, .67f, .86f), new(1.73f * side, .28f, .13f), .032f, .032f, 0xb6a073);
        }
        for (int i = -7; i <= 7; i++)
        {
            float u = i / 7f;
            float width = 1.43f - .99f * u * u;
            s.Box(i * .24f, .026f, 0, .244f, .14f, width, 0x584331, material: Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(i * .24f, .155f, side * width * .46f, .26f, .32f, .19f, 0x425d55, material: Wood);
                s.Box(i * .24f, .315f, side * width * .46f, .26f, .057f, .196f, 0xb08753, material: Wood);
            }
            if (i % 4 == 0)
                s.Box(i * .24f, .244f, 0, .27f, .078f, width * .86f, 0x957041, material: Wood);
        }
        s.Box(-.06f, .37f, 0, 2.7f, .07f, .07f, 0xca9865, .42f, material: Wood);
        s.Box(-1.23f, .37f, .52f, .53f, .05f, .195f, 0xae7c47, .42f, material: Wood);
        s.Transform = previous;
    }
}
