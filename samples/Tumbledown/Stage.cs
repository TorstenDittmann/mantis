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
    private const int Dots = 16;
    private readonly Scene _scene = new()
    {
        HdrExposure = -.75f, Bloom = new(1.15f, .4f, .72f, .5f), Grading = new(Temperature: .16f, Contrast: 1.1f, Saturation: 1.05f),
        AmbientOcclusion = new(.7f, 1.3f), SunShadows = new() { Cascades = 3, Distance = 95, Softness = .05f, CasterReach = 70, Resolution = 2048 }
    };
    private readonly StaticGeometry _still;
    private readonly Batch _dome, _turf, _water;
    private readonly List<(Mesh Mesh, int[] Ids, Vector4[] Tones, DynamicInstances Items)> _masonry = [];
    private readonly Mesh _barrel, _carriage, _ball, _dot, _keg;
    private readonly DynamicInstances _gun = new(1), _mount = new(1), _sky = new(1), _dots = new(Dots), _kegs = new(3);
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
        var wedge = Stone(Masonry.Wedge(.045f, Limestone, Rough));
        var slate = new PbrMaterial(Vector4.One, .1f, .55f);
        Vector3[] roof = [new(-1.08f, 0, -1.08f), new(1.08f, 0, -1.08f), new(1.08f, 0, 1.08f), new(-1.08f, 0, 1.08f), new(0, 2.5f, 0), new(0, -.02f, 0)];
        var gorge = new Viaduct();
        foreach (var part in Enum.GetValues<Part>())
        {
            var ids = gorge.Stones.Where(s => s.Part == part).Select(s => s.Id).ToArray();
            if (ids.Length == 0) continue;
            var mesh = part switch
            {
                Part.Voussoir or Part.Keystone => wedge,
                Part.PierWide => Block(Viaduct.PierWidth / 2, Viaduct.Course, Viaduct.Depth),
                Part.PierLong => Block(Viaduct.PierWidth, Viaduct.Course, Viaduct.Depth / 2),
                Part.Column => Block(Viaduct.PierWidth - 1.9f, Viaduct.Outer / 3, Viaduct.Depth),
                Part.Slab => Block(Viaduct.Pitch / 2 - .01f, Viaduct.SlabHeight, Viaduct.Depth + .4f),
                Part.Parapet => Block(Viaduct.Pitch / 6 - .04f, .7f, .34f),
                Part.TowerBlock => Block(1.8f, 1.25f, 1.8f),
                Part.Belfry => Model("belfry", 0, .8f, ashlar, 1.4f),
                _ => Stone(Masonry.Facets(roof, [0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4, 0, 1, 5, 1, 2, 5, 2, 3, 5, 3, 0, 5], new(0, .6f, 0), new(.1f, .125f, .155f), slate), 1.2f)
            };
            var tones = ids.Select(id => part switch
            {
                Part.Keystone => new Vector4(1.42f, 1.13f, .74f, 1),
                Part.TowerBlock or Part.Belfry => new Vector4(1.25f, 1.24f, 1.22f, 1) * new Vector4(new Vector3(.95f + .1f * Noise.Hash(id, 1, 7)), 1),
                Part.Spire => Vector4.One,
                _ => Tone(id)
            }).ToArray();
            _masonry.Add((mesh, ids, tones, new(ids.Length)));
        }

        _keg = Model("keg", 0, .7f);
        _barrel = Model("barrel", .85f, .36f, bronze, .9f);
        _carriage = Model("carriage", 0, .75f, bronze, 1.1f);
        _ball = Masonry.Ball(.45f, 14, new(Vector4.One, .55f, .5f));
        _dot = Masonry.Ball(1, 6, new(new(0, 0, 0, 1), 0, 1, new(3.4f, 2.1f, .8f)));
        var chip = Masonry.Ball(.6f, 3, Rough, p => .75f + .5f * Noise.At(p.X * 3 + 9, p.Y * 3 + p.Z * 5 + 20, 4), flat: true);
        _effects = new(new(chip.Vertices.Select(v => v with { Color = new(Limestone * 1.1f, 1) }).ToArray(), chip.Indices) { Material = Rough });

        _dome = _sky.Bind(Sky.Dome(), RenderPass.Color);
        var (turf, rock) = Landscape.Build(Rough with { Roughness = .96f }, Rough);
        _turf = new(Finishes.Apply(turf, ground, 3.4f), [new(Identity, Vector4.One)]) { Id = "turf", StaticTransforms = true };
        _water = new(Landscape.Water(new(new(.035f, .05f, .045f, 1), 0, .09f, NormalScale: .2f)), [new(Identity, Vector4.One)]) { Passes = RenderPass.Color, StaticTransforms = true };

        List<Batch> still = [];
        void Place(Mesh mesh, IEnumerable<Instance> items, RenderPass passes = RenderPass.Both)
        {
            var all = items.ToArray();
            if (all.Length > 0) still.Add(new(mesh, all) { StaticTransforms = true, Passes = passes });
        }
        Place(Stone(rock, 4.5f), [new(Identity, Vector4.One)]);
        Abutments(Place, Block);
        Place(Model("nave", 0, .8f, ashlar, 1.6f), [new(CreateTranslation(Viaduct.Tower + new Vector3(3.6f, 0, -.6f)), Vector4.One)]);
        Place(Block(10, 1.6f, 7.2f), [new(CreateTranslation(Viaduct.Tower + new Vector3(1.6f, -.8f, -1)), new(.82f, .84f, .8f, 1))]);
        var oak = Masonry.Box(new(24, .14f, .24f), .03f, new(.2f, .13f, .08f), Rough);
        var sleeper = Masonry.Box(new(.3f, .16f, 3.2f), .03f, new(.24f, .16f, .1f), Rough);
        Place(oak, new[] { -.45f, 1.75f }.Select(z => new Instance(CreateTranslation(ProjectGame.Battery + new Vector3(0, -1.76f, z)), Vector4.One)));
        Place(sleeper, Enumerable.Range(0, 17).Select(i => new Instance(CreateTranslation(ProjectGame.Battery + new Vector3((i - 8) * 1.4f, -1.84f, .65f)), Tone(i))));
        Plants(Place, Model("pine", 0, .95f), chip);
        _still = new(still);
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

        foreach (var (mesh, ids, tones, items) in _masonry)
        {
            for (int i = 0; i < ids.Length; i++) items[i] = new(Pose(game, ids[i], blend), tones[i]);
            _scene.Batches.Add(items.Bind(mesh));
        }
        for (int i = 0; i < 3; i++) _kegs[i] = new(Pose(game, game.KegIds[i], blend), Vector4.One);
        _scene.Batches.Add(_kegs.Bind(_keg));
        var shots = game.Fired;
        if (shots.Count > 0)
            _scene.Batches.Add(new(_ball, [.. shots.Select(s => new Instance(Pose(game, s.Id, blend), s.Ammo == Ammo.Powder ? new(.3f, .06f, .035f, 1) : new(.09f, .09f, .1f, 1)))]));
        DrawGun(game);
        // The effects only move forward and back with the tick, so a paused frame and a replayed frame match.
        _scene.Lighting = new(_shadow, new(camera.Eye, seconds), new(Sky.Sun, 2.5f), default, default);
        _effects.Draw(_scene, game, seconds);
        _scene.Lighting = _scene.Lighting.Value with { Flash = _effects.Flash() };
        _scene.SortTransparent(camera.Eye);
        _interface.Draw(_scene, game, aspect);
        return _scene;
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
    }
}
