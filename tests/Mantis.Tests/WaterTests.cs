using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// ENV-03 and WATER-01: waves, tide, rivers, ripples and floating bodies.
[Collection(nameof(AllocationTests))]
public class WaterTests
{
    private const float Dt = Physics3D.TickSeconds;

    [Fact]
    public void WavesHaveTheirSignificantHeight()
    {
        var waves = new WaterWaves(new(3, 1), 20, 1.2f);
        double sum = 0, squares = 0;
        int count = 0;
        for (int t = 0; t < 40; t++)
            for (int i = 0; i < 200; i++, count++)
            {
                waves.Sample(i * 7.3f, i * 3.1f, t * 11.7, out float y, out _, out _);
                Assert.InRange(y, -waves.Reach, waves.Reach);
                sum += y;
                squares += y * y;
            }
        double mean = sum / count, deviation = Math.Sqrt(squares / count - mean * mean);
        Assert.Equal(1.2, 4 * deviation, .12);
    }

    [Fact]
    public void WaveNormalAndVelocityMatchDifferences()
    {
        var waves = new WaterWaves(new(1, .4f), 24, 1.5f, choppiness: 1);
        for (int i = 0; i < 200; i++)
        {
            float x = i * 1.7f, z = i * -.9f;
            double t = i * .31;
            waves.Sample(x, z, t, out float y, out var normal, out var velocity);
            const float E = .01f;
            waves.Sample(x + E, z, t, out float right, out _, out _);
            waves.Sample(x, z + E, t, out float far, out _, out _);
            Assert.Equal(-(right - y) / E, normal.X / normal.Y, .03f);
            Assert.Equal(-(far - y) / E, normal.Z / normal.Y, .03f);
            Assert.InRange(velocity.Length(), 0, 6);
        }
    }

    [Fact]
    public void WavesEndAtTheShoreAndTheTideMovesIt()
    {
        var bed = new WaterBed(new(-50, -50), 100, (x, _) => x * .1f, 201);
        var water = new Water(0, new WaterWaves(Vector2.UnitX, 16, .8f), bed);
        float shallow = 0, deep = 0;
        for (int i = 0; i < 600; i++)
        {
            water.Step();
            if (water.Sample(-1, 0, out var near)) shallow = MathF.Max(shallow, MathF.Abs(near.Height));
            Assert.True(water.Sample(-45, 0, out var far));
            deep = MathF.Max(deep, MathF.Abs(far.Height));
            Assert.False(water.Sample(8, 0, out _));
        }
        Assert.InRange(shallow, 0, deep * .4f);
        for (int i = 0; i < 120; i++)
        {
            water.Level += 1f / 120;
            water.Step();
            Assert.Equal(.5f, water.TideVelocity, .01f);
        }
        Assert.True(water.Sample(8, 0, out var flooded));
        Assert.InRange(flooded.Depth, .05f, .5f);
        water.Step();
        Assert.Equal(0, water.TideVelocity);
    }

    private static River Straight(params ReadOnlySpan<Vector3> rocks) =>
        new(new TerrainPath([new(0, 10, 0), new(50, 9, 0), new(100, 8, 0)], width: 8, shoulder: 4, depth: 1.5f), speed: 2, rocks: rocks);

    [Fact]
    public void RiverStaysInItsBedAndRunsDownhill()
    {
        var river = Straight();
        var water = new Water(rivers: river);
        Assert.True(water.Sample(50, 0, out var middle));
        Assert.Equal(9 - river.Freeboard, middle.Height, .001f);
        Assert.Equal(2, middle.Current.X, .05f);
        Assert.InRange(middle.Current.Y, -.05f, -.01f);
        Assert.Equal(1.2f, middle.Depth, .001f);
        Assert.True(water.Sample(50, river.HalfWidth - .01f, out var edge));
        Assert.InRange(edge.Depth, 0, .02f);
        Assert.InRange(edge.Current.X, 0, .5f);
        Assert.False(water.Sample(50, river.HalfWidth + .05f, out _));
        // The ground beside the waterline is higher than the water, whatever the terrain around it.
        foreach (float ground in (ReadOnlySpan<float>)[2, 9, 20]) Assert.True(river.Path.Shape(50, river.HalfWidth, ground) >= middle.Height - .001f);
    }

