using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the cove and moves the camera from the river to the beach, under the boat and back up.</summary>
internal sealed class View : IDisposable
{
    // Tick, eye and target. The camera moves smoothly between them.
    private static readonly (float Tick, Vector3 Eye, Vector3 Target)[] Shots =
    [
        (0, new(-34, 8.6f, -50), new(-43, 4.6f, -68)),
        (150, new(-31, 7.6f, -47), new(-41, 4.4f, -62)),
        (420, new(-13, 4.6f, -30), new(-26, 1.6f, -40)),
        (720, new(6, 3.4f, 2), new(-14, .2f, -12)),
        (980, new(23, 2.4f, 19), new(6, -.8f, 4)),
        (1260, new(24, 1.6f, 22), new(12, .2f, 14)),
        (1480, new(22, 1.5f, 24), new(33, 2.6f, 33)),
        (1640, new(20, 1.4f, 26), new(32, .4f, 34)),
        (1800, new(8, 1.9f, 27), new(14.5f, 1, 25)),
        (1930, new(9, -.3f, 31), new(15, .7f, 28)),
        (2120, new(10, -1.1f, 36), new(15.4f, .7f, 33.5f)),
        (2290, new(9, 2.6f, 36), new(15.5f, 1, 39)),
        (2700, new(5, 4.6f, 36), new(16, .6f, 48)),
    ];
    private static readonly DaySky Sky = new(new DaySkySettings { Latitude = 38, North = 150 });

    // Spray that the boulder throws up. Drops fade before they fall back.
    private static readonly ParticleEffect Spray = new()
    {
        Capacity = 900, Bursts = [new(0, 500), new(.06f, 260), new(.12f, 140)], Lifetime = new(.7f, 1.7f), Shape = ParticleShape.Disc,
        ShapeSize = new(1.1f), Spread = .62f, Speed = new(2.5f, 9.5f), Drag = .35f, Size = new(.04f, .12f), SizeCurve = ParticleCurve.Line(.6f, 1.7f),
        Opacity = new(.55f, .4f, .22f, 0), StartColor = new(.85f, .92f, .96f), EndColor = new(.7f, .8f, .86f), Look = ParticleLook.Glow, Stretch = .02f
    };

