using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

// Hot reload fixture. Three crates sit in a row. East and West move the selection, Use marks
// the selected crate, and the camera follows the selection. The atlas sprite, crate model, paint
// material and glow surface shader all come from Art/ so each can be edited while the game runs.
public sealed class ProjectGame : Game
{
    internal const int Crates = 3;
    public override string Title => "Hot Reload Fixture";
    public override bool IsComplete => false;
    public override Replay<GameInput> Replay { get; } = new([
        new(20, GameInput.East), new(40, GameInput.Use), new(70, GameInput.East), new(90, GameInput.Use),
        new(130, GameInput.West), new(20000, GameInput.None)
    ]);

    private int _selected;
    private readonly bool[] _marked = new bool[Crates];
    private Yard? _yard;

    protected override void OnReset()
    {
        _selected = 0;
        Array.Clear(_marked);
    }

    protected override void OnTick(GameInput input)
    {
        switch (input)
        {
            case GameInput.East when _selected < Crates - 1: _selected++; Emit(new("selected", $"crate-{_selected}")); break;
            case GameInput.West when _selected > 0: _selected--; Emit(new("selected", $"crate-{_selected}")); break;
            case GameInput.Use: _marked[_selected] = !_marked[_selected]; Emit(new("marked", $"crate-{_selected}")); break;
        }
    }

    public override JsonObject State => new()
    {
        ["selection"] = new JsonObject { ["index"] = _selected, ["marked"] = new JsonArray(_marked.Select(m => (JsonNode)m).ToArray()) }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_yard ??= new()).Draw(_selected, _marked, aspect, yaw);
}

internal sealed class Yard
{
    private readonly Scene _scene = new() { ClearColor = new(.05f, .06f, .08f, 1) };
    private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
    private readonly Mesh _glow;

    public Yard()
    {
        _scene.Texture = _assets.Atlas;
        var shader = _assets.Surface("glow");
        _glow = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Shading = shader.CreateMaterial(new PbrMaterial(new(.5f, .5f, .5f, 1), 0, .6f))
        };
    }

    public Scene Draw(int selected, bool[] marked, float aspect, float yaw)
    {
        _scene.Batches.Clear();
        var paint = _assets.Material("paint");
        var crate = _assets.Mesh("crate");
        for (int i = 0; i < ProjectGame.Crates; i++)
        {
            float lift = i == selected ? .35f : 0;
            _scene.Add(crate, CreateScale(i == selected ? 1.2f : 1) * CreateTranslation((i - 1) * 2.4f, lift, 0),
                marked[i] ? new Vector4(1, 1, 1, 1) : paint);
            // A pedestal with the project surface shader under every crate.
            _scene.Add(_glow, CreateScale(1.8f, .3f, 1.8f) * CreateTranslation((i - 1) * 2.4f, -.8f, 0), Vector4.One);
        }
        // The atlas sprite is a flat, unlit sign above the selected crate.
        _scene.Add(_assets.Sprite("tile"), CreateScale(1.6f) * CreateTranslation((selected - 1) * 2.4f, 2.1f, .2f), Vector4.One);

        var target = new Vector3((selected - 1) * 2.4f, .4f, 0);
        var eye = target + new Vector3(MathF.Sin(yaw) * 7, 3.2f, MathF.Cos(yaw) * 7);
        var camera = new CameraPose(eye, target, .9f);
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 60);
        var sun = Vector3.Normalize(new(-.5f, .8f, .45f));
        _scene.Lighting = new(Lighting.DirectionalShadow(target, sun, 12), new(eye, 0), new(sun, 1), default, default);
        return _scene;
    }
}
