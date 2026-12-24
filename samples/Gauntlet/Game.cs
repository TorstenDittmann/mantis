using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// An explorer crosses a corridor of traps. Every trap runs on the physics world alone: trigger areas, rays, sliders,
/// hinges and welds. A hit throws the explorer, who then gets up at the last resting place.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private const int Down = 75;
    private static readonly SoundClip Clunk = SoundClip.Sweep(140, 60, 90, .6f, .3f), Zap = SoundClip.Sweep(1900, 240, 160, .5f, .2f),
        Thud = SoundClip.Sweep(110, 45, 140, .8f, .4f), Chime = SoundClip.Sweep(520, 780, 260, .35f);

    private Room _room = null!;
    private JointPose[] _before = [], _now = [];
    private float _focus, _focusBefore, _steadyBefore;
    private int _downFor, _hurts;
    private View? _view;

    public override string Title => "Gauntlet";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.gauntlet";
    public override Replay<PlayerCommand> CommandReplay { get; } = Route.Record();
    public override bool IsComplete => _room.Escaped;

    public Room Room => _room;

    /// <summary>The explorer, crate, block, gate and blades, in this order.</summary>
    private int[] Moving => [_room.Explorer, _room.Crated, _room.Blocked, _room.Gate, .. _room.Rods, .. _room.Discs];

    internal JointPose Pose(int index, float blend) => new(Vector3.Lerp(_before[index].Position, _now[index].Position, blend),
        Quaternion.Slerp(_before[index].Rotation, _now[index].Rotation, blend));
    internal float Focus(float blend) => float.Lerp(_focusBefore, _focus, blend);
    internal float SteadyEnd(float blend) => float.Lerp(_steadyBefore, _room.SteadyEnd, blend);
    internal double Moment(float blend) => TickAt(blend);

    protected override void OnReset()
    {
        _room = new();
        _downFor = _hurts = 0;
        _now = Read();
        _before = Read();
        _focus = _focusBefore = _room.World[_room.Explorer].Position.X;
        _steadyBefore = _room.SteadyEnd;
    }

    private JointPose[] Read() => [.. Moving.Select(id => new JointPose(_room.World[id].Position, _room.World[id].Orientation))];

    protected override void OnCommand(PlayerCommand input)
    {
        (_before, _focusBefore, _steadyBefore) = (_now, _focus, _room.SteadyEnd);
        bool open = _room.GateOpen;
        int rest = _room.Rest;
        var walk = new Vector3((float)input.MoveX, 0, (float)-input.MoveY);
        if (walk.LengthSquared() > 1) walk = Room.Unit(walk);
        _room.Step(walk);

        if (open != _room.GateOpen) Emit(new(_room.GateOpen ? "opened" : "closed", "gate"));
        if (rest != _room.Rest) Emit(new("reached", $"rest-{_room.Rest}"));
        bool jumped = false;
        if (_room.Hurt is { } trap)
        {
            _hurts++;
            _downFor = Down;
            _room.Drop();
            Emit(new("hurt", "explorer", trap));
        }
        else if (_downFor > 0 ? --_downFor == 0 : (input.Pressed & PlayerButtons.Reload) != 0)
        {
            _room.Recover();
            jumped = true;
            Emit(new("recovered", "explorer"));
        }
        if (_room.Escaped) Emit(new("escaped", "explorer"));
        _now = Read();
        if (jumped) _before = _now;
        _focus += (_now[0].Position.X - _focus) * .07f;
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "opened" or "closed" => new(Clunk, new(Room.GateX, 1, 0), ReferenceDistance: 5),
        "hurt" => new(item.Reason == "laser" ? Zap : Thud, _now[0].Position, ReferenceDistance: 6),
        "reached" or "escaped" => new(Chime, _now[0].Position, ReferenceDistance: 6),
        _ => base.SpatialSoundFor(item)
    };

    public override AudioListener Listener => new(new(_focus, 4, 5), Vector3.UnitX);

    public override JsonObject State
    {
        get
        {
            JsonObject At(int id) => new()
            {
                ["x"] = Q(_room.World[id].Position.X), ["y"] = Q(_room.World[id].Position.Y), ["z"] = Q(_room.World[id].Position.Z)
            };
            var explorer = At(_room.Explorer);
            explorer["down"] = _downFor > 0;
            explorer["hurts"] = _hurts;
            explorer["rest"] = _room.Rest;
            var gate = At(_room.Gate);
            gate["open"] = _room.GateOpen;
            return new()
            {
                ["explorer"] = explorer, ["gate"] = gate, ["crate"] = At(_room.Crated), ["block"] = At(_room.Blocked),
                ["lasers"] = new JsonObject { ["blinking"] = _room.BeamLit, ["steadyEnd"] = Q(_room.SteadyEnd) },
                ["blade-0"] = At(_room.Discs[0]), ["blade-1"] = At(_room.Discs[1]),
                ["world"] = new JsonObject { ["digest"] = _room.World.Digest().ToString("x16") }
            };
        }
    }

    private static float Q(float n) => MathF.Round(n, 3);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
