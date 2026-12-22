using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Core.Behavior<MantisProject.Porter>;

namespace MantisProject;

/// <summary>One porter. A behavior tree picks its errand and the crowd walks it there.</summary>
public sealed class Porter(int id, int agent, NavCrowd crowd, BehaviorTree<Porter> tree, ProjectGame yard)
{
    public int Id => id;
    public BehaviorTree<Porter> Tree => tree;
    public bool Carrying { get; set; }
    public int Deliveries { get; set; }
    /// <summary>Where the porter stood one tick ago, for drawing.</summary>
    public Vector3 Before { get; set; } = crowd[agent].Position;
    public NavAgent Agent => crowd[agent];
    public bool Warned => yard.Closed;

    // Everyone has a place of their own, so nobody waits for a spot that is taken.
    public Vector3 Pickup => new(-8.5f + id % 2, 0, -5 + id * .8f);
    public Vector3 Dropoff => new(8.5f - id % 2, 0, -5 + id * .8f);

    /// <summary>The nearest end of the hall, or the place where the porter already stands outside.</summary>
    public Vector3 Refuge
    {
        get
        {
            var at = Agent.Position;
            if (!ProjectGame.InDanger(at)) return at;
            float x = Hall.Danger.HalfSize.X + ProjectGame.Body.HalfSize.X + .2f;
            return new(at.X < 0 ? -x : x, 0, Pickup.Z);
        }
    }

    public BehaviorStatus WalkTo(Vector3 goal)
    {
        crowd.SetGoal(agent, goal);
        return BehaviorStatus.Running;
    }
}

/// <summary>
/// Six porters carry sacks through a stone hall. The player blows up its pillars once everyone is out. The roof falls
/// when the pillars that are left cannot hold it, and the porters plan around the debris. Then the player leaves, which takes the hall out of
/// memory, and comes back to the same ruin.
/// </summary>
public sealed class ProjectGame : Game
{
    public const float Speed = 2.4f;
    public const int Porters = 6;
    public static readonly NavBody Body = new(new(.3f, .9f, .3f), .25f);

    /// <summary>The ground and the walls. The hall fills the northern opening in the middle wall.</summary>
    public static readonly PhysicsBox[] Yard =
    [
        Hall.Ground,
        PhysicsBox.FromBounds(new(-10.4f, 0, -7.4f), new(10.4f, 2.2f, -7)),            // north
        PhysicsBox.FromBounds(new(-10.4f, 0, 7), new(10.4f, 2.2f, 7.4f)),              // south
        PhysicsBox.FromBounds(new(-10.4f, 0, -7), new(-10, 2.2f, 7)),                  // west
        PhysicsBox.FromBounds(new(10, 0, -7), new(10.4f, 2.2f, 7)),                    // east
        PhysicsBox.FromBounds(new(-.2f, 0, -7), new(.2f, 2.2f, Hall.North - .02f)),    // middle, north of the hall
        PhysicsBox.FromBounds(new(-.2f, 0, Hall.South + .02f), new(.2f, 2.2f, 4)),     // middle, between hall and gate
        PhysicsBox.FromBounds(new(-.2f, 0, 6), new(.2f, 2.2f, 7)),                     // middle, south of the gate
        PhysicsBox.FromBounds(new(-4.6f, 0, 1.4f), new(-3, 1.2f, 3)),                  // crates
        PhysicsBox.FromBounds(new(3, 0, 2), new(4.2f, 1.2f, 3.2f)),
    ];

    /// <summary>The pillars that carry a charge, in the order they go off.</summary>
    public static readonly int[] Charges = [4, 1];

    private readonly List<Porter> _porters = [];
    private readonly List<ImpactEvent> _blasts = [];
    private NavMesh _mesh = null!;
    private NavCrowd _crowd = null!;
    private RigidWorld _world = null!;
    private Structure? _hall;
    // Every stone one tick ago. Draw blends from there to its body.
    private readonly JointPose[] _stones = new JointPose[Hall.Design.Pieces.Count];
    private StructureObstacles _obstacles = null!;
    private byte[] _save = [];
    private bool _fuse;
    private int _fired, _deliveries, _returned;

