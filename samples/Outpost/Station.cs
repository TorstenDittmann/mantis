using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // Build static batches and load models on first draw. A replay can run without them.
    private sealed partial class Station
    {
        private const int Ink = 0x152632, Black = 0x0f1922, Dark = 0x2a4050, Steel = 0x657c88;
        private const int Orange = 0xe75826, Gold = 0xffb72b, Cyan = 0x43e9e4;
        private const int Ivory = 0xf1ecd6, Ice = 0xc5e5ef, Snow = 0xe9f6fa, Glow = 0xfd9b39;
        private static readonly Mesh Lights = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Emissive };
        private static readonly Mesh Sky = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky };
        private static readonly Vector3 Sun = Vector3.Normalize(new(-.64f, .76f, -.86f));
        private readonly ProjectGame _game;
        private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
        private readonly Dictionary<Mesh, List<Instance>> _props = [];
        private readonly StaticGeometry _fixed;
        private readonly List<Instance> _blocks = [], _lights = [];
        private readonly Random _rng = new(461);
        private Matrix4x4 _local = Identity;
        // The moment this picture shows: the blended stance, the tick with its fraction, and the blend itself.
        private Stance _view;
        private float _tick, _blend;
        private float Time => _tick / 60;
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

        // Hand-scale Sculta props get a lit PBR material and a seeded 4K finish when the build baked them
        // (see Art/finishes.json). Display colors become linear pigment for the PBR path.
        private static readonly Dictionary<string, (string Finish, float Tile, float Metal, float Roughness)> Dressing = new()
        {
            ["bollard"] = ("cast", .4f, 0, .6f), ["cargo"] = ("cast", 1f, 0, .65f), ["console"] = ("brushed", .5f, 0, .55f),
            ["cutter"] = ("cast", .3f, 0, .5f), ["fan"] = ("brushed", .5f, 0, .5f), ["lock"] = ("cast", .4f, 0, .5f),
            ["medkit"] = ("plaster", .4f, 0, .6f), ["rotor"] = ("brushed", .8f, 0, .5f)
        };

        private readonly Dictionary<string, Mesh> _dressed = [];

        private Mesh Dressed(string name)
        {
            if (_dressed.TryGetValue(name, out var done)) return done;
            var source = _assets.Mesh(name);
            var mesh = source;
            if (Dressing.TryGetValue(name, out var d) && Finishes.Find(typeof(ProjectGame).Assembly, d.Finish) is { } maps)
                mesh = Finishes.Apply(new Mesh(source.Vertices.Select(v => v with { Color = v.Color * v.Color }).ToArray(), source.Indices)
                    { Material = new PbrMaterial(Vector4.One, d.Metal, d.Roughness) }, maps, d.Tile);
            return _dressed[name] = mesh;
        }

        private void Place(string name, Matrix4x4 pose)
        {
            var mesh = Dressed(name);
            if (!_props.TryGetValue(mesh, out var group))
                _props.Add(mesh, group = []);
            group.Add(new(pose, Vector4.One));
        }

        private void Submit(Scene scene, RenderPass passes = RenderPass.Both)
        {
            foreach (var (mesh, instances) in _props)
            {
                if (instances.Count == 0) continue;
                scene.Batches.Add(new(mesh, instances.ToArray()) { Passes = passes });
                instances.Clear();
            }
            if (_blocks.Count != 0) scene.Batches.Add(new(Geometry.Cube, _blocks.ToArray()) { Passes = passes });
            if (_lights.Count != 0) scene.Batches.Add(new(Lights, _lights.ToArray()) { Passes = passes });
            _blocks.Clear();
            _lights.Clear();
        }

        public Scene Draw(float aspect, float blend)
        {
            var g = _game;
            _view = Stance.Lerp(g._before, g.Now, blend);
            _tick = (float)g.TickAt(blend);
            _blend = blend;
            float bob = g._grounded ? Sin(_view.Stride * 2) * Min(_view.Speed / 6, 1) : 0;
            var eye = _view.Eye + Vector3.UnitY * (.024f * bob + .004f * Sin(Time * 2.7f));
            float fov = (63 + 5 * _view.Run - 16 * _view.Zoom) * PI / 180;
            var view = CreateLookAt(eye, eye + _view.Forward, Vector3.UnitY) * CreateRotationZ(_view.Tilt * .099f);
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
                Place("bollard", CreateTranslation(3.59f * side, 0, RailZ));
                Box(3.59f * side, 1.008f, RailZ, .435f, .118f, .435f, Glow, glow: true);
                Box(.51f * side, .016f, RailZ + 1.29f, 1.128f, .02f, .138f, Ivory, -side * .51f);
            }
            Fence(0, 11.43f, PI, 8);
            Fence(0, -13.59f, 0, 8);
            Box(0, .293f, RailZ, 7.54f, .58f, .305f, Black);
            for (int i = -11; i <= 11; i++)
                Box(i * .309f, .294f, RailZ, .167f, .57f, .33f, Gold, roll: -.52f);
            Box(0, .599f, RailZ, 7.61f, .046f, .374f, Glow, glow: true);
            foreach (var cargo in Cargo)
                Place("cargo", CreateScale(cargo.HalfSize) * CreateTranslation(cargo.Center));
            Place("helipad", CreateTranslation(Pad.X, 0, Pad.Z));
            for (int j = 0; j < 28; j++)
            {
                float a = j * Tau / 28;
                Box(1.91f * Sin(a), .047f, Pad.Z + 1.91f * Cos(a), .43f, .017f, .085f, Cyan, a, glow: true);
            }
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
            Place("bulkhead", CreateTranslation(x, 0, 0) * _local);
            Place("console", CreateTranslation(side * 2.16f, 1.566f, .805f) * _local);
            Box(side * 1.76f, 1.62f, 0, .369f, 3.36f, 1.67f, Ink);
            Box(side * 1.68f, 1.635f, .868f, .053f, 2.816f, .066f, Cyan, glow: true);
            Box(side * 2.16f, 1.675f, 1.012f, .28f, .022f, .009f, Cyan, glow: true);
            Box(side * 2.16f, 1.748f, 1.012f, .137f, .033f, .009f, Cyan, glow: true);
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
    }
}
