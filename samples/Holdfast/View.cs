using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new(this)).Draw(this, aspect, blend);
}

/// <summary>The tower as it is seen. It reads the game and never changes it.</summary>
internal sealed class View
{
    private static readonly Vector3 Lime = new(.56f, .475f, .35f), Oak = new(.17f, .092f, .042f), Iron = new(.1f, .1f, .11f), Bronze = new(.36f, .24f, .11f);
    private static readonly PbrMaterial Rough = new(Vector4.One, 0, 1), Shiny = new(Vector4.One, 1, 1);

    private readonly Scene _scene = new()
    {
        Bloom = new Bloom(Threshold: 1.1f, Intensity: .32f), AmbientOcclusion = new AmbientOcclusion(.9f, 1.1f), Temporal = new TemporalAntialiasing(),
        SunShadows = new SunShadows { Cascades = 3, Distance = 60, Softness = .025f, CasterReach = 40, Resolution = 2048 },
        Grading = new ColorGrading(Temperature: .1f, Contrast: 1.08f, Saturation: 1.05f)
    };
    // Late in an autumn afternoon the sun comes in over the broken west wall.
    private readonly DaySky _sky = new(new DaySkySettings { Latitude = 44, DayOfYear = 280, North = .55f, Ground = new(.24f, .19f, .13f), Stars = 0 });
    private readonly List<Batch> _still = [];
    private readonly List<(Mesh Mesh, int[] Ids, Vector4[] Tones, DynamicInstances Items)> _pieces = [];
    private readonly Mesh _rope;
    private readonly DynamicInstances _ropes = new(8), _person = new(1);
    private readonly SkinPose _pose = Figure.Rig.CreatePose();
    private readonly Bone[] _bones = new Bone[Figure.Rig.Bones.Count];
    private readonly Effects _effects;
    private readonly Interface _interface = new();

    public View(ProjectGame game)
    {
        Still(Walls());
        Still(Mound());
        Still(Boulders());
        Still(Meadow());
        Still(Hills());
        Crumbs();
        var chips = Tower.Chips.Select(c => Finishes.Apply(Geometry.Hull(c, Rough with { BaseColor = new(Lime, 1) }), Surfaces.Stone, 1.1f)).ToArray();
        var tower = game.Tower;
        int chunk = 0;
        foreach (var group in tower.Pieces.Where(p => p.Look is not (Look.Chunk or Look.Wheel)).GroupBy(p => (p.Look, p.Look == Look.Brick ? 0 : p.Id)))
            Add(Model(group.First()), [.. group.Select(p => p.Id)], group.Key.Look);
        var (iron, boards) = Wheel();
        Add(iron, [tower.Wheel], Look.Wheel);
        Add(boards, [tower.Wheel], Look.Wheel);
        foreach (var group in tower.Falling.GroupBy(_ => chunk++ % chips.Length)) Add(chips[group.Key], [.. group], Look.Chunk);
        _rope = Finishes.Apply(Rope(), Surfaces.Stone, .25f);
        _effects = new(chips[1]);

        void Add(Mesh mesh, int[] ids, Look look) => _pieces.Add((mesh, ids, [.. ids.Select(id => Tone(id, look))], new(ids.Length)));
    }

    private static Vector4 Tone(int id, Look look)
    {
        if (look is not (Look.Brick or Look.Chunk)) return Vector4.One;
        float light = .8f + .4f * SeededNoise.At(id, 3), warm = SeededNoise.At(id, 4) - .5f;
        return new(light * (1 + .16f * warm), light, light * (1 - .16f * warm), 1);
    }

    private void Still(Mesh mesh) => _still.Add(new(mesh, [new(Identity, Vector4.One)]) { StaticTransforms = true });

    // Stone color with some variety. Low courses are damp.
    private static Vector4 Weather(int seed, float y)
    {
        float light = .78f + .42f * SeededNoise.At(seed, 5), warm = SeededNoise.At(seed, 6) - .5f, damp = Easing.Smooth(Math.Clamp(1.2f - y / 3, 0, 1));
        var tone = Lime * light * new Vector3(1 + .14f * warm, 1, 1 - .2f * warm);
        return new(Vector3.Lerp(tone, tone * new Vector3(.62f, .66f, .6f), damp * .7f), 1);
    }

