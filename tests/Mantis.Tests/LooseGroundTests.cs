using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// Loose ground: constant volume, resting slopes, ruts of feet, wheels and bodies, streaming, saves and replays.
public class LooseGroundTests
{
    private static readonly LooseMaterial Sand = new("sand") { Repose = .6f, Firmness = 800_000, Packing = .1f, Grip = .7f, PackedGrip = .85f };
    private static readonly LooseMaterial Snow = new("snow") { Repose = .8f, Cohesion = .3f, Firmness = 250_000, Packing = .6f, Grip = .35f, PackedGrip = .5f };
    private static readonly LooseMaterial Mud = new("mud") { Repose = .3f, Cohesion = .15f, Flow = .05f, Firmness = 400_000, Packing = .15f, Grip = .4f, PackedGrip = .5f, Churn = .04f };
    private static readonly TerrainNoise Dunes = new(12, 3, new TerrainLayer(60, 4, 2));

    private static LooseGround Flat(LooseMaterial material, float depth = 1, float height = 2) => new(new Terrain((_, _) => height), material, (_, _) => depth);

    private static void Settle(LooseGround loose, int most = 4000)
    {
        for (int i = 0; loose.Settling; i++)
        {
            Assert.True(i < most, $"Still sliding after {most} ticks: {loose.Sliding} samples.");
            loose.Step();
        }
    }

    private static float Steepest(LooseGround loose, Vector2 center, float radius)
    {
        float cell = loose.CellSize, most = 0;
        for (float z = center.Y - radius; z <= center.Y + radius; z += cell)
            for (float x = center.X - radius; x <= center.X + radius; x += cell)
            {
                float h = loose.Surface.Height(x, z);
                most = MathF.Max(most, MathF.Abs(loose.Surface.Height(x + cell, z) - h) / cell);
                most = MathF.Max(most, MathF.Abs(loose.Surface.Height(x, z + cell) - h) / cell);
            }
        return most;
    }

    [Fact]
    public void UntouchedGroundIsTheTerrain()
    {
        var terrain = new Terrain(Dunes.Height);
        var loose = new LooseGround(terrain, Sand, (_, _) => 2);
        loose.Stream(Vector2.Zero, 10);
        terrain.Stream(Vector2.Zero, 10);
        for (int i = 0; i < 400; i++)
        {
            float x = i * .37f % 14 - 7, z = i * .53f % 14 - 7;
            Assert.Equal(terrain.Height(x, z), loose.Surface.Height(x, z), 1e-4f);
        }
        Assert.Equal(0, loose.LiveBlocks);
        Assert.False(loose.Settling);
        Assert.Equal("sand", loose.At(1, 1).Material!.Name);
        Assert.Throws<InvalidOperationException>(() => loose.Surface.Set(0, 0, 9));
        Assert.Throws<ArgumentException>(() => new LooseGround(loose.Surface, Sand, (_, _) => 1));
    }

    [Theory]
    [InlineData(.4f)]
    [InlineData(.6f)]
    [InlineData(1)]
    public void APileSettlesAtItsAngle(float repose)
    {
        var loose = Flat(Sand with { Repose = repose }, depth: 0);
        float volume = loose.Pour(new(.3f, .1f), .5f, 3);
        Assert.Equal(3, volume, 1e-3f);
        Assert.Equal(volume, loose.Added, 1e-4);
        Settle(loose);
        Assert.Equal(volume, loose.Added, 1e-4);
        Assert.InRange(Steepest(loose, new(.3f, .1f), 3.5f), repose * .97f, repose * 1.04f);
        // A cone with this slope and volume, between its corners and its flats.
        float height = MathF.Cbrt(3 * volume * repose * repose / MathF.PI);
        Assert.InRange(loose.Surface.Height(.3f, .1f) - 2, height * .9f, height * 1.12f);
    }

    [Fact]
    public void AHoleFillsFromItsWalls()
    {
        var loose = Flat(Sand, depth: 2);
        float taken = 0;
        for (int i = 0; i < 20; i++) taken += loose.Dig(new(0, 0), .4f, .3f);
        Assert.True(taken > .5f);
        Settle(loose);
        Assert.Equal(-taken, loose.Added, 1e-4);
        Assert.InRange(Steepest(loose, default, 3), .5f, .62f);
        // Nothing below the loose layer goes away.
        for (int i = 0; i < 60; i++) loose.Dig(new(0, 0), .5f, 1);
        Assert.True(loose.Surface.Height(0, 0) >= -1e-4f);
        Assert.Null(loose.At(0, 0).Material);
    }

