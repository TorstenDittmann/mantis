using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>What one person does on one tick, as far as the picture needs it.</summary>
public readonly record struct Stance(Vector3 Position, float Heading, float Walk, float Stride, float Rest)
{
    public static Stance Lerp(in Stance a, in Stance b, float t) => new(Vector3.Lerp(a.Position, b.Position, t), a.Heading + Wrap(b.Heading - a.Heading) * t,
        float.Lerp(a.Walk, b.Walk, t), float.Lerp(a.Stride, b.Stride, t), float.Lerp(a.Rest, b.Rest, t));
    public static float Wrap(float a) => a - MathF.Tau * MathF.Floor((a + MathF.PI) / MathF.Tau);
}

/// <summary>How someone looks. Figure picks a body, Seed the colors of the clothes.</summary>
public readonly record struct Looks(int Figure, int Seed, float Height, bool Phone, bool Bag, bool Talks);

/// <summary>One model of the traffic, with the driver that suits it.</summary>
public sealed record Make(string Name, TrafficDriver Driver, float Wheel, int Share, Vector3[] Paints)
{
    public bool Scooter => Driver.Length < 3;
}

/// <summary>Where a vehicle is drawn. Rolled is the distance its wheels have turned.</summary>
public readonly record struct Drive(Vector3 Position, Vector3 Forward, float Speed, float Rolled, int Lamps);

/// <summary>How full the town is.</summary>
public sealed record Density(string Name, int People, int Cars, int Express)
{
    /// <summary>Seeds pick one of these. The first is the ordinary evening.</summary>
    public static readonly Density[] All = [new("busy", 1000, 96, 44), new("quiet", 150, 18, 8), new("rush hour", 3000, 170, 84)];
}

/// <summary>Everyone in the town except the player: thousands on foot and the traffic. Same seed, same evening.</summary>
public sealed class Life
{
    private static readonly Vector3 White = new(.76f, .77f, .76f), Black = new(.018f, .019f, .022f), Silver = new(.42f, .44f, .46f), Grey = new(.12f, .13f, .14f),
        Blue = new(.03f, .07f, .19f), Red = new(.36f, .02f, .02f), Sand = new(.42f, .36f, .26f), Green = new(.03f, .1f, .07f), Coral = new(.6f, .1f, .05f), Mint = new(.3f, .52f, .45f);
    public static readonly Make[] Makes =
    [
        new("city-taxi", new() { Length = 4.7f, Width = 1.75f, Pace = 1.02f }, .32f, 20, [Black, Black, new(.02f, .05f, .16f), new(.6f, .35f, .02f)]),
        new("hatchback", new() { Length = 4.1f, Width = 1.8f }, .32f, 15, [Red, White, Blue, Silver, Mint]),
        new("estate-car", new() { Length = 4.7f, Width = 1.85f }, .33f, 14, [Grey, Silver, Black, Green, White]),
        new("suv", new() { Length = 4.65f, Width = 1.88f, Pace = 1.05f }, .36f, 14, [White, Black, Red, Grey, Sand]),
        new("kei-van", new() { Length = 3.4f, Width = 1.5f, Pace = .94f }, .27f, 12, [White, White, Sand, Mint, Silver]),
        new("delivery-van", new() { Length = 5.95f, Width = 2.02f, Acceleration = 1.5f, Pace = .92f }, .35f, 10, [White, White, Silver, Blue]),
        new("non-step-city-bus", new() { Length = 11.4f, Width = 2.5f, Acceleration = 1, Pace = .8f }, .48f, 5, [new(.74f, .74f, .7f)]),
        new("motor-scooter", new() { Length = 1.9f, Width = .75f, Acceleration = 2.6f, Pace = 1.05f }, .236f, 6, [Coral, White, Black, Mint]),
        new("delivery-scooter", new() { Length = 2, Width = .75f, Acceleration = 2.4f }, .24f, 4, [White, Red, Blue]),
    ];
    public const int Figures = 10;

    public Density Density { get; }
    public Traffic Traffic { get; }
    public NavCrowd Crowd { get; }
    public StreetCrowd Street { get; }
    public Looks[] People { get; }
    /// <summary>For every vehicle its make and paint.</summary>
    public (int Make, int Paint, int Rider)[] Cars { get; }
    /// <summary>Ticks that people wait before they walk on.</summary>
    private readonly int[] _until;
    /// <summary>For how many ticks someone has stood on the road although they want to leave it.</summary>
    private readonly int[] _stuck;
    private readonly int[] _ids;
    private readonly bool[] _express;
    private Stance[] _before, _now;
    private Drive[] _carsBefore, _carsNow;
    private readonly Random _random;
    private readonly float[] _speed;
    private readonly int[] _stands;
    public int Arrivals { get; private set; }
    /// <summary>The most ticks that a vehicle has stood in one place so far.</summary>
    public int LongestStop { get; private set; }
    public int Self { get; }

