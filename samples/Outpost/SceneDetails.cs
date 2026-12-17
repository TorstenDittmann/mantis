using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private sealed partial class Station
    {
        private static readonly Vector3[] Turbines = [new(-17, 7, -13), new(15, 9, -23), new(-11, 6, 21)];
        private void Mountains()
        {
            // Layered ridges drop away into a blue valley beneath the catwalk.
            Box(0, -13.7f, 0, 190, 2, 190, 0x90b0c0);
            for (int i = 0; i < 51; i++)
            {
                float a = Tau * i / 51, distance = 63 + Jitter(17), h = 29 + Jitter(15);
                float x = distance * Sin(a), z = distance * Cos(a);
                float w = 19 + Jitter(7), slope = Jitter(.38f);
                for (int j = 0; j < 11; j++)
                {
                    float r = w * (1 - j * .087f);
                    float dx = Jitter(r * .13f);
                    int color = j < 5 ? 0x607c94 : j < 8 ? 0x8faec0 : 0xf1f6ff;
                    Box(x + j * slope + dx, -10 + j * h / 11, z, r, h / 9, r, color, a + .41f);
                    if (j is > 2 and < 8)
                        Box(x + j * slope + dx, -10 + j * h / 11 + h / 18, z, r, .74f, r, Ice, a + .41f);
                }
            }
            for (int i = 0; i < 55; i++)
            {
                float a = Tau * i / 55, distance = 15 + Jitter(4);
                float x = distance * Sin(a) * 1.15f, z = distance * Cos(a) * 1.54f;
                float h = 7 + Jitter(6);
                Box(x, -13 + h / 2, z, 5, h, 5, 0x395161, a);
                Box(x, -13 + h, z, 5.07f, .67f, 5.08f, Snow, a);
                for (int j = 0; j < 2; j++)
                {
                    float dx = x + Jitter(1.6f), dz = z + Jitter(1.6f), size = 1.31f + Jitter(.53f);
                    Box(dx, h - 12, dz, .27f, 1.96f, .29f, 0x563c33);
                    for (int k = 0; k < 4; k++)
                    {
                        float r = size * (1.72f - k * .417f), y = h - 12 + size * .705f * k;
                        Box(dx, y, dz, r, size * .865f, r, k == 3 ? Ice : 0x1a4a4e, a + k * .39f);
                        Box(dx, y + .401f * size, dz, r, .184f, r, Snow, a + k * .39f);
                    }
                }
            }

            foreach (var t in Turbines)
            {
                Box(t.X, t.Y - 8, t.Z, .41f, 16, .41f, Ivory);
                Box(t.X, t.Y, t.Z - .7f, 1.11f, .83f, 2.06f, Ice);
                Box(t.X, t.Y + .51f, t.Z - 1.37f, .124f, .23f, .152f, 0xf03824, glow: true);
            }
            // Snowbound station towers on either side of the service bridge.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 3; j++)
                {
                    float x = side * (8.7f + Jitter(1.2f)), z = 7.44f - 10.2f * j + Jitter(2.1f);
                    float y = 2.51f + Jitter(1.74f);
                    Box(x, -4, z, 4, 10, 4, Dark);
                    Box(x, y - 1.75f, z, 4.62f, 3.5f, 4.52f, 0x8da2b0);
                    Box(x, y - 1, z, 4.69f, .95f, 4.67f, Orange);
                    Box(x, y + .19f, z, 5.14f, .42f, 5.06f, Ink);
                    Box(x, y + .52f, z, 5.08f, .25f, 5.03f, Snow);
                    for (int i = -2; i <= 2; i++)
                    {
                        Box(x, y - 1, z + i * .746f, 4.74f, .62f, .656f, Ink);
                        Box(x, y - 1, z + i * .746f, 4.76f, .43f, .534f,
                            i == 0 ? 0xb27135 : 0x385368, glow: i == 0);
                        Box(x + i * .746f, y - 1, z, .65f, .621f, 4.76f, Dark);
                    }
                    Box(x, y + 1.86f, z, .13f, 3.69f, .13f, Black);
                    Box(x, y + 3.73f, z, .18f, .22f, .18f, 0xe53311, glow: true);
                    Box(x, y + 2.53f, z, 1.65f, .16f, .14f, Steel);
                }
            }
        }

        private void Shutter()
        {
            var g = _game;
            float up = 3.1f * g.Slide;
            _local = CreateTranslation(0, up, GateZ);
            float height = 3.4f - up;
            Box(0, height / 2, 0, 3.139f, height, .315f, Ink);
            for (int i = 0; i < 12; i++)
                if (.254f * i < height)
                    Box(0, .128f + .254f * i, 0, 3.119f, .24f, .39f, i % 2 == 0 ? Steel : 0x6a8592);
            if (height > 2.1f)
            {
                Box(0, 2.379f, 0, 2.981f, .552f, .469f, 0x2e404e);
                Label("BAY 07", 0, 2.38f, .241f, .054f, Ice);
            }
            if (height > .91f)
            {
                Box(0, 1.271f, .224f, .71f, .671f, .139f, Ink);
                Box(0, 1.271f, .304f, .517f, .483f, .034f, 0x26424a);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                if (height > .91f)
                    Box(i * .067f, 1.261f, .335f, .2f, .061f, .014f, g._opened == 0 ? Glow : Cyan, roll: -i * .75f, glow: true);
                Box(i * 1.436f, height / 2, .196f, .196f, height, .092f, Dark);
            }
            Box(0, .24f, .221f, 3.164f, .43f, .107f, Black);
            for (int k = -5; k <= 5; k++) Box(.268f * k, .239f, .288f, .144f, .403f, .039f, Gold, roll: -.55f);
            _local = Identity;
        }

        private void Moving()
        {
            var g = _game;
            Shutter();
            if (g._pickup == 0)
            {
                _local = CreateRotationY(-.24f + .12f * Sin(Time * 2)) * CreateTranslation(Case + new Vector3(0, .057f * Sin(Time * 3), 0));
                Box(0, 0, 0, 1.011f, .734f, .48f, Gold);
                for (int i = -1; i <= 1; i += 2)
                {
                    Box(i * .407f, 0, 0, .122f, .797f, .532f, Ink);
                    Box(0, i * .29f, 0, .69f, .062f, .529f, 0xff862f, glow: true);
                }
                Box(0, .444f, 0, .41f, .165f, .131f, Dark);
                Box(0, 0, 0, .409f, .108f, .536f, Ivory, glow: true);
                Box(0, 0, 0, .117f, .409f, .536f, Ivory, glow: true);
                _local = Identity;
            }
            else
            {
                for (int i = 0; i < 36; i++)
                {
                    float a = Tau * i / 36, y = (Time * 1.5f + i * .137f) % 1;
                    Box(1.79f * Sin(a), .05f + y * 1.29f, Pad.Z + 1.79f * Cos(a), .041f, .168f, .04f, Cyan, glow: true);
                }
            }
            foreach (var t in Turbines)
            {
                for (int i = 0; i < 3; i++)
                {
                    _local = CreateRotationZ(i * Tau / 3 + Time * .82f) * CreateTranslation(t);
                    Box(0, 2.32f, .571f, .394f, 4.62f, .114f, Ivory);
                    Box(0, 4.721f, .571f, .395f, .601f, .123f, Orange);
                }
                _local = Identity;
                Box(t.X, t.Y, t.Z + .59f, .61f, .61f, .61f, Orange);
            }
            for (int i = 0; i < 224; i++)
            {
                float p = (i * .6172f + Time * .179f) % 1;
                float x = (i * .59274f % 1) * 12 - 6 + .34f * Sin(Time + i);
                Box(x, 6 - p * 6, 12 - i * .4193f % 26, .017f, .042f, .017f, 0x8ea9ba, roll: -.23f, glow: true);
            }
        }

        private void Hands(Matrix4x4 camera, float aspect, float fov, float bob)
        {
            // The cutter sits in camera space, below the sight line. Aim draws it
            // to the center. Its raised gauge and glove shift independently on a sprint.
            var g = _game;
            float kick = Max(0, 1 - (g.Tick - g._fired) / 5f);
            float frame = Tan(fov / 2);
            float size = .069f * frame * Min(1, aspect + .18f);
            float sway = .021f * Sin(g._stride) * Min(1, g.Speed / 5);
            float dx = (Min(.647f, aspect * .451f) * (1 - g._zoom) + sway) * frame;
            float dy = (-.604f - .138f * g._run + .189f * g._zoom + .052f * bob + .06f * kick) * frame;
            _local = CreateScale(size) * CreateRotationX(.046f + kick * .12f - g._run * .159f)
                * CreateRotationY(.165f + sway) * CreateTranslation(dx * .122f, dy * .122f, -.125f + kick * .009f) * camera;
            Box(.123f, -1.28f, .54f, .72f, .791f, 2.06f, Orange, pitch: .381f);
            Box(.123f, -.798f, .437f, .82f, .693f, .726f, Black);
            for (int i = 0; i < 4; i++)
                Box(-.179f, -.529f - i * .124f, .271f, .505f, .137f, .53f, Dark);
            Box(0, -.364f, .291f, .413f, .949f, .48f, Ink);
            Box(0, .085f, 0, .897f, .781f, 1.993f, Black);
            Box(0, .141f, -.231f, .93f, .755f, 1.26f, Orange);
            Box(-.463f, .348f, -.006f, .048f, .16f, .521f, Rust);
            for (int i = 0; i < 4; i++)
                Box(-.49f, .349f, -.185f + i * .127f, .031f, .129f, .06f, Ink, pitch: .35f);
            Box(-.468f, -.054f, -.503f, .024f, .105f, .308f, Ivory);
            Box(-.468f, -.054f, -.503f, .024f, .298f, .103f, Ivory);
            Box(0, .135f, -.793f, .957f, .789f, .104f, Gold);
            Box(0, .245f, .863f, .757f, .719f, .463f, Steel);
            Box(0, .235f, 1.112f, .613f, .479f, .069f, Ink);
            for (int i = 0; i < 5; i++)
                Box(-.222f + .112f * i, .243f, 1.154f, .066f, .224f, .021f, i == 4 ? Glow : Cyan, glow: true);
            Box(0, .489f, -.231f, .45f, .31f, 1.338f, Dark);
            Box(0, .65f, -.231f, .138f, .048f, 1.143f, Cyan, glow: true);
            Box(0, .057f, -1.47f, .624f, .631f, 1.051f, Ink);
            for (int i = 0; i < 5; i++)
                Box(0, .088f, -1.033f - i * .183f, .73f, .729f, .109f,
                    i == 3 ? 0x2397ac : Steel, glow: i == 3);
            if (kick > 0) Box(0, .08f, -2.051f, .553f * kick, .56f * kick, .74f, Cyan, glow: true);
            _local = Identity;
        }
    }
}
