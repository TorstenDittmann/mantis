using System.Numerics;

namespace Mantis.Core;

/// <summary>How a vehicle is built and driven, in units and seconds.</summary>
public sealed record TrafficDriver
{
    public static TrafficDriver Default { get; } = new();

    public float Length { get; init; } = 4.4f;
    public float Width { get; init; } = 1.8f;
    public float Acceleration { get; init; } = 2;
    /// <summary>The braking it plans with. In an emergency it brakes with <see cref="Traffic.HardBraking"/>.</summary>
    public float Braking { get; init; } = 2.5f;
    /// <summary>Seconds it stays behind the vehicle ahead.</summary>
    public float Headway { get; init; } = 1.2f;
    /// <summary>The space it leaves in a queue.</summary>
    public float Gap { get; init; } = 2;
    /// <summary>Its cruising speed as a share of the speed limit.</summary>
    public float Pace { get; init; } = 1;

    internal void Validate()
    {
        foreach (float value in (ReadOnlySpan<float>)[Length, Width, Acceleration, Braking, Gap, Pace])
            if (!(value > 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(TrafficDriver));
        if (!(Headway >= 0) || !float.IsFinite(Headway) || Braking > Traffic.HardBraking) throw new ArgumentOutOfRangeException(nameof(TrafficDriver));
    }
}

/// <summary>What a vehicle slows down or stands still for.</summary>
public enum TrafficWait : byte { None, Vehicle, Signal, Junction, People, Destination }

/// <summary>
/// One vehicle. Position is the middle of its footprint on the road and Forward the unit direction it points in.
/// Distance is the front bumper's place along the lane. Bend announces its next turn: -1 is left and 1 is right.
/// </summary>
public readonly record struct TrafficVehicle(Vector3 Position, Vector3 Forward, float Speed, float Acceleration, int Lane, float Distance,
    float Travelled, int Bend, TrafficWait Waiting, bool Arrived, TrafficDriver Driver);

/// <summary>
/// Drives vehicles along the lanes of a <see cref="RoadMap"/>. They keep their distance (IDM, Treiber et al. 2000), obey
/// signals, take turns at junctions and stop for people. A vehicle enters a junction only when the turn is free and there
/// is room behind it. Vehicles are processed in the order they were added, so the same calls give the same traffic.
/// </summary>
public sealed partial class Traffic
{
    /// <summary>The strongest braking, in units per second squared.</summary>
    public const float HardBraking = 8;
    private const float StepAside = .2f; // Space to the side between a vehicle and a person that it passes.
    private const int Patience = 75 * 60; // Ticks at a stop line after which a vehicle goes before the others.
    private const int Detour = 15 * 60; // Ticks after which one without a destination takes a turn that has room.
    private const float Foresight = 3.5f; // Seconds that a person on a crossing is expected to keep walking.

    private struct Hop
    {
        public int Lane;
        public float Start; // The odometer reading of the front bumper at the lane's start.
        public bool Granted;
        public int Asked; // The tick at which the vehicle first asked for this turn. -1 before that.
    }

    private sealed class Car(TrafficDriver driver)
    {
        public readonly TrafficDriver Driver = driver;
        public readonly List<Hop> Hops = []; // From the lane that holds the tail to the farthest planned one.
        public int At; // The hop that holds the front.
        public float Front, First, Speed, Acceleration;
        public int GoalLane = -1, Choices;
        public int Since = -1; // The tick at which it came to the current stop line first in the queue.
        public float Goal;
        public bool Arrived;
        public TrafficWait Waiting;
        public float Rear => Front - Driver.Length;
        /// <summary>Where it stands still if it brakes a little harder than planned.</summary>
        public float Halt => Speed * Speed / (2.6f * Driver.Braking);
    }

    private readonly record struct Person(Vector3 Position, Vector3 Velocity, float Radius);
    private readonly record struct Block(float At, float Side, float Radius);
    private readonly record struct Request(int Car, int Hop, int Priority, int Asked, bool Impatient);
    private readonly record struct Span(float Low, float High);
    /// <summary>A rectangle on a crossing: from one kerb to the other, and to the side.</summary>
    private readonly record struct Body(float Low, float High, float Left, float Right);