    private Mesh Walls()
    {
        Shape shape = new(), core = new();
        // Where a stone ends and the next one of its course goes on.
        var ends = Masonry.Walls.Select(s => End(s, 1)).ToHashSet();
        var starts = Masonry.Walls.Select(s => End(s, -1)).ToHashSet();
        foreach (var s in Masonry.Walls)
        {
            shape.Block(s.Center, s.Size - new Vector3(.01f), .024f, .035f, Weather(s.Seed, s.Center.Y), s.Seed);
            // A dark core set back from the faces, which reaches into the stones below and before it. No light falls through the joints.
            const float inset = .045f;
            var along = Along(s);
            float before = ends.Contains(End(s, -1)) ? -inset : inset, after = starts.Contains(End(s, 1)) ? 0 : inset;
            var size = s.Size - along * (before + after) - (Vector3.One - along - Vector3.UnitY) * (2 * inset);
            core.Box(s.Center + along * ((before - after) / 2) - Vector3.UnitY * inset, size, new(Lime * .5f, 1));
        }
        Still(core.Mesh(Rough));
        return shape.Mesh(Rough, Surfaces.Stone, 1.9f);
    }

    private static Vector3 Along(Stone s) => s.Size.Z == Masonry.Thick ? Vector3.UnitX : Vector3.UnitZ;

    private static (int, int, int) End(Stone s, int side)
    {
        // Walls are named by the side they stand on, because the stones of one are not quite in line.
        var along = Along(s);
        float at = Vector3.Dot(s.Center + s.Size * (.5f * side), along), plane = Vector3.Dot(s.Center, Vector3.One - along - Vector3.UnitY);
        return ((int)Round(at * 100), (int)Round(s.Center.Y * 4), (along.X > 0 ? 1 : 2) * Math.Sign(plane));
    }

    private static Mesh Boulders()
    {
        var shape = new Shape();
        foreach (var s in Masonry.Boulders) shape.Block(s.Center, s.Size * 1.02f, .035f, .09f, Weather(s.Seed, 2), s.Seed, s.Turn);
        return shape.Mesh(Rough, Surfaces.Stone, 1.5f);
    }

    private static Mesh Mound()
    {
        var (points, corners) = Masonry.MoundMesh();
        var normals = new Vector3[points.Length];
        for (int i = 0; i < corners.Length; i += 3)
        {
            var n = Vector3.Cross(points[corners[i + 1]] - points[corners[i]], points[corners[i + 2]] - points[corners[i]]);
            for (int k = 0; k < 3; k++) normals[corners[i + k]] += n;
        }
        var vertices = points.Select((p, i) => new Vertex(p, Vector3.Normalize(normals[i]), new(Dust(p), 1), default)).ToArray();
        return Finishes.Apply(new([.. vertices], [.. corners.Select(c => (uint)c)]) { Material = Rough }, Surfaces.Rubble, 1.7f);
    }

    private static Vector3 Dust(Vector3 p)
    {
        float patch = SeededNoise.Fractal(new Vector2(p.X, p.Z) * .5f, 3, 81);
        return Vector3.Lerp(new(.58f, .49f, .36f), new(.4f, .32f, .22f), patch);
    }

    private static Vertex Turf(float x, float z, float sink = 0)
    {
        float r = Sqrt(x * x + z * z), tone = SeededNoise.Fractal(new Vector2(x, z) * .16f, 3, 93), e = .02f * r + .1f;
        var color = Vector3.Lerp(new(.2f, .185f, .05f), new(.07f, .115f, .022f), tone);
        color = Vector3.Lerp(new(.3f, .25f, .175f), color, Easing.Smooth(Math.Clamp((r - 8 + 5 * tone) / 8, 0, 1)));
        float dx = Masonry.Ground(x - e, z) - Masonry.Ground(x + e, z), dz = Masonry.Ground(x, z - e) - Masonry.Ground(x, z + e);
        return new(new(x, Masonry.Ground(x, z) - sink, z), Vector3.Normalize(new(dx / (2 * e), 1, dz / (2 * e))), new(color, 1), default);
    }

    private static Mesh Meadow()
    {
        var (points, corners) = Masonry.MeadowMesh();
        return Finishes.Apply(new([.. points.Select(p => Turf(p.X, p.Z))], [.. corners.Select(c => (uint)c)]) { Material = Rough }, Surfaces.Earth, 3.4f);
    }

