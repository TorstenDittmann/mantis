using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Crates wait behind a boom at the top of a river. Opened, they run the rapids and drift into a cove, while the tide
/// rises under a boat that lies stranded on the beach. Afloat, the boat motors to a mooring post. A boulder pushed off
/// the cliff makes a splash that rocks everything. Water, waves, ripples and floating bodies are all part of the
/// simulation, so the run ends the same way on every machine and at every frame rate.
/// </summary>
public sealed class ProjectGame : Game
{
    public const int CrateCount = 6, Gate = 22, TideStart = 240, TideEnd = 1620;
    public const float LowTide = -1.1f, HighTide = .95f;
    public static readonly Vector3 CrateHalf = new(.5f, .42f, .5f);
    public static readonly Vector2 Mooring = new(17, 50);
    private static readonly Vector3 Ledge = new(42, 10.6f, 34);

    private readonly Terrain _terrain = new(Cove.Height, capacity: 128);
    private readonly WaterBed _bed;
    private RigidWorld _world = null!;
    private Water _water = null!;
    private Buoyancy _floats = null!;
    private readonly int[] _crates = new int[CrateCount];
    private readonly HashSet<int> _delivered = [];
    private int _boat, _boom, _boulder, _stage;
    private bool _afloat, _moored, _splashed;
    private readonly Dictionary<int, (Vector3 Position, Quaternion Turn)> _before = [];

    public ProjectGame()
    {
        _terrain.Stream(Vector2.Zero, Cove.Half);
        _bed = new(new(-Cove.Half, -Cove.Half), 2 * Cove.Half, Cove.Height, 257);
    }

