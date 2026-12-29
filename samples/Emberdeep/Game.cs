using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The mine has gone dark. A keeper carries a torch down through it and lights six braziers. The flame shrinks on the way,
/// and the gloom waits just outside of its light. Physics, clips and the camera all advance in the fixed tick.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
    private readonly View _view;
    private readonly Sound _sound;
    private Mine _mine = null!;
    private Vector2 _camera, _cameraBefore;

    public ProjectGame()
    {
        _view = new(_assets);
        _sound = new(Audio);
    }

    public override string Title => "Emberdeep";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Flare";
    public override Replay<PlayerCommand> CommandReplay => Recording.Run;
    public override bool IsComplete => _mine.Left >= 150;

    /// <summary>The whole play, for the view, the sounds and the tests.</summary>
    public Mine Mine => _mine;

    public override JsonObject State => new()
    {
        ["keeper"] = new JsonObject
        {
            ["x"] = _mine.Keeper.Feet.X, ["y"] = _mine.Keeper.Feet.Y, ["flame"] = _mine.Flame, ["clip"] = _mine.Sprite.Clip?.Name, ["grounded"] = _mine.Keeper.Grounded,
        },
        ["mine"] = new JsonObject
        {
            ["braziers"] = _mine.Lit, ["cinders"] = _mine.Cinders, ["deaths"] = _mine.Deaths, ["gate"] = _mine.GateOpen, ["door"] = _mine.DoorOpen, ["left"] = _mine.Left > 0,
        },
        // Two runtimes that agree on this number agree on every body, gloom and spark.
        ["world"] = new JsonObject { ["digest"] = _mine.Digest().ToString("x16") },
    };

    protected override void OnReset()
    {
        _mine = new Mine(_assets.Map("mine"), _assets.Sheet("keeper"));
        _camera = _cameraBefore = Within(_mine.Keeper.Center);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _cameraBefore = _camera;
        _mine.Step(input);
        foreach (string said in _mine.Said) Emit(new(said, "mine"));
        if (_mine.Returned)
        {
            _camera = _cameraBefore = Within(_mine.Keeper.Center);
            return;
        }
        // Look below the keeper during a drop so the landing appears before it is needed.
        float falling = Math.Clamp((_mine.Keeper.Velocity.Y - 100) / 180, 0, 1);
        var aim = Within(_mine.Keeper.Center + new Vector2(_mine.FacesLeft ? -26 : 26, -10 + 32 * falling));
        _camera += (aim - _camera) * new Vector2(.06f, .09f + .11f * falling);
    }

    private Vector2 Within(Vector2 camera)
    {
        var size = _mine.Art.Map.PixelSize;
        return Vector2.Clamp(camera, new(160, 90), size - new Vector2(160, 90));
    }

    public override AudioListener Listener => new(new Vector3(_camera / Sound.Tile, 0), Vector3.UnitX);
    public override SpatialSound? SpatialSoundFor(GameEvent item) => _sound.For(item.Kind, _mine);
    public override void Loops(AudioLoops loops) => _sound.Loops(loops, _mine);
    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "hurt" => new(.8f, .5f, 260),
        "flare" => new(.3f, .6f, 160),
        "kindle" => new(.2f, .4f, 220),
        _ => null
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        _view.Draw(_mine, Vector2.Lerp(_cameraBefore, _camera, blend), Output, TickAt(blend), blend);
}
