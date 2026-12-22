using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Core.Behavior<MantisProject.ProjectGame>;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A guard patrols a walled yard. The intruder, which the player controls, rattles a can. The guard hears it,
/// walks over, spots the intruder, chases, loses sight when the intruder slips behind the shed and out of the
/// east gate, searches the last sighting and then resumes the patrol. A behavior tree picks the guard's
/// action every tick. Each change of action records the rule and the observations behind it in the state.
/// </summary>
public sealed class ProjectGame : Game
{
    public const float EyeHeight = 1.6f, ChestHeight = 1.1f;
    public const int RecallTicks = 150, LookAroundTicks = 90;
    public static readonly SightCone Cone = new(9, 50 * PI / 180);
    public static readonly Vector3 GuardSize = new(.3f, .9f, .3f), IntruderSize = new(.25f, .8f, .25f);
    public static readonly Vector2[] Route = [new(-5, 4), new(5, 4)];

    /// <summary>The perimeter walls with an east gate, then the shed in the middle of the yard.</summary>
    public static readonly PhysicsBox[] Walls =
    [
        PhysicsBox.FromBounds(new(-8.2f, 0, 6), new(8.2f, 2.2f, 6.2f)),     // south
        PhysicsBox.FromBounds(new(-8.2f, 0, -6.2f), new(8.2f, 2.2f, -6)),   // north
        PhysicsBox.FromBounds(new(-8.2f, 0, -6), new(-8, 2.2f, 6)),         // west
        PhysicsBox.FromBounds(new(8, 0, -1), new(8.2f, 2.2f, 6)),           // east, south of the gate
        PhysicsBox.FromBounds(new(8, 0, -6), new(8.2f, 2.2f, -2.5f)),       // east, north of the gate
        PhysicsBox.FromBounds(new(-2, 0, -2), new(2, 2.2f, 0)),             // shed
    ];

    public static readonly string[] WallNames = ["south wall", "north wall", "west wall", "east wall", "east wall", "shed"];

    // The mesh is a little wider than the guard, so rounding at a corner never catches it.
    private static readonly NavBody Body = new(GuardSize + new Vector3(.01f, 0, .01f));
    private static readonly NavMesh Ground = new(Body, [PhysicsBox.FromBounds(new(-8.2f, -1, -6.2f), new(8.2f, 0, 6.2f)), .. Walls]);

    private readonly BehaviorTree<ProjectGame> _tree;
    private NavPath? _path;
    private Vector3 _pathGoal;
    private Vector3 _guard, _intruder, _intruderGoal;
    private float _yaw;
    private int _waypoint, _lookedAround;
    private Noise? _noise, _heardNoise;
    private Hearing _hearing;
    private Sighting _sight;
    private TargetMemory _memory;
    private bool _resumed;

    public ProjectGame()
    {
        _tree = new(Selector("guard",
            Sequence("pursue",
                Condition("sees intruder", g => g._sight.Seen, g => g.DescribeSight()),
                Action("chase intruder", g => g.Chase())),
            Sequence("search",
                Condition("remembers intruder", g => g._memory.Recalls(g.Tick, RecallTicks), g => g.DescribeMemory()),
                Action("search last sighting", g => g.Search())),
            Sequence("investigate",
                Condition("heard noise", g => g._heardNoise is not null, g => g.DescribeNoise()),
                Action("walk to noise", g => g.Investigate())),
            Action("patrol route", g => g.Patrol())));
    }

    public override string Title => "Watchpost";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Rattle";
    public override bool IsComplete => _resumed;
    public BehaviorTree<ProjectGame> Behavior => _tree;
    public Vector3 Guard => _guard;
    public Vector3 Intruder => _intruder;
    public Sighting Sight => _sight;

    /// <summary>
    /// Rattle the can at tick 30, run east along the north wall, around the shed, out of the east gate and
    /// north behind the east wall. The idle entry at the end lets the guard finish its search.
    /// </summary>
    public override Replay<GameInput> Replay { get; } = new([
        new(30, GameInput.Use), new(100, GameInput.East), new(114, GameInput.East), new(128, GameInput.East), new(142, GameInput.East), new(156, GameInput.East),
        new(170, GameInput.East), new(184, GameInput.East), new(198, GameInput.East), new(212, GameInput.East), new(226, GameInput.South), new(240, GameInput.South),
        new(254, GameInput.South), new(268, GameInput.East), new(282, GameInput.East), new(296, GameInput.East), new(310, GameInput.East), new(324, GameInput.East),
        new(338, GameInput.East), new(352, GameInput.East), new(366, GameInput.North), new(380, GameInput.North), new(394, GameInput.North), new(408, GameInput.North),
        new(422, GameInput.North), new(436, GameInput.North), new(450, GameInput.North), new(464, GameInput.North), new(1500, GameInput.None),
    ]);

    protected override void OnReset()
    {
        _guard = new(-5, 0, 4);
        _yaw = PI / 2;
        _intruder = _intruderGoal = new(-6, 0, -4.5f);
        _waypoint = 1;
        _lookedAround = 0;
        _noise = _heardNoise = null;
        _hearing = default;
        _sight = default;
        _memory = default;
        _resumed = false;
        _path = null;
        _tree.Reset();
        _before = Now;
    }

