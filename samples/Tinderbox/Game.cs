using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A trail of powder runs from a campfire to a stone store full of barrels. Light it and the flame runs along the trail,
/// the store blows up, and its wreck burns. The simulation decides when each spark, blast and landing happens and records
/// it. The view draws fire, smoke and dust from those records alone.
/// </summary>
public sealed class ProjectGame : Game
{
    public const float Pace = 2.6f;
    public static readonly Vector3 Camp = new(-3.4f, 0, 1.6f), Kiln = new(-5.6f, 0, -5);

    /// <summary>The powder trail on the ground, from beside the campfire through the door of the store.</summary>
    public static readonly Vector3[] Trail =
        [new(-2.8f, 0, 1.7f), new(-1.5f, 0, 2.4f), new(.2f, 0, 1.6f), new(1.7f, 0, 1.9f), new(3.1f, 0, .7f), Store.Center + new Vector3(0, 0, .2f)];

    private const int MaxLandings = 48;
    private readonly List<ImpactEvent> _sparks = [], _landings = [];
    private readonly JointPose[] _pieces = new JointPose[Store.Design.Pieces.Count];
    private RigidWorld _world = null!;
    private Structure _store = null!;
    private int _lit, _blast;
    private float _burnt;

    public override string Title => "Tinderbox";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => _lit < 0 ? "Light the trail" : "Wait";
    public override Replay<GameInput> Replay { get; } = new([new(150, GameInput.Use), new(1500, GameInput.None)]);

    public Structure Structure => _store;
    /// <summary>Where the flame runs along the trail, or null while it is out.</summary>
    public Vector3? Flame => _lit >= 0 && _blast < 0 ? Along(_burnt) : null;
    /// <summary>World units of the trail that have burned.</summary>
    public float Burnt => _burnt;
    public IReadOnlyList<ImpactEvent> Sparks => _sparks;
    /// <summary>Where stones and timbers hit the ground hard enough to raise dust.</summary>
    public IReadOnlyList<ImpactEvent> Landings => _landings;
    /// <summary>The explosion, once it has happened.</summary>
    public ImpactEvent? Blast { get; private set; }

    /// <summary>The run ends when the last stone rests and the wreck has burned for a while.</summary>
    public override bool IsComplete => _blast >= 0 && !_store.Moving && Tick >= _blast + 600;

    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(Store.Ground.HalfSize)], Store.Ground.Center);
        _store = new(Store.Design, _world);
        _lit = _blast = -1;
        _burnt = 0;
        Blast = null;
        _sparks.Clear();
        _landings.Clear();
        Remember();
    }

    protected override void OnTick(GameInput input)
    {
        if (input == GameInput.Use && _lit < 0)
        {
            _lit = Tick;
            Emit(new("lit", "trail"));
        }
        Remember();
        if (Flame is not null)
        {
            _burnt = MathF.Min(_burnt + Pace / 60, Length);
            var at = Along(_burnt);
            if ((Tick - _lit) % 5 == 0) _sparks.Add(Record(1000 + _sparks.Count, at + new Vector3(0, .04f, 0)));
            if (_burnt >= Length) Explode();
        }
        _world.Step();
        _store.Step();
        if (_blast >= 0) RecordLandings();
        if (_blast >= 0 && Tick == _blast + 599) Emit(new("burning", "store"));
    }

    private void Explode()
    {
        _blast = Tick;
        var at = Store.Center + new Vector3(0, .7f, 0);
        // The walls fly outward. A second push from below lifts the roof.
        _store.Damage(at, radius: 2.5f, amount: 4, speed: 5.5f);
        _store.Damage(at with { Y = 1.4f }, radius: 2, amount: 4, speed: 4);
        Blast = Record(1, at);
        Emit(new("exploded", "store"));
    }

    private void RecordLandings()
    {
        for (int i = 0; i < _world.ContactCount && _landings.Count < MaxLandings; i++)
        {
            var contact = _world.Contact(i);
            if (contact.Speed < 3.2f || contact.Point.Y > .15f) continue;
            float now = Tick / 60f;
            // One cloud per spot and moment is enough.
            if (_landings.Exists(l => now - l.Time < .4f && Vector3.DistanceSquared(l.Position, contact.Point) < .8f)) continue;
            _landings.Add(Record(2000 + _landings.Count, contact.Point with { Y = 0 }));
        }
    }

    private ImpactEvent Record(int id, Vector3 at) => new((ulong)id, Tick / 60f, at, Vector3.UnitY, Seed: (uint)id);

    private static float Length { get; } = Trail.Zip(Trail.Skip(1), Vector3.Distance).Sum();

    /// <summary>The point <paramref name="distance"/> world units along the trail.</summary>
    public static Vector3 Along(float distance)
    {
        for (int i = 1; i < Trail.Length; i++)
        {
            float span = Vector3.Distance(Trail[i - 1], Trail[i]);
            if (distance <= span) return Vector3.Lerp(Trail[i - 1], Trail[i], distance / span);
            distance -= span;
        }
        return Trail[^1];
    }

    private void Remember()
    {
        for (int p = 0; p < _pieces.Length; p++) _pieces[p] = Now(p);
    }

    private JointPose Now(int piece)
    {
        var (position, orientation) = _store.Pose(piece);
        return new(position, orientation);
    }

    /// <summary>A piece of the store between the previous tick (0) and the current one (1).</summary>
    public JointPose Piece(int piece, float blend) => JointPose.Lerp(_pieces[piece], Now(piece), blend);

    /// <summary>Seconds at the same moment.</summary>
    public float Seconds(float blend) => (float)TickAt(blend) / 60;

    public override JsonObject State => new()
    {
        ["trail"] = new JsonObject { ["lit"] = _lit >= 0, ["burnt"] = MathF.Round(_burnt, 3), ["sparks"] = _sparks.Count },
        ["store"] = new JsonObject
        {
            ["standing"] = Enumerable.Range(0, _pieces.Length).Count(p => _store.State(p) == StructurePieceState.Standing),
            ["loose"] = Enumerable.Range(0, _pieces.Length).Count(p => _store.State(p) == StructurePieceState.Loose),
            ["moving"] = _store.Moving, ["burning"] = _blast >= 0, ["landings"] = _landings.Count,
            // Follows every piece, so two runtimes that agree on it agree on the whole wreck.
            ["sum"] = MathF.Round(Enumerable.Range(0, _pieces.Length).Sum(p => { var at = _store.Pose(p).Position; return at.X + 2 * at.Y + 3 * at.Z; }), 3),
        },
    };

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
