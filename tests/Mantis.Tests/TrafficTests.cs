using System.Numerics;
using Mantis.Core;
using MantisProject;
using Xunit;

namespace Mantis.Tests;

public class TrafficTests
{
    private const float Limit = 10;

    private static Traffic Road(out int lane, float length = 200, Action<RoadMap>? more = null)
    {
        var map = new RoadMap();
        lane = map.AddLane([new(0, 0, 0), new(length, 0, 0)], Limit);
        more?.Invoke(map);
        return new(map);
    }

    /// <summary>
    /// Two one-way streets that cross in the middle, straight on only. Lanes 0 and 1 go east and lanes 2 and 3 go south.
    /// </summary>
    private static Traffic Crossroads(RoadSignal? east = null, RoadSignal? south = null, int eastPriority = 0, int southPriority = 0)
    {
        var map = new RoadMap();
        map.AddLane([new(-150, 0, 0), new(-5, 0, 0)], Limit);
        map.AddLane([new(5, 0, 0), new(150, 0, 0)], Limit);
        map.AddLane([new(0, 0, -150), new(0, 0, -5)], Limit);
        map.AddLane([new(0, 0, 5), new(0, 0, 150)], Limit);
        map.AddTurn(0, 1, east, eastPriority);
        map.AddTurn(2, 3, south, southPriority);
        return new(map);
    }

