using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// WATER-02: waterfalls, hulls that take on water, and swimming.
[Collection(nameof(AllocationTests))]
public class WaterFlowTests
{
    private const float Dt = Physics3D.TickSeconds;

    // A lake over a pool with a lip of 4 units at Z = 0 between them. The water leaves toward -Z.
    private static (Water Lake, Water Pool, Waterfall Fall) Weir(float head = .5f, float gate = 1, float drop = 5, WaterRipples? ripples = null)
    {
        var lake = new Water(drop + head) { Area = 200 };
        var pool = new Water(0) { Area = 100, Ripples = ripples };
        return (lake, pool, lake.PourInto(pool, new(-2, drop, 0), new(2, drop, 0), gate));
    }

    private static void Step(Water lake, Water pool, int ticks = 1)
    {
        for (int i = 0; i < ticks; i++)
        {
            lake.Step();
            pool.Step();
        }
    }

    [Fact]
    public void AWaterfallFollowsTheWeirFormulaAndABallisticPath()
    {
        var (lake, pool, fall) = Weir();
        // Critical flow over a broad crest: q = (2/3)^1.5 √g h^1.5 per unit of width.
        Assert.Equal(4 * MathF.Pow(2f / 3, 1.5f) * MathF.Sqrt(9.81f) * MathF.Pow(.5f, 1.5f), fall.Flow, .01f);
        Assert.Equal(fall.Flow, fall.Landing, 1e-4f);
        Assert.Equal(-Vector3.UnitZ, fall.Outward);
        Assert.Equal(MathF.Sqrt(2 * 9.81f * 5), fall.ImpactSpeed, .01f);
        // Halfway down, the sheet has moved out by its first speed times the time of the fall.
        float t = MathF.Sqrt(2 * 2.5f / 9.81f), z = -MathF.Sqrt(2f / 3 * 9.81f * .5f) * t;
        Assert.True(fall.Sample(new(0, 2.5f, z), out var velocity, out float thickness));
        Assert.Equal(-9.81f * t, velocity.Y, .02f);
        Assert.InRange(thickness, .02f, .15f);
        Assert.False(fall.Sample(new(0, 2.5f, z - 1), out _, out _));
        Assert.False(fall.Sample(new(3, 2.5f, z), out _, out _));
        // The pool churns at the foot and is calm far away.
        Assert.True(pool.Sample(fall.Foot.X, fall.Foot.Z - 1, out var near));
        Assert.True(near.Current.Z < -.2f && near.Rough > .2f);
        Assert.True(pool.Sample(30, 30, out var far));
        Assert.Equal((Vector3.Zero, 0f), (far.Current, far.Rough));
        _ = lake;
    }

    [Fact]
    public void WaterOnlyMovesFromTheLakeToThePoolUntilTheLipIsDry()
    {
        var (lake, pool, fall) = Weir();
        float air = fall.Landing * 1.01f;
        double before = 200.0 * lake.Level + 100.0 * pool.Level;
        Step(lake, pool, 60 * 600);
        Assert.InRange(lake.Level, 5, 5.03f);
        Assert.InRange(fall.Flow, 0, .05f);
        // What was in the air at the start arrives too.
        Assert.InRange(200.0 * lake.Level + 100.0 * pool.Level - before, 0, air + .1);
        Assert.InRange(pool.Level, .9f, 1.05f);
    }

    [Fact]
    public void ThePoolBacksUpToTheLakeAndStops()
    {
        var lake = new Water(5.5f) { Area = 100 };
        var pool = new Water(4.9f) { Area = 20 };
        var fall = lake.PourInto(pool, new(-2, 5, 0), new(2, 5, 0));
        Step(lake, pool, 60 * 300);
        Assert.Equal(lake.Level, pool.Level, .02f);
        Assert.InRange(fall.Flow, 0, .05f);
        Assert.InRange(lake.Level, 5.3f, 5.5f);
    }

