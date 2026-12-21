using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private Quay? _quay;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var scene = (_quay ??= new Quay()).Draw(is3D, aspect, yaw, (float)TickAt(blend) / 60);
        DrawActors(scene, is3D, aspect, blend);
        _quay.DrawGlows();
        return scene;
    }

    // All scenery comes from the collision map. The breach tile gets pavement
    // here, and its destructible barrier is drawn with the dynamic objects.
    private sealed class Quay
    {
        private const int Iron = 0x172436, Slate = 0x344364, Brass = 0xd99755;
        private const float Water = -.61f;
        private readonly Random _rng = new(4281);
        private readonly Scene _scene = new();
        private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
        private readonly Dictionary<string, List<Instance>> _props = [];
        private readonly Batch[] _scenery;
        private readonly List<Instance> _boxes = [];
        private readonly Instance[] _fixed = [new(Identity, Vector4.One)];
        private readonly Instance[] _structures;
        private readonly Surface _stone = new(), _glows = new();
        private readonly Mesh _base, _sea, _sweep, _halos;

        private static readonly (int X, int Z)[] Lamps = [(6, 1), (10, 1), (14, 4), (5, 5), (8, 6), (3, 8), (11, 8), (8, 10)];

        public Quay()
        {
            _scene.Texture = _assets.Atlas;
            _scene.ClearColor = Rgb(0x071f36);
            Ocean();
            for (int z = 0; z < Height; z++)
                for (int x = 0; x < Width; x++)
                {
                    if (Sea(x, z)) continue;
                    Paving(x, z);
                    if (Map[z][x] == '#')
                        Structure(x, z);
                }
            Place("beacon", CreateTranslation(8, 0, 0));
            Docks();
            _base = _stone.Build();
            _structures = _boxes.ToArray();
            _scenery = _props.Select(p => new Batch(_assets.Mesh(p.Key), p.Value.ToArray())).ToArray();
            _props.Clear();
            _boxes.Clear();
            _boxes.TrimExcess();

            var ripples = new Surface();
            for (int i = 0; i < 940; i++)
            {
                float x = 8 + Rand(19), z = 6 + Rand(15);
                ripples.Tile(x, Water + .015f, z, .27f + Rand(.2f), .032f + Rand(.014f),
                    Rgb(i % 8 == 0 ? 0x87d9df : 0x34a8b8, .44f + Rand(.23f)));
            }
            _sea = ripples.Build();

            var beam = new Surface();
            beam.Quad(new(-.16f, 0, 0), new(.16f, 0, 0), new(2.5f, 0, -13), new(-2.5f, 0, -13),
                _assets.Material("searchlight"), Rgb(0x5effff, 0));
            beam.Quad(new(-.06f, .01f, 0), new(.06f, .01f, 0), new(.95f, .01f, -10), new(-.95f, .01f, -10),
                Rgb(0xe5ffff, .68f), Rgb(0x9affff, 0));
            _sweep = beam.Build();

            _glows.Halo(new(8, 3.04f, 0), 1.85f, 0x4afffd, .68f);
            _halos = _glows.Build();
        }

        public Scene Draw(bool is3D, float aspect, float yaw, float time)
        {
            var target = new Vector3(8, is3D ? .31f : 0, 6);
            float azimuth = .30f + yaw;
            var offset = is3D ? new Vector3(17 * MathF.Sin(azimuth), 20, 17 * MathF.Cos(azimuth)) : Vector3.UnitY * 20;
            float size = is3D ? Math.Max(14.95f, 19.3f / aspect) : Math.Max(15, 17.5f / aspect);
            _scene.ViewProjection = CreateLookAt(target + offset, target, is3D ? Vector3.UnitY : -Vector3.UnitZ)
                * CreateOrthographic(size * aspect, size, .1f, 65);

            _scene.Batches.Clear();
            _scene.Add(_base, _fixed);
            _scene.Add(Geometry.Cube, _structures);
            _scene.Batches.AddRange(_scenery);
            _scene.Add(_sea, CreateTranslation(.16f * MathF.Sin(time), 0, .035f * MathF.Cos(time)), Vector4.One);
            float angle = 1.28f * MathF.Cos(time * .57f);
            _scene.Add(_sweep, CreateRotationY(angle) * CreateTranslation(8, 2.75f, 0), Vector4.One);
            return _scene;
        }

        // Alpha-blend only after the opaque actors have written their depth.
        public void DrawGlows() => _scene.Add(_halos, _fixed);

        private float Rand(float r) => r * (2 * _rng.NextSingle() - 1);
        private static bool Sea(int x, int z) => x < 0 || x >= Width || z < 0 || z >= Height || Map[z][x] == '~';
        private static Vector4 Rgb(int rgb, float alpha = 1) =>
            new((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

        private void Block(float x, float y, float z, float w, float h, float d, int tint, float yaw = 0, float roll = 0)
        {
            var matrix = CreateScale(w, h, d) * CreateRotationZ(roll) * CreateRotationY(yaw) * CreateTranslation(x, y, z);
            _boxes.Add(new(matrix, Rgb(tint)));
        }

        private void Ocean()
        {
            // An irregular patchwork of facets. Keep the brightest water near the quay.
            var deep = _assets.Material("deep-water");
            var shallows = _assets.Material("shallows");
            for (int row = -16; row < 28; row++)
            {
                float left = row % 2 * .66f;
                for (int col = -11; col < 17; col++)
                {
                    float x = col * 2.1f + left, z = row * 1.16f;
                    float rim = Math.Clamp(1.35f - Vector2.Distance(new(x, z), new(8, 6)) / 14, 0, 1);
                    var color = Vector4.Lerp(deep, shallows, rim + Rand(.056f));
                    var end = Vector4.Lerp(color, Rgb(0x20788c), Rand(.082f));
                    _stone.Quad(new(x, Water, z), new(x + 2.11f, Water, z),
                        new(x + 2.11f - left, Water, z + 1.17f), new(x - left, Water, z + 1.17f), color, end);
                }
            }

            // Breaking foam, stone embankments, and the dark water beneath each ledge.
            for (int z = 0; z < Height; z++)
                for (int x = 0; x < Width; x++)
                {
                    if (Sea(x, z)) continue;
                    foreach (var (dx, dz) in Directions)
                    {
                        if (!Sea(x + dx, z + dz)) continue;
                        float cx = x + dx * .5f, cz = z + dz * .5f;
                        float turn = dx == 0 ? 0 : MathF.PI / 2;
                        Block(cx, -.31f, cz, 1, .55f, .16f, 0x274056, turn);
                        Block(cx, -.52f, cz, 1, .12f, .19f, 0x102b3d, turn);
                        Block(cx, -.11f, cz, .98f, .16f, .19f, 0x60738a, turn);
                        Block(cx + dx * .17f, Water + .016f, cz + dz * .17f, 1, .02f, .32f, 0x164352, turn);
                        for (int i = -1; i <= 1; i++)
                            Block(cx + dx * (.2f + Rand(.09f)) + dz * i * .31f, Water + .038f,
                                cz + dz * (.2f + Rand(.09f)) + dx * i * .31f, .22f + Rand(.09f), .02f, .037f, 0x4fabb3, turn);
                        if ((x + z) % 2 == 0)
                        {
                            Block(cx, -.13f, cz, .14f, .9f, .14f, 0x513c41);
                            Block(cx, .33f, cz, .165f, .056f, .165f, Brass);
                        }
                    }
                }
        }

        private void Paving(int x, int z)
        {
            bool timber = z >= 11 || z == 10 && x >= 11 || x is 1 or 15;
            Block(x, -.36f, z, 1, .63f, 1, Iron);
            if (timber)
            {
                for (int i = -2; i <= 2; i++)
                    Block(x + .2f * i, -.03f, z, .189f, .06f, .98f, _rng.Next(3) switch
                    {
                        0 => 0x895b51,
                        1 => 0x765253,
                        _ => 0x986959
                    });
                foreach (int side in new[] { -1, 1 })
                    Block(x + side * .38f, .005f, z + .39f, .043f, .01f, .043f, Brass);
                return;
            }

            // Tint cobbles with a pool of lamplight. Darken paving next to walls.
            _stone.Tile(x, -.013f, z, .987f, .987f, Rgb(0x293452));
            float light = 0;
            foreach (var (sx, sz) in Lamps)
                light = Math.Max(light, 1 - MathF.Sqrt((sx - x) * (sx - x) + (sz - z) * (sz - z)) / 2.1f);
            var color = Vector4.Lerp(_assets.Material("paving"), _assets.Material("lamp-pool"), light * .85f);
            float shadow = 0;
            foreach (var (dx, dz) in Directions)
                if (!Sea(x + dx, z + dz) && Map[z + dz][x + dx] == '#')
                    shadow += dx < 0 || dz < 0 ? .21f : .095f;
            color = Vector4.Lerp(color, Rgb(0x16213e), shadow);
            for (int row = 0; row < 3; row++)
            {
                float offset = row * .325f - .325f;
                float seam = Rand(.19f);
                Tile(x + (seam - .49f) / 2, .486f + seam);
                Tile(x + (seam + .49f) / 2, .486f - seam);

                void Tile(float center, float width)
                {
                    var tone = Vector4.Lerp(color, Rgb(0x252e4d), .095f + Rand(.11f));
                    _stone.Tile(center, 0, z + offset, width, .314f, tone);
                    if (_rng.Next(5) == 0)
                        _stone.Tile(center, .002f, z + offset - .123f, width * .57f, .026f, Vector4.Lerp(tone, Rgb(0xb6d1db), .24f));
                }
            }
            foreach (var (dx, dz) in Directions)
            {
                int nx = x + dx, nz = z + dz;
                if (Sea(nx, nz) || Map[nz][nx] != '#') continue;
                Block(x + .428f * dx, .003f, z + .428f * dz, dx == 0 ? .985f : .12f,
                    .005f, dz == 0 ? .985f : .12f, 0x26314c);
            }
            if (_rng.Next(3) == 0)
                _stone.Tile(x + Rand(.27f), .008f, z + Rand(.38f), .17f, .024f, Rgb(0x82a0a9));
        }

        private void Structure(int x, int z)
        {
            foreach (var (left, back) in new[] { (3, 2), (7, 3), (11, 3), (2, 5) })
            {
                if (x < left || x > left + 1 || z < back || z > back + 1) continue;
                if (x == left && z == back)
                    Warehouse(left + .5f, back + .5f, left is 3 or 11);
                return;
            }

            Block(x, .24f, z, .987f, .5f, .987f, 0x2b3349);
            for (int i = 0; i < 2; i++)
            {
                Block(x - .245f + i * .49f, .44f, z, .465f, .31f, .98f, i % 2 == 0 ? 0x414765 : 0x384461);
                Block(x - .245f + i * .49f, .193f, z, .465f, .123f, .997f, 0x50526a);
            }
            Block(x, .58f, z, .98f, .11f, .982f, 0x696888);
            Block(x, .642f, z, .83f, .03f, .83f, 0x3b4764);
            if (Array.IndexOf(Lamps, (x, z)) != -1)
                Lamp(x, .655f, z);
            else if ((x, z) is (3, 9) or (5, 10) or (13, 9) or (11, 1))
                Crate(x, .66f, z, .59f);
            else
                Place("planter", CreateRotationY(Rand(2)) * CreateTranslation(x, .68f, z));
        }

        private void Place(string id, Matrix4x4 pose, Vector4? tint = null)
        {
            if (!_props.TryGetValue(id, out var instances))
                _props.Add(id, instances = []);
            instances.Add(new(pose, tint ?? Vector4.One));
        }

        private void Warehouse(float x, float z, bool red)
        {
            // A guard standing behind the roof must remain visible.
            var pose = CreateScale(.933f, .79f, .933f) * CreateTranslation(x, 0, z);
            Place("warehouse", pose);
            Place("shingles", pose, Rgb(red ? 0xc6635c : 0x5086ac));
        }

        private void Lamp(float x, float y, float z)
        {
            Place("lantern", CreateTranslation(x, y, z));
            // The OBJ cap fits between the eaves and the brass ribs of the Sculta model.
            Place("lantern-cap", CreateScale(.279f, .17f, .279f) * CreateTranslation(x, y + .56f, z),
                _assets.Material("lamp-roof"));
            _glows.Halo(new(x, y + .335f, z), 1.12f, 0xff9428, .51f);
            _glows.Halo(new(x, y + .35f, z), .46f, 0xffe18c, .72f);
        }

        private void Crate(float x, float y, float z, float size)
        {
            Block(x, y + size / 2, z, size, size, size, 0x985830);
            foreach (var side in new[] { -1, 1 })
            {
                Block(x + size * .39f * side, y + size / 2, z, .06f, size + .035f, size + .035f, 0x493342);
                Block(x, y + size, z + size * .42f * side, size, .04f, .05f, Brass);
            }
            Block(x, y + size, z, size, .04f, .07f, Brass, .77f);
        }

        private void Docks()
        {
            Skiff(1.17f, 9.45f, -1);
            Skiff(15.64f, 8.68f, 1);
            Skiff(9.95f, 12.45f, -1);
            for (int i = 0; i < 3; i++)
                Block(9.11f + i * .8f, -.06f, 11.5f, .11f, .68f, .11f, 0x583739);

            // Detached docks in the margins frame the playable island.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 8 + 10.2f * side, z = 6 - side * 4;
                for (int i = -3; i <= 3; i++)
                {
                    Block(x + side * .6f, -.18f, z + i * .26f, 3.25f, .22f, .25f, i % 2 == 0 ? 0x493748 : 0x574354);
                    Block(x + i * .45f + .5f, -.46f, z + 1.1f, .073f, .017f, .56f, 0x154457);
                }
                foreach (int edge in new[] { -1, 1 })
                {
                    Block(x - .95f * side, -.21f, z + edge * .85f, .145f, .98f, .145f, 0x302836);
                    Block(x - .95f * side, .3f, z + edge * .85f, .17f, .045f, .17f, Brass);
                }
                Crate(x + side, -.05f, z + .46f, .66f);
                Crate(x + .42f, -.062f, z + .13f, .41f);
                Lamp(x - side * .65f, -.07f, z + .52f);
                Place("derrick", CreateRotationY(side > 0 ? MathF.PI : 0) * CreateTranslation(x, 0, z - .35f));
                Crate(x - 1.473f * side, .426f, z - .35f, .51f);
                for (int i = 0; i < 20; i++)
                    _stone.Tile(x - .62f * side + Rand(.27f), Water + .03f, z + 1.06f + i * .072f,
                        .33f + Rand(.21f), .032f, Rgb(0xff9433, .49f - i / 48f));
            }

            for (int i = 0; i < 24; i++)
            {
                float angle = MathF.Tau * i / 24 + Rand(.23f);
                float x = 8 + MathF.Sin(angle) * (12 + Rand(1.5f)), z = 6 + MathF.Cos(angle) * (10 + Rand(.9f));
                float size = .48f + Rand(.35f);
                _stone.Course(x, z, Water, Water + size, size * 1.4f, size * .61f, 0x1e3748, 6);
                _stone.Course(x + .34f, z + .5f, Water, Water + size / 2, size, size * .4f, Slate, 5);
            }
        }

        private void Skiff(float x, float z, int side)
        {
            float yaw = z > 12 ? MathF.PI / 2 : side == 1 ? 0 : MathF.PI;
            Place("skiff", CreateRotationY(yaw) * CreateTranslation(x, Water, z));
            for (int i = 0; i < 10; i++)
                _stone.Tile(x + Rand(.23f), Water + .04f, z + 1.08f + i * .1f, .28f + Rand(.21f), .05f, Rgb(0xff9a31, .44f - .041f * i));
        }

        // A few continuous surfaces supplement the instanced boxes. They use baked colors
        // so moonlight, lantern pools and the fading beam need no special shader.
        private sealed class Surface
        {
            private readonly List<Vertex> _vertices = [];
            private readonly List<uint> _indices = [];
            public Mesh Build()
            {
                var mesh = new Mesh(_vertices.ToArray(), _indices.ToArray());
                _vertices.Clear();
                _indices.Clear();
                _vertices.TrimExcess();
                _indices.TrimExcess();
                return mesh;
            }

            public void Tile(float x, float y, float z, float w, float d, Vector4 color) =>
                Quad(new(x - w / 2, y, z - d / 2), new(x + w / 2, y, z - d / 2),
                    new(x + w / 2, y, z + d / 2), new(x - w / 2, y, z + d / 2), color, color);

            public void Course(float x, float z, float bottom, float top, float low, float high, int color, int count = 12)
            {
                Vector3 Point(float r, float y, float angle) => new(x + r * MathF.Sin(angle), y, z + r * MathF.Cos(angle));
                for (int i = 0; i < count; i++)
                {
                    float a = i * MathF.Tau / count, b = (i + 1) * MathF.Tau / count;
                    float diffuse = .78f + .18f * MathF.Cos((a + b) / 2 + .9f);
                    var tint = Rgb(color) * new Vector4(diffuse, diffuse, diffuse, 1);
                    var p = Point(high, top, a);
                    var q = Point(high, top, b);
                    Quad(Point(low, bottom, a), Point(low, bottom, b), q, p, tint, tint);
                    Triangle(new(x, top, z), p, q, Rgb(color), Rgb(color));
                }
            }

            public void Halo(Vector3 center, float radius, int color, float strength)
            {
                Vector3 Point(float a) => center + radius * new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
                for (int i = 0; i < 12; i++)
                    Triangle(center, Point(i * MathF.Tau / 12), Point((i + 1) * MathF.Tau / 12),
                        Rgb(color, strength), Rgb(color, 0));
            }

            private void Triangle(Vector3 center, Vector3 a, Vector3 b, Vector4 start, Vector4 end)
            {
                uint n = (uint)_vertices.Count;
                _vertices.Add(new(center, default, start, default));
                _vertices.Add(new(a, default, end, default));
                _vertices.Add(new(b, default, end, default));
                _indices.AddRange([n, n + 1, n + 2]);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 start, Vector4 end)
            {
                uint n = (uint)_vertices.Count;
                _vertices.Add(new(a, default, start, default));
                _vertices.Add(new(b, default, start, default));
                _vertices.Add(new(c, default, end, default));
                _vertices.Add(new(d, default, end, default));
                _indices.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]);
            }
        }
    }
}
