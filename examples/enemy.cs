// A guard that patrols, sees the player, hunts them around walls, searches where they were last seen and then gives up.
// Perception answers what it sees, a BehaviorTree decides and a NavCrowd walks it there. State shows what it thinks.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Core.Behavior<MantisProject.ProjectGame>;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    private const int Remember = 240;
    private static readonly SightCone Cone = new(range: 9, halfAngle: 55 * MathF.PI / 180);
    private static readonly Vector3[] Route = [new(-7, 0, -6), new(7, 0, -6), new(7, 0, 6), new(-7, 0, 6)];
    private static readonly PhysicsBox Floor = PhysicsBox.FromBounds(new(-10, -1, -8), new(10, 0, 8));
    private static readonly PhysicsBox[] Walls =
    [
        PhysicsBox.FromBounds(new(-4, 0, -3), new(-1, 2.4f, 3)),
        PhysicsBox.FromBounds(new(2, 0, -4), new(4.5f, 2.4f, 1)),
        PhysicsBox.FromBounds(new(3, 0, 3), new(5, 1.1f, 4)),
    ];
    private static readonly NavMesh Ground = new(new NavBody(new(.35f, .9f, .35f)), [Floor, .. Walls]);

    private readonly BehaviorTree<ProjectGame> _mind;
    private NavCrowd _crowd = null!;
    private int _guard, _corner, _caught;
    private Vector3 _player, _playerBefore, _guardBefore, _look;
    private Sighting _sight;
    private TargetMemory _memory;

    public ProjectGame() => _mind = new(Selector("guard",
        Sequence("in sight",
            Condition("sees the player", g => g._sight.Seen, g => $"{g._sight.Result} at {g._sight.Distance:0.0}"),
            Action("chase", g => g.Go(g._player, 3.4f, BehaviorStatus.Running))),
        Sequence("in mind",
            Condition("remembers the player", g => g._memory.Recalls(g.Tick, Remember), g => $"seen {g._memory.Age(g.Tick)} ticks ago"),
            Action("search", g => g.Go(g._memory.LastSeen, 2.6f, BehaviorStatus.Running))),
        Action("patrol", g => g.Patrol())));

    public override string Title => "Enemy";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => _caught > 0 || Tick == 430;
    public override bool Succeeded => _caught == 0;

    // Step out in front of the guard, run around the second wall and wait there until it goes back to its route.
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 430).Select(tick =>
        new ScheduledInput<PlayerCommand>(tick, tick switch { < 40 => new(MoveY: 1), < 115 => new(MoveY: -1), < 200 => new(MoveX: 1), < 270 => new(MoveY: 1), _ => default }))]);

    protected override void OnReset()
    {
        _player = _playerBefore = new(.5f, 0, 0);
        _crowd = new(Ground);
        _guard = _crowd.Add(Route[0], speed: 1.8f);
        (_guardBefore, _look, _corner, _caught, _sight, _memory) = (Route[0], Vector3.UnitX, 1, 0, default, default);
        _mind.Reset();
    }

    protected override void OnCommand(PlayerCommand input)
    {
        (_playerBefore, _guardBefore) = (_player, _crowd[_guard].Position);
        // The screen's up is -Z. Slide keeps the player on the walkable floor.
        var way = new Vector2((float)input.MoveX, -(float)input.MoveY);
        float length = MathF.Sqrt(way.X * way.X + way.Y * way.Y);
        _player = Ground.Slide(_player, way * (4 / 60f / MathF.Max(1, length)));

        // First look, then decide, then move.
        _sight = Perception.Look(_guardBefore + new Vector3(0, 1.6f, 0), _look, Cone, _player + new Vector3(0, 1.1f, 0), Walls);
        _memory.Observe(_sight, _player, Tick);
        _mind.Tick(this, Tick);
        if (_mind.Changed) Emit(new("decided", "guard", _mind.Active));
        _crowd.Step();

        var velocity = _crowd[_guard].Velocity;
        float speed = MathF.Sqrt(velocity.X * velocity.X + velocity.Z * velocity.Z);
        if (speed > .1f) _look = Turned(_look, velocity / speed);
        var gap = _player - _crowd[_guard].Position;
        if (_sight.Seen && gap.X * gap.X + gap.Z * gap.Z < .8f)
        {
            _caught = Tick;
            Emit(new("caught", "player"));
        }
    }

    private static Vector3 Turned(Vector3 from, Vector3 to)
    {
        var way = from + (to - from) * .15f + new Vector3(to.Z, 0, -to.X) * .01f;
        return way / MathF.Sqrt(way.X * way.X + way.Z * way.Z);
    }

    private BehaviorStatus Go(Vector3 goal, float speed, BehaviorStatus status)
    {
        _crowd.SetSpeed(_guard, speed);
        _crowd.SetGoal(_guard, goal);
        return status;
    }

    private BehaviorStatus Patrol()
    {
        if (_crowd[_guard].Arrived && _crowd[_guard].Goal == Route[_corner]) _corner = (_corner + 1) % Route.Length;
        return Go(Route[_corner], 1.8f, BehaviorStatus.Running);
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item switch
    {
        { Kind: "decided", Reason: "chase" } => new(Alarm, _guardBefore, ReferenceDistance: 6),
        { Kind: "decided", Reason: "search" } => new(Doubt, _guardBefore, ReferenceDistance: 6),
        _ => null
    };
    private static readonly SoundClip Alarm = SoundClip.Notes(80, 740, 988), Doubt = SoundClip.Notes(140, 494, 440);
    public override AudioListener Listener => new(_player, Vector3.UnitX);

    public override JsonObject State => new()
    {
        ["player"] = new JsonObject { ["x"] = _player.X, ["z"] = _player.Z, ["caught"] = _caught > 0 },
        ["guard"] = new JsonObject
        {
            ["x"] = _crowd[_guard].Position.X, ["z"] = _crowd[_guard].Position.Z, ["does"] = _mind.Active, ["sight"] = _sight.Result.ToString(),
            ["why"] = _mind.Transition?.Observation
        }
    };

    private readonly Mesh _box = Solid.Box(Vector3.One).With(new(Vector4.One, 0, .85f));
    private readonly Mesh _body = Solid.Capsule(.32f, 1.7f).With(new(Vector4.One, 0, .6f));
    private readonly Mesh _nose = Solid.Box(new(.3f, .12f, .2f)).With(new(new(.02f, .02f, .02f, 1), 0, .3f));
    private readonly DaySky _sky = new();

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var camera = new CameraPose(new(0, 17, 12), new(0, 0, .8f), .85f);
        var scene = new Scene { ViewProjection = camera.ViewProjection(aspect), SunShadows = new() { Distance = 40 }, AmbientOcclusion = new() };
        var sky = _sky.At(9.5);
        scene.Lighting = new(Lighting.DirectionalShadow(default, sky.LightDirection, 28), new(camera.Eye, (float)TickAt(blend) / 60), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);
        var guard = Vector3.Lerp(_guardBefore, _crowd[_guard].Position, blend);
        // A lamp shows where the guard looks, and how it feels about it.
        var mood = _mind.Active switch { "chase" => new Vector3(9, .5f, .2f), "search" => new Vector3(8, 4, .4f), _ => new Vector3(1.5f, 4, 6) };
        scene.LocalLights = [LocalLight.Spot(guard + new Vector3(0, 1.9f, 0), mood * 6, Cone.Range, Vector3.Normalize(_look - new Vector3(0, .25f, 0)), .5f, Cone.HalfAngle)];
        scene.Batches.Add(new(_box, [Block(Floor, new(.16f, .17f, .16f)), .. Walls.Select(w => Block(w, new(.32f, .22f, .15f)))]));
        var turn = Matrix4x4.CreateRotationY(MathF.Atan2(_look.X, _look.Z));
        scene.Batches.Add(new(_body,
        [
            new(Matrix4x4.CreateTranslation(guard + new Vector3(0, .85f, 0)), new(.35f, .05f, .04f, 1)),
            new(Matrix4x4.CreateTranslation(Vector3.Lerp(_playerBefore, _player, blend) + new Vector3(0, .85f, 0)), new(.05f, .16f, .3f, 1))
        ]));
        scene.Batches.Add(new(_nose, [new(Matrix4x4.CreateTranslation(0, 1.4f, .3f) * turn * Matrix4x4.CreateTranslation(guard), Vector4.One)]));
        return scene;

        static Instance Block(PhysicsBox b, Vector3 color) => new(Matrix4x4.CreateScale(b.HalfSize * 2) * Matrix4x4.CreateTranslation(b.Center), new(color, 1));
    }
}