    public override string Title => "Keystone";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => Away ? "Return" : _fired < Charges.Length ? "Fire the charge" : "Leave";
    public IReadOnlyList<Porter> Crew => _porters;
    public IReadOnlyList<ImpactEvent> Blasts => _blasts;
    public NavMesh Mesh => _mesh;
    public Structure? Structure => _hall;
    public bool Away => _hall is null;
    public bool Fuse => _fuse;
    /// <summary>From the lit fuse until the last stone rests, the porters stay out of the hall.</summary>
    public bool Closed { get; private set; }
    public int Fired => _fired;

    /// <summary>The run ends once every porter has delivered a sack after the player came back to the ruin.</summary>
    public override bool IsComplete => _returned > 0 && _porters.All(p => p.Deliveries > 0);

    public override Replay<GameInput> Replay { get; } = new(
        [new(300, GameInput.Use), new(900, GameInput.Use), new(1500, GameInput.Use), new(1560, GameInput.Use), new(3600, GameInput.None)]);

    protected override void OnReset()
    {
        _world = new();
        foreach (var solid in Yard) _world.Add(RigidMotion.Static, [RigidShape.Box(solid.HalfSize)], solid.Center);
        _hall = new(Hall.Design, _world);
        Remember();
        _mesh = new(Body, Yard);
        _obstacles = new(_mesh);
        _obstacles.Sync(_hall);
        _crowd = new(_mesh);
        _fuse = Closed = false;
        _save = [];
        _fired = _deliveries = _returned = 0;
        _blasts.Clear();
        _porters.Clear();
        for (int i = 0; i < Porters; i++)
        {
            var tree = new BehaviorTree<Porter>(Selector("porter",
                Sequence("take cover", Condition("sees a fuse or falling stones", p => p.Warned), Action("wait outside", p => p.WalkTo(p.Refuge))),
                Sequence("deliver",
                    Condition("carries a sack", p => p.Carrying),
                    Action("walk to the store", p => p.WalkTo(p.Dropoff))),
                Action("walk to the stack", p => p.WalkTo(p.Pickup))));
            _porters.Add(new(i, _crowd.Add(new(-8.5f + i % 2, 0, -5 + i * .8f), Speed), _crowd, tree, this) { Carrying = i % 2 == 0 });
        }
    }

    protected override void OnTick(GameInput input)
    {
        if (input == GameInput.Use) Act();
        // Nothing happens in the yard while the player is away.
        if (_hall is null) return;
        Remember();
        foreach (var porter in _porters) porter.Before = porter.Agent.Position;
        if (_fuse && !_porters.Exists(p => InDanger(p.Agent.Position))) Fire();
        _world.Step();
        _hall.Step();
        if (Closed && !_fuse && !_hall.Moving)
        {
            Closed = false;
            Emit(new("settled", "hall"));
        }
        _obstacles.Sync(_hall);
        foreach (var porter in _porters) porter.Tree.Tick(porter, Tick);
        _crowd.Step();
        foreach (var porter in _porters)
        {
            if (Closed || !porter.Agent.Arrived) continue;
            if (porter.Carrying)
            {
                _deliveries++;
                if (_returned > 0) porter.Deliveries++;
                Emit(new("delivered", $"porter-{porter.Id}"));
            }
            porter.Carrying = !porter.Carrying;
        }
    }

    private void Remember()
    {
        for (int p = 0; p < _stones.Length; p++)
            if (_hall!.State(p) != StructurePieceState.Removed)
                _stones[p] = Now(p);
    }

    private JointPose Now(int piece)
    {
        var (position, orientation) = _hall!.Pose(piece);
        return new(position, orientation);
    }

