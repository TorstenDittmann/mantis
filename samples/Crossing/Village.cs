using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

// Metres, Y up. Place individual buildings in their own coordinates, with the
// door at z=0, the street at positive z and a ridge running along local X.
internal sealed partial class Village(Assets models)
{
    private const float Right = MathF.PI / 2;
    private const int Iron = 0x343638, Glass = 0x28363d, Oak = 0x5a3e33, Walnut = 0x79513c;
    private const int Limestone = 0xcaba9e, Chalk = 0xe1cfad, Ochre = 0xd5a962, Brick = 0xb26748;
    private const int Moss = 0x526e43, Cream = 0xe9d9b5, Red = 0x94473b, Blue = 0x486774;
    private const int Teal = 0x37625b, Slate = 0x515d67, Coal = 0x413530, Gold = 0xe6ad49;

    private readonly Random _random = new(1944);
    private Shapes _s = null!;
    public List<Vector3> Chimneys { get; } = [];

    private float Vary(float range) => (2 * _random.NextSingle() - 1) * range;
    private int Pick(int a, int b) => _random.Next(2) == 0 ? a : b;
    private int Tint(int color, int spread = 12)
    {
        int d = _random.Next(-spread, spread + 1);
        int Channel(int v) => Math.Clamp((v & 255) + d, 0, 255);
        return Channel(color >> 16) << 16 | Channel(color >> 8) << 8 | Channel(color);
    }

    private readonly struct Local(Shapes scene, Matrix4x4 previous) : IDisposable
    {
        public void Dispose() => scene.Transform = previous;
    }

    private Local At(float x, float y, float z, float yaw = 0, float pitch = 0, float roll = 0)
    {
        var before = _s.Transform;
        _s.Transform = CreateFromYawPitchRoll(yaw, pitch, roll) * CreateTranslation(x, y, z) * before;
        return new(_s, before);
    }

    private void B(float x, float y, float z, float w, float h, float d, int color,
        float yaw = 0, float pitch = 0, float roll = 0, int mat = 0) =>
        _s.Box(x, y, z, w, h, d, color, yaw, pitch, roll, mat);

    private void Wood(float x, float y, float z, float w, float h, float d, int color = Oak,
        float yaw = 0, float pitch = 0, float roll = 0) =>
        B(x, y, z, w, h, d, color, yaw, pitch, roll, 6);

