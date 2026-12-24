using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Lights and draws the valley. Everything follows from the tick, so a seek shows the same frame.</summary>
internal sealed class View : IDisposable
{
    /// <summary>A clear morning. The compass is turned so that the sun stands ahead on the way out and behind on the way home.</summary>
    private static readonly DaySky Sky = new(new() { Latitude = 47, DayOfYear = 215, North = -.95f });
    private const double Hour = 8.1;

    private readonly TerrainGeometry _ground;
    private readonly TerrainFoliage _plants;
    private readonly Batch _land;
    private readonly Batch[] _cairn;
    private readonly MaterialGlobals _globals;
    private readonly Scene _scene = new();
    private readonly DetailStream _details = new() { Ahead = Valley.Ahead };
    private readonly HashSet<TerrainTile> _ready = [];
    private bool _started;

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        _globals.SetTexture("gravel", Scenes.Ground("gravel"));
        _ground = new(game.Terrain)
        {
            Materials = Valley.Ground,
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("needles", Scenes.Ground("needles")).With("moss", Scenes.Ground("moss")).With("rock", Scenes.Ground("rock")),
        };
        _plants = Plants.Create(game.Terrain, assets, 1.5f * ProjectGame.Weather.Wind(0).Velocity.Length());
        _land = new(Land(assets.Surface("land").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f)).With("recede", new Vector4(Valley.Radius - 78, Valley.Radius - 24, 0, 0))),
            [new(Identity, Vector4.One)]) { Passes = RenderPass.Color, Id = "land" };
        _cairn = Cairn();
        _scene.Globals = _globals;
        _scene.Details = _details;
        _scene.ClearColor = new(.5f, .6f, .7f, 1);
        _scene.SunShadows = new SunShadows { Cascades = 4, Distance = 130, Resolution = 2048, Softness = .05f, CasterReach = 60, ContactLength = 0 };
        _scene.AmbientOcclusion = new(.6f, 1.1f, 6) { HalfResolution = true };
        _scene.Bloom = new(1.6f, .12f, .7f);
        // Trees are the dearest part of the picture. Draw them once for depth and motion together, and let their simpler
        // levels begin a little earlier.
        _scene.Temporal = new(.9f) { ShareDepth = true };
        _scene.LodPixelError = 1.5f;
        _scene.Grading = new(.04f, 0, 1.06f, 1.04f);
    }

    public int PlantCount => _plants.Plants;

    /// <summary>
    /// Everything that takes long, one piece at a time: the scans, the photographs, the light of the sky, and then the
    /// ground and the plants around the eye. Draw builds what is missing. Yields how much is done, from 0 to 1.
    /// </summary>
    public static IEnumerable<float> Build(ProjectGame game, Func<View> view, Vector3 eye)
    {
        string[] scans = ["forest", "wardrobe"], grounds = ["gravel", "needles", "moss", "rock"];
        float done = 0;
        foreach (var name in scans)
        {
            Scenes.Load(name);
            yield return done += .15f;
        }
        foreach (var name in grounds)
        {
            Scenes.Ground(name);
            yield return done += .04f;
        }
        Sky.At(Hour);
        yield return done += .06f;
        var shown = view();
        yield return done += .08f;
        var around = new Scene { ViewProjection = new CameraPose(eye, eye - Vector3.UnitZ, 1).ViewProjection(16f / 9, .1f, 3200), LodPixelError = shown._scene.LodPixelError };
        around.Lighting = new(Identity, new(eye, 0), default, default, default);
        var projection = LodProjection.Create(around.ViewProjection, 1920, 1080, around.LodPixelError);
        var tiles = game.Terrain.Tiles.Where(shown._ready.Add).ToArray();
        for (int i = 0; i < tiles.Length; i++)
        {
            shown._ground.Get(tiles[i], projection);
            if (i % 4 == 3) yield return done + .2f * i / tiles.Length;
        }
        done += .2f;
        int all = 0;
        do
        {
            around.Batches.Clear();
            shown._plants.Append(around, 8);
            all = Math.Max(all, shown._plants.Waiting);
            yield return 1 - (1 - done) * shown._plants.Waiting / Math.Max(1, all);
        }
        while (shown._plants.Waiting > 0);
    }

    public void Dispose()
    {
        _ground.Dispose();
        _plants.Dispose();
    }

    public Scene Draw(ProjectGame game, CameraPose camera, int shot, float aspect, double tick, bool wait)
    {
        // A capture or a seek shows every plant, and so does the first frame.
        _details.Wait = wait || !_started;
        _started = true;
        var sky = Sky.At(Hour);
        float seconds = (float)(tick / 60);
        _scene.Batches.Clear();
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 3200);
        _scene.CameraShot = shot;
        _scene.Lighting = new(Lighting.DirectionalShadow(camera.Eye, sky.LightDirection, 60), new(camera.Eye, seconds), new(sky.LightDirection, 1),
            default, new(.42f, .53f, .68f, .00022f));
        // Mist lies in the valley and thins out towards the ridge.
        _scene.Atmosphere = new() { Density = .0075f, Height = 9, Falloff = .05f, Anisotropy = .62f, Distance = 110, SunIntensity = 1.5f, HalfResolution = true };
        _scene.Wind = ProjectGame.Weather.Wind(tick);
        // The eye opens below the trees.
        sky.Apply(_scene, .9f * Valley.Shade(camera.Eye.X, camera.Eye.Z));
        _ground.AppendVisible(_scene, (int)(1080 * aspect), 1080);
        Prepare(game.Terrain, LodProjection.Create(_scene.ViewProjection, (int)(1080 * aspect), 1080, _scene.LodPixelError));
        _plants.Append(_scene);
        _scene.Batches.Add(_land);
        _scene.Batches.AddRange(_cairn);
        return _scene;
    }

    // The ground mixes its materials for each tile once, when it first comes into view. Do that for one more tile in every
    // frame, or a cut to another camera does it for the whole picture at once.
    private void Prepare(Terrain terrain, in LodProjection projection)
    {
        _ready.RemoveWhere(tile => !terrain.Contains(tile));
        foreach (var tile in terrain.Tiles)
        {
            if (!_ready.Add(tile)) continue;
            _ground.Get(tile, projection);
            return;
        }
    }

    // Everything beyond the resident ground as one mesh: fine cells near the trail and wide ones towards the horizon.
    private static Mesh Land(ShaderMaterial shading)
    {
        const int half = 90;
        var at = new float[2 * half + 1];
        float step = 9;
        for (int i = 1; i <= half; i++)
        {
            if (i > 27) step *= 1.06f;
            (at[half + i], at[half - i]) = (at[half + i - 1] + step, at[half - i + 1] - step);
        }
        int n = at.Length;
        var points = new Vector3[n * n];
        Parallel.For(0, n, j =>
        {
            for (int i = 0; i < n; i++)
            {
                float x = at[i], z = at[j] - 140;
                // The crowns of the forest carry the surface.
                points[j * n + i] = new(x, Valley.Height(x, z) + 8.5f * Valley.Shade(x, z), z);
            }
        });
        var vertices = new Vertex[n * n];
        var indices = new List<uint>();
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                Vector3 a = points[j * n + Math.Max(i - 1, 0)], b = points[j * n + Math.Min(i + 1, n - 1)], c = points[Math.Max(j - 1, 0) * n + i], d = points[Math.Min(j + 1, n - 1) * n + i];
                vertices[j * n + i] = new(points[j * n + i], Vector3.Normalize(Vector3.Cross(d - c, b - a)), Vector4.One, new(points[j * n + i].X, points[j * n + i].Z));
                if (i == 0 || j == 0) continue;
                uint k = (uint)(j * n + i), up = k - (uint)n;
                indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
            }
        return new(vertices, [.. indices]) { Shading = shading };
    }

    // A pile of flat stones marks the turning point.
    private static Batch[] Cairn()
    {
        var stone = Scenes.Load("forest").Primitives.Single(p => p.MeshName == "mossy-4-1").Mesh;
        var place = Valley.Cairn;
        var pile = new List<Instance>();
        for (int i = 0; i < 9; i++)
        {
            float size = .62f - i * .058f, y = i * .155f - .05f;
            pile.Add(new(CreateScale(size * .55f, .16f, size * .42f) * CreateRotationY(i * 2.1f) * CreateTranslation(place + new Vector3(.05f * Sin(i * 2.7f), y, .05f * Cos(i * 1.9f))), Vector4.One));
        }
        return [new(stone, [.. pile]) { Id = "cairn" }];
    }
}