    [Fact]
    public void WallsStandInMudAndSnowButNotInSand()
    {
        foreach (var (material, stands) in new[] { (Sand, false), (Snow, true), (Mud, true) })
        {
            var loose = Flat(material);
            for (int i = 0; i < 3; i++) loose.Press(new(0, 0, -2), new(0, 0, 2), .4f, 60_000);
            Settle(loose, 20000);
            Assert.Equal(0, loose.Added, 1e-9);
            float slope = Steepest(loose, default, 1);
            Assert.Equal(stands, slope > material.Repose * 1.1f);
        }
    }

    [Fact]
    public void ALoadSinksUntilTheGroundCarriesIt()
    {
        var loose = Flat(Sand);
        // 0.5 m² at 80 kPa.
        float area = .5f * 1 + MathF.PI * .0625f, depth = loose.Press(new(0, 0, -.5f), new(0, 0, .5f), .5f, area * 80_000);
        Assert.InRange(depth, .08f, .115f);
        // The same load again finds firm ground, and a heavier one goes on.
        Assert.InRange(loose.Press(new(0, 0, -.5f), new(0, 0, .5f), .5f, area * 80_000), 0, .002f);
        Assert.InRange(loose.Press(new(0, 0, -.5f), new(0, 0, .5f), .5f, area * 160_000), .07f, .13f);
        Assert.Equal(0, loose.Added, 1e-9);
        Assert.True(loose.At(0, 0).Grip > loose.At(3, 3).Grip);
        // Sand rises beside the print. Snow packs instead.
        Assert.True(loose.At(.32f, 0).Rise > .02f);
        var snow = Flat(Snow);
        snow.Press(new(0, 0, -.5f), new(0, 0, .5f), .5f, area * 30_000);
        Assert.True(snow.At(0, 0).Rise < -.05f);
        Assert.InRange(snow.At(.38f, 0).Rise, -.001f, .001f);
    }

    [Fact]
    public void AThinLayerStopsAtTheHardGround()
    {
        var loose = Flat(Sand, depth: .05f);
        Assert.InRange(loose.Press(default, default, .4f, 1e7f), .03f, .0501f);
        Assert.True(loose.Surface.Height(0, 0) >= 1.95f - 1e-4f);
    }

