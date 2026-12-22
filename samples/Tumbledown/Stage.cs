using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private Stage? _stage;
    public override Scene Draw(bool is3D, float aspect, float yaw) => Draw(is3D, aspect, yaw, 1);
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_stage ??= new()).Draw(this, aspect, blend);
}

/// <summary>The gorge as it is seen. It reads the game and never changes it.</summary>
internal sealed class Stage
{
    private const int Dots = 16, Echo = 48;
    private readonly Scene _scene = new()
    {
        HdrExposure = -.75f, Bloom = new(1.15f, .4f, .72f, .5f), Grading = new(Temperature: .16f, Contrast: 1.1f, Saturation: 1.05f),
        AmbientOcclusion = new(.7f, 1.3f), SunShadows = new() { Cascades = 3, Distance = 95, Softness = .05f, CasterReach = 70, Resolution = 2048 }
    };
    private readonly StaticGeometry _still, _abutments;
    private readonly Batch _dome, _turf, _water;
    private readonly Dictionary<(Look, Vector3), Mesh> _meshes = [];
    private readonly Func<Look, Vector3, Mesh> _build;
    private readonly List<(Mesh Mesh, int[] Ids, Vector4[] Tones, DynamicInstances Items)> _pieces = [];
    private readonly Mesh _barrel, _carriage, _ball, _dot, _keg, _rope, _pole, _cloth, _echo;
    private readonly DynamicInstances _gun = new(1), _mount = new(1), _sky = new(1), _dots = new(Dots);
    private int _level = -1;
    private readonly Effects _effects;
    private readonly Interface _interface = new();
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(new(0, 5, 0), Sky.Sun, 80);

    private static readonly PbrMaterial Rough = new(Vector4.One, 0, .9f);
    private static readonly Vector3 Limestone = new(.5f, .445f, .365f);

