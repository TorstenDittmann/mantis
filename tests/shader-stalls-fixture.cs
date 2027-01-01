using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// The export opens on a menu. Prepare a wet floor and a dry one with a lamp and glass, then cut to both at once.
public sealed class ProjectGame : Game
{
    public override string Title => "Shader transitions";
    public override Replay<GameInput> Replay { get; } = new([new(6, GameInput.None)]);
    public override bool IsComplete => Tick == 6;
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }
    public override JsonObject State => new() { ["shot"] = Tick };
    public override IEnumerable<Scene> Looks(bool is3D, float aspect) => [Shot(1, aspect), Shot(2, aspect)];
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => Shot(Tick, aspect);

    private static Vertex Corner(float x, float z) => new(new(x, 0, z), Vector3.UnitY, Vector4.One, default);
    private static readonly Mesh Floor = new([Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)], [0, 2, 1, 0, 3, 2])
        { Material = new PbrMaterial(new(.55f, .5f, .45f, 1), 0, .8f) };
    private static readonly Mesh Glass = new([.. Floor.Vertices], [.. Floor.Indices])
    {
        Material = Floor.Material, Maps = new SurfaceMaps { Transmission = 1, Ior = 1.33f, Thickness = .2f }, Uv1 = new Vector2[4]
    };
    private static readonly Mesh Sheet = new([.. Floor.Vertices], [.. Floor.Indices])
        { Material = Floor.Material, Maps = new SurfaceMaps(Alpha: AlphaMode.Blend), Uv1 = new Vector2[4] };

    private static Scene Shot(int tick, float aspect)
    {
        if (tick is 0 or 3) return new Scene { ClearColor = new(.12f, .15f, .3f, 1) };
        var eye = new Vector3(tick == 5 ? 1 : 0, 2, 4);
        var sun = Vector3.Normalize(new Vector3(-.5f, .8f, .3f));
        var scene = new Scene
        {
            CameraShot = tick,
            ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.9f, aspect, .1f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 10, 512), new(eye, 0), new(sun, 1), default, default),
            HdrExposure = 0
        };
        scene.Batches.Add(new(Floor, [new(Matrix4x4.CreateScale(8), Vector4.One)]));
        if (tick != 2) scene.Weather = new Weather { Rain = .7f, Wetness = .8f, Puddles = .4f };
        if (tick != 1) scene.LocalLights = [LocalLight.Point(new(0, 1.5f, 0), new(6, 4, 2), 4)];
        scene.Batches.Add(new(tick == 1 ? Sheet : Glass, [new(Matrix4x4.CreateTranslation(0, .5f, 0), Vector4.One)]) { Passes = RenderPass.Transparent });
        return scene;
    }
}