    // They begin a little under the edge of the meadow.
    private static Mesh Hills()
    {
        ReadOnlySpan<float> rings = [42, 54, 70, 90, 115, 145, 180, 220, 270, 330];
        const int sides = 180;
        var vertices = new Vertex[rings.Length * (sides + 1)];
        List<uint> indices = [];
        for (int ring = 0; ring < rings.Length; ring++)
            for (int side = 0; side <= sides; side++)
            {
                var (s, c) = SinCos(Tau * (side % sides) / sides);
                vertices[ring * (sides + 1) + side] = Turf(c * rings[ring], s * rings[ring], ring == 0 ? 1.5f : ring < 3 ? .25f : 0);
                if (ring + 1 == rings.Length || side == sides) continue;
                uint a = (uint)(ring * (sides + 1) + side), d = a + sides + 1;
                indices.AddRange([a, a + 1, d + 1, a, d + 1, d]);
            }
        return Finishes.Apply(new(vertices, [.. indices]) { Material = Rough }, Surfaces.Earth, 3.4f);
    }

    // Small broken stone all over the mound, and dry grass outside. None of it stops anybody.
    private void Crumbs()
    {
        var random = new SeededRandom(1212);
        var lists = new List<Instance>[3];
        for (int i = 0; i < 3; i++) lists[i] = [];
        for (int i = 0; i < 2600; i++)
        {
            float x = random.Range(-4.6f, 9), z = random.Range(-4.6f, 10.5f), size = .035f + .15f * Pow(random.Value(), 3), light = random.Range(.7f, 1.25f), warm = random.Range(-.1f, .1f);
            var turn = CreateFromYawPitchRoll(random.Range(0, 6), random.Range(0, 6), random.Range(0, 6));
            lists[i % 3].Add(new(CreateScale(size) * turn * CreateTranslation(x, Masonry.Mound(x, z) + size * .25f, z), new(light * (1 + warm), light, light * (1 - warm), 1)));
        }
        for (int i = 0; i < 3; i++)
        {
            var shape = new Shape();
            shape.Block(default, new(1.5f, .8f, 1), .12f, .3f, new(i == 2 ? new Vector3(.38f, .15f, .07f) : Lime, 1), 40 + i);
            _still.Add(new(shape.Mesh(Rough, Surfaces.Stone, 5), [.. lists[i]]) { StaticTransforms = true });
        }
        var grass = new List<Instance>();
        for (int i = 0; i < 26000; i++)
        {
            float a = random.Range(0, Tau), r = 7 + 36 * Pow(random.Value(), 1.5f), x = Cos(a) * r, z = Sin(a) * r;
            if (Abs(x) < 6 && Abs(z) < 6 || SeededNoise.Fractal(new Vector2(x, z) * .3f, 3, 95) < .34f + (r < 12 ? .06f : 0) || Masonry.Mound(x, z) > .12f && x < 10 && z < 11) continue;
            float size = random.Range(.5f, 1.15f), tone = random.Range(.7f, 1.2f), y = Masonry.Ground(x, z) - .03f;
            grass.Add(new(CreateScale(size) * CreateRotationY(random.Range(0, 6)) * CreateTranslation(x, y, z), new(tone * random.Range(.95f, 1.3f), tone, tone * .8f, 1)));
        }
        _still.Add(new(Tuft(), [.. grass]) { StaticTransforms = true, Passes = RenderPass.Color });
    }