    private static void Run(Traffic traffic, int ticks, Action? each = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            each?.Invoke();
            traffic.Step();
        }
    }

    [Fact]
    public void AVehicleReachesTheLimitAndStopsAtItsDestination()
    {
        var traffic = Road(out int lane);
        int car = traffic.TryAdd(lane, 5);
        Assert.True(traffic.SetDestination(car, lane, 150));
        float fastest = 0, hardest = 0;
        Run(traffic, 60 * 40, () =>
        {
            fastest = MathF.Max(fastest, traffic[car].Speed);
            hardest = MathF.Max(hardest, -traffic[car].Acceleration);
        });
        Assert.InRange(fastest, 9.5f, Limit);
        Assert.InRange(hardest, 1, 2.8f);
        Assert.InRange(traffic[car].Distance, 149.8f, 150.05f);
        Assert.True(traffic[car].Arrived);
        // A new destination behind it on a road without a way back changes nothing.
        Assert.False(traffic.SetDestination(car, lane, 20));
        Assert.True(traffic[car].Arrived);
        Assert.True(traffic.SetDestination(car, lane, 190));
        Run(traffic, 60 * 20);
        Assert.InRange(traffic[car].Distance, 189.8f, 190.05f);
    }

    [Fact]
    public void AQueueFormsBehindAStandingVehicleAndKeepsItsGaps()
    {
        var traffic = Road(out int lane);
        int[] cars = [traffic.TryAdd(lane, 100), traffic.TryAdd(lane, 60), traffic.TryAdd(lane, 40), traffic.TryAdd(lane, 20)];
        traffic.SetDestination(cars[0], lane, 160);
        Run(traffic, 60 * 60, () =>
        {
            for (int i = 1; i < cars.Length; i++)
                Assert.True(traffic[cars[i - 1]].Distance - 4.4f - traffic[cars[i]].Distance > .5f);
        });
        for (int i = 1; i < cars.Length; i++)
        {
            Assert.InRange(traffic[cars[i - 1]].Distance - 4.4f - traffic[cars[i]].Distance, 1.6f, 3);
            Assert.Equal(TrafficWait.Vehicle, traffic[cars[i]].Waiting);
        }
    }

    [Fact]
    public void VehiclesWaitForGreen()
    {
        var light = new RoadSignal(1800, 900, 600, 120);
        var traffic = Crossroads(east: light);
        int car = traffic.TryAdd(0, 100);
        Run(traffic, 890);
        Assert.InRange(traffic[car].Distance, 144.5f, 145.05f);
        Assert.Equal(TrafficWait.Signal, traffic[car].Waiting);
        Run(traffic, 400);
        Assert.Equal(1, traffic[car].Lane);
    }

    [Fact]
    public void VehiclesTakeTurnsWhereTheirPathsCross()
    {
        var traffic = Crossroads();
        List<int> cars = [];
        for (int i = 0; i < 6; i++)
        {
            cars.Add(traffic.TryAdd(0, 140 - i * 15));
            cars.Add(traffic.TryAdd(2, 140 - i * 15));
        }
        Run(traffic, 60 * 45, () =>
        {
            for (int i = 0; i < cars.Count; i++)
                for (int j = i + 1; j < cars.Count; j++) Assert.False(Touch(traffic[cars[i]], traffic[cars[j]]));
        });
        Assert.All(cars, c => Assert.Contains(traffic[c].Lane, new[] { 1, 3 }));
    }

    [Fact]
    public void TheLowerPriorityWaits()
    {
        var traffic = Crossroads(southPriority: 1);
        int minor = traffic.TryAdd(0, 144), major = traffic.TryAdd(2, 130, speed: 9);
        int first = -1;
        Run(traffic, 60 * 12, () =>
        {
            if (first < 0 && traffic[minor].Lane == 1) first = minor;
            if (first < 0 && traffic[major].Lane == 3) first = major;
        });
        Assert.Equal(major, first);
        Assert.Equal(1, traffic[minor].Lane);
    }

    [Fact]
    public void NobodyEntersAJunctionWithoutRoomBehindIt()
    {
        var traffic = Crossroads();
        // A queue that ends right behind the junction, and one more vehicle that wants to join it.
        int blocker = traffic.TryAdd(1, 5);
        traffic.SetDestination(blocker, 1, 5.5f);
        int waits = traffic.TryAdd(0, 100), crosses = traffic.TryAdd(2, 60);
        Run(traffic, 60 * 30);
        Assert.Equal(0, traffic[waits].Lane);
        Assert.Equal(TrafficWait.Junction, traffic[waits].Waiting);
        Assert.Equal(3, traffic[crosses].Lane);
        traffic.Remove(blocker);
        Assert.False(traffic.Contains(blocker));
        Run(traffic, 60 * 10);
        Assert.Equal(1, traffic[waits].Lane);
    }

    [Fact]
    public void AVehicleBrakesForSomeoneOnTheRoadAndDrivesOnAfterwards()
    {
        var traffic = Road(out int lane);
        int car = traffic.TryAdd(lane, 10, speed: 9);
        var person = new Vector3(60, 0, .5f);
        Run(traffic, 60 * 15, () => traffic.Report(person, default));
        Assert.InRange(traffic[car].Distance, 58, 59.5f);
        Assert.Equal(TrafficWait.People, traffic[car].Waiting);
        // Next to the lane or on a bridge above, they are not in the way.
        person = new(60, 0, 2.5f);
        Run(traffic, 60 * 4, () => { traffic.Report(person, default); traffic.Report(new(70, 5, 0), default); });
        Assert.True(traffic[car].Distance > 70);
    }

    [Fact]
    public void AnEmergencyStopUsesTheHardestBraking()
    {
        var traffic = Road(out int lane);
        int car = traffic.TryAdd(lane, 10, speed: Limit);
        float stop = traffic[car].Distance + Limit * Limit / (2 * Traffic.HardBraking) + 1.6f, hardest = 0;
        Run(traffic, 180, () => { traffic.Report(new(stop, 0, 0), default); hardest = MathF.Max(hardest, -traffic[car].Acceleration); });
        Assert.Equal(0, traffic[car].Speed);
        Assert.True(traffic[car].Distance < stop - .3f);
        Assert.InRange(hardest, 5, Traffic.HardBraking + .01f);
    }

    [Fact]
    public void VehiclesGiveWayAtACrossingWithoutALight()
    {
        var traffic = Road(out int lane, more: m => m.AddCrossing(new(100, 0, -4), new(100, 0, 4), 3));
        int car = traffic.TryAdd(lane, 60, speed: 9);
        Run(traffic, 60 * 8, () => traffic.RequestCrossing(0));
        Assert.InRange(traffic[car].Distance, 96.5f, 98.5f);
        Assert.True(traffic.CanCross(0, 10));
        // Someone crosses. The car waits while they come toward its lane and goes once they are past it.
        for (float z = -3.9f; z < 4; z += 1.4f / 60)
        {
            traffic.Report(new(100, 0, z), new(0, 0, 1.4f));
            traffic.Step();
            if (z < 1) Assert.True(traffic[car].Distance < 98.5f);
        }
        Run(traffic, 120);
        Assert.True(traffic[car].Distance > 102);
    }

    [Fact]
    public void NobodyMayCrossInFrontOfAVehicleThatCannotStop()
    {
        var traffic = Road(out int lane, more: m => m.AddCrossing(new(100, 0, -4), new(100, 0, 4), 3));
        int car = traffic.TryAdd(lane, 90, speed: Limit);
        Run(traffic, 1, () => traffic.RequestCrossing(0));
        Assert.False(traffic.CanCross(0, 5));
        Assert.True(float.IsFinite(traffic.FreeUntil(0, new(.1f, 0), true)));
        Run(traffic, 180);
        Assert.True(traffic[car].Distance > 110);
        Assert.True(traffic.CanCross(0, 5));
        Assert.Equal(float.PositiveInfinity, traffic.FreeUntil(0, new(.1f, 0), true));
    }

    [Fact]
    public void PeopleWithALightNeedEnoughGreen()
    {
        var traffic = Road(out _, more: m => m.AddCrossing(new(100, 0, -4), new(100, 0, 4), 3, new(1200, 0, 300, 300)));
        Assert.True(traffic.CanCross(0, 9));
        Run(traffic, 120);
        Assert.False(traffic.CanCross(0, 9));
        Assert.True(traffic.CanCross(0, 7));
        Run(traffic, 200);
        Assert.False(traffic.CanCross(0, 1));
    }

    [Fact]
    public void ADestinationIsReachedByTheFastestRoute()
    {
        var city = new City(3);
        // One after the other, because a vehicle that has arrived stands on the road.
        for (int i = 0; i < city.Roads.Count; i += 5)
        {
            var traffic = new Traffic(city.Map, 1);
            int car = traffic.TryAdd(city.Roads[i], 20), goal = city.Roads[^(i + 1)];
            Assert.True(traffic.SetDestination(car, goal, 15));
            Run(traffic, 60 * 200);
            Assert.True(traffic[car].Arrived, $"{i}: {traffic[car]}");
            Assert.Equal((goal, 15), (traffic[car].Lane, MathF.Round(traffic[car].Distance)));
            // Straight across the city and back is 150 units each way.
            Assert.True(traffic[car].Travelled < 400);
        }
    }

    [Fact]
    public void ADestinationJustBehindTheVehicleLeadsAroundTheBlock()
    {
        var city = new City(2);
        var traffic = new Traffic(city.Map);
        int lane = city.Roads[0], car = traffic.TryAdd(lane, 25);
        Assert.True(traffic.SetDestination(car, lane, 10));
        bool left = false;
        Run(traffic, 60 * 180, () => left |= traffic[car].Lane != lane);
        Assert.True(left && traffic[car].Arrived);
        Assert.Equal(lane, traffic[car].Lane);
        Assert.InRange(traffic[car].Distance, 9.8f, 10.1f);
    }

    [Fact]
    public void AddingNeedsSpace()
    {
        var traffic = Road(out int lane);
        Assert.Equal(0, traffic.TryAdd(lane, 50));
        Assert.Equal(-1, traffic.TryAdd(lane, 48));
        Assert.Equal(-1, traffic.TryAdd(lane, 40, speed: Limit)); // Too fast to stop behind it.
        Assert.Equal(1, traffic.TryAdd(lane, 40));
        Assert.Equal(2, traffic.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => traffic.TryAdd(lane, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => traffic[7]);
        Assert.Throws<ArgumentOutOfRangeException>(() => traffic.TryAdd(lane, 100, new() { Length = 0 }));
        Assert.Throws<InvalidOperationException>(() => traffic.Map.AddLane([default, new(1, 0, 0)], 5));
    }

    [Fact]
    public void LanesMayOnlyMeetInTurns()
    {
        var map = new RoadMap();
        map.AddLane([new(-20, 0, 0), new(20, 0, 0)], Limit);
        map.AddLane([new(0, 0, -20), new(0, 0, 20)], Limit);
        Assert.Throws<InvalidOperationException>(() => new Traffic(map));

        var bridge = new RoadMap();
        bridge.AddLane([new(-20, 0, 0), new(20, 0, 0)], Limit);
        bridge.AddLane([new(0, 6, -20), new(0, 6, 20)], Limit);
        Assert.NotNull(new Traffic(bridge));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RoadSignal(100, 0, 90, 20));
    }

    [Fact]
    public void TurnsBendTheRightWayAndSlowVehiclesDown()
    {
        var map = new RoadMap();
        // North (-Z), then to the east, which is right.
        int from = map.AddLane([new(0, 0, 50), new(0, 0, 5)], Limit), east = map.AddLane([new(5, 0, 0), new(50, 0, 0)], Limit),
            west = map.AddLane([new(-5, 0, 0), new(-50, 0, 0)], Limit);
        var right = map.Lanes[map.AddTurn(from, east)];
        var left = map.Lanes[map.AddTurn(from, west)];
        Assert.Equal((1, -1, 0), (right.Bend, left.Bend, map.Lanes[from].Bend));
        Assert.InRange(right.SpeedLimit, 2.5f, 4.5f);
        // Close to a quarter circle.
        Assert.InRange(right.Length, 7.7f, 8);
        var traffic = new Traffic(map);
        int car = traffic.TryAdd(from, 20, speed: Limit);
        traffic.SetDestination(car, east, 40);
        Run(traffic, 60 * 25, () =>
        {
            if (traffic[car].Lane == right.Id) Assert.InRange(traffic[car].Speed, 1, right.SpeedLimit * 1.15f);
        });
        Assert.True(traffic[car].Arrived);
    }

    // ---- A whole city.

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    /// <summary>Whether two footprints overlap by more than a few centimetres.</summary>
    private static bool Touch(in TrafficVehicle a, in TrafficVehicle b)
    {
        const float slack = .05f;
        var apart = Flat(b.Position - a.Position);
        if (apart.LengthSquared() > 100) return false;
        Vector2 fa = Flat(a.Forward), fb = Flat(b.Forward);
        foreach (var axis in (ReadOnlySpan<Vector2>)[fa, new(-fa.Y, fa.X), fb, new(-fb.Y, fb.X)])
            if (MathF.Abs(Vector2.Dot(apart, axis)) > Reach(a.Driver, fa, axis) + Reach(b.Driver, fb, axis)) return false;
        return true;

        static float Reach(TrafficDriver d, Vector2 forward, Vector2 axis) =>
            (d.Length / 2 - slack) * MathF.Abs(Vector2.Dot(forward, axis)) + (d.Width / 2 - slack) * MathF.Abs(forward.X * axis.Y - forward.Y * axis.X);
    }

    private sealed record Outcome(float Driven, int LongestStop, int LongestWait, int Arrivals, string Places);

    private static Outcome Live(int blocks, int lanes, int cars, int people, int seconds, int seed)
    {
        var city = new City(blocks, lanes);
        var traffic = new Traffic(city.Map, seed);
        var mesh = new NavMesh(new(new(.25f, .9f, .25f), .2f), [.. city.Floors, .. city.Buildings]);
        var crowd = new NavCrowd(mesh) { LookInterval = 4 };
        var street = new StreetCrowd(crowd, traffic);
        var random = new Random(seed);
        for (int tries = 0; traffic.Count < cars && tries < cars * 30; tries++)
        {
            int lane = city.Roads[random.Next(city.Roads.Count)];
            var driver = new TrafficDriver { Pace = .85f + .3f * random.NextSingle(), Length = random.Next(6) == 0 ? 6 : 4.4f };
            traffic.TryAdd(lane, 6 + random.NextSingle() * (city.Map.Lanes[lane].StopLine - 6), driver);
        }
        Assert.Equal(cars, traffic.Count);
        for (int i = 0; i < people; i++) crowd.Add(Somewhere(), 1.1f + .5f * random.NextSingle());
        for (int i = 0; i < people; i++) crowd.SetGoal(i, Somewhere());
        Vector3 Somewhere() => city.Place(random, random.Next(blocks), random.Next(blocks));

        int[] stopped = new int[cars], held = new int[people], lane0 = new int[cars], on = [.. Enumerable.Repeat(-1, people)];
        var front = new float[cars];
        int longestStop = 0, longestWait = 0, arrivals = 0;
        var now = new TrafficVehicle[cars];
        for (int tick = 0; tick < seconds * 60; tick++)
        {
            street.Step();
            for (int i = 0; i < cars; i++)
            {
                now[i] = traffic[i];
                longestStop = Math.Max(longestStop, stopped[i] = now[i].Speed < .1f ? stopped[i] + 1 : 0);
                // Nobody drives over a stop line at red.
                var road = city.Map.Lanes[now[i].Lane];
                if (!road.IsTurn && lane0[i] == road.Id && front[i] <= road.StopLine && now[i].Distance > road.StopLine)
                    Assert.NotEqual(SignalLight.Red, city.Map.Lanes[road.Turns[0]].Signal!.Value.At(traffic.Tick));
                (lane0[i], front[i]) = (road.Id, now[i].Distance);
            }
            for (int i = 0; i < people; i++)
            {
                var agent = crowd[i];
                longestWait = Math.Max(longestWait, held[i] = agent.Velocity.LengthSquared() < .01f ? held[i] + 1 : 0);
                // Nobody steps onto a crossing at red either.
                int crossing = street.CrossingOf(i);
                if (crossing >= 0 && on[i] < 0) Assert.Equal(SignalLight.Green, city.Map.Crossings[crossing].Signal!.Value.At(traffic.Tick));
                on[i] = crossing;
                if (!agent.Arrived) continue;
                arrivals++;
                held[i] = 0;
                crowd.SetGoal(i, Somewhere());
            }
            if (tick % 5 != 0) continue;
            for (int i = 0; i < cars; i++)
                for (int j = i + 1; j < cars; j++)
                    if (Touch(now[i], now[j])) Assert.Fail($"tick {tick}: {i} {now[i]} and {j} {now[j]}");
            for (int p = 0; p < people; p++)
            {
                var agent = crowd[p];
                if (agent.Position.Y > .05f) continue; // On the pavement.
                foreach (ref readonly var car in now.AsSpan())
                {
                    Vector2 d = Flat(agent.Position - car.Position), f = Flat(car.Forward);
                    if (MathF.Abs(Vector2.Dot(d, f)) < car.Driver.Length / 2 - .1f && MathF.Abs(d.X * f.Y - d.Y * f.X) < car.Driver.Width / 2 - .1f)
                        Assert.Fail($"tick {tick}: person {p} at {agent.Position} and {car}");
                }
            }
        }
        float driven = now.Sum(c => c.Travelled);
        return new(driven, longestStop, longestWait, arrivals, string.Join('|', now.Select(c => c.Position)) + crowd[people - 1].Position);
    }

    [Theory]
    [InlineData(2, 1, 24, 120, 1)]
    [InlineData(3, 1, 45, 200, 2)]
    [InlineData(3, 2, 110, 200, 3)]
    public void ACityKeepsMovingAndNobodyIsHit(int blocks, int lanes, int cars, int people, int seed)
    {
        var a = Live(blocks, lanes, cars, people, 120, seed);
        Assert.True(a.Driven > cars * 120 * 1.2f, $"drove {a.Driven / cars / 120} units/s");
        Assert.True(a.LongestStop < 110 * 60, $"stood for {a.LongestStop / 60} s");
        Assert.True(a.LongestWait < 60 * 60, $"waited for {a.LongestWait / 60} s");
        Assert.True(a.Arrivals > people / 2, $"{a.Arrivals} arrivals");
    }

    [Fact]
    public void AFullCityDoesNotLockUp()
    {
        var city = new City(3);
        var traffic = new Traffic(city.Map, 9);
        // Bumper to bumper on every lane.
        foreach (int lane in city.Roads)
            for (float at = city.Map.Lanes[lane].StopLine - .1f; at > 6; at -= 7) traffic.TryAdd(lane, at);
        Assert.True(traffic.Count > 200);
        Run(traffic, 60 * 60 * 8);
        var before = Enumerable.Range(0, traffic.Capacity).Select(i => traffic[i].Travelled).ToArray();
        Run(traffic, 60 * 60 * 4);
        double moved = Enumerable.Range(0, traffic.Capacity).Average(i => traffic[i].Travelled - before[i]);
        Assert.True(moved > 40, $"{moved} units in four minutes");
    }

    [Fact]
    public void TheSameSeedGivesTheSameCity()
    {
        Assert.Equal(Live(2, 1, 16, 60, 40, 4), Live(2, 1, 16, 60, 40, 4));
        Assert.NotEqual(Live(2, 1, 16, 60, 40, 4).Places, Live(2, 1, 16, 60, 40, 5).Places);
    }

    [Fact]
    public void AFenceHoldsACrowdThatPushes()
    {
        var mesh = new NavMesh(new(new(.25f, .9f, .25f)), [PhysicsBox.FromBounds(new(-20, -1, -20), new(20, 0, 20))]);
        var crowd = new NavCrowd(mesh);
        for (int i = 0; i < 40; i++)
        {
            int id = crowd.Add(new(-12 + i % 8 * .6f, 0, -1.5f + i / 8 * .6f), 1.4f);
            crowd.SetGoal(id, new(12 + i % 8 * .6f, 0, -1.5f + i / 8 * .6f));
            crowd.SetFence(id, new(0, 0, 0), new(2, 0, 0));
        }
        for (int tick = 0; tick < 60 * 25; tick++)
        {
            crowd.Step();
            for (int i = 0; i < 40; i++) Assert.True(crowd[i].Position.X < 1e-3f);
        }
        Assert.True(Enumerable.Range(0, 40).Max(i => crowd[i].Position.X) > -.01f);
        for (int i = 0; i < 40; i++) crowd.ClearFence(i);
        for (int tick = 0; tick < 60 * 25; tick++) crowd.Step();
        Assert.All(Enumerable.Range(0, 40), i => Assert.True(crowd[i].Position.X > 10));
    }

    /// <summary>Two crowds pass each other along the kerb. Where a crossing begins they must not push each other onto it at red.</summary>
    [Fact]
    public void NobodyIsPushedOntoACrossingWhileWalkingPastIt()
    {
        var map = new RoadMap();
        map.AddLane([new(-50, 0, 0), new(50, 0, 0)], 10);
        map.AddCrossing(new(0, 0, -4), new(0, 0, 4), 6, new(6000, 0, 1, 1));
        var crowd = new NavCrowd(new NavMesh(new(new(.25f, .9f, .25f)), [PhysicsBox.FromBounds(new(-40, -1, -12), new(40, 0, -4)), PhysicsBox.FromBounds(new(-3, -1, -4), new(3, 0, 4))]));
        var street = new StreetCrowd(crowd, new Traffic(map));
        for (int i = 0; i < 120; i++)
        {
            float side = i % 2 == 0 ? -1 : 1, row = i / 2 % 5 * .55f;
            int id = crowd.Add(new(side * (6 + i / 10 * .8f), 0, -4.4f - row), 1.4f);
            crowd.SetGoal(id, new(-side * (6 + i / 10 * .8f), 0, -4.4f - row));
        }
        Run(street.Traffic, 60);
        for (int tick = 0; tick < 60 * 20; tick++)
        {
            street.Step();
            for (int i = 0; i < 120; i++) Assert.True(street.CrossingOf(i) < 0, $"Person {i} is on the road at {crowd[i].Position} in tick {tick}.");
        }
        Assert.True(Enumerable.Range(0, 120).Count(i => crowd[i].Position.X * (i % 2 == 0 ? 1 : -1) > 3) > 100);
    }
}
