using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// Draws the hills through the year, the wall, the two places and the courier with its route. The calendar gives the sun,
/// the weather and the season of a tick, and everything here follows them.
/// </summary>
internal sealed class View : IDisposable
{
    /// <summary>Ground and plants reach farther than the ground that the simulation needs.</summary>
    private const float Radius = 225;
    private const double Hour = 10.2;
    private static readonly DaySky Sky = new(new() { Latitude = 47, DayOfYear = 0, North = -.35f });

    // The ground of the view. It has the same hills and cut as that of the simulation, which stays small.
    private readonly Terrain _terrain = new(ProjectGame.Craggy, capacity: 400);
    private readonly TerrainGeometry _ground;
    private readonly TerrainFoliage _plants;
    private readonly Leaves _leaves;
    private readonly Batch _country;
    private readonly VoxelGeometry _wall;
    private readonly MaterialGlobals _globals;
    private readonly Mesh _marker = Scans.Prop("stone5-1");
    private readonly (Mesh[] Solid, Mesh Glass) _village = Cottage.Build(slate: false, 4), _depot = Cottage.Build(slate: true, 9);
    private readonly Mesh[] _warm, _dark, _barrel;
    private readonly Postman _postman = new();
    private readonly Hud _hud = new(640, 360);
    private VisualEmitter? _villageSmoke, _depotSmoke;
    private readonly Dictionary<Mesh, Mesh> _bricks = [];
    private bool _cut;

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        _globals.SetTexture("pebbles", Scans.Ground("pebbles"));
        _globals.SetTexture("litter", Scans.Ground("litter"));
        _plants = Plants.Create(game, _terrain, assets);
        _leaves = new(game, _terrain);
        _ground = new(_terrain)
        {
            Materials = game.Materials,
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("sward", Scans.Ground("sward")).With("cliff", Scans.Ground("cliff")).With("earth", Scans.Ground("earth")),
        };
        _country = new(Country.Create(assets.Surface("land").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))), [new(Identity, Vector4.One)])
            { Passes = RenderPass.Color, Id = "country" };
        _wall = new(game.Voxels, static _ => Vector4.One);
        Mesh[] glass = [_village.Glass, _depot.Glass];
        _warm = [.. glass.Select(g => new Mesh(g.Vertices, g.Indices) { Material = new PbrMaterial(new(.3f, .2f, .1f, 1), 0, .3f, new(1.5f, .72f, .22f)) })];
        _dark = [.. glass.Select(g => new Mesh(g.Vertices, g.Indices) { Material = new PbrMaterial(new(.03f, .045f, .055f, 1), 0, .08f) })];
        _barrel = [.. Enumerable.Range(0, 4).Select(i => Scans.Prop($"barrel{i}-0"))];
    }

    public void Dispose()
    {
        _ground.Dispose();
        _plants.Dispose();
        _wall.Dispose();
    }

    public Scene Draw(ProjectGame game, float blend, float aspect, double tick)
    {
        var feet = game.Feet(blend);
        if (!_cut && game.Stage > 0)
        {
            _cut = true;
            _terrain.Stream(new(feet.X, feet.Z), Radius);
            _terrain.Carve(ProjectGame.Cut);
        }
        // The first frame and every capture have all ground. Afterwards one tile per frame keeps ahead of the courier.
        _terrain.Stream(new(feet.X, feet.Z), Radius, maxLoads: blend == 1 || _terrain.Count == 0 ? int.MaxValue : 1);

        float seconds = (float)(tick / 60);
        var season = Almanac.Season(tick);
        var weather = Almanac.Weather.Render((int)tick);
        var conditions = Almanac.Weather.Conditions((int)tick);
        var sky = Sky.At(Almanac.Day(tick) * 24 + Hour, new SkyWeather(Clouds: .1f + .75f * (1 - conditions.Sun), Haze: Mist(season.Year)));

        var target = feet + new Vector3(8.5f, 3, -4.2f);
        var eye = target + new Vector3(-24, 8.8f, 12);
        // In the cut the camera swings around and looks along it, or the ridge would hide the courier.
        float cut = game.Stage == 0 ? 0 : Rise(-26, -8, feet.X) * (1 - Rise(32, 54, feet.X)) * (1 - Rise(10, 24, Abs(feet.Z)));
        (target.Z, eye.Z) = (float.Lerp(target.Z, feet.Z, cut), float.Lerp(eye.Z, .3f * feet.Z, cut));
        // Stay above the hills between the camera and the courier.
        eye.Y = Max(eye.Y, _terrain.Height(eye.X, eye.Z) + 7);
        var scene = new Scene
        {
            ViewProjection = new CameraPose(eye, target, 44 * PI / 180).ViewProjection(aspect, .5f, 3000),
            ClearColor = new(.5f, .6f, .7f, 1),
            Lighting = new(Lighting.DirectionalShadow(target, sky.LightDirection, 60), new(eye, seconds), new(sky.LightDirection, 1), default, new(.5f, .6f, .72f, .0004f)),
            SunShadows = new SunShadows { Distance = 130, Resolution = 2048, CasterReach = 60, ReuseTiles = true, ContactLength = 0 },
            Atmosphere = new() { Density = .0016f + .006f * Mist(season.Year), Height = 2, Falloff = .035f, Distance = 170, HalfResolution = true },
            AmbientOcclusion = new(.7f, 1, 6) { HalfResolution = true },
            Bloom = new(1.5f, .1f, .7f),
            Temporal = new(.9f) { ShareDepth = true },
            LodPixelError = 1.25f,
            Season = season,
            Wind = Almanac.Weather.Wind(tick),
            // Precipitation draws what falls. A little of the engine's haze stays.
            Weather = weather with { Rain = .25f * weather.Rain, Snow = .3f * weather.Snow, Streaks = 0, Flakes = 0, Ripples = weather.Rain },
            Globals = _globals,
            PlantContacts = game.Pressed.At(feet, blend),
        };
        sky.Apply(scene, .15f);
        Paint(season, weather.SnowCover);

        // Trees between the eye and the courier open their crowns.
        _globals["sight"] = new(feet + new Vector3(0, 1.2f, 0), 1);
        _ground.AppendVisible(scene, (int)(1080 * aspect), 1080);
        _plants.Append(scene);
        scene.Batches.Add(_country);
        Wall(scene);
        _leaves.Append(scene, feet, tick);
        Precipitation.Append(scene, conditions, target, eye, tick / 60);

        // People heat while it is cold.
        bool cold = conditions.Temperature < 8;
        House(scene, game.Place(false), depot: false, cold);
        House(scene, game.Place(true), depot: true, cold);
        var (facing, walked) = game.Stride(blend);
        _postman.Append(scene, feet, facing, walked, Math.Clamp(Vector3.Distance(game.Feet(1), game.Feet(0)) / .1f, 0, 1), seconds, game.Outbound);
        Route(scene, game, feet);
        Smoke(scene, game, seconds);
        Calendar(scene, aspect, tick);
        return scene;
    }

    // Voxel meshes have neither a physical material nor texture coordinates, so give each a copy with old bricks.
    private void Wall(Scene scene)
    {
        const float Picture = 1.9f;
        int first = scene.Batches.Count;
        _wall.AppendVisible(scene);
        for (int i = first; i < scene.Batches.Count; i++)
        {
            var batch = scene.Batches[i];
            if (!_bricks.TryGetValue(batch.Mesh, out var bricks))
            {
                var place = batch.Instances[0].Model;
                var vertices = Array.ConvertAll(batch.Mesh.Vertices, v =>
                {
                    var p = Vector3.Transform(v.Position, place) / Picture;
                    // Damp climbs up from the ground.
                    float damp = Math.Clamp((p.Y * Picture - 2.6f) / 1.6f, 0, 1);
                    return v with { UV = Abs(v.Normal.X) > .5f ? new(p.Z, -p.Y) : Abs(v.Normal.Y) > .5f ? new(p.Z, p.X * 2) : new(p.X, -p.Y), Color = new(Vector3.Lerp(new(.55f, .56f, .48f), Vector3.One, damp), 1) };
                });
                _bricks.Add(batch.Mesh, bricks = new(vertices, batch.Mesh.Indices)
                    { Material = new PbrMaterial(Vector4.One, 0, .9f), Maps = Scans.Solid("brick"), Uv1 = new Vector2[vertices.Length] });
            }
            scene.Batches[i] = batch with { Mesh = bricks };
        }
    }

    // How much of the ground lies under leaves.
    private static float Fallen(float year) => year < .5f ? .6f * (1 - Rise(0, .07f, year)) : Rise(.6f, .72f, year);
    private static float Mist(float year) => Rise(.5f, .64f, year) * (1 - Rise(.72f, .8f, year)) * .55f;
    private static float Rise(float a, float b, float x) => (x = Math.Clamp((x - a) / (b - a), 0, 1)) * x * (3 - 2 * x);

    // The ground and the far woods do not read the season. They get the colors that grass and trees have today.
    private void Paint(Season season, float snow)
    {
        var middle = (season with { Spread = 0 }).At(default);
        _globals["turf"] = new(middle.Tint(-1, Plants.Straw), snow);
        Vector3 leaves = default, bark = new(.075f, .06f, .05f);
        foreach (var kind in Plants.Kinds) leaves += kind.Leaf * middle.Tint(.5f, kind.Autumn) / Plants.Kinds.Length;
        _globals["woods"] = new(Vector3.Lerp(bark, leaves * .8f, middle.Leaves), Fallen(season.Year));
    }

    private void Route(Scene scene, ProjectGame game, Vector3 feet)
    {
        // Pale stones mark the rest of the route.
        if (game.Home || game.Courier.Path is not { } path) return;
        float next = Travelled(path, feet) + 1.5f, passed = 0;
        var markers = new List<Instance>();
        for (int i = 1; i < path.Points.Count; i++)
        {
            Vector2 a = new(path.Points[i - 1].X, path.Points[i - 1].Z), b = new(path.Points[i].X, path.Points[i].Z);
            float length = Vector2.Distance(a, b);
            for (; next < passed + length; next += 1.5f)
            {
                var p = Vector2.Lerp(a, b, (next - passed) / length);
                if (game.Terrain.FindSurface(p.X, p.Y, out float height, out _))
                    markers.Add(new(CreateScale(.13f) * CreateRotationY(next * 1.9f) * CreateTranslation(p.X, height + .01f, p.Y), new(4.2f, 3.3f, 1.9f, 1)));
            }
            passed += length;
        }
        if (markers.Count > 0) scene.Batches.Add(new(_marker, [.. markers]) { Passes = RenderPass.Color, Id = "route" });
    }

    // How far along its route the courier is.
    private static float Travelled(NavPath path, Vector3 feet)
    {
        float best = float.PositiveInfinity, at = 0, passed = 0;
        for (int i = 1; i < path.Points.Count; i++)
        {
            Vector2 a = new(path.Points[i - 1].X, path.Points[i - 1].Z), b = new(path.Points[i].X, path.Points[i].Z), p = new(feet.X, feet.Z);
            float length = Vector2.Distance(a, b);
            float t = length == 0 ? 0 : Math.Clamp(Vector2.Dot(p - a, b - a) / (length * length), 0, 1);
            float distance = Vector2.Distance(Vector2.Lerp(a, b, t), p);
            if (distance < best) (best, at) = (distance, passed + t * length);
            passed += length;
        }
        return at;
    }

    private void House(Scene scene, Vector3 at, bool depot, bool cold)
    {
        // Beside the goal, so the courier can stand on it.
        var place = CreateRotationY(depot ? .06f : -.04f) * CreateTranslation(at + new Vector3(-1, 0, -5));
        foreach (var part in (depot ? _depot : _village).Solid) scene.Batches.Add(new(part, [new(place, Vector4.One)]) { Id = "house" });
        scene.Batches.Add(new((cold ? _warm : _dark)[depot ? 1 : 0], [new(place, Vector4.One)]) { Id = "window" });
        Instance[] barrels = [new(CreateScale(1.05f) * CreateRotationY(.4f) * CreateTranslation(1.75f, -.02f, 2.25f) * place, Vector4.One),
            new(CreateRotationY(2.1f) * CreateRotationZ(.03f) * CreateTranslation(-1.95f, -.05f, 2.35f) * place, new(.85f, .8f, .75f, 1))];
        foreach (var part in _barrel) scene.Batches.Add(new(part, barrels) { Id = "barrel" });
    }

    // The stoves burn in the last weeks of winter and again from autumn on.
    private void Smoke(Scene scene, ProjectGame game, float seconds)
    {
        VisualEmitter Chimney(bool depot, uint seed) => new(EffectLibrary.Smoke(.5f, .55f), seed, game.Place(depot) + new Vector3(-2.35f, 5.65f, -5.55f), Almanac.TickOf(.6) / 60f);
        _villageSmoke ??= Chimney(false, 5);
        _depotSmoke ??= Chimney(true, 6);
        var wind = scene.Wind!.Velocity * .5f;
        foreach (var smoke in (ReadOnlySpan<VisualEmitter>)[_villageSmoke, _depotSmoke])
        {
            smoke.Wind = new(wind.X, 0, wind.Y);
            smoke.Advance(seconds);
            smoke.Draw(scene);
        }
    }

    // A dial with the four seasons. The year begins at the top with spring.
    private void Calendar(Scene scene, float aspect, double tick)
    {
        _hud.Begin(aspect);
        var center = new Vector2(38, _hud.Height - 38);
        float year = Almanac.Season(tick).Year;
        ReadOnlySpan<Vector4> colors = [new(.62f, .85f, .4f, 1), new(.98f, .8f, .3f, 1), new(.93f, .45f, .16f, 1), new(.75f, .87f, .98f, 1)];
        int now = (int)(year * 4);
        _hud.Panel(new(12, _hud.Height - 64, 52, 52), new(new(.03f, .04f, .05f, .5f)) { Radius = 26 });
        for (int i = 0; i < 4; i++)
            _hud.Arc(center, 20, -PI / 2 + i * PI / 2 + .05f, PI / 2 - .1f, i == now ? 6 : 3, colors[i] with { W = i == now ? 1 : .55f });
        var (sin, cos) = SinCos(year * Tau);
        _hud.Line(center, center + new Vector2(sin, -cos) * 15, 2, Vector4.One, LineCap.Round);
        _hud.AppendTo(scene);
    }
}
