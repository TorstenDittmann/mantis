using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    public override string Title => "Glasshouse";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Shot.Length;
    public override Replay<GameInput> Replay { get; } = new([new(Shot.Length, GameInput.None)]);
    private Shot _shot;
    private Conservatory? _garden;

    protected override void OnReset() => _shot = Shot.At(0);
    protected override void OnTick(GameInput input)
    {
        _shot = Shot.At(Tick);
        if (Tick == Shot.Length / 2) Emit(new("approached", "armillary"));
        if (IsComplete) Emit(new("returned", "camera"));
    }

    private static float Q(float n) => Round(n, 3);
    public override JsonObject State => new()
    {
        ["camera"] = new JsonObject
        {
            ["x"] = Q(_shot.Eye.X), ["y"] = Q(_shot.Eye.Y), ["z"] = Q(_shot.Eye.Z)
        },
        ["armillary"] = new JsonObject { ["rotation"] = Q(_shot.Phase) },
        ["tint"] = new JsonObject { ["r"] = Q(_shot.Tint.X), ["g"] = Q(_shot.Tint.Y), ["b"] = Q(_shot.Tint.Z) }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_garden ??= new()).Draw(Shot.At(TickAt(blend)), aspect);
}

// The clock is absolute so a seek, a live frame between two ticks and a replay share the same pose.
internal readonly record struct Shot(float Phase, Vector3 Eye, Vector3 Target, Vector3 Tint)
{
    public const int Length = 960;
    public static Shot At(double tick)
    {
        double a = tick % Length * (Math.Tau / Length);
        float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
        return new((float)a, new(1.11f * s, 1.89f - .5f * c + .24f * c * s, 4.25f + 5.5f * c),
            new(.27f * s, 2.76f + .26f * c, -6.6f), new(.915f + .085f * c, .96f, .90f - .10f * c));
    }
}

