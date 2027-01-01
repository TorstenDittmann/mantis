using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Lights and draws the crossing. Everything follows from the game and its tick, so a seek shows the same picture.</summary>
internal sealed class View : IDisposable
{
    /// <summary>The Gobi in the middle of October. The way leads south, so the sun stands ahead on the right and sets there.</summary>
    private static readonly DaySky Sky = new(new() { Latitude = 44, DayOfYear = 288, Ground = new(.30f, .21f, .13f), Adaptation = .82f });

    /// <summary>The ger of the camp.</summary>
    public static readonly Vector2 Ger = new(7, Land.Camp + 8);

    /// <summary>The hull of a stone. All three scans fit it well enough for a tire.</summary>
    private static readonly Vector3[] Corners = [new(-.9f, -.5f, -.6f), new(.85f, -.5f, -.7f), new(.95f, -.4f, .5f), new(-.7f, -.5f, .8f), new(-.7f, .45f, -.4f), new(.5f, .6f, -.4f), new(.45f, .42f, .55f), new(-.4f, .6f, .4f)];

    public static ConvexHull Hull(float size) => ConvexHull.FromPoints([.. Corners.Select(c => c * size)]);

    private readonly TerrainGeometry _tiles;
    private readonly LooseGeometry _ground;
    private readonly MaterialGlobals _globals;
    private readonly Scene _scene = new();
    private readonly HashSet<TerrainTile> _ready = [];
    private readonly List<Batch> _still = [];
    private readonly Stones[] _stones;
    private readonly (string Id, Mesh Mesh, RenderPass Passes)[] _body, _wheel, _axle;
    private readonly Mesh _lampOn, _tailOn, _puff, _flakes;
    private readonly ShaderMaterial _tread;
    private readonly Instruments _instruments = new();
    // The prints in pieces, by their first step, how many they have and whether they fade at their beginning.
    private Dictionary<(Vector3, int, bool), Mesh> _prints = [], _printsBefore = [];
    private readonly List<Mesh> _printed = [];
    private int _changes = -1;
    private readonly List<(Instance Card, Vector4 Data)> _puffs = [];

    public static float Hour(float progress) => 15.35f + 1.9f * Land.Smooth(progress * .98f + .02f * progress);

