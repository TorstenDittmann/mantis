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
                float a = Tau * i / 51, distance = 82 + Jitter(16), h = 29 + Jitter(13);
                float x = distance * Sin(a), z = distance * Cos(a);
                float w = 34 + Jitter(12);
                Place("peak", CreateScale(w, h, w) * CreateRotationY(a + Jitter(1.35f)) * CreateTranslation(x, -13, z));
            }
            for (int i = 0; i < 55; i++)
            {
                float a = Tau * i / 55, distance = 15 + Jitter(4);
                float x = distance * Sin(a) * 1.15f, z = distance * Cos(a) * 1.54f;
                float h = 9 + Jitter(4);
                Box(x, -13 + h / 2, z, 5, h, 5, 0x395161, a);
                Box(x, -13 + h, z, 5.07f, .67f, 5.08f, Snow, a);
                for (int j = 0; j < 2; j++)
                {
                    float dx = x + Jitter(1.6f), dz = z + Jitter(1.6f), size = 1.31f + Jitter(.53f);
                    Place("fir", CreateScale(size) * CreateRotationY(a) * CreateTranslation(dx, h - 12.81f, dz));
                }
            }

            foreach (var t in Turbines)
            {
                Place("mast", CreateTranslation(t));
                Box(t.X, t.Y + .51f, t.Z - 1.37f, .124f, .23f, .152f, 0xf03824, glow: true);
            }
            // Snowbound station towers on either side of the service bridge.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 3; j++)
                {
                    float x = side * (8.7f + Jitter(1.2f)), z = 7.44f - 10.2f * j + Jitter(2.1f);
                    float y = 2.51f + Jitter(1.74f);
                    Place("tower", CreateTranslation(x, y, z));
                    Box(x, y - .995f, z, 4.905f, .52f, .546f, 0xbd7528, glow: true);
                    Box(x, y + 3.73f, z, .18f, .22f, .18f, 0xe53311, glow: true);
                }
            }
        }

        private void Shutter()
        {
            var g = _game;
            float up = 3.1f * g.SlideAt(_tick);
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
                Place("lock", CreateTranslation(0, 1.271f, .248f) * _local);
                int color = g._opened == 0 ? Glow : Cyan;
                Box(0, 1.326f, .352f, .061f, .061f, .014f, color, roll: PI / 4, glow: true);
                for (int i = -1; i <= 1; i += 2)
                    Box(i * .067f, 1.259f, .352f, .2f, .061f, .014f, color, roll: -i * PI / 4, glow: true);
            }
            for (int i = -1; i <= 1; i += 2)
                Box(i * 1.436f, height / 2, .196f, .196f, height, .092f, Dark);
            Box(0, .24f, .221f, 3.164f, .43f, .107f, Black);
            for (int k = -5; k <= 5; k++) Box(.268f * k, .239f, .288f, .144f, .403f, .039f, Gold, roll: -.55f);
            _local = Identity;
        }

        private void Moving()
        {
            var g = _game;
            Shutter();
            foreach (var (hook, pose) in g._lanterns.Poses(_blend))
            {
                // The rope is attached to the top of the lantern, wherever the swing has turned it.
                var top = Vector3.Transform(new Vector3(0, .13f, 0), pose);
                var cord = hook - top;
                _local = CreateScale(.012f, cord.Length(), .012f) * CreateRotationX(Atan2(cord.Z, cord.Y)) *
                    CreateRotationZ(-Atan2(cord.X, new Vector2(cord.Y, cord.Z).Length())) * CreateTranslation((hook + top) / 2);
                Box(0, 0, 0, 1, 1, 1, Black);
                _local = pose;
                Box(0, .12f, 0, .2f, .025f, .2f, Ink);
                Box(0, -.12f, 0, .2f, .025f, .2f, Ink);
                Box(0, 0, 0, .13f, .22f, .13f, Glow, glow: true);
                for (int i = 0; i < 4; i++)
                    Box(i < 2 ? -.085f : .085f, 0, i % 2 == 0 ? -.085f : .085f, .02f, .23f, .02f, Ink);
                _local = Identity;
            }
            for (int side = -1; side <= 1; side += 2)
                Place("fan", CreateRotationZ(side * Time * 2.2f) * CreateTranslation(side * 3.45f, 1.378f, GateZ + .718f));
            if (g._pickup == 0)
            {
                _local = CreateRotationY(-.24f + .12f * Sin(Time * 2)) * CreateTranslation(Case + new Vector3(0, .057f * Sin(Time * 3), 0));
                Place("medkit", _local);
                Box(0, 0, 0, .398f, .121f, .556f, Ivory, glow: true);
                Box(0, 0, 0, .121f, .4f, .556f, Ivory, glow: true);
                for (int i = -1; i <= 1; i += 2)
                    Box(0, i * .295f, 0, .574f, .036f, .497f, 0xff862f, glow: true);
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
                Place("rotor", CreateRotationZ(Time * .82f) * CreateTranslation(t + Vector3.UnitZ * .63f));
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
            // to the center. The pressure gauge responds to the same recoil as the tool.
            var g = _game;
            float kick = Math.Clamp(1 - (_tick - g._fired) / 5, 0, 1);
            float frame = Tan(fov / 2);
            float size = .064f * frame * Min(1, aspect + .18f);
            float sway = .021f * Sin(_view.Stride) * Min(1, _view.Speed / 5);
            float dx = (Min(.647f, aspect * .451f) * (1 - _view.Zoom) + sway) * frame;
            float dy = (-.558f - .16f * _view.Run + .189f * _view.Zoom + .052f * bob + .06f * kick) * frame;
            _local = CreateScale(size) * CreateRotationX(.046f + kick * .12f - _view.Run * .159f)
                * CreateRotationY(.165f + sway) * CreateTranslation(dx * .122f, dy * .122f, -.125f + kick * .009f) * camera;
            Box(.123f, -1.28f, .54f, .72f, .791f, 2.06f, Orange, pitch: .381f);
            Box(.123f, -.798f, .437f, .82f, .693f, .726f, Black);
            for (int i = 0; i < 4; i++)
                Box(-.179f, -.529f - i * .124f, .271f, .505f, .137f, .53f, Dark);
            Place("cutter", _local);
            Box(0, .67f, -.136f, .106f, .033f, 1.118f, Cyan, glow: true);

            // Analog recharge dial. Sweep up from amber to cyan over five ticks.
            for (int i = -5; i <= 5; i++)
            {
                float angle = i * .384f;
                Box(.198f * Sin(angle), .217f + .198f * Cos(angle), 1.186f,
                    .02f, .049f, .011f, i <= -3 ? Glow : Cyan, roll: -angle, glow: true);
            }
            float needle = (1 - 2 * kick) * 1.9f;
            Box(.094f * Sin(needle), .217f + .094f * Cos(needle), 1.193f, .017f, .157f, .01f,
                Ivory, roll: -needle, glow: true);
            for (int i = 0; i < 5; i++)
                Box((i - 2) * .04f, .104f, 1.186f, .026f, .038f, .011f,
                    g.Tick - g._fired >= i ? Cyan : Ink, glow: true);
            if (kick > 0) Box(0, .097f, -2.252f, .504f * kick, .51f * kick, .68f, Cyan, glow: true);
            _local = Identity;
        }
    }
}