    private ParticleEmitter? _spray;
    private readonly TerrainGeometry _ground;
    private readonly WaterGeometry _water;
    private readonly Vector4[] _tide = new Vector4[1];
    private readonly Batch[] _still;
    private readonly Mesh _hull, _rock, _box = Lit(Geometry.Cube, .8f);

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _ground = new(game.Terrain)
        {
            Materials = new(
                new TerrainMaterial("grass"),
                new TerrainMaterial("rock", Slope: TerrainBand.Above(.8f, .3f)),
                new TerrainMaterial("pebbles", Mask: Cove.Bed.Coverage),
                new TerrainMaterial("sand", Height: TerrainBand.Below(1.7f, .8f), Slope: TerrainBand.Below(.5f, .25f))),
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("turf", GroundTextures.Turf).With("stone", GroundTextures.Stone).With("sand", GroundTextures.Sand),
        };
        _water = new(game.Water) { Distance = 1200 };
        var stone = new PbrMaterial(new(.27f, .25f, .22f, 1), 0, .8f);
        _hull = Geometry.Hull(Shapes.Hull, new PbrMaterial(new(.5f, .09f, .05f, 1), 0, .45f));
        _rock = Geometry.Hull(Shapes.Rock(1.25f, 5), stone);
        _still = [.. Cove.Rocks.Select(r => new Batch(Geometry.Hull(Shapes.Rock(r.Z, (int)(r.X * 7)), stone),
            [new(CreateTranslation(r.X, game.Terrain.Height(r.X, r.Y) + r.Z * .45f, r.Y), Vector4.One)]) { StaticTransforms = true })];
    }

    public void Dispose() => _ground.Dispose();

    private static Mesh Lit(Mesh mesh, float roughness) => new(mesh.Vertices, mesh.Indices) { Material = new PbrMaterial(Vector4.One, 0, roughness) };

    private static CameraPose Camera(float tick)
    {
        int i = 0;
        while (i < Shots.Length - 2 && tick >= Shots[i + 1].Tick) i++;
        var (a, b, c, d) = (Shots[Math.Max(i - 1, 0)], Shots[i], Shots[i + 1], Shots[Math.Min(i + 2, Shots.Length - 1)]);
        float t = Math.Clamp((tick - b.Tick) / (c.Tick - b.Tick), 0, 1);
        return new(Curve(a.Eye, b.Eye, c.Eye, d.Eye), Curve(a.Target, b.Target, c.Target, d.Target), 50 * PI / 180);

        // A cubic whose speed at each shot follows from its neighbors.
        Vector3 Curve(Vector3 before, Vector3 from, Vector3 to, Vector3 after)
        {
            var start = (to - before) * ((c.Tick - b.Tick) / Max(c.Tick - a.Tick, 1));
            var end = (after - from) * ((c.Tick - b.Tick) / Max(d.Tick - b.Tick, 1));
            float u = t * t, v = u * t;
            return from * (2 * v - 3 * u + 1) + start * (v - 2 * u + t) + to * (3 * u - 2 * v) + end * (v - u);
        }
    }

    public Scene Draw(ProjectGame game, float blend, float aspect, double seconds)
    {
        var camera = Camera((float)(seconds * 60));
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .08f, 1500),
            Lighting = new(Identity, new(camera.Eye, (float)seconds), new(Vector3.UnitY, 1), default, new(.66f, .75f, .84f, .0016f)),
            SunShadows = new SunShadows { Distance = 110 },
            Reflections = new ScreenReflections(),
        };
        Sky.At(10.2).Apply(scene);

        // The ground is wet up to the tide.
        float level = game.Water.LevelAt(blend);
        if (_tide[0].X != level)
        {
            _tide[0].X = level;
            InstanceData.MarkChanged(_tide);
        }
        int first = scene.Batches.Count;
        _ground.AppendVisible(scene, (int)(1080 * aspect), 1080);
        for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Data = _tide };
        scene.Batches.AddRange(_still);

        // The crates carry planks, and the boat a rim, benches and its motor.
        for (int i = 0; i < game.Crates.Count; i++)
        {
            var at = Place(game.Pose(game.Crates[i], blend));
            var half = ProjectGame.CrateHalf;
            var wood = Vector4.Lerp(new(.5f, .33f, .17f, 1), new(.62f, .44f, .25f, 1), i / 5f);
            Box(scene, at, default, half * 1.96f, wood);
            foreach (float s in (ReadOnlySpan<float>)[-1, 1])
            {
                Box(scene, at, new(0, s * (half.Y - .07f), 0), new(half.X * 2.04f, .13f, half.Z * 2.04f), wood * .72f);
                Box(scene, at, new(s * (half.X - .07f), 0, 0), new(.15f, half.Y * 1.8f, half.Z * 2.04f), wood * .72f);
                Box(scene, at, new(0, 0, s * (half.Z - .07f)), new(.13f, half.Y * 1.8f, .153f), wood * .72f);
            }
        }
        var boat = Place(game.Pose(game.Boat, blend));
        scene.Batches.Add(new(_hull, [new(boat, Vector4.One)]));
        Vector4 cream = new(.8f, .74f, .6f, 1), dark = new(.09f, .1f, .12f, 1);
        Box(scene, boat, new(-.55f, .47f, 0), new(2.9f, .09f, 1.25f), cream);
        foreach (float x in (ReadOnlySpan<float>)[-1.4f, .1f]) Box(scene, boat, new(x, .58f, 0), new(.32f, .12f, 1.3f), new(.45f, .28f, .15f, 1));
        Box(scene, boat, new(-2.5f, .62f, 0), new(.34f, .42f, .3f), dark);
        Box(scene, boat, new(-2.5f, -.1f, 0), new(.12f, 1.1f, .12f), dark);
        scene.Batches.Add(new(_rock, [new(Place(game.Pose(game.Boulder, blend)), Vector4.One)]));

        Box(scene, Identity, new(ProjectGame.Mooring.X, -3.5f, ProjectGame.Mooring.Y), new(.44f, 14, .44f), new(.24f, .17f, .11f, 1));
        Box(scene, Identity, new(ProjectGame.Mooring.X, 3.3f, ProjectGame.Mooring.Y), new(.6f, .5f, .6f), new(.85f, .16f, .08f, 1));
        if (game.Stage == 0) Box(scene, Place(game.Pose(game.Boom, blend)), default, new(.4f, .6f, 10), new(.42f, .28f, .16f, 1));

        _water.Append(scene, blend);
        if (game.Splash is { } splash)
        {
            float start = splash.Tick / 60f;
            if (_spray?.Start != start) _spray = new(Spray, 9, splash.Position + new Vector3(0, .3f, 0), start);
            _spray.Advance((float)seconds);
            _spray.Draw(scene);
        }
        scene.SortTransparent(camera.Eye);
        return scene;
    }

    private static Matrix4x4 Place((Vector3 Position, Quaternion Turn) pose) => CreateFromQuaternion(pose.Turn) * CreateTranslation(pose.Position);

    private void Box(Scene scene, Matrix4x4 at, Vector3 center, Vector3 size, Vector4 color) =>
        scene.Batches.Add(new(_box, [new Instance(CreateScale(size) * CreateTranslation(center) * at, color with { W = 1 })]));
}