    [Fact]
    public void AGateSendsAFrontDownAndTheLastWaterStillFalls()
    {
        var (lake, pool, fall) = Weir(gate: 0);
        Assert.Equal((0f, 0f), (fall.Flow, fall.Landing));
        fall.Gate = 1;
        Step(lake, pool, 30);
        float t = 29 * Dt, half = .5f * 9.81f * t * t;
        float speed = MathF.Sqrt(2f / 3 * 9.81f * .5f);
        Assert.True(fall.Sample(new(0, 5 - half * .8f, -speed * t * MathF.Sqrt(.8f)), out _, out _));
        Assert.False(fall.Sample(new(0, 5 - half * 1.3f, -speed * t * MathF.Sqrt(1.3f)), out _, out _));
        Assert.Equal(0, fall.Landing);
        Assert.Equal(0, pool.Level);
        Step(lake, pool, 60);
        Assert.True(fall.Landing > 0 && pool.Level > 0);
        fall.Gate = 0;
        Step(lake, pool, 5);
        Assert.True(fall.Flow == 0 && fall.Landing > 0);
        Step(lake, pool, 70);
        Assert.Equal(0, fall.Landing);
    }

    [Fact]
    public void ARiverEndsAtItsFallAndTheSeaBelowIsItsOwn()
    {
        var path = new TerrainPath([new(0, 10, 0), new(50, 9.5f, 0)], width: 8, shoulder: 4, depth: 1.5f);
        var water = new Water(0, rivers: new River(path, 2));
        Assert.True(water.Sample(52, 0, out var cap) && cap.Height > 5);
        var fall = water.PourInto(water, new(50, 8.4f, -3.5f), new(50, 8.4f, 3.5f));
        Assert.Equal(Vector3.UnitX, fall.Outward);
        Assert.True(water.Sample(49, 0, out var above) && above.Height > 9);
        Assert.True(water.Sample(52, 0, out var below));
        Assert.Equal(0, below.Height);
        // The banks thin the sheet at both sides.
        fall.Sheet(.5f, .2f, 1, out _, out _, out float middle);
        fall.Sheet(.02f, .2f, 1, out _, out _, out float side);
        Assert.True(side < .7f * middle);
        Assert.Throws<ArgumentException>(() => water.PourInto(water, new(50, 8, 0), new(50, 9, 4)));
        Assert.Throws<ArgumentException>(() => new Water(5).PourInto(new Water(8), new(0, 4, 0), new(4, 4, 0)));
    }