    public Life(Density density, int seed, Vector3 player)
    {
        Density = density;
        _random = new(seed * 7 + 11);
        Traffic = new(Town.Map, seed);
        Cars = new (int, int, int)[density.Cars + density.Express];
        _ids = new int[Cars.Length];
        _express = new bool[Cars.Length];
        _stands = new int[Cars.Length];
        _carsNow = new Drive[Cars.Length];
        int shares = Makes.Sum(m => m.Share);
        for (int i = 0; i < Cars.Length; i++)
        {
            _express[i] = i >= density.Cars;
            int pick = _random.Next(shares), make = 0;
            while ((pick -= Makes[make].Share) >= 0) make++;
            if (_express[i] && make == 6) make = 5;
            Cars[i] = (make, _random.Next(Makes[make].Paints.Length), _random.Next(Figures * 64));
            var driver = Personal(Makes[make].Driver);
            for (_ids[i] = -1; _ids[i] < 0;)
            {
                var lanes = _express[i] ? Town.Express : Town.Roads;
                var lane = Town.Map.Lanes[lanes[_random.Next(lanes.Count)]];
                _ids[i] = Traffic.TryAdd(lane.Id, driver.Length + 1 + _random.NextSingle() * (lane.StopLine - driver.Length - 2), driver, _express[i] ? 14 : 0);
            }
            _carsNow[i] = Look(i, 0);
        }
        _carsBefore = [.. _carsNow];

        // Boxes that lie in each other are fine for the walkers.
        Crowd = new(new NavMesh(new NavBody(new(.24f, .85f, .24f), .2f), [.. Town.Floors, .. Town.Buildings, .. Town.Posts]))
        {
            LookInterval = density.People > 2000 ? 6 : 4, PlansPerTick = 16, Horizon = 1.3f
        };
        People = new Looks[density.People];
        _until = new int[People.Length];
        _stuck = new int[People.Length];
        _speed = new float[People.Length];
        _now = new Stance[People.Length];
        for (int i = 0; i < People.Length; i++)
        {
            int figure = _random.Next(Figures);
            // Some of the figures are short, so people of one body differ in height and still look like a crowd.
            People[i] = new(figure, 1 + _random.Next(4000), Heights[figure] * (.96f + .1f * _random.NextSingle()), _random.Next(5) == 0, _random.Next(5) < 3, _random.Next(3) == 0);
            _speed[i] = 1.15f + .4f * _random.NextSingle();
            var at = Somewhere(i);
            Crowd.Add(at, _speed[i], .3f);
            _until[i] = i % 4 == 0 ? _random.Next(900) : 0;
            if (_until[i] == 0) Crowd.SetGoal(i, Somewhere(i));
            _now[i] = new(Crowd[i].Position, _random.NextSingle() * MathF.Tau, 0, _random.NextSingle(), _random.NextSingle() * 20);
        }
        _before = [.. _now];
        Self = Crowd.Add(player, 1.6f, .35f);
        Street = new(Crowd, Traffic);
    }

    private static readonly float[] Heights = [1.05f, 1.02f, 1.1f, .97f, 1.01f, 1.06f, 1.05f, 1.04f, 1.05f, 1.12f];

    private TrafficDriver Personal(TrafficDriver driver) => driver with { Pace = driver.Pace * (.92f + .18f * _random.NextSingle()), Headway = .9f + .6f * _random.NextSingle() };

    /// <summary>Most people are near the scramble and in the shopping street. The rest are spread over the town.</summary>
    private Vector3 Somewhere(int person)
    {
        float roll = _random.NextSingle(), t = _random.NextSingle(), u = _random.NextSingle();
        const float kerb = Town.Street / 2 + 1.2f, wall = Town.Street / 2 + Town.Pavement - .5f, walk = Town.KerbHeight;
        if (roll < .3f) return new((t * 2 - 1) * (Town.ArcadeHalf - .7f), walk, wall + u * (Town.Block - 2 * Town.Pavement));
        // Thousands would fill the corners of the scramble until nobody can leave the road, so then more of them live elsewhere.
        float busy = Density.People > 2000 ? .42f : .75f;
        // Nobody stops right at the corner, where they would keep others from leaving the road.
        float along = kerb + 9 + (Town.Block - 11.4f) * (roll < busy ? u * u : u), across = Between(kerb, wall, t);
        int sx = _random.Next(2) * 2 - 1, sz = _random.Next(2) * 2 - 1;
        // The four corners of the scramble and the pavements that lead there.
        if (roll < busy) return _random.Next(3) == 0 && sz < 0 ? new(sx * across, walk, sz * along) : new(sx * along, walk, sz * across);
        int x = _random.Next(Town.West, Town.East), z = _random.Next(Town.North, Town.South);
        var (x0, z0, x1, z1) = Town.Land(x, z);
        float d = across - Town.Street / 2;
        return _random.Next(4) switch
        {
            0 => new(Between(x0 + 2, x1 - 2, u), walk, z0 + d),
            1 => new(Between(x0 + 2, x1 - 2, u), walk, z1 - d),
            2 => new(x0 + d, walk, Between(z0 + 2, z1 - 2, u)),
            _ => new(x1 - d, walk, Between(z0 + 2, z1 - 2, u)),
        };
    }