    [Fact]
    public void CurrentFlowsAroundARock()
    {
        var river = Straight(new Vector3(50, 0, .5f));
        Assert.True(river.Sample(49.4f, 0, out _, out var front, out _));
        Assert.True(river.Sample(50, .6f, out _, out var side, out _));
        Assert.True(river.Sample(51.2f, 0, out _, out _, out float wake));
        Assert.True(river.Sample(30, 0, out _, out var free, out float calm));
        Assert.InRange(front.X, 0, free.X * .4f);
        Assert.True(side.X > free.X * 1.4f);
        Assert.True(wake > .5f && calm < .1f);
    }

    [Fact]
    public void PathReportsWhereAPointLies()
    {
        var path = new TerrainPath([new(0, 5, 0), new(10, 4, 0), new(10, 3, 10)], 4, 2);
        Assert.True(path.Find(4, 1, out var at));
        Assert.Equal((1f, 4f), (at.Side, at.Along));
        Assert.True(path.Find(4, -1, out at));
        Assert.Equal(-1, at.Side);
        Assert.Equal(20, path.Length);
        Assert.Equal(.1f, path.At(0).Slope, 1e-6f);
        Assert.Equal(MathF.Sqrt(.5f), path.At(1).Direction.X, 1e-6f);
    }

    private static (RigidWorld World, Water Water, Buoyancy Floats) Pool(WaterRipples? ripples = null)
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -5.5f, 0));
        var water = new Water(0) { Ripples = ripples };
        return (world, water, new Buoyancy(world, water));
    }

    private static void Run(RigidWorld world, Buoyancy floats, int ticks, Action? each = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            floats.Water.Step();
            floats.Step();
            each?.Invoke();
            world.Step();
        }
    }

    [Theory]
    [InlineData(.25f)]
    [InlineData(.5f)]
    [InlineData(.9f)]
    public void ABoxFloatsAtItsDensityAndSleeps(float density)
    {
        // It falls asleep a few millimetres before it is quite level.
        var (world, _, floats) = Pool();
        int box = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1, .3f, 1), density: density)], new(0, 1, 0));
        Run(world, floats, 1200);
        Assert.Equal(density, floats.Submerged(box), .015f);
        Assert.Equal(.3f - .6f * density, world[box].Position.Y, .01f);
        Assert.True(world[box].Sleeping);
        // Raising the tide lifts it again.
        for (int i = 0; i < 300; i++)
        {
            floats.Water.Level += .005f;
            Run(world, floats, 1);
        }
        Run(world, floats, 600);
        Assert.Equal(1.5f + .3f - .6f * density, world[box].Position.Y, .02f);
    }

    [Fact]
    public void ASphereFloatsAndAStoneSinks()
    {
        var (world, _, floats) = Pool();
        int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f, density: .5f)], new(-3, .5f, 0));
        int stone = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.4f, density: 2.5f)], new(3, 1, 0));
        Run(world, floats, 1500);
        Assert.Equal(0, world[ball].Position.Y, .02f);
        Assert.Equal(-4.6f, world[stone].Position.Y, .02f);
        Assert.Equal(1, floats.Submerged(stone), 1e-4f);
        Assert.True(world[stone].Sleeping);
    }

    [Fact]
    public void ATallPlankFallsFlat()
    {
        var (world, _, floats) = Pool();
        int plank = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.2f, 1.5f, .3f), density: .5f)], new(0, 0, 0), Quaternion.CreateFromYawPitchRoll(0, 0, .05f));
        Run(world, floats, 1200);
        var up = Vector3.Transform(Vector3.UnitY, world[plank].Orientation);
        Assert.InRange(MathF.Abs(up.Y), 0, .05f);
    }

    [Fact]
    public void ACurrentCarriesACrateAtItsOwnSpeed()
    {
        var world = new RigidWorld();
        var water = new Water(rivers: Straight());
        var floats = new Buoyancy(world, water);
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: .4f)], new(5, 9.8f, 0));
        Run(world, floats, 600);
        // It also slides down the slope of the surface a little.
        Assert.InRange(world[crate].Velocity.X, 1.6f, 2.4f);
        Assert.InRange(world[crate].Position.X, 18, 28);
        Assert.InRange(MathF.Abs(world[crate].Position.Z), 0, .5f);
    }

    private static ConvexHull Bow() => ConvexHull.FromPoints([
        new(-2, .4f, -.8f), new(-2, .4f, .8f), new(1, .4f, -.8f), new(1, .4f, .8f), new(2.4f, .4f, 0),
        new(-2, -.3f, -.5f), new(-2, -.3f, .5f), new(1, -.3f, -.5f), new(1, -.3f, .5f), new(2, -.3f, 0)]);

    [Fact]
    public void ABoatGlidesForwardAndResistsSideways()
    {
        float Glide(Vector3 push)
        {
            var (world, _, floats) = Pool();
            int boat = world.Add(RigidMotion.Dynamic, [RigidShape.Convex(Bow(), density: .4f)], new(0, .1f, 0));
            Run(world, floats, 300);
            var start = world[boat].Position;
            world.SetVelocity(boat, push);
            Run(world, floats, 240);
            Assert.True(Vector3.Transform(Vector3.UnitY, world[boat].Orientation).Y > .95f);
            return (world[boat].Position - start).Length();
        }
        Assert.True(Glide(new(4, 0, 0)) > 1.5f * Glide(new(0, 0, 4)));
    }

    [Fact]
    public void AFallMakesOneSplashAndRings()
    {
        var ripples = new WaterRipples();
        var (world, water, floats) = Pool(ripples);
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f), density: .5f)], new(0, 3, 0));
        int splashes = 0;
        float ring = 0;
        Run(world, floats, 180, () =>
        {
            splashes += floats.Splashes.Count;
            if (water.Sample(5, 0, out var far)) ring = MathF.Max(ring, MathF.Abs(far.Height));
        });
        Assert.Equal(1, splashes);
        Assert.InRange(ring, .003f, .5f);
        // The rings die down, and the crate comes to rest on them.
        Run(world, floats, 2400);
        Assert.True(world[crate].Sleeping);
        Assert.Equal(.5f, floats.Submerged(crate), .02f);
    }

    [Fact]
    public void AWakeRocksAnotherBody()
    {
        float Rock(bool pass)
        {
            var (world, _, floats) = Pool(new WaterRipples());
            int buoy = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f, density: .4f)], new(2, 0, 3));
            int boat = world.Add(RigidMotion.Dynamic, [RigidShape.Convex(Bow(), density: .4f)], new(-8, .1f, 0));
            float highest = -1, lowest = 1;
            Run(world, floats, 400);
            Run(world, floats, 300, () =>
            {
                if (pass) world.ApplyForce(boat, new(18, 0, 0));
                highest = MathF.Max(highest, world[buoy].Position.Y);
                lowest = MathF.Min(lowest, world[buoy].Position.Y);
            });
            return highest - lowest;
        }
        Assert.InRange(Rock(false), 0, .005f);
        Assert.InRange(Rock(true), .03f, .6f);
    }

    [Fact]
    public void ASaveContinuesBitForBit()
    {
        (RigidWorld World, Water Water, Buoyancy Floats, int Boat) Build()
        {
            var world = new RigidWorld();
            var path = new TerrainPath([new(-40, 4, 0), new(-10, 1, 0), new(20, -2, 0)], width: 8, shoulder: 4, depth: 1.5f);
            var bed = new WaterBed(new(-64, -64), 128, (x, z) => path.Shape(x, z, MathF.Max(-6, -.1f * x)), 257);
            var water = new Water(0, new WaterWaves(Vector2.UnitX, 12, .5f), bed, new River(path, 2)) { Ripples = new(64) };
            var floats = new Buoyancy(world, water);
            for (int i = 0; i < 5; i++) world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: .3f + .1f * i)], new(-20 + 3 * i, 5, .3f * i));
            return (world, water, floats, 2);
        }
        void Tick((RigidWorld World, Water Water, Buoyancy Floats, int Boat) s, int tick)
        {
            s.Water.Level = .4f * (tick % 400) / 400;
            var at = s.World[s.Boat].Position;
            s.Water.Ripples!.Focus = new(at.X, at.Z);
            s.Water.Step();
            s.Floats.Step();
            s.World.Step();
        }
        var original = Build();
        for (int i = 0; i < 350; i++) Tick(original, i);
        var (world, water) = (original.World.Save(), original.Water.Save());
        var copy = Build();
        copy.World.Restore(world);
        copy.Water.Restore(water);
        for (int i = 350; i < 900; i++)
        {
            Tick(original, i);
            Tick(copy, i);
            Assert.Equal(original.World.Digest(), copy.World.Digest());
        }
        Assert.Equal(original.Water.Digest(), copy.Water.Digest());
        Assert.Throws<InvalidDataException>(() => copy.Water.Restore(water.AsSpan(0, 60)));
    }

    // After a move the grid looks up only the ground and the current that came into it. A restored one looks up everything.
    [Fact]
    public void RipplesThatMoveKeepTheirBedAndCurrents()
    {
        var path = new TerrainPath([new(-60, 3, -10), new(0, 1, 10), new(60, -1, -10)], width: 8, shoulder: 4, depth: 1.5f);
        var bed = new WaterBed(new(-64, -64), 128, (x, z) => path.Shape(x, z, 1 - .08f * x), 129);
        var river = new River(path, 2);
        Water Build() => new(0, new WaterWaves(Vector2.UnitX, 12, .3f), bed, river) { Ripples = new(64) };
        var moving = Build();
        var focus = Vector2.Zero;
        Vector2[] ways = [new(.21f, 0), new(0, .17f), new(-.3f, .05f), new(.1f, -.33f), new(-2.5f, 3), new(9, -20)];
        for (int tick = 0; tick < 480; tick++)
        {
            focus += ways[tick / 80] * (tick < 320 ? 1 : tick % 40 == 0 ? 3 : 0);
            if (tick % 6 == 0) moving.Ripples!.Splash(focus + new Vector2(MathF.Abs(tick % 24 - 12) * .4f, 1), .8f, .1f);
            var fresh = Build();
            fresh.Restore(moving.Save());
            moving.Ripples!.Focus = fresh.Ripples!.Focus = focus;
            moving.Step();
            fresh.Step();
            Assert.Equal(fresh.Digest(), moving.Digest());
        }
    }

    [Fact]
    public void ForcesBalanceGravityWithoutMotion()
    {
        var world = new RigidWorld();
        int box = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, 3, 0));
        for (int i = 0; i < 60; i++)
        {
            world.ApplyForce(box, new(0, 9.81f, 0));
            world.Step();
        }
        Assert.Equal(3, world[box].Position.Y, 1e-4f);
        Assert.True(world[box].Sleeping);
        // The force ends with its step.
        world.ApplyForce(box, new(1, 9.81f, 0));
        for (int i = 0; i < 60; i++) world.Step();
        Assert.InRange(world[box].Position.Y, -2.2f, -1.5f);
        Assert.Equal(Dt, world[box].Velocity.X, 1e-4f);
    }

    [Fact]
    public void StepsWithoutAllocating()
    {
        var (world, water, floats) = Pool(new WaterRipples());
        for (int i = 0; i < 20; i++) world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: .5f)], new(i % 5 * 2 - 4, 1, i / 5 * 2 - 4));
        Run(world, floats, 120);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 60; i++)
        {
            water.Step();
            floats.Step();
            world.Step();
        }
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 4096);
    }
}