    public View(ProjectGame game)
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _globals = assets.CreateGlobals();
        _globals.SetTexture("rock", Scenes.Ground("rock"));
        _globals.SetTexture("firn", Scenes.Ground("snow"));
        // Untouched ground. The shader reads what the wheels did from the same color.
        var calm = new Vector4(0, 0, .5f, 1);
        _tiles = new(game.Terrain, (_, _) => calm)
        {
            Materials = Land.Ground,
            Shading = assets.Surface("ground").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f)).With("sand", Scenes.Ground("sand")).With("crust", Scenes.Ground("crust")).With("mire", Scenes.Ground("mire")),
        };
        _ground = new(game.Loose, _tiles, static (_, spot) => new(
            Math.Clamp(spot.Pressed * 7, 0, 1), Math.Clamp(spot.Loosened * 5, 0, 1), Math.Clamp(.5f + spot.Rise * .5f, 0, 1), 1));

        // ---- Things
        TextureMap metal = Scenes.Ground("metal"), planks = Scenes.Ground("planks"), linen = Scenes.Ground("linen"), wool = Scenes.Ground("wool");
        var stuff = assets.Surface("stuff");
        ShaderMaterial Look(TextureMap grain, float size, float strength, float rough, float shine, float relief, float dirt, PbrMaterial? factors = null) =>
            stuff.CreateMaterial(factors ?? new PbrMaterial(Vector4.One, 0, .8f)).With("grain", grain).With("look", new Vector4(size, strength, rough, shine)).With("wear", new Vector4(relief, dirt, 0, 0));
        ShaderMaterial Lamp(float strength) => stuff.CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f)).With("grain", metal).With("look", new Vector4(1, .1f, .2f, 0)).With("wear", new Vector4(0, 0, strength, 0));
        var glass = stuff.CreateMaterial(new PbrMaterial(Vector4.One, 0, .05f)).With("grain", metal).With("wear", new Vector4(0, .2f, 0, .62f));
        var looks = new Dictionary<string, ShaderMaterial>
        {
            ["paint"] = Look(metal, 1.6f, .55f, .42f, 0, .004f, 1), ["steel"] = Look(metal, .9f, 1, .58f, .35f, .006f, 1), ["rubber"] = Look(wool, .5f, .4f, .88f, 0, .002f, 1.1f),
            ["mirror"] = Look(metal, 1, .1f, .06f, 1, 0, .2f), ["canvas"] = Look(linen, .55f, 1, .95f, 0, .004f, .8f, new PbrMaterial(Vector4.One, 0, .95f) { Translucency = new(.10f, .08f, .055f) }),
            ["wood"] = Look(planks, 1.1f, 1, .85f, 0, .012f, .9f), ["felt"] = Look(wool, .5f, 1.3f, 1, 0, .012f, .6f), ["wool"] = Look(wool, .9f, 1.2f, 1, 0, .02f, 0),
            ["rope"] = Look(linen, .05f, 1.4f, .95f, 0, .002f, .5f), ["metal"] = Look(metal, .7f, 1.1f, .6f, .5f, .005f, 0), ["glass"] = glass,
            ["lamp"] = Lamp(0), ["amber"] = Lamp(.03f), ["tail"] = Lamp(0), ["glow"] = Lamp(1),
        };
        (string, Mesh, RenderPass)[] Dress(string file, string part, bool dirty = true) => [.. looks.Keys.Where(k => Scenes.Has(file, $"{part}-{k}")).Select(k =>
        {
            var look = looks[k];
            if (!dirty && k is "wood" or "canvas") look = look.With("wear", new Vector4(.012f, 0, 0, 0));
            return ($"{part} {k}", Shade(Scenes.Part(file, $"{part}-{k}"), look), k == "glass" ? RenderPass.Transparent : k is "lamp" or "amber" or "tail" or "mirror" or "glow" ? RenderPass.Color : RenderPass.Both);
        })];
        _body = Dress("truck", "body");
        _wheel = Dress("truck", "wheel");
        _axle = Dress("truck", "axle");
        _lampOn = Shade(Scenes.Part("truck", "body-lamp"), Lamp(9));
        _tailOn = Shade(Scenes.Part("truck", "body-tail"), Lamp(3.5f));

        float camp = Land.Height(Ger.X, Ger.Y);
        var here = CreateRotationY(.42f) * CreateTranslation(Ger.X, camp + .1f, Ger.Y);
        foreach (string part in (ReadOnlySpan<string>)["ger", "yard"])
            foreach (var (id, mesh, passes) in Dress("camp", part, false))
                _still.Add(new(mesh, [new(here, id.EndsWith("glow", StringComparison.Ordinal) ? new(3.4f, 1.55f, .5f, 1) : Vector4.One)]) { Passes = passes, Id = id });

        // ---- The poles stand to the left of the way, each in a heap of stones.
        var poles = Land.Poles.Select(i => Pole(Land.Way[i])).ToArray();
        foreach (string k in (ReadOnlySpan<string>)["wood", "rope"])
            _still.Add(new(Shade(Scenes.Part("camp", "pole-" + k), looks[k].With("wear", new Vector4(.012f, 0, 0, 0))), [.. poles.Select((p, i) => new Instance(CreateRotationZ(.05f * Sin(i * 2f)) * CreateTranslation(p), Vector4.One))]) { Id = "pole " + k });
        var silk = assets.Surface("scarf").CreateMaterial(new PbrMaterial(Vector4.One, 0, .55f) { Translucency = new(.10f, .25f, .6f) });
        _still.Add(new(Shade(Scenes.Part("camp", "pole-scarf"), silk), [.. poles.Select(p => new Instance(CreateTranslation(p), Vector4.One))]) { Id = "scarves" });

        // ---- Stones: those that stop a tire, those of the heaps and pebbles.
        var stone = assets.Surface("stone").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f));
        var stones = new List<Instance>[4];
        var pebbles = new List<Instance>[4];
        for (int i = 0; i < 4; i++) (stones[i], pebbles[i]) = ([], []);
        foreach (var b in Land.Boulders())
        {
            var turn = CreateFromQuaternion(Quaternion.Normalize(new(0, b.Turn - 3, 0, 1)));
            stones[b.Kind].Add(new(CreateScale(b.Size) * turn * CreateTranslation(b.At.X, Land.Height(b.At.X, b.At.Y) + b.Size * .1f, b.At.Y), Tone(b.At.Y, b.Turn)));
        }
        for (int i = 0; i < poles.Length; i++)
            for (int k = 0; k < 26; k++)
            {
                float a = k * 2.4f, away = .16f + .115f * Sqrt(k) * 1.35f, size = .11f + .12f * SeededNoise.At(k, i, 3), x = poles[i].X + Sin(a) * away, z = poles[i].Z + Cos(a) * away;
                (k < 12 ? stones : pebbles)[k % 4].Add(new(CreateScale(size, size * 1.1f, size) * CreateRotationX(a) * CreateRotationY(a * 1.7f) * CreateTranslation(x, Land.Height(x, z) + MathF.Max(0, .42f - away * .62f), z), Tone(poles[i].Z, k % 6)));
            }
        for (int i = 0; i < 1500; i++)
        {
            float z = 268 + 390 * SeededNoise.At(i, 1, 9), side = SeededNoise.At(i, 2, 9) * 2 - 1, x = Land.Center(z) + side * MathF.Abs(side) * 60, size = .03f + .15f * Pow(SeededNoise.At(i, 3, 9), 4);
            if (Land.Height(x, z) is var y) pebbles[i % 4].Add(new(CreateScale(size) * CreateRotationY(i) * CreateTranslation(x, y + size * .1f, z), Tone(z, i % 6)));
        }
        _stones = [.. Enumerable.Range(0, 4).Select(i =>
        {
            var coarse = Scenes.Part("camp", $"stone{i}1-rock");
            return new Stones([.. new[] { Scenes.Part("camp", $"stone{i}0-rock"), coarse, MeshReducer.Simplify(coarse, 130), MeshReducer.Simplify(coarse, 40) }.Select(m => Shade(m, stone))], [.. stones[i]], [.. pebbles[i]]);
        })];

        _still.Add(new(Country(assets.Surface("land").CreateMaterial(new PbrMaterial(Vector4.One, 0, .95f)).With("recede", new Vector4(Land.Radius - 62, Land.Radius - 18, 0, 0))), [new(Identity, Vector4.One)]) { Passes = RenderPass.Color, Id = "country" });
        _puff = Card(assets.Surface("puff").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Scatter = new(.5f, .5f, .5f), ScatterDepth = 1 }));
        _flakes = Flakes(assets.Surface("flake").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)));
        _tread = assets.Surface("tread").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f));

        _scene.Globals = _globals;
        _scene.ClearColor = new(.5f, .6f, .7f, 1);
        _scene.SunShadows = new SunShadows { Cascades = 4, Distance = 150, Resolution = 2048, Softness = .04f, CasterReach = 90, ContactLength = .25f };
        _scene.AmbientOcclusion = new(1.2f, .8f, 6) { HalfResolution = true };
        _scene.Bloom = new(1.5f, .14f, .7f);
        _scene.Temporal = new(.9f) { ShareDepth = true };
        _scene.LodPixelError = 1.3f;
        _scene.Grading = new(.02f, 0, 1.09f, 1.05f);
    }

    private static Vector4 Tone(float z, float pick) => new(new Vector3(.8f + pick * .07f) * new Vector3(1, .97f + pick % 2 * .03f, .94f), Land.Smooth((z - 425) / 30));

    private static Mesh Shade(Mesh mesh, ShaderMaterial look)
    {
        mesh = Geometry.RemoveDegenerateTriangles(mesh);
        return new(mesh.Vertices, mesh.Indices) { Shading = look };
    }

    internal static Vector3 Pole(Vector2 way)
    {
        float x = way.X + 4.4f;
        return new(x, Land.Height(x, way.Y), way.Y);
    }

    public void Dispose()
    {
        _ground.Dispose();
        _tiles.Dispose();
    }

    private static Matrix4x4 Frame(JointPose pose) => CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position);

    public Scene Draw(ProjectGame game, float blend, float aspect, double tick, bool wait)
    {
        var camera = Film.On ? Film.Camera(game, blend, tick) : game.Camera(blend);
        float progress = game.Progress, seconds = (float)(tick / 60), cold = Land.Smooth((camera.Eye.Z - 400) / 60);
        var sky = Sky.At(Hour(progress), new SkyWeather(Haze: .10f));
        int width = (int)(1080 * aspect);
        _scene.Batches.Clear();
        _scene.ViewProjection = camera.ViewProjection(aspect, .12f, 5200);
        _scene.CameraShot = game.Cuts;
        _scene.Lighting = new(Lighting.DirectionalShadow(camera.Eye, sky.LightDirection, 60), new(camera.Eye, seconds), new(sky.LightDirection, 1), default, new(Haze(sky, 1), .00009f));
        _scene.HazeAway = Haze(sky, -1);
        _scene.Atmosphere = new()
        {
            Density = .0022f, Height = camera.Eye.Y - 4, Falloff = .045f, Anisotropy = .66f, Distance = 160, SunIntensity = .9f, HalfResolution = true,
            Albedo = Vector3.Lerp(new(.96f, .88f, .78f), new(.90f, .93f, .97f), cold),
            Clouds = new CloudLayer { Coverage = .34f, Base = 1500, Thickness = 420, FeatureSize = 1500, Towers = .12f, Density = .012f, Wind = new(4, 9), Shadow = .25f }
        };
        var wind = ProjectGame.Weather.Wind(tick);
        _scene.Wind = wind;
        sky.Apply(_scene, -.35f + .15f * cold - .75f * Land.Smooth((progress - .8f) / .2f));
        _ground.AppendVisible(_scene, width, 1080);
        Prepare(game.Terrain, LodProjection.Create(_scene.ViewProjection, width, 1080, _scene.LodPixelError));
        _scene.Batches.AddRange(_still);
        foreach (var kind in _stones) kind.Append(_scene.Batches, camera.Eye);
        _globals["sunward"] = new(sky.SunDirection, 0);
        _globals["heart"] = new(game.Vehicle.Body.Position, 0);
        Truck(game, blend, sky);
        Prints(game);
        Air(game, camera.Eye, seconds, tick, cold);
        if (!Film.On) _instruments.Draw(_scene, game, aspect, tick);
        return _scene;
    }

    // The air takes the color of the sky above the horizon, on the side of the sun and across from it.
    private static Vector3 Haze(DaySky.Frame sky, float side)
    {
        var toward = Vector3.Normalize(sky.SunDirection with { Y = 0 }) * side;
        var light = sky.Radiance(Vector3.Normalize(toward + new Vector3(0, .07f, 0)));
        return new(Pow(light.X, 1 / 2.2f), Pow(light.Y, 1 / 2.2f), Pow(light.Z, 1 / 2.2f));
    }

    // The ground mixes its materials for each tile once. Do that for one more tile in every frame, before it comes into view.
    private void Prepare(Terrain terrain, in LodProjection projection)
    {
        _ready.RemoveWhere(tile => !terrain.Contains(tile));
        foreach (var tile in terrain.Tiles)
        {
            if (!_ready.Add(tile)) continue;
            _tiles.Get(tile, projection);
            return;
        }
    }

    private void Truck(ProjectGame game, float blend, DaySky.Frame sky)
    {
        var pose = game.Pose(0, blend);
        var frame = Frame(pose);
        var up = Vector3.Transform(Vector3.UnitY, pose.Rotation);
        _globals["plumb"] = new(up, Vector3.Dot(pose.Position, up) - .3f);
        // Dust settles in the dunes, mud sprays on the lake, and snow covers both.
        float z = game.Along;
        _globals["soil"] = new(.35f + .45f * Land.Smooth(z / 220), .9f * Land.Smooth((z - 285) / 70) * (1 - .35f * Land.Smooth((z - 480) / 100)), .85f * Land.Smooth((z - 440) / 130), 0);
        bool lit = game.Progress > .52f;
        Instance[] here = [new(frame, new(1, .93f, .78f, 1))];
        foreach (var (id, mesh, passes) in _body)
        {
            var part = lit ? id switch { "body lamp" => _lampOn, "body tail" => _tailOn, _ => mesh } : mesh;
            _scene.Batches.Add(new(part, here) { Passes = passes, Id = id });
        }
        var wheels = new Matrix4x4[game.Vehicle.WheelCount];
        for (int i = 0; i < wheels.Length; i++) wheels[i] = Frame(game.Pose(1 + i, blend));
        foreach (var (id, mesh, passes) in _wheel)
            _scene.Batches.Add(new(mesh, [.. wheels.Select((w, i) => new Instance((i % 2 == 1 ? CreateRotationY(PI) : Identity) * w, Vector4.One))]) { Passes = passes, Id = id });
        // An axle joins the two hubs, wherever the springs have them.
        var axles = new Instance[2];
        for (int i = 0; i < 2; i++)
        {
            Vector3 a = wheels[i * 2].Translation, b = wheels[i * 2 + 1].Translation, x = Vector3.Normalize(a - b), y = Vector3.Normalize(up - x * Vector3.Dot(up, x)), forward = Vector3.Cross(x, y), m = (a + b) / 2;
            axles[i] = new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, forward.X, forward.Y, forward.Z, 0, m.X, m.Y, m.Z, 1), Vector4.One);
        }
        foreach (var (id, mesh, passes) in _axle) _scene.Batches.Add(new(mesh, axles) { Passes = passes, Id = id });

        var lights = new List<LocalLight>();
        if (lit)
        {
            float power = Land.Smooth((game.Progress - .52f) / .2f);
            foreach (float side in (ReadOnlySpan<float>)[-.73f, .73f])
            {
                lights.Add(LocalLight.Spot(Vector3.Transform(new(side, .47f, 2.75f), frame), new Vector3(1, .84f, .60f) * (6 + 60 * power), 60, Vector3.TransformNormal(new(side * .06f, -.085f, 1), frame), .16f, .44f, shadows: side > 0));
                // A little of the rear lamps' red light catches in the ruts at dusk.
                lights.Add(LocalLight.Point(Vector3.Transform(new(CopySign(.87f, side), .15f, -2.89f), frame),
                    new Vector3(.34f, .016f, .006f) * power, 2.2f) with { Specular = 0 });
            }
        }
        float camp = Land.Height(Ger.X, Ger.Y);
        if (Vector3.Distance(pose.Position, new(Ger.X, camp, Ger.Y)) < 160)
        {
            var place = CreateRotationY(.42f) * CreateTranslation(Ger.X, camp + .1f, Ger.Y);
            lights.Add(LocalLight.Point(Vector3.Transform(new(-1.22f, 1.44f, -3.75f), place), new Vector3(1, .52f, .19f) * 1.6f, 11, shadows: true));
            lights.Add(LocalLight.Area(Vector3.Transform(new(0, .8f, -2.95f), place), new Vector3(1, .47f, .15f) * 1.2f, 8, Vector3.TransformNormal(-Vector3.UnitZ, place), .5f, 1.2f));
        }
        _scene.LocalLights = [.. lights];
    }

    // The prints of the rear tires as strips along the bottom of each rut. A strip comes in pieces, and only the piece with the newest steps
    // changes, because the ground under a print stays as it is once the truck has gone on.
    // The opening has no tire trail yet. Prepare the same transparent strip in the opening light
    // while the loading bar is up, without adding a mark to the drive.
    public Scene WithTirePrints(ProjectGame game, float aspect, double tick)
    {
        var scene = Draw(game, 1, aspect, tick, wait: true);
        var at = game.Vehicle.Body.Position;
        var side = Vector3.UnitX * (game.Pressure.Width * .5f);
        var first = new Marks.Step(at, side, 1, 0, Marks.Kind.Sand, false);
        var last = first with { At = at + Vector3.UnitZ, Along = 1 };
        if (Strip(game.Terrain, [first, last], 0, 2) is { } strip) scene.Batches.Add(PrintBatch(strip));
        return scene;
    }

    private static Batch PrintBatch(Mesh mesh) => new(mesh, _here) { Passes = RenderPass.Transparent, Id = "prints", StaticTransforms = true };

    private void Prints(ProjectGame game)
    {
        var marks = game.Marks;
        if (_changes != marks.Changes)
        {
            _changes = marks.Changes;
            _printed.Clear();
            (_prints, _printsBefore) = (_printsBefore, _prints);
            _prints.Clear();
            foreach (var trail in marks.Trails)
                for (int first = 0; first < trail.Count - 1; first += Marks.Piece)
                {
                    int count = Math.Min(Marks.Piece + 1, trail.Count - first);
                    var key = (trail[first].At, count, first == 0);
                    if (first + count > trail.Count - 6 || !_printsBefore.TryGetValue(key, out var mesh)) mesh = Strip(game.Loose.Surface, trail, first, count);
                    if (mesh == null) continue;
                    _prints[key] = mesh;
                    _printed.Add(mesh);
                }
        }
        foreach (var mesh in _printed) _scene.Batches.Add(PrintBatch(mesh));
    }

    private static readonly Instance[] _here = [new(Identity, Vector4.One)];

    private Mesh? Strip(Terrain ground, List<Marks.Step> trail, int first, int count)
    {
        var vertices = new Vertex[count * 5];
        var indices = new List<uint>(count * 24);
        for (int i = 0; i < count; i++)
        {
            float worn = Math.Clamp((first + i) / 40f, 0, 1);
            Lay(ground, trail[first + i], worn, vertices.AsSpan(i * 5, 5));
            if (i == 0 || trail[first + i - 1].Gap) continue;
            uint at = (uint)i * 5;
            for (uint k = 0; k < 4; k++) indices.AddRange([at + k - 5, at + k - 4, at + k + 1, at + k - 5, at + k + 1, at + k]);
        }
        return indices.Count == 0 ? null : new(vertices, [.. indices]) { Shading = _tread };
    }

    private static void Lay(Terrain ground, Marks.Step step, float worn, Span<Vertex> row)
    {
        var way = Vector3.Normalize(Vector3.Cross(step.Side, Vector3.UnitY));
        for (int k = -2; k <= 2; k++)
        {
            var at = step.At + step.Side * (k * .46f);
            at.Y = ground.Height(at.X, at.Z) + .006f;
            row[k + 2] = new(at, Normal(ground, at), new(way.X * .5f + .5f, way.Z * .5f + .5f, (int)step.Kind / 3f, step.Firm * worn), new(k * .5f, step.Along));
        }
    }

    private static Vector3 Normal(Terrain ground, Vector3 p) =>
        Vector3.Normalize(new(ground.Height(p.X - .15f, p.Z) - ground.Height(p.X + .15f, p.Z), .3f, ground.Height(p.X, p.Z - .15f) - ground.Height(p.X, p.Z + .15f)));

    private static readonly Vector3[] Dust = [new(.74f, .57f, .39f), new(.13f, .095f, .065f), new(.86f, .89f, .94f), new(.42f, .40f, .38f)];
    private static readonly Vector3[] Clods = [new(.45f, .285f, .15f), new(.085f, .062f, .044f), new(.80f, .84f, .90f), new(.2f, .2f, .2f)];

    private void Air(ProjectGame game, Vector3 eye, float seconds, double tick, float cold)
    {
        var carried = new Vector3(1.1f, -.25f, 6.6f) * seconds;
        _globals["blown"] = new(carried, .85f);
        _globals["breeze"] = new(1.1f, -.25f, 6.6f, 0);
        float still = 1 - .8f * Land.Smooth((eye.Z - 280) / 30) * (1 - Land.Smooth((eye.Z - 400) / 40));
        _globals["cold"] = new(cold, .22f * still + .35f * cold, 0, 0);
        _scene.Batches.Add(new(_flakes, [new(Identity, Vector4.One)]) { Bounds = new(eye - new Vector3(12, 5, 12), eye + new Vector3(12, 5, 12)), Passes = RenderPass.Transparent, Id = "flakes" });

        var puffs = _puffs;
        puffs.Clear();
        void Add(Vector3 at, Vector2 size, float thick, float torn, float own, float stream, Vector3 color, float clod = 0) =>
            puffs.Add((new(CreateScale(size.X, size.Y, 1) * CreateTranslation(at), new(thick, torn, own, stream)), new(color, clod)));
        foreach (var p in game.Marks.Puffs)
        {
            float age = (float)(tick - p.Tick) / 60, left = 1 - age / p.Life;
            if (age < 0 || left <= 0) continue;
            float own = SeededNoise.At(p.Tick, (int)(p.At.X * 100), 5);
            if (p.Clod)
            {
                var at = p.At + p.Way * age - new Vector3(0, 4.9f * age * age, 0);
                if (at.Y < game.Loose.Surface.Height(at.X, at.Z) - .02f) continue;
                Add(at, new(p.Size), 1, 0, own, 0, Clods[(int)p.Kind], 1);
                continue;
            }
            // Drag slows it, and then it goes with the wind.
            float slow = (1 - Exp(-2.6f * age)) / 2.6f, size = p.Size * (1 + 3.4f * Sqrt(age));
            var place = p.At + p.Way * slow + new Vector3(1.1f, .15f, 5.2f) * ((age - slow) * .5f) + new Vector3(0, size * .25f, 0);
            Add(place, new(size), p.Thick * left * Math.Clamp(age * 14, 0, 1), .75f, own, 0, Dust[(int)p.Kind]);
        }
        // The exhaust breathes at its mouth behind the cab, blacker when the driver steps on it.
        var pose = game.Pose(0, 1);
        var mouth = Vector3.Transform(new(.72f, 1.68f, .68f), pose.Rotation) + pose.Position;
        float pedal = Abs(game.Throttle);
        for (int i = 0; i < 9 && game.Arrived == 0; i++)
        {
            float beat = seconds * 1.5f + i / 9f, age = beat - Floor(beat);
            Add(mouth + new Vector3(.15f, .9f - .3f * age, .9f) * age * 1.1f - game.Vehicle.Body.Velocity * (age * .35f), new(.07f + .42f * age), (.10f + .22f * pedal) * (1 - age) * Math.Clamp(age * 9, 0, 1), .7f, i * .11f + Floor(beat) * .37f % 1, 0, Vector3.Lerp(new(.55f), new(.12f), pedal * .8f));
        }
        // Sand and snow stream low over the ground, each streak in its own cell of the air around the camera. They ask the hard ground for its
        // height, because the loose one is only in memory around the truck.
        const float Room = 60;
        for (int i = 0; i < 60; i++)
        {
            float a = SeededNoise.At(i, 11), b = SeededNoise.At(i, 12), c = SeededNoise.At(i, 13), speed = .75f + .4f * c;
            float x = eye.X + Mod(a * Room + carried.X * speed - eye.X) - Room / 2, z = eye.Z + Mod(b * Room + carried.Z * speed - eye.Z) - Room / 2;
            float off = MathF.Max(Abs(x - eye.X), Abs(z - eye.Z)), rim = 1 - Math.Clamp((off / (Room / 2) - .6f) / .4f, 0, 1), high = .25f + .5f * c * c;
            float loose = z < 272 ? 1 : z < 425 ? .15f : .9f, ground = game.Terrain.Height(x, z), crest = Math.Clamp((ground - game.Terrain.Height(x, z + 5)) * .35f, 0, 1);
            if (rim * loose < .05f || off < 3) continue;
            // Where the ground falls away behind a crest the wind lifts a plume.
            Add(new(x, ground + high * (.4f + 1.3f * crest), z), new(1.6f + 2.2f * b + 2 * crest, high * (1 + 1.6f * crest)), .34f * rim * loose * (.35f + .65f * a) * (.55f + crest), .9f, a, 1, z < 420 ? Dust[0] : Dust[2]);
        }
        // Smoke of the stove.
        var stove = Vector3.Transform(new(.24f, 3.6f, -.18f), CreateRotationY(.42f)) + new Vector3(Ger.X, Land.Height(Ger.X, Ger.Y), Ger.Y);
        if (Vector3.Distance(stove, eye) < 380)
            for (int i = 0; i < 26; i++)
            {
                float beat = seconds / 7 + i / 26f, age = beat - Floor(beat), k = SeededNoise.At(i, (int)Floor(beat), 4);
                Add(stove + new Vector3(.5f * age + (k - .5f) * age, 2.6f * Sqrt(age), 8.5f * age * age + 1.2f * age), new(.14f + 1.5f * age), .42f * (1 - age) * Math.Clamp(age * 20, 0, 1), .8f, k, 0, new(.62f, .63f, .66f));
            }
        if (puffs.Count == 0) return;
        // The farthest first.
        var away = new float[puffs.Count];
        var order = new int[puffs.Count];
        for (int i = 0; i < order.Length; i++) (away[i], order[i]) = (-Vector3.DistanceSquared(puffs[i].Card.Model.Translation, eye), i);
        Array.Sort(away, order);
        var cards = new Instance[order.Length];
        var data = new Vector4[order.Length];
        for (int i = 0; i < order.Length; i++) (cards[i], data[i]) = puffs[order[i]];
        _scene.Batches.Add(new(_puff, cards) { Data = data, Passes = RenderPass.Transparent, SoftDistance = .3f, Id = "puffs" });

        static float Mod(float x) => x - Floor(x / Room) * Room;
    }

    private static Mesh Card(ShaderMaterial shading) => new(
        [.. ((ReadOnlySpan<Vector2>)[new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)]).ToArray().Select(p => new Vertex(new(p, 0), Vector3.UnitZ, Vector4.One, p))], [0, 1, 2, 0, 2, 3]) { Shading = shading };

    private static Mesh Flakes(ShaderMaterial shading)
    {
        const int Count = 6000;
        var vertices = new Vertex[Count * 4];
        var indices = new uint[Count * 6];
        for (int i = 0; i < Count; i++)
        {
            var own = new Vector4(SeededNoise.At(i, 1), SeededNoise.At(i, 2), SeededNoise.At(i, 3), SeededNoise.At(i, 4));
            for (int k = 0; k < 4; k++)
            {
                var at = new Vector2(k is 1 or 2 ? 1 : -1, k > 1 ? 1 : -1);
                vertices[i * 4 + k] = new(new(at, 0), Vector3.UnitZ, own, at);
            }
            uint b = (uint)i * 4;
            ((uint[])[b, b + 1, b + 2, b, b + 2, b + 3]).CopyTo(indices, i * 6);
        }
        return new(vertices, indices) { Shading = shading };
    }

    // Everything beyond the loaded ground as one mesh: fine along the way and ever wider towards the horizon.
    private static Mesh Country(ShaderMaterial shading)
    {
        float[] xs = Line(38), zs = Line(62);
        int w = xs.Length, d = zs.Length;
        var points = new Vector3[w * d];
        Parallel.For(0, d, j =>
        {
            for (int i = 0; i < w; i++) points[j * w + i] = new(xs[i], Land.Height(xs[i], zs[j] + 300), zs[j] + 300);
        });
        var vertices = new Vertex[w * d];
        var indices = new List<uint>();
        for (int j = 0; j < d; j++)
            for (int i = 0; i < w; i++)
            {
                Vector3 p = points[j * w + i], a = points[j * w + Math.Max(i - 1, 0)], b = points[j * w + Math.Min(i + 1, w - 1)], c = points[Math.Max(j - 1, 0) * w + i], e = points[Math.Min(j + 1, d - 1) * w + i];
                var normal = Vector3.Normalize(Vector3.Cross(e - c, b - a));
                var share = Land.Ground.Blend(p.X, p.Z, p.Y, Sqrt(1 - normal.Y * normal.Y) / normal.Y);
                vertices[j * w + i] = new(p, normal, new(share.X, share.Y, share.Z, 1), new(p.X, p.Z));
                if (i == 0 || j == 0) continue;
                uint k = (uint)(j * w + i), up = k - (uint)w;
                indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
            }
        return new(vertices, [.. indices]) { Shading = shading };

        static float[] Line(int even)
        {
            const int Half = 105;
            var at = new float[2 * Half + 1];
            float step = 9;
            for (int i = 1; i <= Half; i++)
            {
                if (i > even) step *= 1.055f;
                (at[Half + i], at[Half - i]) = (at[Half + i - 1] + step, at[Half - i + 1] - step);
                if (at[Half + i] > 5200) step = 60;
            }
            return at;
        }
    }
}