    [Fact]
    public void ABallAndABoxSinkInAndComeToRest()
    {
        var loose = Flat(Sand);
        var world = new RigidWorld();
        world.AddTerrain(loose.Surface, 1);
        int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f, density: 2600)], new(0, 3, 0));
        int box = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: 7000)], new(4, 3, 0));
        int light = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: 100)], new(-4, 2.5f, 0));
        int most = 0;
        for (int i = 0; i < 600; i++)
        {
            world.Step();
            loose.Step(world);
            most = Math.Max(most, loose.Presses.Count);
        }
        Assert.True(most > 0);
        Assert.InRange(world[ball].Position.Y, 2.2f, 2.46f);
        Assert.InRange(world[box].Position.Y, 2.2f, 2.36f);
        Assert.InRange(world[light].Position.Y, 2.37f, 2.41f);
        Assert.All(new[] { ball, box, light }, id => Assert.True(world[id].Sleeping, $"{id} moves"));
        Assert.False(loose.Settling);
        Assert.Equal(0, loose.Added, 1e-9);
    }

    [Fact]
    public void EditsOfTheTerrainCarryTheLayer()
    {
        var terrain = new Terrain((_, _) => 2);
        var loose = new LooseGround(terrain, Sand, (_, _) => .5f);
        loose.Stream(Vector2.Zero, 10);
        terrain.Deform(default, 4, -3);
        Assert.Equal(-1, loose.Surface.Height(0, 0), .01f);
        Settle(loose);
        // The walls of the crater were too steep.
        Assert.True(loose.Surface.Height(0, 0) > -.95f);
        Assert.Equal(0, loose.Added, 1e-9);
    }

    [Fact]
    public void APloughPushesAHeapAhead()
    {
        var loose = Flat(Snow);
        float moved = 0;
        for (int i = 0; i < 120; i++)
        {
            moved += loose.Plough(new(-1, 1.7f, i * .05f), new(1, 1.7f, i * .05f), new(0, 0, .05f));
            loose.Step();
        }
        Assert.True(moved > 1);
        Settle(loose);
        Assert.Equal(0, loose.Added, 1e-9);
        Assert.InRange(loose.Surface.Height(0, 2), 1.65f, 1.8f);
        Assert.True(loose.Surface.Height(0, 6.4f) > 2.2f);
    }

    private static (RigidWorld World, LooseGround Loose, Vehicle Truck) Drive(LooseMaterial material, float width = .35f, Func<float, float, float>? height = null, float depth = 1)
    {
        var loose = new LooseGround(new Terrain(height ?? ((_, _) => 0)), material, (_, _) => depth);
        var world = new RigidWorld();
        world.AddTerrain(loose.Surface, 1);
        var truck = new Vehicle(world, new()
        {
            Chassis = [RigidShape.Box(new(.8f, .3f, 2), density: 600)],
            Wheels =
            [
                new(new(.9f, -.3f, 1.4f), .5f, Steered: true) { Width = width }, new(new(-.9f, -.3f, 1.4f), .5f, Steered: true) { Width = width },
                new(new(.9f, -.3f, -1.4f), .5f) { Width = width }, new(new(-.9f, -.3f, -1.4f), .5f) { Width = width }
            ],
            TopSpeed = 15, Acceleration = 5
        }, new(0, loose.Surface.Height(0, 0) + .85f, 0));
        return (world, loose, truck);
    }

    private static void Tick(RigidWorld world, LooseGround loose, Vehicle truck, int tick)
    {
        truck.Drive(new(tick < 60 ? 0 : 1, tick is > 200 and < 320 ? .6f : 0));
        world.Step();
        loose.Step(world);
    }

    [Fact]
    public void ATruckLeavesTwoRutsAndIsSlowerThanOnHardGround()
    {
        float[] speeds = new float[3];
        LooseMaterial?[] grounds = [null, Sand, Mud];
        for (int g = 0; g < 3; g++)
        {
            var (world, loose, truck) = Drive(grounds[g] ?? Sand, depth: grounds[g] is null ? 0 : 1);
            for (int i = 0; i < 240; i++)
            {
                truck.Drive(new(i < 60 ? 0 : 1));
                world.Step();
                loose.Step(world);
            }
            speeds[g] = truck.Speed;
            Assert.Equal(0, loose.Added, 1e-9);
            if (g != 1) continue;
            float z = 3, rut = loose.At(.9f, z).Rise;
            Assert.InRange(rut, -.25f, -.03f);
            Assert.InRange(loose.At(-.9f, z).Rise, -.25f, -.03f);
            Assert.InRange(loose.At(0, z).Rise, -.01f, .01f);
            Assert.True(loose.At(.9f + .22f, z).Rise > .01f);
        }
        Assert.True(speeds[0] > speeds[1] && speeds[1] > speeds[2], string.Join(" ", speeds));
        Assert.True(speeds[1] > 3, string.Join(" ", speeds));
    }

    [Fact]
    public void AReplayFindsTheSameGroundWhateverIsStreamed()
    {
        ulong[] hashes = new ulong[3];
        for (int run = 0; run < 3; run++)
        {
            var (world, loose, truck) = Drive(Sand, height: Dunes.Height);
            for (int i = 0; i < 500; i++)
            {
                // Without tiles, near the truck, and only far away from it.
                if (run == 1) loose.Stream(new(truck.Body.Position.X, truck.Body.Position.Z), 8, 2);
                if (run == 2) loose.Stream(new(300, 300), 8);
                Tick(world, loose, truck, i);
            }
            hashes[run] = world.Digest() ^ loose.Digest() * 31;
        }
        Assert.Equal(hashes[0], hashes[1]);
        Assert.Equal(hashes[0], hashes[2]);
    }

    [Fact]
    public void RutsSurviveEvictionAndReload()
    {
        var (world, loose, truck) = Drive(Sand, height: Dunes.Height);
        for (int i = 0; i < 400; i++) Tick(world, loose, truck, i);
        Settle(loose);
        var before = loose.Capture();
        float rut = loose.Surface.Height(.9f, 3);
        Assert.True(loose.At(.9f, 3).Rise < -.02f);
        int live = loose.LiveBlocks;
        loose.Stream(new(500, 500), 8);
        Assert.Equal(0, loose.LiveBlocks);
        Assert.InRange(loose.PackedBlocks, 5, live);
        Assert.Equal(before, loose.Capture());
        Assert.Equal(rut, loose.Surface.Height(.9f, 3));
        loose.Stream(default, 8);
        Assert.Equal(before, loose.Capture());
        Assert.True(before.Length < loose.PackedBlocks * 5000 + loose.LiveBlocks * 5000);
    }

    [Fact]
    public void AddedDoesNotRecreatePackedGroundAndSurvivesAFailedRead()
    {
        bool fail = false;
        int calls = 0;
        var loose = new LooseGround(new Terrain((_, _) => 2), Sand, (_, _) =>
        {
            calls++;
            if (fail) throw new InvalidOperationException();
            return 1;
        });
        // Two single samples in different blocks, both below the slope at which sand slides.
        double poured = loose.Pour(new(1, 1), .04f, 1f / 1024);
        double taken = loose.Dig(new(-1, -1), .04f, 1f / 32);
        Settle(loose);
        loose.Stream(new(500, 500), 8);
        Assert.Equal(2, loose.PackedBlocks);
        var save = loose.Capture();
        loose.Restore(save);
        Assert.Equal(2, loose.PackedBlocks);
        int before = calls;
        Assert.Equal(poured - taken, loose.Added);
        Assert.Equal(before, calls);
        Assert.Equal(0, loose.LiveBlocks);

        fail = true;
        Assert.Throws<InvalidOperationException>(() => loose.At(1, 1));
        Assert.Equal(poured - taken, loose.Added);
        fail = false;
        Assert.Equal(save, loose.Capture());
        Assert.Equal(1f / 16, loose.At(1, 1).Rise);
        Assert.Equal(poured - taken, loose.Added);
    }

    [Fact]
    public void AddedChangesBeforeNotificationsAndOnlyAfterACompleteRestore()
    {
        var loose = Flat(Sand);
        var empty = loose.Capture();
        double seen = double.NaN;
        loose.Changed += _ => seen = loose.Added;
        double poured = loose.Pour(default, 1, 1);
        Assert.Equal(poured, seen);
        var pile = loose.Capture();
        double taken = loose.Dig(new(10, 10), .5f, .5f);
        Assert.Equal(poured - taken, seen);
        Assert.Throws<InvalidDataException>(() => loose.Restore(pile.AsSpan(0, pile.Length - 1)));
        Assert.Equal(poured - taken, loose.Added);

        loose.Restore(pile);
        Assert.Equal(poured, seen);
        Assert.Equal(pile, loose.Capture());
        loose.Ground.Deform(default, 1, -.5f);
        loose.Step();
        Assert.Equal(poured, loose.Added);
        loose.Restore(empty);
        Assert.Equal(0d, seen);
        Assert.Equal(0d, loose.Added);
    }

    [Fact]
    public void ASaveContinuesInTheMiddleOfASlideAndADrive()
    {
        var (world, loose, truck) = Drive(Sand, height: Dunes.Height);
        for (int i = 0; i < 260; i++) Tick(world, loose, truck, i);
        loose.Pour(new(5, 5), .6f, 2);
        loose.Step();
        Assert.True(loose.Settling);
        byte[] ground = loose.Capture(), bodies = world.Save();
        var (world2, loose2, truck2) = Drive(Sand, height: Dunes.Height);
        loose2.Restore(ground);
        world2.Restore(bodies);
        for (int i = 260; i < 420; i++)
        {
            Tick(world, loose, truck, i);
            Tick(world2, loose2, truck2, i);
        }
        Assert.Equal(world.Digest(), world2.Digest());
        Assert.Equal(loose.Capture(), loose2.Capture());
        // A restore over a used ground clears what was there.
        loose.Restore(ground);
        Assert.Equal(ground, loose.Capture());
    }

    [Fact]
    public void DamagedAndForeignSavesChangeNothing()
    {
        var loose = Flat(Sand);
        loose.Pour(default, 1, 1);
        Settle(loose);
        var save = loose.Capture();
        Assert.Throws<InvalidDataException>(() => loose.Restore(save.AsSpan(0, save.Length - 3)));
        Assert.Throws<InvalidDataException>(() => loose.Restore([1, 2, 3]));
        Assert.Throws<InvalidDataException>(() => Flat(Sand, depth: .5f).Restore(save));
        Assert.Equal(save, loose.Capture());
        var random = new Random(4);
        for (int i = 0; i < 300; i++)
        {
            var bad = save.ToArray();
            bad[random.Next(bad.Length)] ^= (byte)(1 << random.Next(8));
            try { Flat(Sand).Restore(bad); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void ATreadStandsOnTheFloorOfItsRut()
    {
        var (world, loose, truck) = Drive(Mud);
        for (int i = 0; i < 300; i++)
        {
            truck.Drive(new(0, 0, 1));
            world.Step();
            loose.Step(world);
        }
        var hub = world[truck.WheelBody(0)].Position;
        Assert.True(loose.At(hub.X, hub.Z).Rise < -.05f);
        Assert.InRange(hub.Y - loose.Surface.Height(hub.X, hub.Z), .47f, .51f);
        Assert.True(world[truck.Chassis].Sleeping);
    }

    [Fact]
    public void ASpinningWheelDigsItselfIn()
    {
        var (world, loose, truck) = Drive(Sand with { Grip = .1f, PackedGrip = .1f });
        for (int i = 0; i < 60; i++) { world.Step(); loose.Step(world); }
        // Held by a rope, all wheels spin in place.
        int post = world.Add(RigidMotion.Static, [RigidShape.Box(new(.1f))], new(0, .5f, -4));
        world.AddRope(post, truck.Chassis, new(0, .5f, -4), truck.Body.Position + new Vector3(0, 0, -2));
        float before = truck.Body.Position.Y;
        for (int i = 0; i < 240; i++)
        {
            truck.Drive(new(1));
            world.Step();
            loose.Step(world);
        }
        Assert.True(truck.Body.Position.Y < before - .1f, $"{before} {truck.Body.Position.Y}");
        Assert.Equal(0, loose.Added, 1e-9);
    }
}
