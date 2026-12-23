using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What is drawn of someone on foot on one tick.</summary>
public readonly record struct Stance(Vector3 Position, Vector3 Facing, float Speed, float Walked)
{
    public static Stance Lerp(Stance a, Stance b, float t) => new(Vector3.Lerp(a.Position, b.Position, t), Vector3.Lerp(a.Facing, b.Facing, t),
        float.Lerp(a.Speed, b.Speed, t), float.Lerp(a.Walked, b.Walked, t));

    /// <summary>The same person after a move of one tick. They turn over a few ticks.</summary>
    public Stance Move(Vector3 position)
    {
        var step = (position - Position) with { Y = 0 };
        float length = step.Length(), speed = length * 60;
        var facing = Facing;
        if (speed > .15f)
        {
            facing += (step / length - facing) * .15f;
            // Exactly backwards, the sum would shrink to nothing.
            facing = facing.LengthSquared() > .01f ? Vector3.Normalize(facing) : new(-Facing.Z, 0, Facing.X);
        }
        return new(position, facing, Speed + (speed - Speed) * .2f, Walked + length);
    }
}

/// <summary>
/// A courier carries a parcel across a busy town. The traffic drives by itself, and people wait at the lights. The courier
/// may cross anywhere, and the cars brake.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    public const int Blocks = 3, Cars = 84, People = 190;
    private const float Speed = 2.6f, Radius = .3f;

    public static City City { get; } = new(Blocks);
    /// <summary>In front of the block in the east.</summary>
    public static Vector3 Door { get; } = new(33.5f, City.KerbHeight, 4);

    private Traffic _traffic = null!;
    private NavCrowd _crowd = null!;
    private StreetCrowd _street = null!;
    private Random _random = null!;
    private Stance[] _before = [], _now = [];
    private TrafficVehicle[] _carsBefore = [], _carsNow = [];
    private Stance _courierBefore, _courier;
    private int _agent, _arrivals, _forPeople;
    private readonly bool[] _braked = new bool[Cars]; // Cars that have stopped for the courier on this walk over the road.
    private bool _onRoad, _done;

    public override string Title => "Crosstown";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.crosstown";
    public override bool IsComplete => _done;
    public Traffic Traffic => _traffic;

    // Ticks and direction. North is up on the screen.
    private static readonly (int Ticks, float X, float Y)[] Legs =
        [(40, 0, 0), (275, 0, -1), (1185, 1, 0), (320, 0, 1), (180, 0, 0), (420, 1, 0)];

    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Legs.SelectMany(leg => Enumerable.Repeat(leg, leg.Ticks))
        .Select((leg, i) => new ScheduledInput<PlayerCommand>(i + 1, new(MoveX: leg.X, MoveY: leg.Y)))]);

    protected override void OnReset()
    {
        _random = new(Seed + 3);
        _traffic = new(City.Map, Seed);
        while (_traffic.Count < Cars)
        {
            int lane = City.Roads[_random.Next(City.Roads.Count)];
            var driver = _random.Next(5) == 0
                ? new TrafficDriver { Length = 5.6f, Width = 1.95f, Acceleration = 1.5f, Pace = .9f }
                : new TrafficDriver { Pace = .9f + .25f * _random.NextSingle() };
            _traffic.TryAdd(lane, 6 + _random.NextSingle() * (City.Map.Lanes[lane].StopLine - 6), driver);
        }
        var body = new NavBody(new(.25f, .9f, .25f), .2f);
        _crowd = new(new NavMesh(body, [.. City.Floors, .. City.Buildings])) { LookInterval = 4 };
        for (int i = 0; i < People; i++) _crowd.Add(Somewhere(), 1.1f + .5f * _random.NextSingle());
        for (int i = 0; i < People; i++) _crowd.SetGoal(i, Somewhere());
        _street = new(_crowd, _traffic);

        _courier = _courierBefore = new(new(-32.5f, City.KerbHeight, 6), Vector3.UnitZ, 0, 0);
        _agent = _crowd.Add(_courier.Position, Speed, .4f);
        _now = new Stance[People];
        for (int i = 0; i < People; i++) _now[i] = new(_crowd[i].Position, City.Way(i), 0, i); // Start at different points of the stride.
        _before = [.. _now];
        _carsNow = [.. Enumerable.Range(0, Cars).Select(i => _traffic[i])];
        _carsBefore = [.. _carsNow];
        (_arrivals, _forPeople, _onRoad, _done) = (0, 0, false, false);
        Array.Clear(_braked);
    }

    private Vector3 Somewhere() => City.Place(_random, _random.Next(Blocks), _random.Next(Blocks));

    protected override void OnCommand(PlayerCommand input)
    {
        (_before, _now) = (_now, _before);
        (_carsBefore, _carsNow) = (_carsNow, _carsBefore);
        _courierBefore = _courier;
        if (!_done) Walk(new((float)input.MoveX, 0, -(float)input.MoveY));

        // The courier is a member of the crowd for the others, but walks where the player wants.
        var velocity = (_courier.Position - _courierBefore.Position) * 60;
        _crowd.Place(_agent, _courier.Position);
        if (velocity.LengthSquared() > .1f) _crowd.SetGoal(_agent, _courier.Position + velocity);
        else _crowd.ClearGoal(_agent);
        _traffic.Report(_courier.Position, velocity, Radius);
        _street.Step();

        for (int i = 0; i < People; i++)
        {
            _now[i] = _before[i].Move(_crowd[i].Position);
            if (!_crowd[i].Arrived) continue;
            _arrivals++;
            _crowd.SetGoal(i, Somewhere());
        }
        _forPeople = 0;
        for (int i = 0; i < Cars; i++)
        {
            _carsNow[i] = _traffic[i];
            if (_carsNow[i].Waiting != TrafficWait.People) continue;
            _forPeople++;
            if (_onRoad && !_braked[i] && Ahead(_carsNow[i]))
            {
                _braked[i] = true;
                Emit(new("braked", $"car-{i}"));
            }
        }
        if (OnRoad(_courier.Position) != _onRoad)
        {
            _onRoad = !_onRoad;
            Array.Clear(_braked);
            Emit(new(_onRoad ? "stepped-out" : "crossed", "courier"));
        }
        if (_done || Vector3.Distance(_courier.Position, Door) > 1.2f) return;
        _done = true;
        Emit(new("delivered", "parcel"));
    }

    // Whether the courier is on the road in front of a car.
    private bool Ahead(in TrafficVehicle car)
    {
        var apart = _courier.Position - car.Position;
        float along = Vector3.Dot(apart, car.Forward);
        return along is > 0 and < 25 && (apart - car.Forward * along).Length() < 4;
    }

    private static bool OnRoad(Vector3 p) => p.Y < City.KerbHeight / 2;

    private void Walk(Vector3 wish)
    {
        float length = wish.Length();
        if (length > 1) wish /= length;
        var to = _courier.Position + wish * (Speed / 60);
        foreach (var wall in City.Buildings)
        {
            var near = Vector3.Clamp(to, wall.Min, wall.Max) with { Y = to.Y };
            Push(to - near);
        }
        for (int i = 0; i < Cars; i++)
        {
            var car = _traffic[i];
            var apart = (to - car.Position) with { Y = 0 };
            if (apart.LengthSquared() > 25) continue;
            Vector3 ahead = car.Forward with { Y = 0 }, side = new(-ahead.Z, 0, ahead.X);
            float along = Vector3.Dot(apart, ahead), across = Vector3.Dot(apart, side), l = car.Driver.Length / 2, w = car.Driver.Width / 2;
            Push(apart - ahead * Math.Clamp(along, -l, l) - side * Math.Clamp(across, -w, w));
        }
        float half = Blocks / 2f * City.Pitch - City.Street / 2;
        to = Vector3.Clamp(to, new(-half), new(half));
        to.Y = 0;
        foreach (var floor in City.Floors)
            if (floor.Max.Y > 0 && to.X >= floor.Min.X && to.X <= floor.Max.X && to.Z >= floor.Min.Z && to.Z <= floor.Max.Z) to.Y = floor.Max.Y;
        _courier = _courier.Move(to);

        void Push(Vector3 off)
        {
            float distance = off.Length();
            if (distance is > 1e-4f and < Radius) to += off * ((Radius - distance) / distance);
        }
    }

    public Stance Courier(float blend) => Stance.Lerp(_courierBefore, _courier, blend);
    public Stance Person(int i, float blend) => Stance.Lerp(_before[i], _now[i], blend);
    public (Vector3 Position, Vector3 Forward, TrafficVehicle Now) Car(int i, float blend)
    {
        var (a, b) = (_carsBefore[i], _carsNow[i]);
        return (Vector3.Lerp(a.Position, b.Position, blend), Vector3.Normalize(Vector3.Lerp(a.Forward, b.Forward, blend)), b);
    }

    public override JsonObject State => new()
    {
        ["courier"] = new JsonObject
        {
            ["x"] = MathF.Round(_courier.Position.X, 3), ["z"] = MathF.Round(_courier.Position.Z, 3), ["onRoad"] = _onRoad, ["delivered"] = _done,
        },
        ["traffic"] = new JsonObject
        {
            ["cars"] = _traffic.Count, ["standing"] = _carsNow.Count(c => c.Speed < .1f), ["forPeople"] = _forPeople,
            ["driven"] = MathF.Round(_carsNow.Sum(c => c.Travelled), 2),
        },
        ["people"] = new JsonObject
        {
            ["count"] = People, ["waiting"] = _street.Waiting, ["crossing"] = _street.Crossing, ["arrivals"] = _arrivals,
            ["walked"] = MathF.Round(_now.Select((p, i) => p.Walked - i).Sum(), 2),
        },
    };

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