    [Fact]
    public void AFallPushesACrateDownAndAway()
    {
        var (lake, pool, fall) = Weir(ripples: new WaterRipples(64));
        var world = new RigidWorld();
        var floats = new Buoyancy(world, pool);
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: .5f)], fall.Foot with { Y = .1f });
        int calm = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: .5f)], new(0, .1f, 40));
        float lowest = 1;
        for (int i = 0; i < 600; i++)
        {
            Step(lake, pool);
            floats.Step();
            world.Step();
            lowest = MathF.Min(lowest, world[crate].Position.Y);
        }
        Assert.True(lowest < world[calm].Position.Y - .1f, $"lowest {lowest}");
        var away = world[crate].Position - fall.Foot;
        Assert.InRange(new Vector2(away.X, away.Z).Length(), 1.5f, 30);
    }

    private static readonly ConvexHull Room = ConvexHull.Box(new(1.4f, .35f, .6f));

    private static (RigidWorld World, Buoyancy Floats, int Boat) Boat(ReadOnlySpan<ConvexHull> rooms, params ReadOnlySpan<HullOpening> openings)
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -6.5f, 0));
        var floats = new Buoyancy(world, new Water(0));
        // Heavier than water once the hull is full.
        int boat = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1.5f, .4f, .75f), density: .3f), RigidShape.Box(new(1.2f, .05f, .3f), new(0, -.36f, 0), density: 5)], new(0, .1f, 0));
        floats.AddHull(boat, rooms, openings);
        return (world, floats, boat);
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

    [Fact]
    public void AHoleSinksABoatAndAClosedHullFloats()
    {
        var (world, floats, boat) = Boat([Room]);
        var hull = floats.Hulls[0];
        Run(world, floats, 600);
        float dry = world[boat].Position.Y;
        Assert.True(dry > -.2f && hull.Volume == 0, $"{dry}");
        // The hole is .3 under the waterline, so water comes in at √(2gh).
        hull.Open(new(new(1.4f, -.3f, 0), .03f));
        Run(world, floats, 1);
        world_check();
        int sunk = 0;
        Run(world, floats, 60 * 120, () => sunk = sunk == 0 && world[boat].Position.Y < -3 ? (int)world.Tick : sunk);
        Assert.InRange(sunk, 600 + 60 * 5, 600 + 60 * 100);
        Assert.Equal(hull.Capacity, hull.Volume, .01f);
        Assert.InRange(world[boat].Position.Y, -6, -5);
        Assert.True(world[boat].Sleeping);

        void world_check()
        {
            float depth = -(world[boat].Position.Y - .3f), expected = .6f * .03f * MathF.Sqrt(2 * 9.81f * depth);
            Assert.InRange(hull.Inflow, .6f * expected, 1.4f * expected);
        }
    }

    [Fact]
    public void WaterInsideWeighsAsMuchAsItsVolume()
    {
        var (world, floats, boat) = Boat([Room]);
        var hull = floats.Hulls[0];
        Assert.Equal(.8f, hull.Pour(0, .8f));
        Run(world, floats, 1500);
        // A box of 3 by 1.5 sinks by the volume of the water over its area.
        float mass = world[boat].Mass, whole = 3 * .8f * 1.5f + 2.4f * .1f * .6f;
        Assert.Equal((mass + .8f) / whole, floats.Submerged(boat), .02f);
        Assert.Equal(-.8f, hull.Pour(0, -5));
        Run(world, floats, 1500);
        Assert.Equal(mass / whole, floats.Submerged(boat), .02f);
    }

    [Fact]
    public void ABulkheadKeepsTheOtherHalfDryAndTheBowGoesDown()
    {
        ConvexHull Half(float x) => ConvexHull.FromPoints([.. ConvexHull.Box(new(.68f, .35f, .6f)).Points.ToArray().Select(p => p + new Vector3(x, 0, 0))]);
        var (world, floats, boat) = Boat([Half(-.7f), Half(.7f)], new HullOpening(new(1.4f, -.3f, 0), .02f, 1));
        var hull = floats.Hulls[0];
        Run(world, floats, 60 * 60);
        Assert.Equal(0, hull.VolumeIn(0));
        Assert.InRange(hull.VolumeIn(1), .5f, hull.Space(1).Volume);
        Assert.True(world[boat].Position.Y > -1.5f, $"{world[boat].Position.Y} {hull.VolumeIn(1)}");
        Assert.True(Vector3.Transform(Vector3.UnitX, world[boat].Orientation).Y < -.1f, $"{world[boat].Position} {world[boat].Orientation} {hull.VolumeIn(1)} {floats.Submerged(boat)}");
        // A door through the bulkhead lets the water pass, and then it sinks.
        hull.Open(new(new(0, -.3f, 0), .1f, 0, 1));
        Run(world, floats, 60 * 120);
        Assert.True(world[boat].Position.Y < -4, $"{world[boat].Position} {hull.VolumeIn(0)} {hull.VolumeIn(1)} {floats.Submerged(boat)}");
    }

    [Fact]
    public void AHullAgroundDrainsWhenTheTideFalls()
    {
        var (world, floats, boat) = Boat([Room], new HullOpening(new(1.4f, -.3f, 0), .06f));
        Run(world, floats, 60 * 60);
        var hull = floats.Hulls[0];
        Assert.Equal(hull.Capacity, hull.Volume, .01f);
        for (int i = 0; i < 600; i++)
        {
            floats.Water.Level -= .0125f;
            Run(world, floats, 1);
        }
        Run(world, floats, 60 * 60);
        // Water below the hole stays.
        Assert.InRange(hull.Volume, 0, .25f * hull.Capacity);
    }

    [Fact]
    public void FloodingAndFallsContinueFromASaveBitForBit()
    {
        (RigidWorld World, Water Lake, Water Pool, Buoyancy Floats, Swimmer Swimmer, Waterfall Fall) Build()
        {
            var (lake, pool, fall) = Weir(ripples: new WaterRipples(64));
            var world = new RigidWorld();
            var floats = new Buoyancy(world, pool);
            int boat = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1.5f, .4f, .75f), density: .3f)], new(0, .1f, -5));
            floats.AddHull(boat, [Room], [new(new(1.4f, -.3f, 0), .01f)]);
            return (world, lake, pool, floats, new Swimmer(new(new(1, -1, -3), new(.25f, .75f, .25f)), pool), fall);
        }
        void Tick((RigidWorld World, Water Lake, Water Pool, Buoyancy Floats, Swimmer Swimmer, Waterfall Fall) s, int tick)
        {
            s.Fall.Gate = tick % 300 < 200 ? 1 : .2f;
            if (tick == 100) s.Floats.Hulls[0].Open(new(new(-1, -.3f, .5f), .02f));
            s.Lake.Step();
            s.Pool.Step();
            s.Swimmer.Step(new(new(tick % 200 < 100 ? 1 : -1, .5f), tick % 250 < 60 ? -1 : 0));
            s.Floats.Step();
            s.World.Step();
        }
        var original = Build();
        for (int i = 0; i < 350; i++) Tick(original, i);
        var (world, lake, pool, floats, swimmer) = (original.World.Save(), original.Lake.Save(), original.Pool.Save(), original.Floats.Save(), original.Swimmer.Save());
        var copy = Build();
        copy.World.Restore(world);
        copy.Lake.Restore(lake);
        copy.Pool.Restore(pool);
        copy.Floats.Restore(floats);
        copy.Swimmer.Restore(swimmer);
        for (int i = 350; i < 900; i++)
        {
            Tick(original, i);
            Tick(copy, i);
            Assert.Equal((original.World.Digest(), original.Lake.Digest(), original.Pool.Digest(), original.Floats.Digest(), original.Swimmer.Digest()),
                (copy.World.Digest(), copy.Lake.Digest(), copy.Pool.Digest(), copy.Floats.Digest(), copy.Swimmer.Digest()));
        }
        Assert.Throws<InvalidDataException>(() => copy.Pool.Restore(pool.AsSpan(0, pool.Length - 3)));
        Assert.Throws<InvalidDataException>(() => copy.Floats.Restore(floats.AsSpan(0, floats.Length - 3)));
        Assert.Throws<InvalidDataException>(() => copy.Swimmer.Restore(swimmer.AsSpan(0, swimmer.Length - 3)));
    }

    private static readonly PhysicsBox Floor = new(new(0, -5.5f, 0), new(50, .5f, 50));

    private static Swimmer Swim(Water water, Vector3 at) => new(new(at, new(.25f, .75f, .25f)), water);

    [Fact]
    public void ASwimmerFallsInFloatsAndMovesAtItsSpeed()
    {
        var swimmer = Swim(new Water(0), new(0, 3, 0));
        var events = new List<SwimEvent>();
        float lowest = 0;
        for (int i = 0; i < 600; i++)
        {
            swimmer.Water.Step();
            var step = swimmer.Step(new(new(i > 300 ? 5 : 0, 0)), [Floor]);
            if (step.Event != SwimEvent.None) events.Add(step.Event);
            lowest = MathF.Min(lowest, swimmer.Motor.Feet.Y);
        }
        Assert.Equal([SwimEvent.Entered, SwimEvent.StartedSwimming, SwimEvent.Dived, SwimEvent.Surfaced], events);
        Assert.InRange(lowest, -3.5f, -1.6f);
        Assert.Equal(-.84f * 1.5f, swimmer.Motor.Feet.Y, .03f);
        Assert.Equal(swimmer.Settings.Speed, swimmer.Motor.Velocity.X, .05f);
        Assert.Equal(SwimMode.Swimming, swimmer.Mode);
        Assert.Equal(swimmer.Settings.Breath, swimmer.Breath);
    }

    [Fact]
    public void ADiverReachesTheGroundRunsOutOfBreathAndComesBackUp()
    {
        var swimmer = Swim(new Water(0), new(0, -1.26f, 0));
        int gasps = 0;
        for (int i = 0; i < 60 * 32; i++)
        {
            swimmer.Water.Step();
            if (swimmer.Step(new(default, -1), [Floor]).Event == SwimEvent.OutOfBreath) gasps++;
        }
        Assert.Equal((-5f, SwimMode.Diving, 0f, 1), (MathF.Round(swimmer.Motor.Feet.Y, 3), swimmer.Mode, swimmer.Breath, gasps));
        int ticks = 0;
        for (; swimmer.Mode == SwimMode.Diving && ticks < 600; ticks++)
        {
            swimmer.Water.Step();
            swimmer.Step(new(default, 1), [Floor]);
        }
        Assert.InRange(ticks, 90, 260);
        for (int i = 0; i < 60 * 8; i++)
        {
            swimmer.Water.Step();
            swimmer.Step(default, [Floor]);
        }
        Assert.Equal(30, swimmer.Breath);
    }

    [Fact]
    public void ASwimmerWalksInAndOutOfTheSea()
    {
        var terrain = new Terrain((x, _) => -.2f * x, 1);
        terrain.Stream(Vector2.Zero, 40);
        var water = new Water(0, new WaterWaves(new(-1, 0), 14, .3f), new WaterBed(new(-64, -64), 128, terrain.Height, 129));
        var swimmer = Swim(water, new(-4, .85f, 0));
        var modes = new List<SwimMode>();
        for (int i = 0; i < 60 * 40; i++)
        {
            water.Step();
            swimmer.Step(new(new(i < 60 * 14 ? 2 : -2, 0)), terrain: terrain);
            Assert.True(swimmer.Motor.Feet.Y >= terrain.Height(swimmer.Motor.Feet.X, swimmer.Motor.Feet.Z) - .01f, $"{i} {swimmer.Mode} {swimmer.Motor.Feet} {swimmer.Motor.Velocity}");
            if (modes.Count == 0 || modes[^1] != swimmer.Mode) modes.Add(swimmer.Mode);
        }
        Assert.Equal((SwimMode.Dry, SwimMode.Dry), (modes[0], swimmer.Mode));
        Assert.Contains(SwimMode.Wading, modes);
        Assert.Contains(SwimMode.Swimming, modes);
        Assert.DoesNotContain(SwimMode.Diving, modes);
        Assert.True(swimmer.Motor.Feet.X < -2);
    }

    [Fact]
    public void ACurrentCarriesASwimmerAndAQuayLetsThemOut()
    {
        var path = new TerrainPath([new(0, 5, 0), new(100, 4, 0)], width: 12, shoulder: 4, depth: 3);
        var river = Swim(new Water(rivers: new River(path, 1.5f)), new(20, 3.2f, 0));
        for (int i = 0; i < 300; i++) river.Step(default);
        Assert.InRange(river.Motor.Velocity.X, 1.3f, 1.6f);

        // The top of the quay is .3 over the water, farther up than a mantle from the feet reaches.
        var swimmer = Swim(new Water(0), new(0, -1.26f, 0));
        PhysicsBox quay = new(new(5, -2.35f, 0), new(3, 2.65f, 3));
        for (int i = 0; i < 400 && !swimmer.Motor.Grounded; i++) swimmer.Step(new(new(1.5f, 0), Grab: true), [Floor, quay]);
        Assert.Equal(.3f, swimmer.Motor.Feet.Y, .001f);
        Assert.Equal(SwimMode.Dry, swimmer.Mode);
    }

    [Fact]
    public void AWaterfallPushesASwimmerUnder()
    {
        var (lake, pool, fall) = Weir(head: .8f);
        var swimmer = Swim(pool, fall.Foot - new Vector3(0, 1.26f, 0));
        float deepest = 0;
        for (int i = 0; i < 400; i++)
        {
            Step(lake, pool);
            swimmer.Step(default, [Floor]);
            deepest = MathF.Min(deepest, swimmer.Motor.Feet.Y - pool.Level);
        }
        Assert.InRange(deepest, -5, -1.6f);
        Assert.True(Vector3.Distance(swimmer.Motor.Feet with { Y = 0 }, fall.Foot with { Y = 0 }) > 1.5f);
    }

    [Fact]
    public void StepsWithoutAllocating()
    {
        var (lake, pool, _) = Weir(ripples: new WaterRipples(64));
        var world = new RigidWorld();
        var floats = new Buoyancy(world, pool);
        int boat = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1.5f, .4f, .75f), density: .3f)], new(0, .1f, -5));
        floats.AddHull(boat, [Room], [new(new(1.4f, -.3f, 0), .001f)]);
        var swimmer = Swim(pool, new(2, -1, -4));
        void Tick()
        {
            Step(lake, pool);
            swimmer.Step(new(new(.5f, 0)));
            floats.Step();
            world.Step();
        }
        for (int i = 0; i < 120; i++) Tick();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 60; i++) Tick();
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 4096);
    }
}