    public Stage()
    {
        var assembly = typeof(ProjectGame).Assembly;
        var assets = Assets.Load(assembly);
        SurfaceMaps? ashlar = Finishes.Find(assembly, "ashlar"), ground = Finishes.Find(assembly, "ground"), bronze = Finishes.Find(assembly, "bronze");
        Mesh Stone(Mesh mesh, float tile = 1.7f) => Finishes.Apply(mesh, ashlar, tile);
        Mesh Model(string name, float metal, float roughness, SurfaceMaps? finish = null, float tile = 1)
        {
            var source = assets.Mesh(name);
            return Finishes.Apply(new Mesh(source.Vertices, source.Indices) { Material = new(Vector4.One, metal, roughness) }, finish, tile);
        }

        // Every stone is drawn a little smaller than its collider, which leaves a joint without a visible gap.
        const float joint = .012f;
        Mesh Block(float x, float y, float z) => Stone(Masonry.Box(new Vector3(x, y, z) - new Vector3(joint), .045f, Limestone, Rough));
        Mesh wedge = Stone(Masonry.Wedge(.045f, Limestone, Rough)), belfry = Model("belfry", 0, .8f, ashlar, 1.4f), nave = Model("nave", 0, .8f, ashlar, 1.6f);
        var slate = new PbrMaterial(Vector4.One, .1f, .55f);
        PbrMaterial iron = new(Vector4.One, .75f, .48f), wood = new(Vector4.One, 0, .8f);
        Vector3 tile = new(.1f, .125f, .155f), oakTone = new(.12f, .062f, .028f), strap = new(.07f, .07f, .075f);
        Vector3[] spire = [new(-1.08f, 0, -1.08f), new(1.08f, 0, -1.08f), new(1.08f, 0, 1.08f), new(-1.08f, 0, 1.08f), new(0, 2.5f, 0), new(0, -.02f, 0)];
        _build = (look, size) => look switch
        {
            Look.Wedge or Look.Keystone => wedge,
            Look.Belfry => belfry,
            Look.Nave => nave,
            Look.Spire => Stone(Masonry.Facets(spire, [0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4, 0, 1, 5, 1, 2, 5, 2, 3, 5, 3, 0, 5], new(0, .6f, 0), tile, slate), 1.2f),
            Look.Plinth => Stone(Masonry.Wall(size, .05f, Limestone * .8f, Rough), 2.1f),
            Look.Oak => Masonry.Box(size, .06f, oakTone, wood),
            Look.Bridge => Planks(size),
            Look.Scale => Masonry.Boxes(wood, (default, size, oakTone), (new(-size.X / 2 + .15f, .5f, 0), new(.24f, .6f, 1.8f), strap), (new(-size.X / 2 + 2.1f, .5f, 0), new(.24f, .6f, 1.8f), strap),
                (new(size.X / 2 - 1.2f, 0, 0), new(1.6f, .46f, 1.86f), strap)),
            // Amber marks what is worth shooting at.
            Look.Block => Masonry.Boxes(wood, (default, size, new(.85f, .3f, .03f)), (default, new(1.05f, .16f, 1.05f), strap), (default, new(.16f, 1.05f, 1.05f), strap)),
            Look.Weight => Masonry.Boxes(iron, (default, size, new(.1f, .1f, .11f)), (new(0, size.Y / 2 + .08f, 0), new(.5f, .16f, .5f), new(.2f, .2f, .21f))),
            Look.Iron => Masonry.Ball(size.X / 2, 16, iron with { BaseColor = new(.1f, .1f, .11f, 1) }),
            Look.Boulder => Masonry.Ball(size.X / 2, 7, Rough with { BaseColor = new(Limestone * .8f, 1) }, p => .97f + .09f * Noise.At(p.X * 2 + 9, p.Y * 2 + p.Z * 3 + 20, 4), flat: true),
            Look.Link => Masonry.Ball(size.X / 2, 6, wood with { BaseColor = new(.22f, .15f, .075f, 1) }),
            Look.Roof => Gable(size, slate, tile),
            _ => Block(size.X, size.Y, size.Z)
        };

        Mesh Planks(Vector3 size)
        {
            var parts = new List<(Vector3, Vector3, Vector3)>();
            for (int i = 0; i < 6; i++)
                parts.Add((new((i - 2.5f) * size.X / 6, 0, 0), new(size.X / 6 - .03f, size.Y, size.Z), oakTone * (.8f + .4f * Noise.Hash(i, 2, 55))));
            for (int i = 0; i < 3; i++) parts.Add((new(0, (i - 1) * size.Y * .36f, 0), new(size.X + .06f, .32f, size.Z + .1f), strap));
            return Masonry.Boxes(wood, parts.ToArray());
        }

        Mesh Gable(Vector3 size, PbrMaterial material, Vector3 color)
        {
            float x = size.X / 2, z = size.Z / 2, y = -size.Y / 2;
            Vector3[] points = [new(-x, y, -z), new(x, y, -z), new(x, y, z), new(-x, y, z), new(-x * .82f, y + 1.25f, 0), new(x * .82f, y + 1.25f, 0)];
            return Stone(Masonry.Facets(points, [0, 1, 5, 0, 5, 4, 3, 2, 5, 3, 5, 4, 0, 3, 4, 1, 2, 5, 0, 1, 2, 0, 2, 3], new(0, y + .4f, 0), color, material), 1.2f);
        }

        _rope = Masonry.Box(new(.09f, .09f, 1), .02f, new(.25f, .17f, .085f), Rough);
        _pole = Masonry.Box(new(.09f, 1, .09f), .02f, new(.3f, .2f, .11f), wood);
        _cloth = Masonry.Cloth(1.7f, 1, new(Vector4.One, 0, .85f));
        _keg = Model("keg", 0, .7f);
        _barrel = Model("barrel", .85f, .36f, bronze, .9f);
        _carriage = Model("carriage", 0, .75f, bronze, 1.1f);
        _ball = Masonry.Ball(.45f, 14, new(Vector4.One, .55f, .5f));
        _dot = Masonry.Ball(1, 6, new(new(0, 0, 0, 1), 0, 1, new(3.4f, 2.1f, .8f)));
        _echo = Masonry.Ball(1, 6, new(new(0, 0, 0, 1), 0, 1, new(.8f, .95f, 1.15f)));
        var chip = Masonry.Ball(.6f, 3, Rough, p => .75f + .5f * Noise.At(p.X * 3 + 9, p.Y * 3 + p.Z * 5 + 20, 4), flat: true);
        _effects = new(new(chip.Vertices.Select(v => v with { Color = new(Limestone * 1.1f, 1) }).ToArray(), chip.Indices) { Material = Rough });

        _dome = _sky.Bind(Sky.Dome(), RenderPass.Color);
        var (turf, rock) = Landscape.Build(Rough with { Roughness = .96f }, Rough);
        _turf = new(Finishes.Apply(turf, ground, 3.4f), [new(Identity, Vector4.One)]) { Id = "turf", StaticTransforms = true };
        _water = new(Landscape.Water(new(new(.035f, .05f, .045f, 1), 0, .09f, NormalScale: .2f)), [new(Identity, Vector4.One)]) { Passes = RenderPass.Color, StaticTransforms = true };

        List<Batch> still = [], abutments = [];
        void Place(Mesh mesh, IEnumerable<Instance> items, RenderPass passes = RenderPass.Both)
        {
            var all = items.ToArray();
            if (all.Length > 0) still.Add(new(mesh, all) { StaticTransforms = true, Passes = passes });
        }
        Place(Stone(rock, 4.5f), [new(Identity, Vector4.One)]);
        Abutments((mesh, items, passes) => abutments.Add(new(mesh, items.ToArray()) { StaticTransforms = true, Passes = passes }), Block);
        var oak = Masonry.Box(new(24, .14f, .24f), .03f, new(.2f, .13f, .08f), Rough);
        var sleeper = Masonry.Box(new(.3f, .16f, 3.2f), .03f, new(.24f, .16f, .1f), Rough);
        Place(oak, new[] { -.45f, 1.75f }.Select(z => new Instance(CreateTranslation(ProjectGame.Battery + new Vector3(0, -1.76f, z)), Vector4.One)));
        Place(sleeper, Enumerable.Range(0, 17).Select(i => new Instance(CreateTranslation(ProjectGame.Battery + new Vector3((i - 8) * 1.4f, -1.84f, .65f)), Tone(i))));
        Plants(Place, Model("pine", 0, .95f), chip);
        _still = new(still);
        _abutments = new(abutments);
    }