    protected override void OnTick(GameInput input)
    {
        _before = Now;
        MoveIntruder(input);
        Perceive();
        var before = _tree.Active;
        _tree.Tick(this, Tick);
        if (_tree.Changed)
        {
            Emit(new("decision", _tree.Active));
            if (before == "search last sighting" && _tree.Active == "patrol route") _memory.Forget();
        }
    }

    // ---- The intruder: one metre per direction press, a can rattle on Use.

    private void MoveIntruder(GameInput input)
    {
        _noise = null;
        switch (input)
        {
            case GameInput.North: _intruderGoal -= Vector3.UnitZ; break;
            case GameInput.South: _intruderGoal += Vector3.UnitZ; break;
            case GameInput.East: _intruderGoal += Vector3.UnitX; break;
            case GameInput.West: _intruderGoal -= Vector3.UnitX; break;
            case GameInput.Use:
                _noise = new(_intruder with { Y = .3f }, 16, Tick);
                Emit(new("noise", "intruder"));
                break;
        }
        var offset = _intruderGoal - _intruder;
        if (offset.LengthSquared() < 1e-6f) return;
        float step = Math.Min(offset.Length(), 4.5f / TicksPerSecond);
        var velocity = Vector3.Normalize(offset) * step * TicksPerSecond;
        var center = _intruder + Vector3.UnitY * IntruderSize.Y;
        var hit = Physics3D.Move(ref center, ref velocity, IntruderSize, Walls);
        _intruder = center - Vector3.UnitY * IntruderSize.Y;
        if (hit.Blocked) _intruderGoal = _intruder;
    }

    // ---- Perception, before the tree decides.

    private Vector3 Forward => new(Sin(_yaw), 0, Cos(_yaw));

    private void Perceive()
    {
        _sight = Perception.Look(_guard + Vector3.UnitY * EyeHeight, Forward, Cone,
            _intruder + Vector3.UnitY * ChestHeight, Walls);
        _memory.Observe(_sight, _intruder, Tick);
        if (_noise is { } noise)
        {
            var hearing = Perception.Listen(_guard + Vector3.UnitY * EyeHeight, noise, Walls);
            if (hearing.Heard)
            {
                _heardNoise = noise;
                _hearing = hearing;
                _lookedAround = 0;
            }
        }
    }

    // ---- Actions. Each moves the guard for one tick and reports whether it is still running.

    private BehaviorStatus Chase()
    {
        _heardNoise = null; // The noise is explained once the intruder is in sight.
        Walk(InYard(_intruder), 3.2f, stop: .9f);
        return BehaviorStatus.Running;
    }

    private BehaviorStatus Search()
    {
        if (Walk(InYard(_memory.LastSeen), 2.4f, stop: .3f)) _yaw += 2.4f / TicksPerSecond; // Look around in place.
        return BehaviorStatus.Running;
    }

    private BehaviorStatus Investigate()
    {
        if (!Walk(_heardNoise!.Value.Position, 2.2f, stop: .8f)) return BehaviorStatus.Running;
        _yaw += 2 / (float)TicksPerSecond;
        if (++_lookedAround < LookAroundTicks) return BehaviorStatus.Running;
        _heardNoise = null;
        return BehaviorStatus.Success;
    }

    private BehaviorStatus Patrol()
    {
        if (Walk(new(Route[_waypoint].X, 0, Route[_waypoint].Y), 1.5f, stop: .05f))
        {
            _waypoint = (_waypoint + 1) % Route.Length;
            // The film ends once the guard reaches a waypoint after giving up a search.
            if (Tick > 1 && _tree.Transition is { From: "search last sighting" }) _resumed = true;
        }
        return BehaviorStatus.Running;
    }

    /// <summary>Walk the shortest way around the walls to a point at the given speed. Returns true on arrival.</summary>
    private bool Walk(Vector3 goal, float speed, float stop)
    {
        var offset = (goal - _guard) with { Y = 0 };
        float distance = offset.Length();
        if (distance <= stop + .01f && Ground.Walkable(_guard, goal)) return true;
        // Plan again when the goal moves. A clear line needs no plan.
        if (Ground.Walkable(_guard, goal)) _path = null;
        else if (_path is null || _pathGoal != goal) (_path, _pathGoal) = (Ground.FindPath(_guard, goal), goal);
        if (_path is { } path)
        {
            // Head for the farthest corner in a straight line. The rest of the path lies behind it.
            var corner = path.Points[^1];
            for (int i = path.Points.Count - 1; i > 0; i--)
                if (Ground.Walkable(_guard, path.Points[i]))
                {
                    corner = path.Points[i];
                    break;
                }
            offset = (corner - _guard) with { Y = 0 };
            distance = offset.Length();
            if (distance < 1e-4f) return true;
            stop = 0;
        }
        float desired = Atan2(offset.X, offset.Z);
        float turn = Math.Clamp(Wrap(desired - _yaw), -5f / TicksPerSecond, 5f / TicksPerSecond);
        _yaw = Wrap(_yaw + turn);
        float step = Math.Min(distance - stop, speed / TicksPerSecond);
        var velocity = offset / distance * step * TicksPerSecond;
        var center = _guard + Vector3.UnitY * GuardSize.Y;
        Physics3D.Move(ref center, ref velocity, GuardSize, Walls);
        _guard = center - Vector3.UnitY * GuardSize.Y;
        return false;
    }

