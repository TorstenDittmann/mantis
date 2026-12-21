using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Core.Behavior<MantisProject.Porter>;

namespace MantisProject;

/// <summary>One porter. A behavior tree picks its errand and the crowd walks it there.</summary>
public sealed class Porter(int id, int agent, NavCrowd crowd, BehaviorTree<Porter> tree)
{
    public int Id => id;
    public BehaviorTree<Porter> Tree => tree;
    public bool Carrying { get; set; }
    public int Deliveries { get; set; }
    public NavAgent Agent => crowd[agent];
    public bool ReachedGoal => Agent.Arrived;
    /// <summary>Where the porter stood one tick ago, for drawing.</summary>
    public Vector3 Before { get; set; } = crowd[agent].Position;

    // Everyone has a place of their own, so nobody waits for a spot that is taken.
    public Vector3 Pickup => new(-8.5f + id % 2, 0, -5 + id * .8f);
    public Vector3 Dropoff => new(8.5f - id % 2, ProjectGame.DockHeight, -5.4f + id * .8f);

    public BehaviorStatus WalkTo(Vector3 goal)
    {
        crowd.SetGoal(agent, goal);
        return BehaviorStatus.Running;
    }
}

/// <summary>
/// Six porters carry sacks across a walled yard. The only way through the middle wall is the south gate, until
/// the player breaks a cracked panel in the north. Then the player closes the gate. The porters plan again after
/// each change, pass each other in the openings and never walk through what is left of the wall.
/// </summary>
public sealed class ProjectGame : Game
{
    public const float DockHeight = .5f, Speed = 2.4f;
    public const int Porters = 6;
    public static readonly NavBody Body = new(new(.3f, .9f, .3f), .25f);

    public static readonly PhysicsBox Panel = PhysicsBox.FromBounds(new(-.2f, 0, -5), new(.2f, 2.2f, -2.6f));
    public static readonly PhysicsBox Gate = PhysicsBox.FromBounds(new(-.1f, 0, 3.6f), new(.1f, 2, 6));

    /// <summary>The ground and everything that never changes.</summary>
    public static readonly PhysicsBox[] Yard =
    [
        PhysicsBox.FromBounds(new(-10, -1, -7), new(10, 0, 7)),
        PhysicsBox.FromBounds(new(-10.4f, 0, -7.4f), new(10.4f, 2.2f, -7)),   // north
        PhysicsBox.FromBounds(new(-10.4f, 0, 7), new(10.4f, 2.2f, 7.4f)),     // south
        PhysicsBox.FromBounds(new(-10.4f, 0, -7), new(-10, 2.2f, 7)),         // west
        PhysicsBox.FromBounds(new(10, 0, -7), new(10.4f, 2.2f, 7)),           // east
        PhysicsBox.FromBounds(new(-.2f, 0, -7), new(.2f, 2.2f, -5)),          // middle, north of the panel
        PhysicsBox.FromBounds(new(-.2f, 0, -2.6f), new(.2f, 2.2f, 3.6f)),     // middle, between panel and gate
        PhysicsBox.FromBounds(new(-.2f, 0, 6), new(.2f, 2.2f, 7)),            // middle, south of the gate
        PhysicsBox.FromBounds(new(6.6f, 0, -7), new(10, DockHeight, 0)),      // loading dock
        PhysicsBox.FromBounds(new(6.2f, 0, -7), new(6.6f, .25f, 0)),          // its step
        PhysicsBox.FromBounds(new(-4.6f, 0, .4f), new(-3, 1.2f, 2)),          // crates
        PhysicsBox.FromBounds(new(2.6f, 0, -1.4f), new(4, 1.2f, .4f)),
        PhysicsBox.FromBounds(new(3, 0, 3), new(4.2f, 1.2f, 4.2f)),
    ];

    private readonly List<Porter> _porters = [];
    private NavMesh _mesh = null!;
    private NavCrowd _crowd = null!;
    private int? _gate;
    private bool _breached;
    private int _closedAt, _deliveries;

    public override string Title => "Shortcut";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => _breached ? "Gate" : "Break the panel";
    public IReadOnlyList<Porter> Crew => _porters;
    public NavMesh Mesh => _mesh;
    public bool Breached => _breached;
    public bool GateClosed => _gate is not null;

    /// <summary>The run ends once every porter has delivered a sack after the gate closed.</summary>
    public override bool IsComplete => GateClosed && _porters.All(p => p.Deliveries > 0);

    public override Replay<GameInput> Replay { get; } = new([new(300, GameInput.Use), new(660, GameInput.Use), new(2400, GameInput.None)]);

    protected override void OnReset()
    {
        _mesh = new(Body, [.. Yard, Panel]);
        _crowd = new(_mesh);
        _gate = null;
        _breached = false;
        _closedAt = _deliveries = 0;
        _porters.Clear();
        for (int i = 0; i < Porters; i++)
        {
            var tree = new BehaviorTree<Porter>(Selector("porter",
                Sequence("deliver",
                    Condition("carries a sack", p => p.Carrying),
                    Action("walk to the dock", p => p.WalkTo(p.Dropoff))),
                Action("walk to the stack", p => p.WalkTo(p.Pickup))));
            _porters.Add(new(i, _crowd.Add(new(-8.5f + i % 2, 0, -5 + i * .8f), Speed), _crowd, tree) { Carrying = i % 2 == 0 });
        }
    }

    protected override void OnTick(GameInput input)
    {
        if (input == GameInput.Use) ChangeTheWall();
        foreach (var porter in _porters)
        {
            porter.Before = porter.Agent.Position;
            porter.Tree.Tick(porter, Tick);
        }
        _crowd.Step();
        foreach (var porter in _porters)
        {
            if (!porter.ReachedGoal) continue;
            if (porter.Carrying)
            {
                _deliveries++;
                if (GateClosed) porter.Deliveries++;
                Emit(new("delivered", $"porter-{porter.Id}"));
            }
            porter.Carrying = !porter.Carrying;
        }
    }

    private void ChangeTheWall()
    {
        if (!_breached)
        {
            // Static geometry changed: rebuild the tiles around it from what is left.
            _breached = true;
            _mesh.Update(Panel, Yard);
            Emit(new("breached", "panel"));
        }
        else if (_gate is { } id)
        {
            _mesh.RemoveObstacle(id);
            _gate = null;
            Emit(new("opened", "gate"));
        }
        else
        {
            _gate = _mesh.AddObstacle(Gate);
            _closedAt = Tick;
            foreach (var porter in _porters) porter.Deliveries = 0;
            Emit(new("closed", "gate"));
        }
    }

    public override JsonObject State
    {
        get
        {
            var state = new JsonObject
            {
                ["wall"] = new JsonObject { ["breached"] = _breached, ["gate"] = GateClosed ? "closed" : "open", ["closedAt"] = _closedAt },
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

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
