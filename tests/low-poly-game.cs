using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

// Compare the same grid submitted one object at a time and grouped by mesh.
public sealed class ProjectGame : Game
{
    public override string Title => "Facets";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override Replay<GameInput> Replay { get; } = new([new(120, GameInput.None)]);
    public override bool IsComplete => Tick == 120;
    public override JsonObject State => new() { ["grouped"] = Tick >= 60 };
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }

    private readonly Scene _single = new(), _grouped = new();

    public ProjectGame()
    {
        _single.ViewProjection = _grouped.ViewProjection = CreateTranslation(0, 0, -50) * CreateOrthographic(640, 360, 1, 100);
        var pine = Solid.Cone(1, 2, sides: 4).Faceted().Mesh;
        var rock = Solid.Icosphere(1).Mesh;
        var objects = new InstanceBatcher();
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
            {
                var mesh = (x + y) % 2 == 0 ? pine : rock;
                var model = CreateScale(9, 9, 27) * CreateTranslation(x * 20 - 310, 165 - y * 22, 0);
                var tint = new Vector4(1 - x / 40f, 1 - y / 20f, 1, 1);
                _single.Add(mesh, model, tint);
                objects.Add(mesh, model, tint);
            }
        _grouped.Batches.AddRange(objects.Build());
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => Tick >= 60 ? _grouped : _single;
}