    private static Mesh Tuft()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 0; i < 11; i++)
        {
            float a = i * 2.4f, reach = .08f + .14f * SeededNoise.At(i, 1, 95), height = .3f + .34f * SeededNoise.At(i, 2, 95);
            var (s, c) = SinCos(a);
            Vector3 root = new Vector3(c, 0, s) * reach * .8f, across = new Vector3(-s, 0, c) * .013f, bend = new Vector3(c, 0, s) * (reach * 1.5f);
            uint at = (uint)vertices.Count;
            void Add(Vector3 p, float tone) => vertices.Add(new(p, Vector3.Normalize(new(p.X * .7f, 1, p.Z * .7f)), new(.33f * tone, .32f * tone, .09f * tone, 1), default));
            Add(root - across, .5f);
            Add(root + across, .5f);
            Add(root + bend * .4f + Vector3.UnitY * height * .62f - across * .7f, .95f);
            Add(root + bend * .4f + Vector3.UnitY * height * .62f + across * .7f, .95f);
            Add(root + bend + Vector3.UnitY * height, 1.35f);
            indices.AddRange([at, at + 2, at + 1, at + 1, at + 2, at + 3, at + 2, at + 4, at + 3]);
        }
        return new([.. vertices], [.. indices]) { Material = Rough with { Translucency = new(.5f, .45f, .2f) }, Maps = new(new TextureMap(Atlas.White), DoubleSided: true), Uv1 = new Vector2[vertices.Count] };
    }

    private static Mesh Rope()
    {
        var shape = new Shape();
        shape.Lathe(new(0, 0, -.5f), Vector3.UnitZ, 8, _ => new(.33f, .24f, .13f, 1), 1, (.032f, 0), (.032f, 1));
        return shape.Mesh(Rough);
    }

    private static Mesh Model(Piece piece)
    {
        var size = piece.Size;
        var shape = new Shape();
        var stone = new Vector4(Lime * 1.05f, 1);
        Vector4 Wood(int seed, float light = 1) => new(Oak * (light * (.72f + .6f * SeededNoise.At(seed, 9))), 1);
        switch (piece.Look)
        {
            case Look.Slab:
                shape.Block(default, size, .03f, .09f, stone, 3);
                shape.Block(new(-2, .26f, .38f), new(.44f, .32f, .6f), .03f, .06f, stone * .9f, 5);
                shape.Block(new(-1.62f, .23f, .5f), new(.32f, .24f, .4f), .03f, .06f, stone * .8f, 6);
                return shape.Mesh(Rough, Surfaces.Stone, 1.6f);
            case Look.Pier:
                for (int i = 0; i < 7; i++) shape.Block(new(0, size.Y * ((i + .5f) / 7 - .5f), 0), new(size.X, size.Y / 7 - .01f, size.Z), .03f, .07f, Weather(70 + i, 3), 70 + i);
                return shape.Mesh(Rough, Surfaces.Stone, 1.6f);
            case Look.Floor:
            {
                // Boards across heavy joists. Their ends broke off where the floor did.
                int boards = (int)Round(size.Z / .24f);
                float wide = size.Z / boards, board = .06f;
                for (int i = 0; i < boards; i++)
                {
                    float shift = .16f * (SeededNoise.At(i, piece.Id, 1) - .5f), cut = .12f * SeededNoise.At(i, piece.Id, 2);
                    shape.Block(new(shift, size.Y / 2 - board / 2, -size.Z / 2 + (i + .5f) * wide), new(size.X + .1f - cut, board, wide - .012f), .008f, .012f, Wood(i + piece.Id * 40, 1.35f), i);
                }
                int joists = Math.Max(2, (int)Round(size.X / .75f));
                for (int i = 0; i < joists; i++)
                    shape.Block(new(size.X * ((i + .5f) / joists - .5f), -board / 2, 0), new(.15f, size.Y - board, size.Z + .16f * SeededNoise.At(i, piece.Id, 3)), .012f, .02f, Wood(i + 900), i + 50);
                return shape.Mesh(Rough, Surfaces.Wood, .9f);
            }
            case Look.Beam:
                shape.Block(default, size, .02f, .03f, Wood(piece.Id, .85f), piece.Id);
                if (size.Z > 5)
                    // An iron strap where the axle lies.
                    shape.Box(new(0, 0, .8f), new(size.X + .03f, size.Y + .03f, .12f), new(Iron, 1));
                return shape.Mesh(Rough, Surfaces.Wood, .9f);
            case Look.Step:
                for (int i = 0; i < 12; i++)
                {
                    var at = new Vector3(0, (i - 5.5f) * size.Y, (i - 5.5f) * size.Z);
                    shape.Block(at + new Vector3(0, -.03f, -.015f), new(size.X, .06f, size.Z + .03f), .01f, .015f, Wood(i + 300, 1.4f), i + 300);
                    shape.Block(at + new Vector3(0, -.14f, size.Z / 2 - .02f), new(size.X - .1f, .17f, .035f), .006f, .01f, Wood(i + 320, .9f), i + 320);
                }
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                    shape.Block(new(side * (size.X / 2 - .05f), -.24f, 0), new(.09f, .3f, 12.2f * Sqrt(size.Y * size.Y + size.Z * size.Z)), .012f, .02f, Wood(side + 340, .8f), side + 342, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Atan2(size.Y, size.Z)));
                return shape.Mesh(Rough, Surfaces.Wood, .9f);
            case Look.Loose:
            {
                int seed = 600;
                foreach (var (center, box) in Tower.LoosePart)
                {
                    int rows = Math.Max(1, (int)Round(box.Y / .48f));
                    bool ledge = box.Z > 1;
                    shape.Block(center, box - new Vector3(.12f), .01f, 0, new(Lime * .5f, 1), 1);
                    for (int r = 0; r < rows; r++)
                    {
                        int count = (int)Round(box.X / (ledge ? 1.3f : .95f));
                        float wide = box.X / count, high = box.Y / rows, shift = r % 2 == 1 ? wide / 2 : 0;
                        for (int i = 0; i < count + (shift > 0 ? 1 : 0); i++)
                        {
                            float a = Max(0, i * wide - shift), b = Min(box.X, (i + 1) * wide - shift);
                            shape.Block(center + new Vector3((a + b - box.X) / 2, (r + .5f) * high - box.Y / 2, 0), new(b - a - .012f, high - .006f, box.Z), .024f, ledge ? .02f : .03f, (Weather(seed++, 9) * (ledge ? 1.15f : 1)) with { W = 1 }, seed);
                        }
                    }
                }
                return shape.Mesh(Rough, Surfaces.Stone, 1.9f);
            }
            case Look.Bell:
                shape.Lathe(default, Vector3.UnitY, 48, p => new(Bronze * (p is 2 or 3 or 8 ? 1.25f : 1), 1), 1, (.6f, -.5f), (.655f, -.56f), (.68f, -.55f), (.665f, -.48f), (.58f, -.36f), (.5f, -.16f), (.44f, .08f), (.41f, .3f), (.405f, .33f), (.38f, .43f), (.28f, .54f), (.12f, .6f), (0, .62f));
                shape.Lathe(default, Vector3.UnitY, 32, _ => new(Bronze * .35f, 1), 1, (0, .5f), (.3f, .42f), (.38f, .1f), (.6f, -.5f));
                shape.Limb(new(0, .45f, 0), new(0, -.45f, 0), .025f, .035f, new(Iron, 1));
                shape.Limb(new(0, -.5f, 0), new(0, -.54f, 0), .1f, .1f, new(Iron, 1));
                shape.Block(new(0, .82f, 0), new(.16f, .46f, .16f), .02f, 0, new(Iron, 1), 1);
                return shape.Mesh(Shiny, Surfaces.Metal, 1.2f);
            default:
                shape.Block(default, new(.23f, .13f, .16f), .012f, .02f, new(.4f, .14f, .065f, 1), 8);
                return shape.Mesh(Rough, Surfaces.Stone, .8f);
        }
    }

    private static (Mesh Iron, Mesh Boards) Wheel()
    {
        const float r = Tower.WheelRadius, h = Tower.WheelThick / 2;
        var iron = new Shape();
        var wood = new Shape();
        iron.Lathe(default, Vector3.UnitY, 84, _ => new(Bronze * .8f, 1), 1, (r - .34f, -h), (r, -h), (r, -h + .001f), (r, h - .02f), (r - .02f, h), (r - .32f, h), (r - .34f, h - .02f), (r - .34f, h - .05f));
        for (int i = 0; i < 28; i++)
        {
            float a = Tau * i / 28;
            var radial = new Vector3(Cos(a), 0, Sin(a));
            iron.Block(radial * (r + .08f), new(.26f, h * 2 - .02f, .3f), .03f, .02f, new(Bronze * .9f, 1), i, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -a));
            iron.Lathe(radial * (r - .17f) + Vector3.UnitY * h, Vector3.UnitY, 10, p => new(p < 2 ? Iron : Bronze * 1.3f, 1), 1, (.055f, -.01f), (.055f, .003f), (.04f, .005f), (.038f, .02f), (0, .022f));
        }
        for (int i = 0; i < 8; i++)
        {
            float a = Tau * i / 8;
            iron.Block(new Vector3(Cos(a), 0, Sin(a)) * (r / 2), new(r - .3f, h * 2 - .012f, .2f), .02f, .01f, new(Bronze * .75f, 1), 40 + i, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -a));
        }
        iron.Lathe(default, Vector3.UnitY, 40, _ => new(Bronze, 1), 1, (0, -h - .3f), (.16f, -h - .3f), (.16f, -h), (.5f, -h), (.52f, h - .02f), (.5f, h), (.3f, h + .004f), (0, h + .004f));
        iron.Lathe(Vector3.UnitY * h, Vector3.UnitY, 12, p => new(p == 2 ? Bronze * 1.3f : Iron, 1), 1, (.24f, 0), (.235f, .022f), (.19f, .032f), (.14f, .032f), (.14f, .052f), (0, .052f));
        // Boards fill the gaps between the spokes.
        float inner = r - .33f, wide = .27f;
        int boards = (int)(2 * inner / wide);
        for (int i = 0; i < boards; i++)
        {
            float x = (i - (boards - 1) / 2f) * wide, half = Sqrt(Max(.01f, inner * inner - (Abs(x) + wide / 2) * (Abs(x) + wide / 2)));
            wood.Block(new(x, h - .045f, 0), new(wide - .012f, .07f, half * 2), .008f, .01f, new(Oak * (1 + .7f * SeededNoise.At(i, 77)), 1), 80 + i);
        }
        return (iron.Mesh(Shiny, Surfaces.Metal, 1.2f), wood.Mesh(Rough, Surfaces.Wood, .9f));
    }

    public Scene Draw(ProjectGame game, float aspect, float blend)
    {
        float seconds = Max(0, game.Tick - 1 + blend) / 60f;
        var tower = game.Tower;
        var camera = game.Shaking.Apply(game.Camera.PoseAt(blend), blend);
        var placement = game.Figure.PlacementAt(blend);
        // Ease out to a wider angle between the tower walls. Measure from the interpolated
        // body so a moving camera cannot pass through the pack between ticks.
        float distance = Vector3.Distance(camera.Eye, placement.Translation + Vector3.UnitY * 1.2f);
        float near = Easing.Smooth(Math.Clamp((3.6f - distance) / 2.5f, 0, 1));
        camera = camera with { FieldOfView = camera.FieldOfView + .24f * near };
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 700);
        _scene.CameraShot = game.Camera.Shot;
        _scene.Atmosphere ??= new Atmosphere { Density = .017f, Height = 0, Falloff = .05f, Distance = 70, Anisotropy = .68f, SunIntensity = 1.1f, Ambient = new(.035f, .04f, .05f), HalfResolution = true };
        _scene.Batches.Clear();
        var sky = _sky.At(15.9, new SkyWeather(.3f, .35f));
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 7, 0), sky.LightDirection, 34), new(camera.Eye, seconds), new(Vector3.UnitY, 1), default, default);
        sky.Apply(_scene, .1f);
        _scene.Batches.AddRange(_still);
        foreach (var (mesh, ids, tones, items) in _pieces)
        {
            for (int i = 0; i < ids.Length; i++) items[i] = new(tower.World[ids[i]].Enabled ? Frame(game.Pose(ids[i], blend)) : Parked, tones[i]);
            _scene.Batches.Add(items.Bind(mesh));
        }
        Ropes(game, blend);

        var figure = game.Figure;
        for (int i = 0; i < _bones.Length; i++) _bones[i] = Bone.Lerp(figure.Before[i], figure.Now[i], blend);
        _pose.SetLocal(_bones);
        // When the camera backs against the body its shadow stays on the stone.
        _person[0] = new(placement, Vector4.One);
        var person = _person.Bind(_pose.Mesh);
        _scene.Batches.Add(distance > .9f ? person : person with { Passes = RenderPass.Shadow });
        _effects.Draw(_scene, game, seconds);
        _scene.SortTransparent(camera.Eye);
        _interface.Draw(_scene, game, aspect);
        return _scene;
    }

    // What is not in play waits under the ground.
    private static readonly Matrix4x4 Parked = CreateScale(.01f) * CreateTranslation(0, -60, 0);

    private static Matrix4x4 Frame(JointPose pose) => CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position);

    private void Ropes(ProjectGame game, float blend)
    {
        var world = game.Tower.World;
        int at = 0;
        foreach (int id in (int[])[.. game.Tower.Ropes, .. game.Tower.StairRopes])
        {
            var rope = world.Joint(id);
            Vector3 a = rope.AnchorA, b = rope.AnchorB;
            // A torn rope hangs from its beam.
            if (rope.Broken) b = a - new Vector3(0, 1.1f + .3f * (id % 3), 0) + .07f * new Vector3(Sin(game.Tick * .03f + id), 0, Cos(game.Tick * .023f + id));
            var along = b - a;
            var ahead = Vector3.Normalize(along);
            var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, ahead));
            var up = Vector3.Cross(ahead, side);
            var m = (a + b) / 2;
            _ropes[at++] = new(new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, along.X, along.Y, along.Z, 0, m.X, m.Y, m.Z, 1), Vector4.One);
        }
        while (at < 8) _ropes[at++] = new(Parked, Vector4.One);
        _scene.Batches.Add(_ropes.Bind(_rope));
    }
}