    private static Vector4 Tone(int id)
    {
        float light = .8f + .34f * Noise.Hash(id, 3, 71), warm = Noise.Hash(id, 5, 72) - .5f;
        return new(light * (1 + .09f * warm), light, light * (1 - .16f * warm), 1);
    }

    /// <summary>Coursed masonry over the two abutments, and the road and parapets that lead off the viaduct.</summary>
    private static void Abutments(Action<Mesh, IEnumerable<Instance>, RenderPass> place, Func<float, float, float, Mesh> block)
    {
        List<Instance> lower = [], upper = [], road = [], rail = [];
        const float inner = Viaduct.End - Viaduct.PierWidth / 2, top = Viaduct.End - .45f;
        for (int side = -1; side <= 1; side += 2)
        {
            void Course(List<Instance> items, float from, float y, int course)
            {
                for (int i = 0; i < 5; i++)
                    for (int k = 0; k < 4; k++)
                        if (i == 0 || k == 3)
                            items.Add(new(CreateTranslation(side * (from + (i + .5f) * 1.5f), y, (k - 1.5f) * 1.5f), Tone(course * 40 + i * 4 + k + side * 1000)));
            }
            for (int c = 0; c < Viaduct.Courses; c++) Course(lower, inner, c + .5f, c);
            for (int c = 0; c < 4; c++) Course(upper, top, Viaduct.Springing + (c + .5f) * Viaduct.Outer / 4, 20 + c);
            for (int i = 0; i < 5; i++)
            {
                road.Add(new(CreateTranslation(side * (Viaduct.End + .03f + (i + .5f) * 4.19f), Viaduct.Deck + Viaduct.SlabHeight / 2, 0), Tone(300 + i + side * 9)));
                if (i > 3) continue;
                foreach (int edge in (ReadOnlySpan<int>)[-1, 1])
                    rail.Add(new(CreateTranslation(side * (Viaduct.End + .72f + i * 1.4f), Viaduct.Road + .35f, edge * (Viaduct.Depth / 2 + .02f)), Tone(400 + i * 2 + edge + side * 9)));
            }
        }
        place(block(1.5f, 1, 1.5f), lower, RenderPass.Both);
        place(block(1.5f, Viaduct.Outer / 4, 1.5f), upper, RenderPass.Both);
        place(block(4.19f, Viaduct.SlabHeight, Viaduct.Depth + .4f), road, RenderPass.Both);
        place(block(1.36f, .7f, .34f), rail, RenderPass.Both);
    }