    public override string Title => "Tidewater";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => _stage switch { 0 => "Open the boom", 1 => "Push the boulder", _ => "" };
    public override bool IsComplete => _moored && _splashed && _delivered.Count == CrateCount;
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.Use), new(1500, GameInput.Use), new(3600, GameInput.None)]);

    public Terrain Terrain => _terrain;
    public Water Water => _water;
    public IReadOnlyList<int> Crates => _crates;
    public int Boat => _boat;
    public int Boom => _boom;
    public int Boulder => _boulder;
    public int Stage => _stage;
    /// <summary>Where and at which tick the boulder hit the water.</summary>
    public (long Tick, Vector3 Position)? Splash { get; private set; }

    /// <summary>A body between the previous tick (0) and the current one (1).</summary>
    public (Vector3 Position, Quaternion Turn) Pose(int body, float blend)
    {
        var now = _world[body];
        return _before.TryGetValue(body, out var then)
            ? (Vector3.Lerp(then.Position, now.Position, blend), Quaternion.Slerp(then.Turn, now.Orientation, blend)) : (now.Position, now.Orientation);
    }

    protected override void OnReset()
    {
        _view?.Dispose();
        _view = null;
        _world = new();
        _world.AddTerrain(_terrain, friction: .5f);
        _water = new(LowTide, new WaterWaves(new(-.35f, -1), wavelength: 17, height: .55f, spread: .55f), _bed, Cove.Stream)
        {
            Ripples = new(cells: 160, cellSize: .25f)
        };
        _floats = new(_world, _water);
        _delivered.Clear();
        _before.Clear();
        Splash = null;
        (_stage, _afloat, _moored, _splashed) = (0, false, false, false);

        foreach (var rock in Cove.Rocks)
            _world.Add(RigidMotion.Static, [RigidShape.Convex(Shapes.Rock(rock.Z, (int)(rock.X * 7)))], new(rock.X, _terrain.Height(rock.X, rock.Y) + rock.Z * .45f, rock.Y));
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(.22f, 7, .22f))], new(Mooring.X, -3.5f, Mooring.Y));

        // The boom lies across the river, and the crates wait above it.
        var gate = Cove.Bed.At(Gate);
        var (at, along) = (Cove.Bed.Points[Gate], new Vector3(gate.Direction.X, 0, gate.Direction.Y));
        var across = new Vector3(-along.Z, 0, along.X);
        var turn = Turn(along);
        _boom = _world.Add(RigidMotion.Static, [RigidShape.Box(new(.2f, .3f, 5))], at + new Vector3(0, -.2f, 0), turn);
        for (int i = 0; i < CrateCount; i++)
        {
            var place = at - along * (1.6f + 1.4f * (i / 3)) + across * (1.5f * (i % 3 - 1) + .3f * (i / 3)) + new Vector3(0, .3f + .06f * i, 0);
            _crates[i] = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(CrateHalf, density: .32f + .05f * i)], place, turn, friction: .35f);
        }
        // Ballast in the keel brings the boat back upright.
        float x = 13, z = 7.5f;
        _boat = _world.Add(RigidMotion.Dynamic,
        [
            RigidShape.Convex(Shapes.Hull, density: .24f),
            RigidShape.Box(new(1.3f, .09f, .13f), new(-.2f, -.5f, 0), density: 5)
        ], new(x, _terrain.Height(x, z) + .8f, z), Turn(new(.25f, 0, 1)), friction: .4f);
        _boulder = _world.Add(RigidMotion.Static, [RigidShape.Convex(Shapes.Rock(1.25f, 5), density: 2.6f)], Ledge);
        Remember();
    }

    // Unit quaternion that turns the X axis to a flat direction. Square roots are the same on every machine.
    private static Quaternion Turn(Vector3 to)
    {
        double length = Math.Sqrt((double)to.X * to.X + (double)to.Z * to.Z), cos = to.X / length, sin = -to.Z / length;
        double half = Math.Sqrt((1 + cos) / 2), other = half < 1e-6 ? 1 : sin / (2 * half);
        return new(0, (float)other, 0, (float)half);
    }

    private void Remember()
    {
        foreach (int id in (ReadOnlySpan<int>)[.. _crates, _boat, _boulder]) _before[id] = (_world[id].Position, _world[id].Orientation);
    }

    protected override void OnTick(GameInput input)
    {
        Remember();
        if (input == GameInput.Use) Work();
        double tide = Math.Clamp((Tick - TideStart) / (double)(TideEnd - TideStart), 0, 1);
        _water.Level = (float)(LowTide + (HighTide - LowTide) * tide * tide * (3 - 2 * tide));
        // Ripples cover forty meters: the river until the crates are through, then the cove.
        var lead = _world[_crates[0]].Position;
        var boat = _world[_boat].Position;
        _water.Ripples!.Focus = _stage < 2 && lead.Z < 4 ? new(lead.X, lead.Z) : new(MathF.Min(boat.X + 8, 28), Math.Clamp(boat.Z + 6, 18, 38));
        _water.Step();
        _floats.Step();
        Steer();
        _world.Step();

        foreach (var splash in _floats.Splashes)
            if (splash.Body == _boulder && !_splashed)
            {
                _splashed = true;
                Splash = (Tick, splash.Position);
                Emit(new("splashed", "boulder"));
            }
        for (int i = 0; i < CrateCount; i++)
            if (_world[_crates[i]].Position.Z > 6 && _delivered.Add(i)) Emit(new("delivered", $"crate-{i}"));
    }

    private void Work()
    {
        if (_stage == 0)
        {
            _world.Remove(_boom);
            Emit(new("opened", "boom"));
        }
        else if (_stage == 1)
        {
            // Trade the resting boulder for one that moves.
            _world.Remove(_boulder);
            _before.Remove(_boulder);
            _boulder = _world.Add(RigidMotion.Dynamic, [RigidShape.Convex(Shapes.Rock(1.25f, 5), density: 2.6f)], Ledge);
            _world.SetVelocity(_boulder, new(-9, 2.5f, 0), new(0, 0, 3));
            _before[_boulder] = (Ledge, Quaternion.Identity);
            Emit(new("pushed", "boulder"));
        }
        else return;
        _stage++;
    }

    // An outboard motor at the stern. It only bites in water, and turns to push the bow toward the mooring.
    private void Steer()
    {
        var state = _world[_boat];
        var bow = Vector3.Transform(Vector3.UnitX, state.Orientation);
        var stern = state.Position + Vector3.Transform(new Vector3(-2.3f, -.45f, 0), state.Orientation);
        var goal = new Vector3(Mooring.X - state.Position.X, 0, Mooring.Y - state.Position.Z);
        float distance = goal.Length();
        if (!_afloat)
        {
            if (!_water.Sample(state.Position.X, state.Position.Z, out var here) || here.Depth < .75f || _floats.Submerged(_boat) < .12f) return;
            _afloat = true;
            Emit(new("afloat", "boat"));
        }
        if (!_moored && distance < 4)
        {
            _moored = true;
            Emit(new("moored", "boat"));
        }
        if (!_water.Sample(stern.X, stern.Z, out var water) || water.Height < stern.Y) return;
        // A short line holds the moored boat near the post.
        if (_moored)
        {
            if (distance > 3) _world.ApplyForce(_boat, goal / distance * (.9f * (distance - 3)), state.Position + bow * 2.4f);
            return;
        }
        float ahead = (bow.X * goal.X + bow.Z * goal.Z) / distance, left = (bow.X * goal.Z - bow.Z * goal.X) / distance;
        float rudder = Math.Clamp(ahead > 0 ? 1.4f * left : left < 0 ? -1 : 1, -1, 1) * .7f - state.AngularVelocity.Y * -.35f;
        float power = (distance > 9 ? 1.5f : .65f) * (ahead > .2f ? 1 : .55f);
        var push = new Vector3(bow.X + bow.Z * rudder, 0, bow.Z - bow.X * rudder);
        _world.ApplyForce(_boat, push * power, stern);
    }

    private JsonObject Body(int id)
    {
        var state = _world[id];
        return new()
        {
            ["x"] = MathF.Round(state.Position.X, 3), ["y"] = MathF.Round(state.Position.Y, 3), ["z"] = MathF.Round(state.Position.Z, 3),
            ["speed"] = MathF.Round(state.Velocity.Length(), 2), ["submerged"] = MathF.Round(_floats.Submerged(id), 2)
        };
    }

    public override JsonObject State
    {
        get
        {
            var state = new JsonObject
            {
                ["water"] = new JsonObject
                {
                    ["level"] = MathF.Round(_water.LevelAt(1), 3), ["tide"] = Tick < TideStart ? "low" : Tick < TideEnd ? "rising" : "high",
                    ["ripples"] = _water.Ripples!.Active
                },
                ["bodies"] = new JsonObject { ["digest"] = $"{_world.Digest():x16}" },
                ["boat"] = Body(_boat),
                ["boulder"] = Body(_boulder)
            };
            state["boat"]!["afloat"] = _afloat;
            state["boat"]!["moored"] = _moored;
            for (int i = 0; i < CrateCount; i++) state[$"crate-{i}"] = Body(_crates[i]);
            return state;
        }
    }

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new(this)).Draw(this, blend, aspect, TickAt(blend) / 60);
}