    /// <summary>The guard keeps to its post: goals outside the yard move to the nearest point inside.</summary>
    private static Vector3 InYard(Vector3 p) => new(Math.Clamp(p.X, -7.4f, 7.4f), 0, Math.Clamp(p.Z, -5.4f, 5.4f));

    private static float Wrap(float angle) => angle - 2 * PI * Floor((angle + PI) / (2 * PI));

    // ---- Observations, written into the decision trace when the action changes.

    private string DescribeSight() => _sight.Result switch
    {
        SightResult.Seen => $"intruder at {Xz(_intruder)}, {_sight.Distance:0.0} m, {Deg(_sight.Angle)} off heading",
        SightResult.Occluded => $"line to {Xz(_intruder)} blocked by the {WallNames[_sight.Occluder]} at {Xz(_sight.Point)}",
        SightResult.OutsideView => $"intruder {Deg(_sight.Angle)} off heading, outside the {Deg(Cone.HalfAngle)} cone",
        _ => $"intruder {_sight.Distance:0.0} m away, beyond {Cone.Range:0} m",
    };

    private string DescribeMemory() => _memory.Known
        ? $"last seen at {Xz(_memory.LastSeen)} {Ticks(_memory.Age(Tick))} ago, recall {RecallTicks}"
        : "never seen";

    private string DescribeNoise() => _heardNoise is { } noise
        ? $"noise at {Xz(noise.Position)} on tick {noise.Tick}, {_hearing.Distance:0.0} m, loudness {_hearing.Loudness:0.00}, {_hearing.Walls} walls"
        : "no noise";

    private static string Ticks(int n) => n == 1 ? "1 tick" : $"{n} ticks";
    private static string Xz(Vector3 p) => $"({p.X:0.0}, {p.Z:0.0})";
    private static string Deg(float radians) => $"{radians * 180 / PI:0}°";

    // ---- State for traces, inspect and compare.

    public override JsonObject State
    {
        get
        {
            var transition = _tree.Transition;
            return new()
            {
                ["guard"] = new JsonObject
                {
                    ["x"] = Round(_guard.X, 3), ["z"] = Round(_guard.Z, 3), ["heading"] = Round(_yaw * 180 / PI, 1),
                    ["action"] = _tree.Active, ["sight"] = _sight.Result.ToString(),
                },
                ["intruder"] = new JsonObject
                {
                    ["x"] = Round(_intruder.X, 3), ["z"] = Round(_intruder.Z, 3), ["inYard"] = Abs(_intruder.X) < 8,
                },
                ["memory"] = new JsonObject
                {
                    ["known"] = _memory.Known,
                    ["x"] = Round(_memory.LastSeen.X, 3), ["z"] = Round(_memory.LastSeen.Z, 3), ["tick"] = _memory.LastSeenTick,
                    ["noise"] = _heardNoise is { } n ? $"{Xz(n.Position)} on tick {n.Tick}" : null,
                },
                // Changes only on a transition, so `inspect decision` finds the last one as lastChange.
                ["decision"] = transition is null ? new JsonObject() : new JsonObject
                {
                    ["tick"] = transition.Tick, ["from"] = transition.From, ["to"] = transition.To,
                    ["path"] = transition.Path, ["rule"] = transition.Rule,
                    ["observations"] = new JsonArray([.. transition.Checks.Select(c => (JsonNode)c.ToString())]),
                },
            };
        }
    }

    /// <summary>What moves in the picture. Draw blends the last two ticks.</summary>
    internal readonly record struct Look(Vector3 Guard, Vector3 Intruder, float Yaw, Vector3 LastSeen, Vector3 SightPoint)
    {
        public static Look Lerp(Look a, Look b, float t) => t >= 1 ? b : new(Vector3.Lerp(a.Guard, b.Guard, t),
            Vector3.Lerp(a.Intruder, b.Intruder, t), a.Yaw + Wrap(b.Yaw - a.Yaw) * t, Near(a.LastSeen, b.LastSeen, t),
            Near(a.SightPoint, b.SightPoint, t));

        // A first sighting or a sight line that lands on another wall jumps. Only a small step is motion.
        private static Vector3 Near(Vector3 a, Vector3 b, float t) =>
            Vector3.DistanceSquared(a, b) < .25f ? Vector3.Lerp(a, b, t) : b;
    }

    private Look _before;
    private Look Now => new(_guard, _intruder, _yaw, _memory.LastSeen, _sight.Point);

    private Yard? _yard;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_yard ??= new()).Draw(this, Look.Lerp(_before, Now, blend), aspect);

    internal Noise? LastNoise => _heardNoise;
    internal TargetMemory Memory => _memory;
}
