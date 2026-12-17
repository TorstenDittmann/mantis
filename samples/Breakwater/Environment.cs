using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private Quay? _quay;

    public override Scene Draw(bool is3D, float aspect, float yaw)
    {
        var scene = (_quay ??= new Quay()).Draw(is3D, aspect, yaw, Tick);
        DrawActors(scene, is3D, aspect, yaw);
        _quay.DrawGlows();
        return scene;
    }

    // All scenery comes from the collision map. The breach tile gets pavement
    // here, and its destructible barrier is drawn with the dynamic objects.
    private sealed class Quay
    {
        private const int Iron = 0x172436, Slate = 0x344364, Brass = 0xd99755;
        private const int Cream = 0xffe4aa, Copper = 0xa6583d, Ruby = 0xe34546;
        private const float Water = -.61f;
        private readonly Random _rng = new(4281);
        private readonly Scene _scene = new();
        private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
        private readonly List<Instance> _caps = [];
        private readonly Instance[] _roofs;
        private readonly List<Instance> _boxes = [];
        private readonly Instance[] _fixed = [new(Identity, Vector4.One)];
        private readonly Instance[] _structures;
        private readonly Surface _stone = new();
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
            Lighthouse();
            Docks();
            _base = _stone.Build();
            _structures = _boxes.ToArray();
            _roofs = _caps.ToArray();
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

            var glows = new Surface();
            foreach (var (x, z) in Lamps)
                glows.Halo(new(x, 1.32f, z), .99f, 0xff9428, .57f);
            glows.Halo(new(8, 3.04f, 0), 1.85f, 0x4afffd, .68f);
            _halos = glows.Build();
        }

        public Scene Draw(bool is3D, float aspect, float yaw, int tick)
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
            _scene.Add(_assets.Mesh("lantern-cap"), _roofs);
            float time = tick / 60f;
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
            {
                for (int i = 0; i < 12; i++)
                    Block(x + Rand(.35f), .675f + Rand(.036f), z + Rand(.34f),
                        .19f + Rand(.08f), .13f, .21f, i % 3 == 0 ? 0x39967a : 0x216257, Rand(.8f));
                Block(x + Rand(.27f), .79f, z + Rand(.32f), .089f, .075f, .091f, 0xa5e1a3);
                for (int i = 0; i < 4; i++)
                    Block(x + Rand(.38f), .57f, z + .5f, .097f, .4f + Rand(.18f), .075f, 0x1d6459);
            }
        }

        private void Warehouse(float x, float z, bool red)
        {
            int first = _boxes.Count;
            Block(x, .39f, z, 1.89f, .8f, 1.89f, 0x59516a);
            Block(x, .09f, z, 1.985f, .2f, 1.985f, Slate);
            Block(x, .71f, z, 1.98f, .13f, 1.98f, 0x322535);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(x + side * .87f, .38f, z, .125f, .65f, 1.98f, 0x352a38);
                // Sloped courses overlap. Their seams pick up the same directional light as the ridge.
                for (int i = 0; i < 5; i++)
                {
                    int tint = (red, i % 2) switch
                    {
                        (true, 0) => 0x984f54,
                        (true, _) => 0x8e4644,
                        (false, 0) => 0x385276,
                        _ => 0x3d5b7c
                    };
                    Block(x + side * (.1f + i * .2f), 1.17f - i * .097f, z, .25f, .085f, 2.02f, tint, 0, -side * .44f);
                }
                Block(x + side * .98f, .755f, z, .074f, .073f, 2.04f, 0x16263c);
                Block(x, .9f, z + side * .93f, .97f, .31f, .08f, 0x3f3040);
                for (int i = -1; i <= 1; i += 2)
                {
                    float wall = z + side * .959f;
                    Block(x + i * .57f, .45f, wall, .37f, .38f, .05f, Iron);
                    Block(x + i * .57f, .46f, wall + side * .03f, .28f, .287f, .05f, 0xffa94d);
                    Block(x + i * .57f, .46f, wall + side * .057f, .035f, .325f, .02f, Iron);
                    Block(x + i * .57f, .51f, wall + side * .059f, .31f, .03f, .022f, Iron);
                    Block(x + i * .57f, .26f, wall, .43f, .06f, .14f, 0x574654);
                    Block(x + side * .951f, .425f, z + .4f * i, .05f, .37f, .41f, Iron);
                    Block(x + side * .98f, .42f, z + .4f * i, .032f, .27f, .31f, 0xffad4a);
                }
                Block(x, .31f, z + side * .96f, .4f, .62f, .071f, 0x271d2a);
                Block(x, .61f, z + side * .96f, .5f, .062f, .15f, Brass);
                Block(x, .88f, z + side * .976f, .165f, .13f, .05f, Cream);
            }
            Block(x, 1.24f, z, .12f, .13f, 2.07f, red ? 0xcc7361 : 0x5c7896);
            Block(x - .38f, 1.18f, z - .46f, .27f, .53f, .29f, Slate);
            Block(x - .38f, 1.43f, z - .46f, .34f, .09f, .36f, 0x8d7e85);
            Block(x - .38f, 1.48f, z - .46f, .22f, .025f, .24f, Iron);
            // A lit dormer on one roof face acts as a landmark in the top-down view.
            Block(x + .49f, 1.02f, z + .27f, .38f, .14f, .41f, Iron, 0, -.44f);
            Block(x + .49f, 1.08f, z + .27f, .28f, .09f, .31f, 0xffaa45, 0, -.44f);
            Block(x + .49f, 1.125f, z + .27f, .28f, .012f, .042f, Iron, 0, -.44f);
            // Keep the roofline below a guard standing one cell behind it.
            var shrink = CreateScale(.97f, .79f, .97f, new Vector3(x, 0, z));
            for (int i = first; i < _boxes.Count; i++)
                _boxes[i] = _boxes[i] with { Model = _boxes[i].Model * shrink };
        }

        private void Lighthouse()
        {
            // Radius, color and height vary by section rather than scaling a single cone.
            void Course(float bottom, float top, float low, float high, int color) =>
                _stone.Course(8, 0, bottom, top, low, high, color);
            Course(.6f, .86f, .79f, .68f, Slate);
            for (int i = 0; i < 5; i++)
                Course(.86f + .316f * i, 1.176f + .316f * i, .62f - .041f * i, .579f - .041f * i,
                    i % 2 == 0 ? 0xe5dfcf : Ruby);
            Course(2.4f, 2.53f, .55f, .73f, 0x1c2e46);
            Course(2.53f, 2.585f, .74f, .74f, Brass);
            Course(2.58f, 2.98f, .36f, .36f, 0x8efeff);
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathF.Tau / 8;
                float dx = MathF.Cos(a), dz = MathF.Sin(a);
                Block(8 + dx * .36f, 2.78f, dz * .36f, .05f, .41f, .05f, Iron);
                Block(8 + dx * .68f, 2.7f, dz * .68f, .038f, .28f, .038f, Iron);
                Block(8 + dx * .63f, 2.84f, dz * .63f, .038f, .036f, .54f, Iron, -a);
            }
            Course(2.97f, 3.03f, .54f, .54f, 0x21374d);
            _caps.Add(new(CreateScale(.57f, .36f, .57f) * CreateTranslation(8, 3.03f, 0), _assets.Material("beacon-roof")));
            Block(8, 3.55f, 0, .047f, .56f, .047f, Iron);
            Block(8.2f, 3.71f, 0, .42f, .22f, .039f, 0xe82f45);
            Block(8, 1.04f, .587f, .28f, .47f, .095f, 0x343449);
            Block(8, 1.81f, .512f, .12f, .19f, .059f, Cream);
            Block(8.5f, 1.81f, 0, .059f, .19f, .12f, 0xffaa61);
        }

        private void Lamp(float x, float y, float z)
        {
            Block(x, y + .11f, z, .26f, .22f, .26f, Iron);
            Block(x, y + .47f, z, .39f, .08f, .39f, 0x4d3844);
            Block(x, y + .31f, z, .28f, .26f, .29f, 0xffdf74);
            Block(x, y + .31f, z, .14f, .16f, .30f, 0xffffde);
            _caps.Add(new(CreateScale(.24f, .164f, .24f) * CreateTranslation(x, y + .51f, z), _assets.Material("lamp-roof")));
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
                Block(x, .8f, z - .35f, .27f, 1.9f, .31f, 0x2e2b40);
                Block(x, 1.19f, z - .35f, .31f, .125f, .35f, Brass);
                Block(x - .52f * side, 1.8f, z - .35f, 2.17f, .16f, .22f, 0x9e5b42, 0, -.32f * side);
                Block(x - .46f * side, 1.51f, z - .35f, 1.34f, .11f, .13f, 0x784536, 0, -.81f * side);
                Block(x - 1.44f * side, 1.55f, z - .35f, .034f, 1.06f, .035f, Iron);
                Crate(x - 1.44f * side, .47f, z - .35f, .51f);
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
            bool across = z > 12;
            void Plank(float dx, float y, float dz, float w, float h, float d, int tint)
            {
                if (across) Block(x + dz, y, z + dx, d, h, w, tint);
                else Block(x + dx, y, z + dz, w, h, d, tint);
            }
            Plank(0, Water + .034f, 0, .95f, .028f, 1.84f, 0x0a2132);
            for (int i = -3; i <= 3; i++)
            {
                float width = .8f - .054f * i * i;
                Plank(0, -.435f, i * .266f, width, .31f, .274f, i == 0 ? Ruby : 0x812f36);
                Plank(0, -.24f, i * .266f, width + .013f, .087f, .27f, 0xe9b577);
                Plank(0, -.19f, i * .266f, width - .125f, .037f, .268f, 0x4e3040);
            }
            Plank(0, -.14f, -.37f, .55f, .055f, .17f, Copper);
            Plank(0, -.14f, .34f, .55f, .055f, .17f, Copper);
            Plank(0, .44f, 0, .056f, 1.29f, .056f, 0x563942);
            Plank(.18f * side, .98f, 0, .36f, .16f, .033f, Ruby);
            Plank(0, .055f, -.36f, .16f, .22f, .16f, 0xffab41);
            Plank(0, .18f, -.36f, .21f, .057f, .21f, Iron);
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
