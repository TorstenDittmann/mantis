using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Polished and weathered copper from one surface shader and one vessel mesh.</summary>
public sealed class ProjectGame : Game
{
    internal const int Period = 720;
    public override string Title => "Verdigris";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Period;
    public override Replay<GameInput> Replay { get; } = new([new(Period, GameInput.None)]);
    private Gallery? _gallery;
    private float _turn;

    private static float Turn(float tick) => tick % Period * (Tau / Period);

    protected override void OnReset() => _turn = 0;
    protected override void OnTick(GameInput input)
    {
        _turn = Turn(Tick);
        if (Tick % (Period / 2) == 0) Emit(new("reversed", "light"));
    }

    public override JsonObject State => new() { ["turn"] = Round(_turn, 5) };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_gallery ??= new()).Draw(Turn((float)TickAt(blend)), aspect);
}

internal sealed class Gallery
{
    private static readonly Vector3 Eye = new(0, 1.9f, 12.5f), Target = new(0, -.75f, .4f);
    // Coverage per draw in the lower row. The surface multiplies the instance's patina by Color.X.
    internal static readonly float[] Coverage = [0, .25f, .5f, .75f, 1];
    private readonly Scene _scene = new() { HdrExposure = -.35f };
    private readonly EnvironmentMap _studio = Studio.Bake();

    public Gallery()
    {
        var copper = Assets.Load(typeof(ProjectGame).Assembly).Surface("copper");
        var vessel = Vessel.Build();
        var bare = new PbrMaterial(new(.955f, .637f, .538f, 1), Metallic: 1, Roughness: .3f);
        // Two reusable instances of the same program. Neither copies the other's parameters.
        var polished = copper.CreateMaterial(bare);
        var weathered = polished.With("patina", 1);

        // Both meshes wrap the same arrays, so the renderers upload the geometry once.
        Add(new Mesh(vessel.Vertices, vessel.Indices) { Shading = polished }, -2.15f, 1);
        Add(new Mesh(vessel.Vertices, vessel.Indices) { Shading = weathered }, 2.15f, 1);
        var row = Coverage.Select((amount, i) => new Instance(
            CreateScale(.46f) * CreateTranslation((i - 2) * 1.6f, -3.2f, 2.2f), new(amount, 1, 1, 1))).ToArray();
        _scene.Add(new Mesh(vessel.Vertices, vessel.Indices) { Shading = weathered }, row);

        var slate = new PbrMaterial(new(.045f, .05f, .056f, 1), .12f, .62f);
        _scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = slate },
            CreateScale(28, .3f, 9) * CreateTranslation(0, -3.35f, .5f), Vector4.One);
        _scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = slate with { Roughness = .9f } },
            CreateScale(30, 18, .3f) * CreateTranslation(0, 2, -3.4f), Vector4.One);
        foreach (float x in new[] { -2.15f, 2.15f })
            _scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = slate with { Roughness = .45f } },
                CreateScale(1.9f, 2.41f, 1.9f) * CreateTranslation(x, -1.995f, -.6f), Vector4.One);

        void Add(Mesh mesh, float x, float scale) =>
            _scene.Add(mesh, CreateScale(scale) * CreateTranslation(x, -.79f, -.6f), Vector4.One);
    }

    public Scene Draw(float turn, float aspect)
    {
        var sun = Vector3.Normalize(new(-.8f * Cos(turn), .62f + .18f * Sin(turn), .55f + .2f * Sin(turn)));
        float height = Max(6.9f, 12.4f / aspect);
        var camera = new CameraPose(Eye, Target, 2 * Atan(.5f * height / Vector3.Distance(Eye, Target)));
        _scene.ViewProjection = camera.ViewProjection(aspect, 1, 40);
        _scene.Lighting = new(Lighting.DirectionalShadow(Target, sun, 9), new(Eye, 0), new(sun, 1), default, default);
        _scene.Environment = new EnvironmentLighting(_studio, -turn, 1);
        return _scene;
    }
}
