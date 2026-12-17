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

    public override Scene Draw(bool is3D, float aspect, float yaw) => (_garden ??= new()).Draw(_shot, aspect);
}

// The clock is absolute so a seek, a live frame and a replay share the same pose.
internal readonly record struct Shot(float Phase, Vector3 Eye, Vector3 Target, Vector3 Tint)
{
    public const int Length = 960;
    public static Shot At(int tick)
    {
        double a = tick % Length * (Math.Tau / Length);
        float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
        return new((float)a, new(.99f * s, 1.7f - .31f * c + .24f * c * s, 5.65f + 4.1f * c),
            new(.39f * s, 2.8f + .22f * c, -5.3f), new(.915f + .085f * c, .96f, .90f - .10f * c));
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

    public Conservatory()
    {
        _static.Add(new(new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky },
            [new(CreateScale(118), Vector4.One)]) { Passes = RenderPass.Color });
        BuildHall();
        Walkway();
        PlantBeds();
        BuildInstrument();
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
        var camera = new CameraPose(shot.Eye, shot.Target, Min(1.65f, Max(.99f, 2 * Atan(.58f / aspect))));
        _scene.ViewProjection = camera.ViewProjection(aspect, .06f, 128);
        _scene.Lighting = new(_shadow, new(shot.Eye, 3 * Sin(a)), new(Sun, 1.14f),
            new(Center, .52f + .07f * Cos(3 * a)), new(.91f, .835f, .69f, .022f));
        _scene.PostTint = shot.Tint;
        _scene.Batches.Clear();
        _scene.Batches.AddRange(_static);
        _scene.Add(_armillary, CreateRotationY(a) * CreateTranslation(Center), Vector4.One);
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
