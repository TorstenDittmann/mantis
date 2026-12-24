using System.Numerics;
using Mantis.Core;
using MantisProject;
using Xunit;

namespace Mantis.Tests;

/// <summary>Crowds, traffic and streets that continue from a save exactly as they would have without it.</summary>
public class CrowdSaveTests
{
    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) =>
        PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));

    // A level where agents climb, jump and drop, with a wall that opens and closes.
    private sealed class Level
    {
        private static readonly PhysicsBox Open = Box(-11, 0, 7, -10, 3, 8), Shut = Box(5, 0, -8, 6, 3, 8);
        private readonly int _door;
        public readonly NavMesh Mesh;
        public readonly NavCrowd Crowd;
        public int Tick;

        public Level()
        {
            Mesh = new(new(new(.31f, .9f, .31f), .3f), [Box(-12, -1, -8, -2, 0, 8), Box(-2, -1, -8, 1, 1.6f, 8), Box(2.6f, -1, -8, 12, 1.2f, 8)], moves: NavMoves.Default);
            Mesh.AddLink(new(NavLinkKind.Jump, new(-2.4f, 0, 7), new(-1.4f, 1.6f, 7), 1.5f));
            _door = Mesh.AddObstacle(Open);
            Crowd = new(Mesh) { PlansPerTick = 2 };
            for (int i = 0; i < 24; i++) Crowd.Add(new(i % 2 == 0 ? -10 + i % 3 : 9 + i % 3, i % 2 == 0 ? 0 : 1.2f, -6 + i * .5f), 2 + i % 5 * .2f);
        }

        public void Door() => Mesh.MoveObstacle(_door, Tick / 90 % 3 == 1 ? Shut : Open);

        public void Step()
        {
            for (int i = 0; i < 24; i++)
                if (Tick == 0 || Crowd.Contains(i) && Crowd[i].Arrived) Crowd.SetGoal(i, new(i % 2 == 0 == Tick / 400 % 2 is 0 ? 9 : -10, i % 2 == 0 == Tick / 400 % 2 is 0 ? 1.2f : 0, -6 + i * .5f));
            if (Tick == 300) Crowd.Remove(5);
            Crowd.Step();
            Tick++;
            Door(); // After the step, so that a save has a change that no agent knows yet.
        }
    }

    [Fact]
    public void ACrowdOnLinksContinuesFromAnyTick()
    {
        var level = new Level();
        var saves = new List<byte[]>();
        int onLinks = 0, pending = 0;
        for (int i = 0; i < 700; i++)
        {
            level.Step();
            saves.Add(level.Crowd.Save());
            for (int k = 0; k < 24; k++) if (level.Crowd.Contains(k) && level.Crowd[k].Crossing is not null) onLinks++;
            if (level.Tick % 90 == 0) pending++;
        }
        Assert.True(onLinks > 500 && pending > 5, $"{onLinks} on links");
        foreach (int from in (int[])[0, 40, 88, 89, 90, 131, 179, 269, 299, 340, 401, 500, 599])
        {
            var again = new Level { Tick = from + 1 };
            again.Door();
            again.Crowd.Restore(saves[from]);
            Assert.Equal(saves[from], again.Crowd.Save());
            for (int i = from + 1; i < Math.Min(from + 130, saves.Count); i++)
            {
                again.Step();
                Assert.True(saves[i].AsSpan().SequenceEqual(again.Crowd.Save()), $"from {from}, tick {i}");
            }
        }
        // Rewind the running crowd as well.
        level.Tick = 300;
        level.Door();
        level.Crowd.Restore(saves[299]);
        for (int i = 300; i < 420; i++)
        {
            level.Step();
            Assert.True(saves[i].AsSpan().SequenceEqual(level.Crowd.Save()), $"rewound, tick {i}");
        }
    }

    [Fact]
    public void ACrowdPlansAgainOnAnotherMeshAndRejectsDamage()
    {
        var level = new Level();
        for (int i = 0; i < 60; i++) level.Step();
        var save = level.Crowd.Save();
        PhysicsBox floor = Box(-12, -1, -8, 12, 0, 8);
        var flat = new NavCrowd(new NavMesh(level.Mesh.Body, [floor]));
        flat.Restore(save);
        for (int i = 0; i < 900; i++) flat.Step();
        Assert.Equal(24, Enumerable.Range(0, flat.Capacity).Count(i => flat[i].Path is { Links.Count: 0 }));

        for (int i = 0; i < 200; i++) level.Step();
        var before = level.Crowd.Save();
        for (int at = 0; at < save.Length; at += 97)
        {
            var damaged = save.ToArray();
            damaged[at] ^= 4;
            Assert.Throws<InvalidDataException>(() => level.Crowd.Restore(damaged));
        }
        Assert.Throws<InvalidDataException>(() => level.Crowd.Restore(save.AsSpan(0, save.Length / 2)));
        Assert.Throws<InvalidDataException>(() => new NavCrowd(new NavMesh(new(new(.5f)), [floor])).Restore(save));
        Assert.Equal(before, level.Crowd.Save());
    }

    private static (StreetCrowd Street, City City) Town(int seed = 3)
    {
        var city = new City(2);
        var traffic = new Traffic(city.Map, seed);
        var crowd = new NavCrowd(new NavMesh(new(new(.25f, .9f, .25f), .2f), [.. city.Floors, .. city.Buildings])) { LookInterval = 4 };
        return (new(crowd, traffic), city);
    }

    private static void Fill(StreetCrowd street, City city)
    {
        var random = new Random(8);
        foreach (int lane in city.Roads)
            for (float at = 6; at < city.Map.Lanes[lane].StopLine; at += 19)
                street.Traffic.TryAdd(lane, at, random.Next(3) == 0 ? new TrafficDriver { Length = 6, Pace = .9f } : null);
        for (int i = 0; i < 80; i++) street.Crowd.Add(city.Place(random, random.Next(2), random.Next(2)), 1.1f + .5f * random.NextSingle());
    }

    // Every agent and some vehicles get goals that follow from the tick, so a restored street needs nothing else.
    private static void Step(StreetCrowd street, City city)
    {
        int tick = street.Traffic.Tick;
        for (int i = 0; i < street.Crowd.Capacity; i++)
            if (tick == 0 || street.Crowd[i].Arrived)
            {
                var random = new Random(tick * 1000 + i);
                street.Crowd.SetGoal(i, city.Place(random, random.Next(2), random.Next(2)));
            }
        if (tick % 200 == 0) street.Traffic.SetDestination(tick / 200, city.Roads[tick / 200 % city.Roads.Count], 10);
        if (tick == 500) street.Traffic.Remove(9);
        street.Step();
    }

    [Fact]
    public void AStreetContinuesFromAnyTick()
    {
        var (street, city) = Town();
        Fill(street, city);
        var saves = new List<byte[]>();
        int crossed = 0;
        for (int i = 0; i < 1500; i++)
        {
            Step(street, city);
            saves.Add(street.Save());
            crossed += street.Crossing;
        }
        Assert.True(crossed > 300, $"{crossed}");
        foreach (int from in (int[])[0, 450, 700, 1210])
        {
            var (again, _) = Town();
            again.Restore(saves[from]);
            Assert.Equal(saves[from], again.Save());
            Assert.Equal(from + 1, again.Traffic.Tick);
            for (int i = from + 1; i < from + 250; i++)
            {
                Step(again, city);
                Assert.True(saves[i].AsSpan().SequenceEqual(again.Save()), $"from {from}, tick {i}");
            }
        }
    }

    [Fact]
    public void TrafficKeepsWhatWasReportedBeforeTheStep()
    {
        var (street, city) = Town();
        Fill(street, city);
        var traffic = street.Traffic;
        for (int i = 0; i < 100; i++) traffic.Step();
        traffic.RequestCrossing(1);
        traffic.Report(traffic[2].Position + traffic[2].Forward * 9, default);
        var save = traffic.Save();
        var again = Town().Street.Traffic;
        again.Restore(save);
        for (int i = 0; i < 60; i++)
        {
            traffic.Step();
            again.Step();
            Assert.Equal(traffic.Save(), again.Save());
        }
        Assert.Equal(traffic.Count, again.Count);
        Assert.Equal(traffic[2], again[2]);
        Assert.Throws<InvalidDataException>(() => Town(4).Street.Traffic.Restore(save));
        Assert.Throws<InvalidDataException>(() => new Traffic(new City(3).Map, 3).Restore(save));
        Assert.Throws<InvalidDataException>(() => again.Restore(street.Crowd.Save()));
        save[200] ^= 1;
        Assert.Throws<InvalidDataException>(() => again.Restore(save));
        Assert.Equal(traffic.Save(), again.Save());
    }
}
