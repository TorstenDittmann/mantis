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
    private static readonly Vector4 Coat = new(.62f, .16f, .07f, 1), Trousers = new(.07f, .08f, .13f, 1), Skin = new(.62f, .4f, .28f, 1),
        Leather = new(.2f, .1f, .045f, 1), Wool = new(.75f, .6f, .2f, 1);

    // The ground of the view. It has the same hills and cut as that of the simulation, which stays small.
    private readonly Terrain _terrain = new(ProjectGame.Height, capacity: 400);
    private readonly TerrainGeometry _ground;
    private readonly TerrainFoliage _plants;
    private readonly Leaves _leaves;
    private readonly Batch _country;
    private readonly VoxelGeometry _wall;
    private readonly MaterialGlobals _globals;
    private readonly Mesh _box = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, .85f) };
    private readonly Mesh _gable = Gable();
    private readonly Hud _hud = new(640, 360);
    private VisualEmitter? _villageSmoke, _depotSmoke;
    private readonly Dictionary<Mesh, Mesh> _bricks = [];
    private bool _cut;

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        _plants = Plants.Create(game, _terrain, assets);
        _leaves = new(game, _terrain);
        _ground = new(_terrain)
        {
            Materials = game.Materials,
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))
                .With("sward", GroundTextures.Turf).With("stone", GroundTextures.Stone).With("earth", GroundTextures.Earth),
        };
        _country = new(Country.Create(assets.Surface("land").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f))), [new(Identity, Vector4.One)])
            { Passes = RenderPass.Color, Id = "country" };
        _wall = new(game.Voxels, id => id == 1 ? new(.42f, .2f, .12f, 1) : new(.31f, .15f, .09f, 1));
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

        var target = feet + new Vector3(11, 3.4f, -5.5f);
        var eye = target + new Vector3(-31, 11.2f, 15.5f);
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
        House(scene, game.Place(false), new(.4f, .1f, .06f, 1), cold);
        House(scene, game.Place(true), new(.07f, .15f, .3f, 1), cold);
        Courier(scene, game, feet, blend, conditions.Temperature < 6);
        Route(scene, game, feet);
        Smoke(scene, game, seconds);
        Calendar(scene, aspect, tick);
        return scene;
    }

    // Voxel meshes have no physical material, so give each its own copy that does.
    private void Wall(Scene scene)
    {
        int first = scene.Batches.Count;
        _wall.AppendVisible(scene);
        for (int i = first; i < scene.Batches.Count; i++)
        {
            var batch = scene.Batches[i];
            if (!_bricks.TryGetValue(batch.Mesh, out var bricks))
                _bricks.Add(batch.Mesh, bricks = new(batch.Mesh.Vertices, batch.Mesh.Indices) { Material = new PbrMaterial(Vector4.One, 0, .9f) });
            scene.Batches[i] = batch with { Mesh = bricks };
        }
    }

    private static float Mist(float year) => Rise(.5f, .64f, year) * (1 - Rise(.72f, .8f, year)) * .55f;
    private static float Rise(float a, float b, float x) => (x = Math.Clamp((x - a) / (b - a), 0, 1)) * x * (3 - 2 * x);

    // The ground and the far woods do not read the season. They get the colors that grass and trees have today.
    private void Paint(Season season, float snow)
    {
        var middle = (season with { Spread = 0 }).At(default);
        _globals["turf"] = new(middle.Tint(-1, Plants.Straw), snow);
        Vector3 leaves = default, bark = new(.075f, .06f, .05f);
        foreach (var kind in Plants.Kinds) leaves += kind.Leaf * middle.Tint(.5f, kind.Autumn) / Plants.Kinds.Length;
        _globals["woods"] = new(Vector3.Lerp(bark, leaves * .8f, middle.Leaves), 0);
    }

    private void Route(Scene scene, ProjectGame game, Vector3 feet)
    {
        // The rest of the route as markers on the ground.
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
                    markers.Add(new(CreateScale(.2f, .1f, .2f) * CreateTranslation(p.X, height + .08f, p.Y), new(1, .72f, .3f, 1)));
            }
            passed += length;
        }
        if (markers.Count > 0) scene.Batches.Add(new(_box, [.. markers]) { Passes = RenderPass.Color, Id = "route" });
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

    private void Courier(Scene scene, ProjectGame game, Vector3 feet, float blend, bool scarf)
    {
        var (facing, walked) = game.Stride(blend);
        // Larger than life, so that it can be seen from here.
        var place = CreateScale(1.25f) * CreateRotationY(facing) * CreateTranslation(feet);
        float swing = .75f * Sin(walked * 1.5f) * Math.Clamp(Vector3.Distance(game.Feet(1), game.Feet(0)) / .06f, 0, 1), bob = .04f * Abs(Cos(walked * 1.5f));
        void Part(Vector3 center, Vector3 size, Vector4 color, float tilt = 0, float pivot = 0) => scene.Batches.Add(new(_box,
            [new(CreateScale(size) * CreateTranslation(center - new Vector3(0, pivot, 0)) * CreateRotationX(tilt) * CreateTranslation(0, pivot + bob, 0) * place, color)]) { Id = "courier" });
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Part(new(.12f * side, .38f, 0), new(.17f, .76f, .2f), Trousers, swing * side, .75f);
            Part(new(.31f * side, .98f, 0), new(.13f, .58f, .16f), Coat, -swing * side, 1.24f);
        }
        Part(new(0, .98f, 0), new(.46f, .66f, .28f), Coat);
        Part(new(0, 1.47f, .01f), new(.26f, .28f, .26f), Skin);
        Part(new(0, 1.64f, 0), new(.4f, .05f, .4f), Leather);
        Part(new(0, 1.71f, 0), new(.27f, .12f, .27f), Leather);
        if (scarf) Part(new(0, 1.32f, .01f), new(.34f, .11f, .34f), Wool);
        // A full bag on the way out.
        Part(new(.05f, .95f, -.27f), game.Outbound ? new(.46f, .5f, .28f) : new(.4f, .34f, .12f), Leather);
    }

    private void House(Scene scene, Vector3 at, Vector4 roof, bool cold)
    {
        // Beside the goal, so the courier can stand on it.
        at += new Vector3(-1, 0, -5);
        Vector4 plaster = new(.55f, .48f, .38f, 1), beam = new(.13f, .075f, .04f, 1), stone = new(.25f, .24f, .22f, 1);
        Box(scene, at + new Vector3(0, .8f, 0), new(4.6f, 3.6f, 3.6f), plaster);
        Box(scene, at + new Vector3(0, .1f, 0), new(4.75f, .9f, 3.75f), stone);
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
            foreach (int z in (ReadOnlySpan<int>)[-1, 1]) Box(scene, at + new Vector3(2.25f * x, .9f, 1.75f * z), new(.2f, 3.5f, .2f), beam);
        scene.Batches.Add(new(_gable, [new(CreateScale(4.5f, 1.9f, 3.55f) * CreateTranslation(at + new Vector3(0, 2.6f, 0)), plaster)]) { Id = "gable" });
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            scene.Batches.Add(new(_box, [new(CreateScale(5.4f, .16f, 2.85f) * CreateRotationX(side * .815f) * CreateTranslation(at + new Vector3(0, 3.55f, side * .98f)), roof)]) { Id = "roof" });
        Box(scene, at + new Vector3(-1.35f, 4.25f, -.55f), new(.6f, 1.7f, .6f), stone);
        Box(scene, at + new Vector3(.9f, 1.1f, 1.8f), new(.95f, 1.9f, .12f), beam);
        foreach (var (p, size) in (ReadOnlySpan<(Vector3, Vector3)>)[(new(-.95f, 1.45f, 1.8f), new(.95f, .8f, .1f)), (new(-2.3f, 1.45f, 0), new(.1f, .8f, .95f)), (new(2.3f, 1.45f, 0), new(.1f, .8f, .95f))])
        {
            Box(scene, at + p, size + (size.X > size.Z ? new Vector3(.2f, .2f, -.02f) : new Vector3(-.02f, .2f, .2f)), beam);
            scene.Batches.Add(new(cold ? Warm : Dark, [new(CreateScale(size) * CreateTranslation(at + p), Vector4.One)]) { Id = "window" });
        }
    }

    private static readonly Mesh Warm = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.3f, .2f, .1f, 1), 0, .4f, new(1.6f, .75f, .22f)) };
    private static readonly Mesh Dark = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.05f, .07f, .09f, 1), 0, .15f) };

    // The wall below a roof: a prism one unit wide, high and deep on its base.
    private static Mesh Gable()
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        foreach (float x in (ReadOnlySpan<float>)[-.5f, .5f])
        {
            uint first = (uint)vertices.Count;
            foreach (var p in (ReadOnlySpan<Vector3>)[new(x, 0, -.5f), new(x, 1, 0), new(x, 0, .5f)]) vertices.Add(new(p, new(2 * x, 0, 0), Vector4.One, default));
            indices.AddRange(x > 0 ? [first, first + 1, first + 2] : [first, first + 2, first + 1]);
        }
        return new([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .85f) };
    }

    // The stoves burn in the last weeks of winter and again from autumn on.
    private void Smoke(Scene scene, ProjectGame game, float seconds)
    {
        VisualEmitter Chimney(bool depot, uint seed) => new(EffectLibrary.Smoke(.5f, .55f), seed, game.Place(depot) + new Vector3(-2.35f, 5.2f, -5.55f), Almanac.TickOf(.6) / 60f);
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
        _hud.Panel(new(12, _hud.Height - 64, 140, 52), new(new(.03f, .04f, .05f, .5f)) { Radius = 26 });
        for (int i = 0; i < 4; i++)
            _hud.Arc(center, 20, -PI / 2 + i * PI / 2 + .05f, PI / 2 - .1f, i == now ? 6 : 3, colors[i] with { W = i == now ? 1 : .55f });
        var (sin, cos) = SinCos(year * Tau);
        _hud.Line(center, center + new Vector2(sin, -cos) * 15, 2, Vector4.One, LineCap.Round);
        _hud.Text(70, _hud.Height - 45, Almanac.Name(tick).ToUpperInvariant(), Vector4.One, 2);
        _hud.AppendTo(scene);
    }

    private void Box(Scene scene, Vector3 center, Vector3 size, Vector4 color) =>
        scene.Batches.Add(new(_box, [new Instance(CreateScale(size) * CreateTranslation(center), color)]));
}