    public void Build(Shapes s)
    {
        _s = s;
        Road();
        // Staggered eaves and materials make each side of the street distinct.
        House(-5.38f, 3.55f, Right, 7.4f, 7.3f, 2, 0xdac5a1, Blue, Brick, false, 0, true);
        House(5.65f, 3.60f, -Right, 6.95f, 7.6f, 2, 0xf1d3a2, Red, Slate, true, 1, true);
        House(-5.15f, -4.2f, Right, 7.32f, 7.8f, 3, 0xe9dbbf, Teal, 0x504c4a, true, 2, false);
        House(5.18f, -4.1f, -Right, 7.58f, 6.2f, 2, 0xb7a689, 0x6c7954, 0x9c5940, false, 3, false);
        House(-5.27f, -13.65f, Right, 7, 7.1f, 2, 0xebcc9a, 0x8b4433, Slate, false, 4, false);
        House(5.52f, -13.70f, -Right, 7.22f, 6.5f, 3, 0xc4ad8f, 0x425569, 0x66433a, true, 5, false);
        House(-5.55f, -20.29f, Right, 5.67f, 7.5f, 2, 0xdfbf8b, Teal, 0xad6948, true, 6, true);
        House(5.18f, -20.36f, -Right, 5.54f, 7.2f, 2, 0xe6dbc1, Blue, 0x566574, false, 7, true);

        // The square opens out to market stalls, a fountain and the church.
        Church();
        Fountain();
        House(4.35f, -40.7f, 0, 9.12f, 8, 3, 0xddccb1, 0x596e7f, Slate, false, 8, false);
        House(12.41f, -41.1f, 0, 6.6f, 7, 2, 0xdbb780, Teal, Brick, true, 9, false);
        House(-15, -40.4f, 0, 7.5f, 8, 2, 0xd7af89, Red, Slate, true, 10, false);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 2; i++)
                House(side * (13.4f + Vary(.24f)), -27.1f - i * 8.5f, -side * Right,
                    8.2f, 6.5f, 2 + i, Tint(0xdec6aa), i == 0 ? Blue : Red, i == 0 ? Brick : Slate, side == 1, 11 + i, false);
            for (int i = 0; i < 5; i++)
                DistantHouse(side * (20.6f + Vary(1.2f)), 5.9f - 9 * i, -side * Right);
            DistantHouse(20 * side, -42.2f, 0);
            DistantHouse(14 * side, -52.7f, 0);
        }
        for (int i = -2; i <= 2; i++) DistantHouse(i * 9.45f, -59 + Vary(1.4f), 0);

        StreetFurniture();
        _s = null!;
    }

    public void Animate(Shapes s, float seconds)
    {
        _s = s;
        FountainSpray(seconds);
        Bunting(seconds);
        _s = null!;
    }

    // A cobble only exposes its crown and a shallow lip toward the bridge.
    // Reuse eight vertices for the lane and the larger square flagstones.
    private static readonly Mesh Paver = new(
    [
        new(new(-.5f, 0, -.5f), Vector3.UnitY, Vector4.One, default),
        new(new(-.5f, 0, .5f), Vector3.UnitY, Vector4.One, default),
        new(new(.5f, 0, .5f), Vector3.UnitY, Vector4.One, default),
        new(new(.5f, 0, -.5f), Vector3.UnitY, Vector4.One, default),
        new(new(-.5f, 0, .5f), Vector3.UnitZ, Vector4.One, default),
        new(new(-.5f, -.03f, .5f), Vector3.UnitZ, Vector4.One, default),
        new(new(.5f, -.03f, .5f), Vector3.UnitZ, Vector4.One, default),
        new(new(.5f, 0, .5f), Vector3.UnitZ, Vector4.One, default)
    ], [0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7]);

    private void Road()
    {
        // The top of the cobbles stays within a centimetre of the walking plane.
        int[] stones = [0x9d917f, 0x958b7e, 0x8e8578, 0x8b8279, 0x9a9387, 0x99968c, 0x807c74, 0x8c887e];
        B(0, -.064f, -6, 8.06f, .086f, 34, 0x756e62, mat: 4);
        for (int row = 0; row < 120; row++)
        {
            float z = 11 - (row + .5f) * (34f / 120);
            float left = -4;
            while (left < 4)
            {
                float w = left == -4 && row % 2 == 0 ? .25f : .482f + Vary(.091f);
                if (4 - left - w < .21f) w = 4 - left;
                float x = left + w / 2, y = Vary(.003f), depth = .268f + Vary(.005f);
                int color = stones[_random.Next(stones.Length)];
                if (Math.Abs(Math.Abs(x) - .96f) < .21f) color -= 0x0e0d0a;
                var model = CreateScale(w - .012f, 1, depth) * CreateRotationY(Vary(.01f)) * CreateTranslation(x, y, z);
                _s.Add(Paver, model, color, 4);
                left += w;
            }
        }

        for (int side = -1; side <= 1; side += 2)
        {
            B(side * 4.9f, -.016f, -6, 1.88f, .137f, 34, 0x6b6155);
            for (int i = 0; i < 47; i++)
            {
                float z = 11 - (i + .5f) * (34f / 47);
                B(side * 4.12f, .034f, z, .27f, .16f, .705f, Tint(Limestone, 24));
                for (int j = 0; j < 2; j++)
                    B(side * (4.65f + j * .8f), .056f, z, .784f, .088f, .701f, Tint(0xa49989));
            }
            // Fragments collect against the kerbs and on the riverbank.
            for (int i = 0; i < 148; i++)
            {
                int color = Pick(0x8a724f, 0xa8a15e);
                float x = side * (3.74f + Vary(.19f)), z = -6 + Vary(16.7f);
                B(x, .011f, z, .13f + Vary(.05f), .027f, .064f, Tint(color, 27), Vary(3));
            }
        }

        B(0, -.067f, -32, 28, .083f, 18, 0x73675a);
        for (int row = 0; row < 32; row++)
            for (int col = -14; col <= 14; col++)
            {
                float x = col + (row % 2 == 0 ? .25f : -.25f);
                var model = CreateScale(.986f, 1, .547f) * CreateTranslation(x, Vary(.003f), -23 - (row + .5f) * .5625f);
                _s.Add(Paver, model, Tint(0xa59681, 14), 4);
            }
        B(0, -.07f, -53, 51, .1f, 24, 0x93816a);
        B(-18.95f, -.061f, -15, 12, .09f, 52, 0x827858);
        B(18.95f, -.061f, -15, 12, .09f, 52, 0x827858);

        Puddle(-2.15f, 7.8f, 1.15f, .75f);
        Puddle(2.8f, 1.7f, .93f, 1.58f);
        Puddle(-1.5f, -5.9f, 1.34f, .95f);
        Puddle(2.73f, -15, .82f, 1.89f);
        Puddle(-2.3f, -19.4f, 1.14f, 1.1f);
        Puddle(1.97f, -26.8f, 1.64f, .96f);
        Puddle(-5.19f, -31.3f, 2.1f, 1.29f);
    }

    private void Puddle(float x, float z, float rx, float rz)
    {
        for (int i = -6; i <= 6; i++)
        {
            float width = rx * MathF.Sqrt(1 - i * i / 43f) * (1.73f + Vary(.24f));
            B(x + Vary(.12f), -.015f, z + i * rz / 7, width, .036f, rz / 7, 0x8b9b9a, mat: 2);
        }
    }
}
