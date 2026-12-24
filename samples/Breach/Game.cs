using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Break the wall of a gatehouse. One rule decides what blocks the way and which stones are drawn.</summary>
public sealed class ProjectGame : Game
{
    /// <summary>Rings of forest around the gatehouse, 1 to 8. The camera and the size of the edit stay the same.</summary>
    public const int Scale = 1;

    private bool _breached;
    private BreachScene? _scene;

    public override string Title => "The Breach";
    public override string ActionLabel => "Break the wall";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => false;
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.Use), new(120, GameInput.None)]);

    protected override void OnReset() => _breached = false;

    protected override void OnTick(GameInput input)
    {
        if (input != GameInput.Use || _breached) return;
        _breached = true;
        Emit(new("breached", "wall"));
    }

    public override JsonObject State => new()
    {
        ["wall"] = new JsonObject { ["breached"] = _breached, ["canCross"] = Wall.CanCross(_breached) }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        // Drawing keeps every chunk that did not change, so only a restart builds the wall again.
        if (_scene == null || _scene.Breached && !_breached) _scene = new(Scale);
        if (_breached) _scene.Breach();
        return _scene.Draw(aspect, yaw);
    }
}