    private static void Plants(Action<Mesh, IEnumerable<Instance>, RenderPass> place, Mesh pine, Mesh boulder)
    {
        var random = new Random(1887);
        float Range(float a, float b) => a + (b - a) * random.NextSingle();
        float tall = pine.Vertices.Max(v => v.Position.Y);
        List<Instance> pines = [], boulders = [], grass = [];
        for (int i = 0; i < 2600 && pines.Count < 420; i++)
        {
            float x = Range(-105, 105), z = Range(-125, 24), y = Landscape.Height(x, z);
            bool gorge = Abs(x) < Viaduct.End + 7.5f && z > Viaduct.Back - 6;
            if (gorge || Abs(x) > 24 && Abs(z) < 6 || Noise.Layers(x * .05f, z * .05f, 81, 2) < .4f) continue;
            if (Abs(Landscape.Height(x + .8f, z) - y) > .9f || Abs(Landscape.Height(x, z + .8f) - y) > .9f) continue;
            float size = Range(4.5f, 10) / tall, tone = Range(.65f, 1.25f);
            pines.Add(new(CreateScale(size * Range(.85f, 1.1f), size, size) * CreateRotationY(Range(0, 6)) * CreateTranslation(x, y - .2f, z),
                new(tone * Range(.9f, 1.25f), tone, tone * .9f, 1)));
        }
        for (int i = 0; i < 700 && boulders.Count < 130; i++)
        {
            float x = Range(-22, 22), z = Range(-37, 25);
            // Boulders have no collider, so they gather at the walls and in the stream, away from falling stones.
            bool foot = Abs(x) > 19.4f || z < -33.5f, stream = Abs(Abs(x - Landscape.StreamX(z)) - Landscape.StreamHalf(z)) < .4f && Abs(z) > 5;
            if (!foot && !stream) continue;
            float size = foot ? Range(.6f, 2.3f) : Range(.25f, .8f), tone = Range(.55f, .85f);
            boulders.Add(new(CreateScale(size, size * Range(.6f, .9f), size) * CreateRotationY(Range(0, 6)) * CreateTranslation(x, Landscape.Height(x, z), z), new(tone, tone * .97f, tone * .9f, 1)));
        }
        for (int i = 0; i < 16000 && grass.Count < 5200; i++)
        {
            bool bluff = i % 4 == 0;
            float x = Range(-21, 21), z = bluff ? Range(28.4f, 38) : Range(-33, 20), y = Landscape.Height(x, z);
            float bank = Abs(x - Landscape.StreamX(z)) / Landscape.StreamHalf(z);
            if (!bluff && (bank < 1.25f || Abs(z) < 2 + 4 * Noise.At(x * .4f, z * .4f, 90))) continue;
            if (bluff && (Abs(z - 30.6f) < 2.1f && Abs(x) < 12.5f || y > 9)) continue;
            if (Noise.Layers(x * .22f, z * .22f, 91, 2) < .42f || y < -.12f) continue;
            if (Abs(x - 6) < 5.4f && Abs(z + 11) < 4) continue;
            float size = Range(.4f, .95f), tone = Range(.75f, 1.25f);
            grass.Add(new(CreateScale(size) * CreateRotationY(Range(0, 6)) * CreateTranslation(x, y - .03f, z), new(tone * Range(.9f, 1.35f), tone, tone * .8f, 1)));
        }
        place(pine, pines, RenderPass.Both);
        place(new(boulder.Vertices.Select(v => v with { Color = new(.36f, .33f, .28f, 1) }).ToArray(), boulder.Indices) { Material = Rough }, boulders, RenderPass.Both);
        place(Tuft(), grass, RenderPass.Color);
    }

