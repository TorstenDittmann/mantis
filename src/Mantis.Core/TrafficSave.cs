using System.Numerics;

namespace Mantis.Core;

public sealed partial class Traffic
{
    private const uint Magic = 0x3152544D; // "MTR1"

    /// <summary>
    /// Save every vehicle with its plans and turns, the tick, and what was reported since the last step. The map and the seed
    /// come from the constructor.
    /// </summary>
    public byte[] Save() => SaveData.Write(Magic, w =>
    {
        w.Write(Map.Content);
        w.Write(_seed);
        w.Write(Tick);
        w.Write(_cars.Count);
        foreach (var car in _cars)
        {
            w.Write(car is not null);
            if (car is null) continue;
            var driver = car.Driver;
            foreach (float value in (ReadOnlySpan<float>)[driver.Length, driver.Width, driver.Acceleration, driver.Braking, driver.Headway, driver.Gap, driver.Pace,
                car.Front, car.First, car.Speed, car.Acceleration, car.Goal]) w.Write(value);
            w.Write(car.Hops.Count);
            foreach (var hop in car.Hops)
            {
                w.Write(hop.Lane);
                w.Write(hop.Start);
                w.Write(hop.Granted);
                w.Write(hop.Asked);
            }
            foreach (int value in (ReadOnlySpan<int>)[car.At, car.GoalLane, car.Choices, car.Since]) w.Write(value);
            w.Write(car.Arrived);
            w.Write((byte)car.Waiting);
        }
        foreach (var list in (ReadOnlySpan<List<int>[]>)[_on, _holders])
            foreach (var cars in list)
            {
                w.Write(cars.Count);
                foreach (int car in cars) w.Write(car);
            }
        foreach (var bodies in _bodies)
        {
            w.Write(bodies.Count);
            foreach (var body in bodies)
            {
                w.Write(new Vector2(body.Low, body.High));
                w.Write(new Vector2(body.Left, body.Right));
            }
        }
        foreach (bool wanted in _wanted) w.Write(wanted);
        w.Write(_people.Count);
        foreach (var person in _people)
        {
            w.Write(person.Position);
            w.Write(person.Velocity);
            w.Write(person.Radius);
        }
    });

    /// <summary>
    /// Continue bit for bit from a save of traffic with the same map and seed. Damaged data or another map throws
    /// <see cref="InvalidDataException"/> and changes nothing.
    /// </summary>
    public void Restore(ReadOnlySpan<byte> save) => Prepare(save)();

    /// <summary>Read a save without changing anything. The result applies it.</summary>
    internal Action Prepare(ReadOnlySpan<byte> save) => SaveData.Read<Action>(save, Magic, "traffic", r =>
    {
        if (r.ReadUInt64() != Map.Content) throw new InvalidDataException("The save belongs to another road map.");
        if (r.ReadInt32() != _seed) throw new InvalidDataException("The save belongs to traffic with another seed.");
        int tick = r.ReadInt32(), lanes = Map.Lanes.Count;
        // Vehicles mostly share a few drivers.
        var drivers = new Dictionary<TrafficDriver, TrafficDriver> { [TrafficDriver.Default] = TrafficDriver.Default };
        foreach (var known in _cars)
            if (known is not null) drivers.TryAdd(known.Driver, known.Driver);
        var cars = new Car?[r.ReadCount(1)];
        for (int i = 0; i < cars.Length; i++)
        {
            if (!r.ReadBoolean()) continue;
            var driver = new TrafficDriver
            {
                Length = r.ReadSingle(), Width = r.ReadSingle(), Acceleration = r.ReadSingle(), Braking = r.ReadSingle(),
                Headway = r.ReadSingle(), Gap = r.ReadSingle(), Pace = r.ReadSingle()
            };
            driver.Validate();
            if (!drivers.TryGetValue(driver, out var shared)) drivers.Add(driver, shared = driver);
            var car = cars[i] = new(shared) { Front = r.ReadSingle(), First = r.ReadSingle(), Speed = r.ReadSingle(), Acceleration = r.ReadSingle(), Goal = r.ReadSingle() };
            int hops = r.ReadCount(13);
            for (int h = 0; h < hops; h++)
                car.Hops.Add(new() { Lane = r.ReadIndex(lanes), Start = r.ReadSingle(), Granted = r.ReadBoolean(), Asked = r.ReadInt32() });
            (car.At, car.GoalLane, car.Choices, car.Since) = (r.ReadIndex(hops), r.ReadIndex(lanes, -1), r.ReadInt32(), r.ReadInt32());
            (car.Arrived, car.Waiting) = (r.ReadBoolean(), (TrafficWait)r.ReadByte());
        }
        int[][] on = Cars(), holders = Cars();
        var bodies = new Body[_bodies.Length][];
        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i] = new Body[r.ReadCount(16)];
            for (int k = 0; k < bodies[i].Length; k++) bodies[i][k] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        }
        var wanted = new bool[_wanted.Length];
        for (int i = 0; i < wanted.Length; i++) wanted[i] = r.ReadBoolean();
        var people = new Person[r.ReadCount(28)];
        for (int i = 0; i < people.Length; i++) people[i] = new(r.ReadVector3(), r.ReadVector3(), r.ReadSingle());
        return () =>
        {
            (Tick, Count) = (tick, cars.Count(c => c is not null));
            _cars.Clear();
            _cars.AddRange(cars);
            Fill(_on, on);
            Fill(_holders, holders);
            Fill(_bodies, bodies);
            wanted.CopyTo(_wanted, 0);
            _people.Clear();
            _people.AddRange(people);
        };

        int[][] Cars()
        {
            var lists = new int[lanes][];
            for (int lane = 0; lane < lanes; lane++)
            {
                lists[lane] = new int[r.ReadCount(4)];
                foreach (ref int car in lists[lane].AsSpan())
                    if (cars[car = r.ReadIndex(cars.Length)] is null) throw new ArgumentException("A vehicle is missing.");
            }
            return lists;
        }

        static void Fill<T>(List<T>[] lists, T[][] values)
        {
            for (int i = 0; i < lists.Length; i++)
            {
                lists[i].Clear();
                lists[i].AddRange(values[i]);
            }
        }
    });
}
