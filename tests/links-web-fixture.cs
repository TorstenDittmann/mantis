using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A pursuer chases a runner over roofs with jumps, a climb and drops. A ledge breaks on the way, a crate falls into the
/// route, and a guard watches the chase and listens to a bell and to the steps of the runner.
/// </summary>
public sealed class ProjectGame : Game
{
    private static readonly NavBody Body = new(new(.31f, .9f, .31f), .3f);
    private static readonly PhysicsBox Ledge = Box(0, 0, -4, 6, 6, 4), Broken = Box(1.4f, 0, -4, 6, 6, 4);
    private static readonly Vector3[] Route = [new(12, 5.5f, 0), new(12, 8, 8), new(12, 5.5f, 0), new(3, 6, 8), new(-10, 6, 0)];
    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) => PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));

    private PhysicsBox[] _roofs = [];
    private NavMesh _mesh = null!;
    private NavCrowd _crowd = null!, _courier = null!;
    private RigidWorld _world = null!;
    private RigidObstacles _debris = null!;
    private SoundRooms _rooms = null!;
    private CharacterMotor[] _motors = [];
    private int _next, _links, _laps;
    private Hearing _heard, _bell;
    private int? _focus;

    public override string Title => "Rooftop links";
    public override Replay<GameInput> Replay { get; } = new([new(1500, GameInput.None)]);
    public override bool IsComplete => Tick == 1500;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

    protected override void OnReset()
    {
        _roofs = [Box(-12, 0, -4, -2, 6, 4), Ledge, Box(8.2f, 0, -4, 14, 5.5f, 4), Box(8.2f, 0, 4, 14, 8, 10), Box(0, 0, 6, 6.5f, 6, 10)];
        _mesh = new(Body, _roofs, moves: NavMoves.Default);
        _crowd = new(_mesh);
        _motors = [new(new(-6, 6, 1), new(.3f, .9f, .3f)), new(new(-10, 6, -1), new(.3f, .9f, .3f))];
        _crowd.Add(_motors[0].Feet, 2.4f);
        _crowd.Add(_motors[1].Feet, 2.8f);
        // This one has no motor, so the crowd moves it over the links.
        _courier = new(_mesh);
        _courier.Add(new(-9, 6, 2), 2.4f);
        _world = new();
        foreach (var roof in _roofs) _world.Add(RigidMotion.Static, [RigidShape.Box(roof.HalfSize)], roof.Center);
        _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f, .4f, .9f))], new(3, 8, 1), Quaternion.CreateFromAxisAngle(Vector3.UnitY, .4f));
        _debris = new(_mesh, _world);
        _rooms = new();
        int hut = _rooms.AddRoom(new(-12, 6, -4), new(-8, 9, 4));
        _rooms.AddPortal(new(-8, 7, 0), hut, open: 0);
        (_next, _links, _laps, _heard, _bell) = (0, 0, 0, default, default);
        _focus = null;
    }

    protected override void OnTick(GameInput input)
    {
        _world.Step();
        _debris.Sync();
        if (Tick == 500)
        {
            _roofs[1] = Broken;
            _mesh.Update(Ledge, _roofs);
        }
        _rooms.SetOpen(0, Tick % 600 < 300 ? 0 : 1);
        if (_crowd[0].Arrived && ++_next % Route.Length == 0) _laps++;
        _crowd.SetGoal(0, Route[_next % Route.Length]);
        _crowd.SetGoal(1, _crowd[0].Position);
        bool on = _crowd[0].Crossing is not null;
        _crowd.Step();
        _courier.SetGoal(0, Tick < 700 ? new(12, 8, 7) : new(3, 6, 8));
        _courier.Step();
        PhysicsBox[] solids = [.. _roofs, .. _debris.AllBoxes];
        for (int i = 0; i < _motors.Length; i++) _crowd.Follow(i, _motors[i], solids);
        if (!on && _crowd[0].Crossing is not null) _links++;
        var ear = new Vector3(-10, 7.6f, 2);
        _heard = Perception.Listen(ear, new(_motors[0].Feet, 24, Tick), _rooms);
        _bell = Perception.Listen(ear, new(new(-4, 7, 0), 24, Tick), _rooms);
        _focus = Perception.Focus(ear, Vector3.UnitX, new(24, MathF.PI / 3),
            [new(0, _motors[0].Feet + Vector3.UnitY), new(1, _motors[1].Feet + Vector3.UnitY)], _world)?.Id;
    }

    public override JsonObject State => new()
    {
        ["runner"] = Agent(0), ["pursuer"] = Agent(1), ["courier"] = Courier(),
        ["guard"] = new JsonObject { ["focus"] = _focus, ["loudness"] = _heard.Loudness, ["bell"] = _bell.Loudness,
            ["portals"] = _heard.Portals, ["walls"] = _heard.Walls, ["open"] = _rooms.Open(0) },
        ["chase"] = new JsonObject { ["links"] = _links, ["laps"] = _laps, ["debris"] = _debris.AllBoxes.Count() },
    };

    private JsonObject Courier() => new()
    {
        ["x"] = _courier[0].Position.X, ["y"] = _courier[0].Position.Y, ["z"] = _courier[0].Position.Z,
        ["link"] = _courier[0].Crossing?.Link.Kind.ToString(),
    };

    private JsonObject Agent(int i) => new()
    {
        ["x"] = _motors[i].Feet.X, ["y"] = _motors[i].Feet.Y, ["z"] = _motors[i].Feet.Z, ["mode"] = _motors[i].Mode.ToString(),
        ["link"] = _crowd[i].Crossing?.Link.Kind.ToString(),
    };
}
