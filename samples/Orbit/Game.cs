using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>One unlit quad illustrates the four vGPU functions over a twelve-second loop.</summary>
public sealed class ProjectGame : Game
{
    private const int Period = 720;
    public override string Title => "Orbit";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Period;
    public override Replay<GameInput> Replay { get; } = new([new(Period, GameInput.None)]);
    public override JsonObject State => new() { ["phase"] = Tick % Period };
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }

    private readonly Scene _scene = new();
    private readonly DynamicInstances _frame = new(1);

    private void MakeSky()
    {
        Vertex Corner(float x, float y) => new(new(x, y, .5f), Vector3.UnitZ, Vector4.One, new(x, y));
        var shader = Assets.Load(typeof(ProjectGame).Assembly).Surface("orbit");
        var sky = new Mesh([Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)], [0, 1, 2, 0, 2, 3])
        {
            Shading = shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1))
        };
        _scene.Batches.Add(_frame.Bind(sky, RenderPass.Color));
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (_scene.Batches.Count == 0) MakeSky();
        float phase = ((float)TickAt(blend) % Period) * MathF.Tau / Period;
        _scene.Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 2, phase), new(0, 1, 0, 1), default, default);
        // Keep the planet round and pull back a little on narrow displays.
        float scale = Math.Clamp(1.3f / aspect, 1, 1.4f);
        _frame[0] = new(Matrix4x4.Identity, new(aspect * scale, scale, 1, 1));
        return _scene;
    }
}