    private readonly List<Car?> _cars = [];
    private readonly List<int>[] _on;      // Cars with any part on each lane, in driving order.
    private readonly List<int>[] _holders; // Cars that may use each turn, until their tail leaves it.
    private readonly List<Block>[] _blocks;
    private readonly List<int> _blocked = [];
    private readonly List<Person> _people = [];
    private readonly List<Span>[] _walkers; // Where people are on each crossing and will be soon.
    private readonly List<Body>[] _bodies; // What part of each crossing vehicles cover or can no longer avoid.
    private readonly bool[] _wanted;
    private readonly List<Request> _requests = [];
    private readonly Dictionary<int, int[]> _routes = [];
    private readonly HashSet<int> _refused = [], _saved = [];
    private readonly List<(float To, float Past, bool Yields)> _strips = [];
    private readonly int[]?[] _entries; // The turns that lead into each lane.
    private readonly int _seed;

    public RoadMap Map { get; }
    public int Tick { get; private set; }
    /// <summary>One more than the highest id. Use <see cref="Contains"/> to skip removed vehicles.</summary>
    public int Capacity => _cars.Count;
    public int Count { get; private set; }

    public Traffic(RoadMap map, int seed = 0)
    {
        Map = map ?? throw new ArgumentNullException(nameof(map));
        map.Close();
        _seed = seed;
        _on = Lists<int>(map.Lanes.Count);
        _holders = Lists<int>(map.Lanes.Count);
        _blocks = Lists<Block>(map.Lanes.Count);
        _walkers = Lists<Span>(map.Crossings.Count);
        _bodies = Lists<Body>(map.Crossings.Count);
        _wanted = new bool[map.Crossings.Count];
        _entries = new int[map.Lanes.Count][];

        static List<T>[] Lists<T>(int count)
        {
            var lists = new List<T>[count];
            for (int i = 0; i < count; i++) lists[i] = [];
            return lists;
        }
    }

    public bool Contains(int id) => id >= 0 && id < _cars.Count && _cars[id] is not null;

    public TrafficVehicle this[int id]
    {
        get
        {
            var car = At(id);
            float axle = car.Driver.Length * .2f;
            Vector3 front = Point(car, car.Front - axle), rear = Point(car, car.Rear + axle), along = front - rear;
            int bend = 0;
            for (int i = car.At; i < car.Hops.Count && i <= car.At + 1; i++)
                if (Map.Lanes[car.Hops[i].Lane] is { IsTurn: true } turn) bend = turn.Bend;
            var hop = car.Hops[car.At];
            return new((front + rear) * .5f, along / RoadMath.Length(along), car.Speed, car.Acceleration, hop.Lane, car.Front - hop.Start,
                car.Front - car.First, bend, car.Waiting, car.Arrived, car.Driver);
        }
    }

