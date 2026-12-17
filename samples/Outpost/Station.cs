using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // All art is generated from geometry on first draw. A replay can run without it.
    private sealed partial class Station
    {
        private const int Ink = 0x152632, Black = 0x0f1922, Dark = 0x2a4050, Steel = 0x657c88;
        private const int Orange = 0xe75826, Rust = 0x9a351e, Gold = 0xffb72b, Cyan = 0x43e9e4;
        private const int Ivory = 0xf1ecd6, Ice = 0xc5e5ef, Snow = 0xe9f6fa, Glow = 0xfd9b39;
        private static readonly Mesh Lights = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Emissive };
        private static readonly Mesh Sky = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky };
        private static readonly Vector3 Sun = Vector3.Normalize(new(-.64f, .76f, -.86f));
        private readonly ProjectGame _game;
        private readonly StaticGeometry _fixed;
        private readonly List<Instance> _blocks = [], _lights = [];
        private readonly Random _rng = new(461);
        private Matrix4x4 _local = Identity;
        private float Time => _game.Tick / 60f;
        private float Jitter(float strength) => (2 * _rng.NextSingle() - 1) * strength;
        private static Vector4 Color(int value, float alpha = 1) =>
            new((value >> 16) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f, alpha);

        public Station(ProjectGame game)
        {
            _game = game;
            Base();
            Mountains();
            var stage = new Scene();
            Submit(stage);
            _fixed = new StaticGeometry(stage.Batches);
        }

        private void Box(float x, float y, float z, float w, float h, float d, int color,
            float yaw = 0, float pitch = 0, float roll = 0, bool glow = false)
        {
            var m = CreateScale(w, h, d) * CreateFromYawPitchRoll(yaw, pitch, roll) * CreateTranslation(x, y, z);
            (glow ? _lights : _blocks).Add(new(m * _local, Color(color)));
        }

        private void Submit(Scene scene, RenderPass passes = RenderPass.Both)
        {
            if (_blocks.Count != 0) scene.Batches.Add(new(Geometry.Cube, _blocks.ToArray()) { Passes = passes });
            if (_lights.Count != 0) scene.Batches.Add(new(Lights, _lights.ToArray()) { Passes = passes });
            _blocks.Clear();
            _lights.Clear();
        }

        public Scene Draw(float aspect)
        {
            var g = _game;
            float bob = g._grounded ? Sin(g._stride * 2) * Min(g.Speed / 6, 1) : 0;
            var eye = g.Eye + Vector3.UnitY * (.024f * bob + .004f * Sin(Time * 2.7f));
            float fov = (63 + 5 * g._run - 16 * g._zoom) * PI / 180;
            var view = CreateLookAt(eye, eye + g.Forward, Vector3.UnitY) * CreateRotationZ(g._tilt * .099f);
            var projection = CreatePerspectiveFieldOfView(fov, aspect, .031f, 270);
            var scene = new Scene
            {
                ViewProjection = view * projection,
                Lighting = new Lighting(Lighting.DirectionalShadow(new(0, 1, -1), Sun, 37),
                    new(eye, Time), new(Sun, 1.05f), new(0, 2, GateZ, .092f), new(.98f, .804f, .68f, .011f))
            };
            scene.Add(Sky, CreateScale(300) * CreateTranslation(eye), Vector4.One);
            _fixed.AppendVisible(scene);
            g._ice.Draw(scene);
            Moving();
            Submit(scene);
            Invert(view, out var camera);
            Hands(camera, aspect, fov, bob);
            Submit(scene, RenderPass.Color);
            Overlay(scene, aspect);
            return scene;
        }

        private void Base()
        {
            Box(0, -.252f, -1, 8.74f, .45f, 25.5f, Ink);
            for (int row = 0; row < 25; row++)
            {
                float z = 11 - row;
                for (int col = 0; col < 8; col++)
                {
                    float x = col - 3.5f;
                    int shade = _rng.Next(3) switch { 0 => 0x637889, 1 => 0x5c707e, _ => 0x6b8291 };
                    Box(x, -.035f, z, .989f, .069f, .991f, shade);
                    for (int i = -1; i <= 1; i += 2)
                        Box(x + i * .393f, .001f, z + .411f, .047f, .003f, .047f, Dark);
                    if (Abs(x) > 2.5f)
                    {
                        for (int j = 0; j < 5; j++) Box(x, .003f, z - .34f + .13f * j, .65f, .004f, .054f, Ink);
                        Box(x, .032f, z, .65f + Jitter(.29f), .073f, .678f + Jitter(.33f), Ice);
                    }
                    if (_rng.Next(4) == 0)
                        Box(x + Jitter(.13f), .005f, z + Jitter(.31f), .421f, .004f, .061f, 0x748c98);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(side * 1.74f, .003f, z, .091f, .006f, .975f, Gold);
                    Box(side * 1.85f, .003f, z, .028f, .006f, .975f, Gold);
                    if (row % 3 == 0)
                        Box(side * 2.12f, .044f, z, .074f, .036f, .714f, 0x47b9bd, glow: true);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Fence(4.08f * side, -1, -side * PI / 2, 25);
                Portal(side);
                Box(3.59f * side, .46f, RailZ, .646f, .96f, .6f, Orange);
                Box(3.59f * side, .91f, RailZ, .532f, .14f, .511f, Glow, glow: true);
                Box(.51f * side, .016f, RailZ + 1.29f, 1.128f, .02f, .138f, Ivory, -side * .51f);
            }
            Fence(0, 11.43f, PI, 8);
            Fence(0, -13.59f, 0, 8);
            Box(0, .293f, RailZ, 7.54f, .58f, .305f, Black);
            for (int i = -11; i <= 11; i++)
                Box(i * .309f, .294f, RailZ, .167f, .57f, .33f, Gold, roll: -.52f);
            Box(0, .599f, RailZ, 7.61f, .046f, .374f, Glow, glow: true);
            foreach (var cargo in Cargo) Crate(cargo.Center, cargo.HalfSize);
            Box(Pad.X, .021f, Pad.Z, 4.36f, .029f, 4.35f, Dark);
            for (int j = 0; j < 28; j++)
            {
                float a = j * Tau / 28;
                Box(1.91f * Sin(a), .047f, Pad.Z + 1.91f * Cos(a), .43f, .017f, .085f, Cyan, a, glow: true);
            }
            Box(0, .053f, Pad.Z, 1.37f, .016f, .322f, Ivory);
            for (int i = -1; i <= 1; i += 2)
                Box(i * .68f, .053f, Pad.Z, .372f, .021f, 2.03f, Ivory);
        }

        private void Fence(float x, float z, float yaw, int length)
        {
            _local = CreateRotationY(yaw) * CreateTranslation(x, 0, z);
            Box(0, .096f, 0, length, .21f, .203f, Ink);
            Box(0, .511f, 0, length, .069f, .079f, Steel);
            Box(0, 1.06f, 0, length, .124f, .123f, Gold);
            for (int i = 0; i <= length; i += 2)
            {
                float u = i - length / 2f;
                Box(u, .55f, 0, .14f, 1.19f, .146f, Ink);
                Box(u, 1.19f, 0, .16f, .056f, .157f, Snow);
                Box(u, .85f, .082f, .053f, .115f, .04f, Glow, glow: true);
            }
            _local = Identity;
        }

        private void Portal(int side)
        {
            _local = CreateTranslation(0, 0, GateZ);
            float x = side * 3.45f;
            Box(x, 2.09f, 0, 3.71f, 4.23f, 1.34f, Dark);
            Box(x, 3.21f, 0, 3.63f, 1.81f, 1.46f, Orange);
            Box(x, 1.217f, 0, 3.53f, 2.31f, 1.49f, 0x2c4551);
            Box(x, .3f, 0, 3.74f, .44f, 1.59f, Black);
            Box(x, 4.279f, 0, 3.771f, .159f, 1.79f, Snow);
            Box(side * 1.76f, 1.62f, 0, .369f, 3.36f, 1.67f, Ink);
            Box(side * 1.68f, 1.635f, .868f, .053f, 2.816f, .066f, Cyan, glow: true);
            Box(side * 2.16f, 1.57f, .834f, .528f, .834f, .18f, Black);
            Box(side * 2.16f, 1.67f, .94f, .349f, .325f, .046f, 0x2094a1, glow: true);
            for (int i = 0; i < 3; i++)
                Box(side * 2.16f, 1.389f - i * .06f, .93f, .321f, .029f, .038f, Steel);
            for (int j = 0; j < 7; j++)
                Box(x, .77f + .165f * j, 0, 1.5f, .091f, 1.66f, Ink);
            for (int i = -1; i <= 1; i += 2)
            {
                Box(x + i * .938f, 1.42f, 0, .122f, 2.597f, 1.69f, Steel);
                Box(x + i * .938f, 3.86f, 0, .105f, .516f, 1.52f, Ivory);
            }
            for (int j = 0; j < 10; j++)
                Box(side * (1.94f + j * .309f), 2.735f, 0, .108f, .369f, 1.56f, Rust);
            Box(x, 4.96f, 0, .106f, 1.56f, .105f, Black);
            Box(x, 5.8f, 0, .17f, .209f, .168f, 0xe74225, glow: true);
            if (side == 1)
            {
                Box(0, 3.638f, 0, 3.89f, 1.09f, 1.516f, Ink);
                Box(0, 4.23f, 0, 4.28f, .171f, 1.77f, Snow);
                Box(0, 3.093f, 0, 3.24f, .06f, 1.286f, 0x68e1dc, glow: true);
                Label("OUTPOST", 0, 3.681f, .785f, .076f, Ivory);
            }
            _local = Identity;
        }

        private void Crate(Vector3 center, Vector3 radius)
        {
            var r = radius;
            _local = CreateTranslation(center);
            Box(0, 0, 0, 2 * r.X, 2 * r.Y, 2 * r.Z, 0xb44b26);
            Box(0, r.Y, 0, 2 * r.X, .101f, 2 * r.Z, Snow);
            for (int i = -1; i <= 1; i += 2)
            {
                Box(r.X * i * .721f, 0, 0, .154f, 2 * r.Y + .122f, 2 * r.Z + .08f, Ink);
                Box(0, r.Y * i * .723f, 0, 2 * r.X + .05f, .078f, 2 * r.Z + .046f, Rust);
                Box(0, 0, r.Z * i, .718f, r.Y * 1.161f, .056f, Orange);
            }
            Box(0, 0, r.Z + .04f, .376f, .109f, .065f, Ivory);
            Box(0, 0, r.Z + .04f, .109f, .377f, .065f, Ivory);
            _local = Identity;
        }
    }
}