internal sealed partial class Conservatory
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.6f, .53f, -.97f));
    private static readonly Vector3 Center = new(0, 2.85f, -6.6f);
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(new(0, 2, 0), Sun, 24);
    private readonly Hud _hud = new(640, 360);
    private readonly Scene _scene = new() { Texture = GlassAtlas() };
    private readonly List<Batch> _static = [];
    private readonly Random _random = new(1912);
    private float Range(float a, float b) => float.Lerp(a, b, _random.NextSingle());

    // Flatten each multicolour Sculta assembly once. The cast and turned pieces
    // share a finish, with the individual enamels baked into the vertex colours.
    // A build that ran `mantis finishes` adds a seeded 4K detail finish; otherwise the plain factors draw.
    private static Mesh Fitting(string name, float metal, float roughness, Vector3 emission = default,
        string? finish = null, float tile = .3f)
    {
        var mesh = Assets.Load(typeof(ProjectGame).Assembly).Mesh(name);
        var plain = new Mesh(mesh.Vertices, mesh.Indices) { Material = new(Vector4.One, metal, roughness, emission) };
        return finish == null ? plain : Finishes.Apply(plain, Finishes.Find(typeof(ProjectGame).Assembly, finish), tile);
    }

    private readonly Mesh _core = Fitting("helios", .21f, .19f, new(.71f, .23f, .028f), "glaze", 1f);
    private readonly Mesh _armillary = Fitting("zodiac", .65f, .25f, finish: "brass", tile: 1.1f);
    private readonly Shapes _hibiscus = new(Fitting("hibiscus", 0, .78f, finish: "leaf", tile: .12f));
    private readonly Shapes _lotus = new(Fitting("lotus", 0, .68f, finish: "leaf", tile: .08f));
    private readonly Shapes _urns = new(Fitting("urn", .33f, .39f, finish: "glaze", tile: .3f));
    private readonly Shapes _tiles = new(Fitting("rosette", .18f, .34f, finish: "stone", tile: .8f));
    private readonly Shapes _lamps = new(Fitting("firefly", .58f, .26f, finish: "cast", tile: .2f));
    private readonly Shapes _frets = new(Fitting("fret", .44f, .34f, finish: "cast", tile: .25f));

    // Long bright windows above a dark green reflecting pool.
    private static EnvironmentMap Skylight()
    {
        const int width = 128, height = 64;
        Vector3[] sky = new Vector3[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var color = y > 33 ? new Vector3(.14f, .23f, .19f) : new(.53f, .75f, .98f);
            if (y < 24 && x % 16 < 10) color = new(1.31f, 1.6f, 1.73f);
            if (y is > 9 and < 38 && x is > 80 and < 95) color = new(4.6f, 3.9f, 2.74f);
            sky[y * width + x] = color;
        }
        return EnvironmentMap.Bake(width, height, sky, size: 16, samples: 32);
    }

    public Conservatory()
    {
        _static.Add(new(new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky },
            [new(CreateScale(118), Vector4.One)]) { Passes = RenderPass.Color });
        BuildHall();
        Walkway();
        PlantBeds();
        _scene.Environment = new(Skylight(), Intensity: .37f);
        _scene.LocalLights =
        [
            LocalLight.Point(Center, new(2.68f, 1.35f, .21f), 2.75f),
            LocalLight.Point(new(1.6f, 4.7f, -3.5f), new(6.3f, 4.3f, 2.5f), 6.8f)
        ];
        _static.Add(new(Fitting("solarium", .56f, .32f, finish: "brass", tile: 1.4f),
            [new(CreateTranslation(0, 0, Center.Z), Vector4.One)]));
        _glows.Add((Center, 4.5f));
        foreach (var fittings in new[] { _lamps, _urns, _tiles, _frets, _hibiscus, _lotus })
        {
            _static.Add(new(fittings.Mesh, fittings.Items.ToArray()) { Passes = RenderPass.Color });
            fittings.Items.Clear();
        }
        _static.Add(new(_cube.Mesh, _cube.Items.ToArray()));
        _static.Add(new(_round.Mesh, _round.Items.ToArray()));
        _static.Add(new(_bulb.Mesh, _bulb.Items.ToArray()) { Passes = RenderPass.Color });
        _static.Add(new(_leaves.Finish(Surface.Foliage), IdentityInstance));
        _cube.Items.Clear();
        _round.Items.Clear();
        _bulb.Items.Clear();
        PrepareGlass();
    }

    public Scene Draw(Shot shot, float aspect)
    {
        float a = shot.Phase;
        // At the close end of the dolly move keep the bronze ring in frame, with a little room for
        // the outer setting. Use the actual distance so a tall phone still gets the approach.
        float radius = 2.55f / Vector3.Distance(shot.Eye, Center);
        var camera = new CameraPose(shot.Eye, shot.Target, Min(1.8f, Max(.99f, 2 * Atan(radius / aspect))));
        _scene.ViewProjection = camera.ViewProjection(aspect, .06f, 128);
        _scene.Lighting = new(_shadow, new(shot.Eye, 2.4f * Sin(a) + .25f * Sin(4 * a)), new(Sun, 1.14f),
            new(Center, .52f + .07f * Cos(3 * a)), new(.91f, .835f, .69f, .022f));
        _scene.PostTint = shot.Tint;
        _scene.Batches.Clear();
        _scene.Batches.AddRange(_static);
        Instance[] orbit = [new(CreateRotationY(a) * CreateTranslation(Center), Vector4.One)];
        _scene.Batches.Add(new(_armillary, orbit));
        _scene.Batches.Add(new(_core, orbit) { Passes = RenderPass.Color });
        DrawGlass(shot);

        // Constant ivory viewfinder. The overlay is added after the changing color wash.
        _hud.Begin(aspect);
        Vector4 ink = Rgb(0xfff1ce, .86f);
        foreach (int x in Signs)
        foreach (int y in Signs)
        {
            float u = x < 0 ? 18 : _hud.Width - 19, v = y < 0 ? 18 : _hud.Height - 19;
            _hud.Fill(new(x < 0 ? u : u - 12, v, 13, 1), ink);
            _hud.Fill(new(u, y < 0 ? v : v - 12, 1, 13), ink);
            _hud.Fill(new(u - 4 * x, v - 4 * y, 1, 1), ink);
        }
        for (int i = -3; i <= 3; i++)
            _hud.Fill(new(_hud.Width / 2 + i * 5, 18, 1, i == 0 ? 6 : 2), ink);
        _hud.AppendTo(_scene);
        return _scene;
    }
}