    /// <summary>A stone between the previous tick (0) and the current one (1).</summary>
    public JointPose Stone(int piece, float blend) => JointPose.Lerp(_stones[piece], Now(piece), blend);

    /// <summary>Seconds at the same moment.</summary>
    public float Seconds(float blend) => (float)TickAt(blend) / 60;

    private void Act()
    {
        if (_hall is null)
        {
            _hall = Structure.Load(Hall.Design, _world, _save);
            _returned = Tick;
            Emit(new("returned", "hall"));
        }
        else if (Closed) return;
        else if (_fired < Charges.Length)
        {
            _fuse = Closed = true;
            Emit(new("lit", $"pillar-{Charges[_fired]}"));
        }
        else
        {
            _save = _hall.Save();
            _hall.Unload();
            _hall = null;
            Emit(new("left", "hall"));
        }
    }

    public static bool InDanger(Vector3 p)
    {
        var (min, max) = (Hall.Danger.Min - Body.HalfSize, Hall.Danger.Max + Body.HalfSize);
        return p.X > min.X && p.X < max.X && p.Z > min.Z && p.Z < max.Z;
    }

    private void Fire()
    {
        int pillar = Charges[_fired++];
        var at = Hall.Pillar(pillar);
        _fuse = false;
        _hall!.Damage(at, radius: 1.7f, amount: 4, speed: 4);
        _blasts.Add(new((ulong)pillar, Tick / 60f, at, Vector3.UnitY, Vector3.Zero, (uint)pillar));
        Emit(new("fired", $"pillar-{pillar}"));
    }

    public override JsonObject State
    {
        get
        {
            int Count(StructurePieceState state) => _hall is null ? 0 : Enumerable.Range(0, Hall.Design.Pieces.Count).Count(p => _hall.State(p) == state);
            var state = new JsonObject
            {
                ["hall"] = new JsonObject
                {
                    ["loaded"] = !Away, ["fired"] = _fired, ["standing"] = Count(StructurePieceState.Standing),
                    ["loose"] = Count(StructurePieceState.Loose), ["moving"] = _hall?.Moving ?? false,
                    ["stress"] = MathF.Round(_hall?.PeakStress ?? 0, 3), ["stones"] = Stones(), ["saveBytes"] = _save.Length,
                },
                ["mesh"] = new JsonObject { ["surfaces"] = _mesh.Surfaces.Count, ["version"] = _mesh.Version, ["tilesBuilt"] = _mesh.TilesBuilt },
                ["yard"] = new JsonObject { ["deliveries"] = _deliveries },
            };
            foreach (var porter in _porters)
            {
                var agent = porter.Agent;
                state[$"porter-{porter.Id}"] = new JsonObject
                {
                    ["x"] = MathF.Round(agent.Position.X, 3), ["y"] = MathF.Round(agent.Position.Y, 3), ["z"] = MathF.Round(agent.Position.Z, 3),
                    ["action"] = porter.Tree.Active, ["carrying"] = porter.Carrying,
                    ["route"] = MathF.Round(agent.Path?.Length ?? 0, 2), ["reachable"] = agent.Path?.Complete ?? true,
                };
            }
            return state;
        }
    }

    // A checksum over every stone's pose and what is left of every bond.
    private string? Stones()
    {
        if (_hall is null) return null;
        ulong hash = 14695981039346656037;
        void Mix(float value) => hash = (hash ^ BitConverter.SingleToUInt32Bits(value)) * 1099511628211;
        for (int p = 0; p < Hall.Design.Pieces.Count; p++)
        {
            var (at, turn) = _hall.Pose(p);
            foreach (float value in (ReadOnlySpan<float>)[at.X, at.Y, at.Z, turn.X, turn.Y, turn.Z, turn.W]) Mix(value);
        }
        for (int b = 0; b < Hall.Design.Bonds.Count; b++) Mix(_hall.Health(b));
        return hash.ToString("x16");
    }

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