    // float.Lerp rounds once on processors that can multiply and add in one step, and twice in WebAssembly.
    // One goal that differs in the last bit sends the whole crowd another way, so this always rounds the same.
    public static float Between(float a, float b, float t) => a + (b - a) * t;
    public static Vector3 Between(Vector3 a, Vector3 b, float t) => a + (b - a) * t;

    public void Step(int tick, Vector3 player, Vector3 velocity, bool onFoot)
    {
        (_before, _now) = (_now, _before);
        (_carsBefore, _carsNow) = (_carsNow, _carsBefore);
        // The player is a member of the crowd for the others, but goes where they want.
        Crowd.Place(Self, onFoot ? player : new(0, Town.KerbHeight, Town.Street / 2 + 2));
        if (onFoot && velocity.LengthSquared() > .1f) Crowd.SetGoal(Self, player + velocity);
        else Crowd.ClearGoal(Self);
        Traffic.Report(player, velocity, onFoot ? .3f : .45f);
        Street.Step();
        for (int i = 0; i < People.Length; i++)
        {
            var agent = Crowd[i];
            ref readonly var last = ref _before[i];
            var step = (agent.Position - last.Position) with { Y = 0 };
            float pace = step.Length() * 60, heading = last.Heading;
            if (pace > .25f) heading += Math.Clamp(Stance.Wrap(MathF.Atan2(step.X, step.Z) - heading) * .16f, -.12f, .12f);
            float walk = last.Walk + Math.Clamp(MathF.Min(1, pace / .7f) - last.Walk, -.07f, .07f);
            _now[i] = new(agent.Position, heading, walk, last.Stride + step.Length(), last.Rest + 1 / 60f);
            // Someone who finds the pavement full tries another way instead of holding up the traffic.
            _stuck[i] = pace < .3f && Street.CrossingOf(i) >= 0 ? _stuck[i] + 1 : 0;
            if (_stuck[i] == 120)
            {
                _stuck[i] = _until[i] = 0;
                Crowd.SetGoal(i, Somewhere(i));
            }
            if (_until[i] > 0)
            {
                if (tick >= _until[i])
                {
                    _until[i] = 0;
                    Crowd.SetGoal(i, Somewhere(i));
                }
            }
            else if (agent.Arrived)
            {
                Arrivals++;
                _until[i] = tick + (_random.Next(3) == 0 ? 240 + _random.Next(900) : 1);
            }
        }
        for (int i = 0; i < _ids.Length; i++)
        {
            if (_express[i] && Traffic[_ids[i]] is var car && car.Distance > Town.Map.Lanes[car.Lane].StopLine - 40)
            {
                // Those who leave over the bridge come back at the other end of the town.
                var driver = Personal(Makes[Cars[i].Make].Driver);
                int id = Traffic.TryAdd(Town.Express[_random.Next(Town.Express.Count)], driver.Length + 1, driver, 12);
                if (id >= 0)
                {
                    Traffic.Remove(_ids[i]);
                    _ids[i] = id;
                    _carsBefore[i] = Look(i, 0);
                }
            }
            _carsNow[i] = Look(i, tick);
            _stands[i] = _carsNow[i].Speed < .1f ? _stands[i] + 1 : 0;
            LongestStop = Math.Max(LongestStop, _stands[i]);
        }
    }

    private Drive Look(int i, int tick)
    {
        var car = Traffic[_ids[i]];
        int lamps = (car.Acceleration < -.6f || car.Speed < .1f ? 1 : 0) | (car.Bend < 0 ? 2 : car.Bend > 0 ? 4 : 0);
        return new(car.Position, car.Forward, car.Speed, car.Travelled, lamps);
    }

    public Stance Person(int i, float blend) => Stance.Lerp(_before[i], _now[i], blend);
    public Vector3 PersonAt(int i) => _now[i].Position;
    public Drive Car(int i, float blend)
    {
        ref readonly var a = ref _carsBefore[i];
        ref readonly var b = ref _carsNow[i];
        return b with { Position = Vector3.Lerp(a.Position, b.Position, blend), Forward = Vector3.Normalize(Vector3.Lerp(a.Forward, b.Forward, blend)), Rolled = float.Lerp(a.Rolled, b.Rolled, blend) };
    }
    public Drive CarNow(int i) => _carsNow[i];
}