    /// <summary>A clump of bent blades. Normals point up, so a clump takes the light of the turf it grows from.</summary>
    private static Mesh Tuft()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, reach = .1f + .16f * Noise.Hash(i, 1, 95), height = .3f + .3f * Noise.Hash(i, 2, 95);
            var root = new Vector3(Cos(a), 0, Sin(a)) * reach * .7f;
            var across = new Vector3(-Sin(a), 0, Cos(a)) * .028f;
            var bend = new Vector3(Cos(a), 0, Sin(a)) * (reach * 1.2f);
            uint at = (uint)vertices.Count;
            void Add(Vector3 p, float tone) => vertices.Add(new(p, Vector3.Normalize(new(p.X * .7f, 1, p.Z * .7f)), new(.3f * tone, .36f * tone, .1f * tone, 1), default));
            Add(root - across, .55f);
            Add(root + across, .55f);
            Add(root + bend * .4f + Vector3.UnitY * height * .62f - across * .7f, .95f);
            Add(root + bend * .4f + Vector3.UnitY * height * .62f + across * .7f, .95f);
            Add(root + bend + Vector3.UnitY * height, 1.3f);
            indices.AddRange([at, at + 2, at + 1, at + 1, at + 2, at + 3, at + 2, at + 4, at + 3]);
        }
        return new([.. vertices], [.. indices]) { Material = Rough, Maps = new(new TextureMap(Atlas.White), DoubleSided: true), Uv1 = new Vector2[vertices.Count] };
    }

    public Scene Draw(ProjectGame game, float aspect, float blend)
    {
        var camera = game.Camera(blend);
        float seconds = Max(0, game.Tick - 1 + blend) / 60f;
        _scene.ViewProjection = camera.ViewProjection(aspect, .15f, 480);
        _scene.Environment ??= new(Sky.Light(), Intensity: .8f);
        _scene.Atmosphere ??= new()
        {
            Density = .014f, Height = 0, Falloff = .13f, Anisotropy = .62f, SunIntensity = .55f, Ambient = new(.03f, .033f, .045f), Distance = 88,
            Volumes =
            [
                new(new(-8, .6f, -24), 13, .035f, new(.85f, .88f, .92f)) { Drift = new(.5f, .08f, .15f) },
                new(new(11, .8f, -27), 11, .035f, new(.85f, .88f, .92f)) { Drift = new(.4f, .06f, -.1f) }
            ]
        };
        _scene.Batches.Clear();
        _sky[0] = new(CreateScale(420) * CreateTranslation(camera.Eye), Vector4.One);
        _scene.Batches.Add(_dome);
        _scene.Batches.Add(_turf);
        _scene.Batches.Add(_water);
        _still.AppendVisible(_scene);

        if (game.Current.Bridge) _abutments.AppendVisible(_scene);
        DrawLevel(game, blend, seconds);
        List<Instance> balls = [];
        foreach (var shot in game.Fired)
            if (!shot.Spent || shot.Ammo == Ammo.Iron) balls.Add(new(Pose(game, shot.Id, blend), shot.Ammo == Ammo.Powder ? new(.3f, .06f, .035f, 1) : new(.09f, .09f, .1f, 1)));
        if (balls.Count > 0) _scene.Batches.Add(new(_ball, [.. balls]));
        DrawGun(game);
        // The effects only move forward and back with the tick, so a paused frame and a replayed frame match.
        _scene.Lighting = new(_shadow, new(camera.Eye, seconds), new(Sky.Sun, 2.5f), default, default);
        _effects.Draw(_scene, game, seconds);
        _scene.Lighting = _scene.Lighting.Value with { Flash = _effects.Flash() };
        _scene.SortTransparent(camera.Eye);
        _interface.Draw(_scene, game, aspect);
        return _scene;
    }

    private void DrawLevel(ProjectGame game, float blend, float seconds)
    {
        var level = game.Current;
        if (_level != level.Index)
        {
            _level = level.Index;
            _pieces.Clear();
            foreach (var group in level.Pieces.Where(p => p.Look != Look.Keg).GroupBy(p => (p.Look, p.Size)))
            {
                if (!_meshes.TryGetValue(group.Key, out var mesh)) _meshes[group.Key] = mesh = _build(group.Key.Look, group.Key.Size);
                var tones = group.Select(p => p.Look switch
                {
                    Look.Keystone => new Vector4(1.42f, 1.13f, .74f, 1),
                    Look.Ashlar or Look.Wedge => Tone(p.Id),
                    _ => Vector4.One
                }).ToArray();
                _pieces.Add((mesh, group.Select(p => p.Id).ToArray(), tones, new(tones.Length)));
            }
        }
        foreach (var (mesh, ids, tones, items) in _pieces)
        {
            for (int i = 0; i < ids.Length; i++) items[i] = new(Pose(game, ids[i], blend), tones[i]);
            _scene.Batches.Add(items.Bind(mesh));
        }
        void Add(Mesh mesh, List<Instance> items)
        {
            if (items.Count > 0) _scene.Batches.Add(new(mesh, [.. items]));
        }
        List<Instance> kegs = [], ropes = [], poles = [], cloths = [];
        foreach (int keg in level.Kegs) kegs.Add(new(CreateScale(1.22f, 1.2f, 1.22f) * Pose(game, keg, blend), Vector4.One));
        foreach (int id in level.Ropes)
        {
            var rope = level.World.Joint(id);
            if (rope.Broken) continue;
            Vector3 along = rope.AnchorB - rope.AnchorA, ahead = Vector3.Normalize(along);
            var side = Vector3.Normalize(Vector3.Cross(Abs(ahead.Y) > .9f ? Vector3.UnitX : Vector3.UnitY, ahead));
            var up = Vector3.Cross(ahead, side);
            var at = (rope.AnchorA + rope.AnchorB) / 2;
            ropes.Add(new(new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, along.X, along.Y, along.Z, 0, at.X, at.Y, at.Z, 1), Vector4.One));
        }
        foreach (var piece in level.Pieces)
        {
            if (piece.Banner == Banner.None) continue;
            // The belfry's origin is at its foot, and its pole has to clear the spire.
            var (foot, tall) = piece.Look switch { Look.Belfry => (1.4f, 4.6f), Look.Roof => (.9f, 2.4f), _ => (piece.Size.Y / 2, 3) };
            var pose = Pose(game, piece.Id, blend);
            poles.Add(new(CreateScale(1, tall, 1) * CreateTranslation(0, foot + tall / 2, 0) * pose, Vector4.One));
            float flap = .35f + .22f * Sin(seconds * 2.3f + piece.Id) + .08f * Sin(seconds * 7.1f + piece.Id * 2);
            cloths.Add(new(CreateScale(1, 1, 1 + .5f * Sin(seconds * 5 + piece.Id)) * CreateRotationY(flap) * CreateTranslation(0, foot + tall - .05f, 0) * pose,
                piece.Banner == Banner.Red ? new(.86f, .05f, .035f, 1) : new(.05f, .2f, .8f, 1)));
        }
        Add(_keg, kegs);
        Add(_rope, ropes);
        Add(_pole, poles);
        Add(_cloth, cloths);
    }

    private static Matrix4x4 Pose(ProjectGame game, int id, float blend)
    {
        var (position, turn) = game.PoseOf(id, blend);
        return CreateFromQuaternion(turn) * CreateTranslation(position);
    }

    private void DrawGun(ProjectGame game)
    {
        Vector3 ahead = game.Aimed, right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)), up = Vector3.Cross(right, ahead);
        var pivot = game.Pivot;
        var at = pivot - ahead * (.75f * game.Recoil);
        _gun[0] = new(new(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -ahead.X, -ahead.Y, -ahead.Z, 0, at.X, at.Y, at.Z, 1), Vector4.One);
        var level = Vector3.Normalize(new Vector3(ahead.X, 0, ahead.Z));
        var back = pivot - level * (.35f * game.Recoil);
        _mount[0] = new(new(right.X, 0, right.Z, 0, 0, 1, 0, 0, -level.X, 0, -level.Z, 0, back.X, back.Y, back.Z, 1), Vector4.One);
        _scene.Batches.Add(_gun.Bind(_barrel));
        _scene.Batches.Add(_mount.Bind(_carriage));
        if (!game.Aiming) return;
        // The first part of the arc for the charge held now. Judging the rest is the player's job.
        float speed = ProjectGame.Speed(game.Power);
        for (int i = 0; i < Dots; i++)
        {
            float t = (i + 1) * .062f;
            var p = game.Muzzle + ahead * (speed * t) + new Vector3(0, -4.905f * t * t, 0);
            _dots[i] = new(CreateScale(.075f * (1 - .035f * i)) * CreateTranslation(p), Vector4.One);
        }
        _scene.Batches.Add(_dots.Bind(_dot, RenderPass.Color));
        // The whole path of the last shot, so the next one can be a correction.
        var ghost = game.Ghost;
        if (ghost.Count < 2) return;
        int step = Math.Max(1, ghost.Count / Echo);
        List<Instance> echo = [];
        for (int i = 1; i < ghost.Count; i += step) echo.Add(new(CreateScale(.085f) * CreateTranslation(ghost[i]), Vector4.One));
        echo.Add(new(CreateScale(.2f) * CreateTranslation(ghost[^1]), Vector4.One));
        _scene.Batches.Add(new(_echo, [.. echo]) { Passes = RenderPass.Color });
    }
}