    /// <summary>
    /// Put a vehicle on an ordinary lane with its front bumper at a distance from the start. Returns its id, or -1 when
    /// another vehicle is in the way. The whole vehicle must fit on the lane before its stop line.
    /// </summary>
    public int TryAdd(int lane, float distance, TrafficDriver? driver = null, float speed = 0)
    {
        driver ??= TrafficDriver.Default;
        driver.Validate();
        var road = Ordinary(lane);
        if (!(distance >= driver.Length) || distance > road.StopLine)
            throw new ArgumentOutOfRangeException(nameof(distance), $"Use a distance from {driver.Length} to {road.StopLine} on lane {lane}.");
        if (!(speed >= 0) || !float.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        int slot = 0;
        foreach (int other in _on[lane])
        {
            var car = _cars[other]!;
            float front = car.Front - StartOf(car, lane), rear = front - car.Driver.Length;
            if (rear - driver.Gap < distance && front + car.Driver.Gap > distance - driver.Length) return -1;
            if (front > distance)
            {
                slot++;
                // Do not appear too close behind a slower vehicle to stop.
                if (Safe(rear - distance, car.Speed) < speed) return -1;
            }
            else if (Safe(distance - driver.Length - front, speed) < car.Speed) return -1;
        }
        // Vehicles that have a turn into this lane count on the room at its start.
        foreach (int turn in Entries(lane))
            if (_holders[turn].Exists(c => _cars[c]!.Hops[_cars[c]!.At].Lane != lane) && distance < road.Length / 2) return -1;
        var added = new Car(driver) { Front = distance, First = distance, Speed = speed };
        added.Hops.Add(new() { Lane = lane, Granted = true, Asked = -1 });
        _cars.Add(added);
        _on[lane].Insert(slot, _cars.Count - 1);
        Count++;
        return _cars.Count - 1;
    }

    public void Remove(int id)
    {
        At(id);
        foreach (var hop in _cars[id]!.Hops)
        {
            _on[hop.Lane].Remove(id);
            _holders[hop.Lane].Remove(id);
        }
        _cars[id] = null;
        Count--;
    }

    /// <summary>
    /// Drive to a place on an ordinary lane by the fastest route and stop there. Returns false, and changes nothing, when no
    /// route leads there. Without a destination a vehicle picks its turns by weight. Setting the same one again changes nothing.
    /// </summary>
    public bool SetDestination(int id, int lane, float distance)
    {
        var car = At(id);
        var road = Ordinary(lane);
        if (!(distance >= 0) || distance > road.Length) throw new ArgumentOutOfRangeException(nameof(distance));
        if (car.GoalLane == lane && car.Goal == distance) return true;
        int last = Committed(car);
        var hop = car.Hops[last];
        int from = Map.Lanes[hop.Lane] is { IsTurn: true } turn ? turn.To : hop.Lane;
        // A goal behind the front needs a way around.
        bool ahead = from == lane && (last > car.At || car.Front - hop.Start <= distance || Map.Lanes[hop.Lane].IsTurn);
        if (!ahead && Route(lane)[from] < 0) return false;
        car.Hops.RemoveRange(last + 1, car.Hops.Count - last - 1);
        (car.GoalLane, car.Goal, car.Arrived) = (lane, distance, false);
        return true;
    }

    /// <summary>Drive on without a destination.</summary>
    public void ClearDestination(int id)
    {
        var car = At(id);
        int last = Committed(car);
        car.Hops.RemoveRange(last + 1, car.Hops.Count - last - 1);
        (car.GoalLane, car.Arrived) = (-1, false);
    }

    /// <summary>
    /// Tell vehicles about someone on foot, once per tick before <see cref="Step"/>. Velocity is where they want to go.
    /// Vehicles brake for anyone in front of them and give way to anyone on a crossing who walks toward their lane.
    /// </summary>
    public void Report(Vector3 position, Vector3 velocity, float radius = .3f)
    {
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!Physics3D.Finite(velocity)) throw new ArgumentOutOfRangeException(nameof(velocity));
        if (!(radius >= 0) || !float.IsFinite(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
        _people.Add(new(position, velocity, radius));
    }

    /// <summary>Say that someone waits at a crossing, once per tick before <see cref="Step"/>. Vehicles let them cross unless it has a signal.</summary>
    public void RequestCrossing(int crossing) => _wanted[Crossing(crossing).Id] = true;

    /// <summary>
    /// Whether someone can start to cross now and take this many seconds. The light must allow it, and every vehicle that
    /// comes toward the crossing must be able to stop.
    /// </summary>
    public bool CanCross(int crossing, float seconds)
    {
        var strip = Crossing(crossing);
        if (strip.Signal is { } signal)
        {
            if (signal.At(Tick) != SignalLight.Green || signal.UntilRed(Tick) * Physics3D.TickSeconds < seconds) return false;
        }
        return _bodies[crossing].Count == 0;
    }

    /// <summary>
    /// How far someone on a crossing can walk before a vehicle that stands on it or can no longer stop. Position is the person's
    /// <see cref="RoadCrossing.Local"/> position, and the result is a distance from the first kerb. It is positive or negative
    /// infinity when the way is free.
    /// </summary>
    public float FreeUntil(int crossing, Vector2 position, bool forward, float radius = .3f)
    {
        float limit = forward ? float.PositiveInfinity : float.NegativeInfinity;
        foreach (var body in _bodies[Crossing(crossing).Id])
        {
            // Someone in front of the bumper can go on, because the vehicle waits for them.
            if (position.Y <= body.Left || position.Y >= body.Right) continue;
            if (forward && body.Low >= position.X) limit = MathF.Min(limit, body.Low - radius - StepAside);
            if (!forward && body.High <= position.X) limit = MathF.Max(limit, body.High + radius + StepAside);
        }
        return limit;
    }

    /// <summary>Advance every vehicle by one tick.</summary>
    public void Step(float seconds = Physics3D.TickSeconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        Tick++;
        PlacePeople();
        Grant();
        foreach (var bodies in _bodies) bodies.Clear();
        // Decide with everyone where they were, then move.
        for (int i = 0; i < _cars.Count; i++)
            if (_cars[i] is { } car) car.Acceleration = Drive(i, car, seconds);
        for (int i = 0; i < _cars.Count; i++)
            if (_cars[i] is { } car) Move(i, car, seconds);
        foreach (int lane in _blocked) _blocks[lane].Clear();
        foreach (var walkers in _walkers) walkers.Clear();
        _blocked.Clear();
        _people.Clear();
        Array.Clear(_wanted);
    }

    // ---- Lookups.

    private Car At(int id) => Contains(id) ? _cars[id]! : throw new ArgumentOutOfRangeException(nameof(id));
    private RoadCrossing Crossing(int id) => id >= 0 && id < Map.Crossings.Count ? Map.Crossings[id] : throw new ArgumentOutOfRangeException(nameof(id));
    private RoadLane Ordinary(int lane) => lane >= 0 && lane < Map.Lanes.Count && !Map.Lanes[lane].IsTurn
        ? Map.Lanes[lane] : throw new ArgumentOutOfRangeException(nameof(lane), "Use an ordinary lane, not a turn.");

    private Vector3 Point(Car car, float odometer)
    {
        int i = car.At;
        while (i > 0 && car.Hops[i].Start > odometer) i--;
        return Map.Lanes[car.Hops[i].Lane].At(odometer - car.Hops[i].Start);
    }

    /// <summary>The odometer reading at the start of a lane that holds a part of the car.</summary>
    private static float StartOf(Car car, int lane)
    {
        for (int i = car.At; i >= 0; i--)
            if (car.Hops[i].Lane == lane) return car.Hops[i].Start;
        return float.PositiveInfinity; // It holds the turn but has not reached it.
    }

    /// <summary>The last hop that can no longer change.</summary>
    private static int Committed(Car car)
    {
        int last = car.At;
        while (last + 1 < car.Hops.Count && car.Hops[last + 1].Granted) last++;
        return last;
    }

    private int[] Entries(int lane)
    {
        if (_entries[lane] is { } known) return known;
        var entries = new List<int>();
        foreach (var turn in Map.Lanes) if (turn.To == lane) entries.Add(turn.Id);
        return _entries[lane] = [.. entries];
    }

    // The fastest speed from which hard braking still stops behind something that brakes equally hard.
    private static float Safe(float gap, float lead) => MathF.Sqrt(lead * lead + 2 * HardBraking * MathF.Max(0, gap));

    /// <summary>For every ordinary lane, the turn that leads to the goal lane fastest, or -1. Includes a way back for the goal lane itself.</summary>
    private int[] Route(int goal)
    {
        if (_routes.TryGetValue(goal, out var known)) return known;
        var next = new int[Map.Lanes.Count];
        var cost = new float[Map.Lanes.Count];
        Array.Fill(next, -1);
        Array.Fill(cost, float.PositiveInfinity);
        var open = new PriorityQueue<int, (float, int)>();
        open.Enqueue(goal, (0, goal));
        var done = new bool[Map.Lanes.Count];
        while (open.TryDequeue(out int lane, out var key))
        {
            // The goal lane is expanded once at no cost. Its own entry is then the way around.
            bool root = lane == goal && key.Item1 == 0;
            if (!root && (done[lane] || key.Item1 > cost[lane])) continue;
            if (!root) done[lane] = true;
            if (lane == goal && !root) continue;
            float here = root ? 0 : cost[lane] + Map.Lanes[lane].Length / Map.Lanes[lane].SpeedLimit;
            foreach (int turn in Entries(lane))
            {
                var t = Map.Lanes[turn];
                float total = here + t.Length / t.SpeedLimit;
                if (total >= cost[t.From]) continue;
                (cost[t.From], next[t.From]) = (total, turn);
                open.Enqueue(t.From, (total, t.From));
            }
        }
        return _routes[goal] = next;
    }

    private int Choose(int id, Car car, int lane)
    {
        if (car.GoalLane >= 0) return Route(car.GoalLane)[lane];
        var turns = Map.Lanes[lane].Turns;
        float total = 0;
        foreach (int turn in turns) total += Map.Lanes[turn].Weight;
        if (total <= 0) return -1;
        // A hash instead of a shared generator, so one vehicle's choices do not depend on the others.
        uint h = (uint)_seed * 0x9E3779B1u ^ (uint)id * 0x85EBCA77u ^ (uint)car.Choices++ * 0xC2B2AE3Du;
        h = (h ^ h >> 15) * 0x2C1B3C6Du;
        h = (h ^ h >> 12) * 0x297A2D39u;
        h ^= h >> 15;
        float pick = (h >> 8) * (1f / (1 << 24)) * total;
        int last = -1;
        foreach (int turn in turns)
        {
            float weight = Map.Lanes[turn].Weight;
            if (weight <= 0) continue;
            last = turn;
            if ((pick -= weight) < 0) break;
        }
        return last;
    }

    /// <summary>Plan the hop after this one. False at the destination and where the road ends.</summary>
    private bool Extend(int id, Car car, int hop)
    {
        if (hop + 1 < car.Hops.Count) return true;
        var here = car.Hops[hop];
        var lane = Map.Lanes[here.Lane];
        if (Ends(car, hop)) return false;
        int next = lane.IsTurn ? lane.To : Choose(id, car, lane.Id);
        if (next < 0) return false;
        car.Hops.Add(new() { Lane = next, Start = here.Start + lane.Length, Granted = lane.IsTurn && here.Granted, Asked = -1 });
        return true;
    }

    private static bool Ends(Car car, int hop) => car.GoalLane == car.Hops[hop].Lane && car.Hops[hop].Start + car.Goal >= car.Front - 1;

    // ---- People.

    private void PlacePeople()
    {
        foreach (var person in _people)
        {
            bool crosses = false;
            foreach (int id in Map.CrossingsNear(person.Position) ?? [])
            {
                var strip = Map.Crossings[id];
                var local = strip.Local(person.Position);
                if (local.X <= 0 || local.X >= strip.Length || MathF.Abs(local.Y) > strip.Width / 2 + person.Radius || !strip.SameLevel(person.Position)) continue;
                float ahead = (person.Velocity.X * strip.Axis.X + person.Velocity.Z * strip.Axis.Y) * Foresight;
                _walkers[id].Add(new(local.X + MathF.Min(0, ahead) - person.Radius, local.X + MathF.Max(0, ahead) + person.Radius));
                crosses = true;
            }
            // Where they are, and off the crossings where they will be in a moment.
            for (int step = 0; step < (crosses ? 1 : 2); step++)
            {
                var at = person.Position + person.Velocity * (step * .25f);
                if (Map.SegmentsNear(at) is not { } near) continue;
                foreach (var (lane, segment) in near)
                {
                    var road = Map.Lanes[lane];
                    Vector3 a = road.Points[segment], b = road.Points[segment + 1];
                    float t = RoadMath.Along(at, a, b, out float side);
                    if (side > 3 || MathF.Abs(a.Y + (b.Y - a.Y) * t - at.Y) > RoadMap.Headroom) continue;
                    if (_blocks[lane].Count == 0) _blocked.Add(lane);
                    _blocks[lane].Add(new(road.Mark(segment) + t * (road.Mark(segment + 1) - road.Mark(segment)), side, person.Radius));
                }
            }
        }
    }

    /// <summary>Whether a vehicle should wait in front of a crossing.</summary>
    private bool Yields(in LaneCrossing strip, float halfWidth)
    {
        if (_wanted[strip.Crossing] && Map.Crossings[strip.Crossing].Signal is null) return true;
        foreach (var (low, high) in _walkers[strip.Crossing])
            if (high > strip.Low - halfWidth - StepAside && low < strip.High + halfWidth + StepAside) return true;
        return false;
    }

    // ---- Junctions.

    // Collect the vehicles that ask for a turn, then let them go by priority and by who asked first.
    private void Grant()
    {
        _requests.Clear();
        for (int i = 0; i < _cars.Count; i++)
        {
            if (_cars[i] is not { } car) continue;
            // Only the next turn, unless the lane before it is so short that the vehicle would have to slow down.
            for (int h = car.At; h < car.Hops.Count || Extend(i, car, h - 1); h++)
            {
                var hop = car.Hops[h];
                var lane = Map.Lanes[hop.Lane];
                if (h == car.At || !lane.IsTurn) continue;
                float line = car.Hops[h - 1].Start + Map.Lanes[lane.From].StopLine - car.Front;
                if (line > car.Speed * car.Speed / (2 * car.Driver.Braking) + car.Speed * 1.5f + 8) break;
                var light = lane.Signal?.At(Tick) ?? SignalLight.Green;
                bool open = light == SignalLight.Green || light == SignalLight.Amber && hop.Asked >= 0 && line < 3 && car.Speed < 3 &&
                    MathF.Sqrt(2 * MathF.Max(0, line) / car.Driver.Acceleration) + .3f < lane.Signal!.Value.UntilRed(Tick) * Physics3D.TickSeconds;
                if (hop.Granted)
                {
                    // Give the turn back when the light changes or something else holds the vehicle in front of the line.
                    bool stops = line > car.Speed * car.Speed / (2 * car.Driver.Braking);
                    bool held = car.Waiting is TrafficWait.People or TrafficWait.Vehicle && car.Speed < .1f;
                    if (line <= 0 || !stops || open && !held) continue;
                    for (int later = h; later < car.Hops.Count; later++) _holders[car.Hops[later].Lane].Remove(i);
                    hop.Granted = false;
                    car.Hops[h] = hop;
                    if (h + 1 < car.Hops.Count) car.Hops.RemoveRange(h + 1, car.Hops.Count - h - 1);
                }
                else if (!open) { if (light == SignalLight.Red) { hop.Asked = -1; car.Hops[h] = hop; } }
                else if (First(i, car, h - 1))
                {
                    if (hop.Asked < 0) { hop.Asked = Tick; car.Hops[h] = hop; }
                    if (car.Since < 0) car.Since = Tick;
                    // Nobody who waits long enough is passed over again, whether for the conflict or for the room behind it.
                    _requests.Add(new(i, h, lane.Priority, hop.Asked, Tick - car.Since > Patience));
                }
                break;
            }
        }
        _requests.Sort(static (a, b) => a.Impatient != b.Impatient ? b.Impatient.CompareTo(a.Impatient)
            : a.Priority != b.Priority ? b.Priority.CompareTo(a.Priority)
            : a.Asked != b.Asked ? a.Asked.CompareTo(b.Asked) : a.Car.CompareTo(b.Car));
        _refused.Clear();
        _saved.Clear();
        foreach (var request in _requests)
        {
            var car = _cars[request.Car]!;
            var hop = car.Hops[request.Hop];
            var turn = Map.Lanes[hop.Lane];
            if (_saved.Contains(turn.To) || !Room(car, turn.To))
            {
                if (car.GoalLane < 0 && Tick - car.Since > Detour && Other(car, turn) is >= 0 and var other)
                {
                    // Nobody expects this vehicle anywhere, so it asks for another turn from the next tick on.
                    car.Hops.RemoveRange(request.Hop, car.Hops.Count - request.Hop);
                    var before = car.Hops[^1];
                    car.Hops.Add(new() { Lane = other, Start = before.Start + Map.Lanes[before.Lane].Length, Asked = -1 });
                }
                else if (request.Impatient) _saved.Add(turn.To);
                continue;
            }
            bool free = true;
            foreach (var conflict in turn.Conflicts)
            {
                if (conflict.SameStart) continue; // Whoever went first is ahead.
                // Someone who asked before and also waits for this conflict goes first.
                if (_refused.Contains(conflict.Other)) free = false;
                foreach (int other in _holders[conflict.Other])
                    if (_cars[other]!.Rear - StartOf(_cars[other]!, conflict.Other) is var rear && !(rear > conflict.OtherEnd && float.IsFinite(rear))) { free = false; break; }
                if (!free) break;
            }
            if (!free) { _refused.Add(hop.Lane); continue; }
            hop.Granted = true;
            car.Since = -1;
            car.Hops[request.Hop] = hop;
            if (request.Hop + 1 < car.Hops.Count) car.Hops.RemoveRange(request.Hop + 1, car.Hops.Count - request.Hop - 1);
            Extend(request.Car, car, request.Hop);
            _holders[hop.Lane].Add(request.Car);
        }
    }

    // Another turn from the same lane with room behind it, or -1.
    private int Other(Car car, RoadLane turn)
    {
        foreach (int other in Map.Lanes[turn.From].Turns)
            if (other != turn.Id && Map.Lanes[other].Weight > 0 && Room(car, Map.Lanes[other].To)) return other;
        return -1;
    }

    // Whether every vehicle between this one and the junction already has its turn.
    private bool First(int id, Car car, int hop)
    {
        var on = _on[car.Hops[hop].Lane];
        int ahead = (car.At == hop ? on.IndexOf(id) : on.Count) - 1;
        if (ahead < 0) return true;
        var other = _cars[on[ahead]]!;
        for (int h = 0; h < other.Hops.Count; h++)
            if (other.Hops[h].Lane == car.Hops[hop].Lane) return other.At > h || h + 1 < other.Hops.Count && other.Hops[h + 1].Granted;
        return false;
    }

    // Whether the vehicle fits behind the last one in a lane if all who go there stop as soon as they can.
    private bool Room(Car car, int lane)
    {
        var road = Map.Lanes[lane];
        float room = road.Length, need = car.Driver.Length + car.Driver.Gap;
        foreach (var strip in road.Crossings)
            if (strip.Start < need) need = MathF.Max(need, strip.End + car.Driver.Length + .5f);
        if (_on[lane].Count > 0)
        {
            var last = _cars[_on[lane][^1]]!;
            room = last.Rear - StartOf(last, lane) + last.Halt;
        }
        foreach (int turn in Entries(lane))
            foreach (int other in _holders[turn])
                if (_cars[other]! is var before && before != car && !float.IsFinite(StartOf(before, lane))) room -= before.Driver.Length + before.Driver.Gap;
        return room >= need;
    }

    // ---- Driving.

    private float Drive(int id, Car car, float seconds)
    {
        var driver = car.Driver;
        float v = car.Speed, half = driver.Width / 2;
        float comfort = v * v / (2 * driver.Braking);
        float sight = comfort * 1.5f + v * (driver.Headway + 1) + 15;
        float limit = Map.Lanes[car.Hops[car.At].Lane].SpeedLimit * driver.Pace;
        float ratio = v / limit;
        float free = MathF.Max(-driver.Braking, driver.Acceleration * (1 - ratio * ratio * ratio * ratio));
        float best = free, cap = float.PositiveInfinity;
        float nearest = float.PositiveInfinity;
        var waiting = TrafficWait.None;
        bool ended = false;
        float room = float.PositiveInfinity; // From the front bumper to where the vehicles ahead leave space.
        _strips.Clear();

        // The tail can still cover a crossing on the lanes behind the front.
        for (int h = 0; h < car.At; h++)
            foreach (var strip in Map.Lanes[car.Hops[h].Lane].Crossings)
                if (car.Hops[h].Start + strip.End > car.Rear) Cover(strip, car.Rear - car.Hops[h].Start, float.PositiveInfinity, .2f); // It swings a little wide.

        for (int h = car.At; h < car.Hops.Count || Extend(id, car, h - 1); h++)
        {
            var hop = car.Hops[h];
            var lane = Map.Lanes[hop.Lane];
            float start = hop.Start - car.Front; // From the front bumper to the start of the lane. Negative on it.
            if (start > sight) break;
            if (h > car.At)
            {
                if (lane.IsTurn && !hop.Granted)
                {
                    float line = car.Hops[h - 1].Start + Map.Lanes[lane.From].StopLine - car.Front;
                    // The stop line lies behind a vehicle that already stands between it and the junction.
                    if (line < 0) line = start;
                    // Whoever turned off just before may stand there with the tail at the end of this lane.
                    if (_on[hop.Lane].Count > 0) { var last = _cars[_on[hop.Lane][^1]]!; Follow(start - StartOf(last, hop.Lane), last); }
                    FollowSiblings(lane, start, false);
                    Stop(line, lane.Signal is { } signal && signal.At(Tick) != SignalLight.Green ? TrafficWait.Signal : TrafficWait.Junction);
                    break;
                }
                float slow = lane.SpeedLimit * driver.Pace, over = v * v - slow * slow;
                if (over > 0)
                {
                    float need = over / (2 * MathF.Max(start, .5f));
                    if (need > .7f * driver.Braking) best = MathF.Min(best, -MathF.Min(need, HardBraking));
                }
            }

            // The vehicle ahead on this lane.
            var on = _on[hop.Lane];
            int slot = (h == car.At ? on.IndexOf(id) : on.Count) - 1;
            if (slot >= 0) Follow(start - StartOf(_cars[on[slot]]!, hop.Lane), _cars[on[slot]]!);
            if (lane.IsTurn) FollowSiblings(lane, start, h == car.At);

            foreach (var strip in lane.Crossings)
            {
                float to = start + strip.Start, past = start + strip.End;
                if (past + driver.Length < 0) continue;
                if (to > sight) break;
                if (to <= 0) { Cover(strip, -start - driver.Length, v > .3f ? float.PositiveInfinity : -start); continue; }
                bool can = to - .3f > v * v / (2.4f * driver.Braking);
                if (can) _strips.Add((to, past, Yields(strip, half)));
                else if (v > .3f) Cover(strip, strip.Start, float.PositiveInfinity);
            }
            foreach (var block in _blocks[hop.Lane])
                if (block.Side < half + block.Radius + StepAside - .05f && start + block.At > -.1f)
                    Stop(start + block.At - block.Radius - .5f, TrafficWait.People);

            if (Ends(car, h)) { Stop(start + car.Goal, TrafficWait.Destination); ended = true; break; }
        }
        if (!ended && car.Hops[^1] is var end && Map.Lanes[end.Lane] is { IsTurn: false } road && road.Exits.Count == 0)
        {
            // The road ends here.
            float left = end.Start + road.Length - car.Front;
            if (left <= sight) { Stop(left, TrafficWait.Destination); ended = true; }
        }
        foreach (var (to, past, yields) in _strips)
        {
            if (yields) Stop(to - .7f, TrafficWait.People);
            else if (room < past + driver.Length + .5f) Stop(to - .7f, TrafficWait.Vehicle); // Do not stand on it.
        }
        car.Arrived = ended && waiting == TrafficWait.Destination && v < .05f && nearest < .15f;
        car.Waiting = waiting;
        float next = MathF.Min(MathF.Max(0, v + MathF.Max(best, -HardBraking) * seconds), MathF.Max(cap, 0));
        return (MathF.Max(next, v - HardBraking * seconds) - v) / seconds;

        // Someone who left the same lane for another turn is still ahead until their tail is out of the way.
        void FollowSiblings(RoadLane lane, float start, bool on)
        {
            foreach (var conflict in lane.Conflicts)
            {
                if (!conflict.SameStart || -start > conflict.End) continue;
                foreach (int other in _on[conflict.Other])
                {
                    var lead = _cars[other]!;
                    float front = lead.Front - StartOf(lead, conflict.Other), rear = front - lead.Driver.Length;
                    if (rear > conflict.OtherEnd || on && (front < -start || front == -start && other > id)) continue;
                    Follow(start - StartOf(lead, conflict.Other), lead);
                }
            }
        }

        // Mark the part of a crossing between two distances along the lane.
        void Cover(in LaneCrossing strip, float from, float to, float extra = 0)
        {
            float a = from <= strip.Start ? strip.Enter * 10 : strip.Side(from), b = to >= strip.End ? strip.Leave * 10 : strip.Side(to);
            _bodies[strip.Crossing].Add(new(strip.Low - half - extra, strip.High + half + extra, MathF.Min(a, b), MathF.Max(a, b)));
        }

        // Start is the distance from the front bumper to where the other vehicle's odometer reads zero.
        void Follow(float start, Car other)
        {
            float gap = start + other.Rear, lead = other.Speed;
            room = MathF.Min(room, gap + other.Halt);
            float wish = driver.Gap + MathF.Max(0, v * driver.Headway + v * (v - lead) / (2 * MathF.Sqrt(driver.Acceleration * driver.Braking)));
            float share = wish / MathF.Max(gap, .05f);
            Take(MathF.Max(-HardBraking, free - driver.Acceleration * share * share), TrafficWait.Vehicle);
            // One tick of travel comes off the gap before the brakes answer.
            cap = MathF.Min(cap, Safe(gap - .5f - v * seconds, lead) - HardBraking * seconds);
            if (gap < .5f) cap = MathF.Min(cap, lead * .5f);
        }

        void Stop(float distance, TrafficWait why)
        {
            // Brake evenly from far away, then roll up to the line.
            float d = MathF.Max(distance, .02f), need = v * v / (2 * d);
            float curve = MathF.Sqrt(1.6f * driver.Braking * (d + .15f)), pace = curve - MathF.Sqrt(.24f * driver.Braking);
            Take(MathF.Max(-HardBraking, need > .9f * driver.Braking ? -need * 1.05f : (pace - v) * 2.5f - v * .8f * driver.Braking / curve), why);
            nearest = MathF.Min(nearest, distance);
            cap = MathF.Min(cap, distance <= .02f ? 0 : Safe(distance - v * seconds, 0));
        }

        void Take(float a, TrafficWait why)
        {
            if (a >= best) return;
            best = a;
            if (a < .25f * driver.Acceleration || v < .5f && a < free * .5f) waiting = why;
        }
    }

    private void Move(int id, Car car, float seconds)
    {
        car.Speed = MathF.Max(0, car.Speed + car.Acceleration * seconds);
        if (car.Speed < 1e-3f) car.Speed = 0;
        car.Front += car.Speed * seconds;
        while (car.At + 1 < car.Hops.Count && car.Front >= car.Hops[car.At + 1].Start && car.Hops[car.At + 1].Granted)
            _on[car.Hops[++car.At].Lane].Add(id);
        while (car.At > 0 && car.Rear >= car.Hops[1].Start)
        {
            int lane = car.Hops[0].Lane;
            _on[lane].Remove(id);
            _holders[lane].Remove(id);
            car.Hops.RemoveAt(0);
            car.At--;
        }
        if (car.Hops[0].Start > 4096)
        {
            // Keep the odometer small enough to be exact.
            float back = car.Hops[0].Start;
            for (int i = 0; i < car.Hops.Count; i++) car.Hops[i] = car.Hops[i] with { Start = car.Hops[i].Start - back };
            (car.Front, car.First) = (car.Front - back, car.First - back);
        }
    }
}
