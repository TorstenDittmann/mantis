using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// PHYS-07. A capsule character in a RigidWorld.
public class CharacterCapsuleTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const float Dt = Physics3D.TickSeconds;

    private static RigidWorld Floor(float friction = .6f)
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(40, .5f, 40))], new(0, -.5f, 0), friction: friction);
        return world;
    }

    private static Quaternion Turn(Vector3 axis, float degrees) => Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), degrees * MathF.PI / 180);

    private static void Run(RigidWorld world, CharacterCapsule walker, int ticks, Vector2 move, Action<TraversalStep>? each = null, bool jump = false, bool grab = false)
    {
        for (int i = 0; i < ticks; i++)
        {
            var step = walker.Move(new(move, jump, grab));
            world.Step();
            each?.Invoke(step);
        }
    }

    [Fact]
    public void ItLandsStandsStillAndWalksAtTheWantedSpeed()
    {
        var world = Floor();
        var walker = new CharacterCapsule(world, new(0, 1, 0));
        Run(world, walker, 60, default);
        Assert.True(walker.Grounded);
        Assert.InRange(walker.Feet.Y, -.001f, .001f);
        var rest = walker.Feet;
        Run(world, walker, 200, default);
        Assert.Equal(rest, walker.Feet);
        Run(world, walker, 30, new(3, 0));
        var from = walker.Feet;
        Run(world, walker, 60, new(3, 0), _ => Assert.True(walker.Grounded));
        Assert.Equal(3, walker.Feet.X - from.X, 3);
        Assert.Equal(from.Y, walker.Feet.Y, 4);
    }

    [Fact]
    public void ALaunchThrowsItOffTheGround()
    {
        var world = Floor();
        var walker = new CharacterCapsule(world, default);
        Run(world, walker, 30, default);
        walker.Launch(new(3, 5, 0));
        Assert.False(walker.Grounded);
        float top = 0;
        Run(world, walker, 40, new(3, 0), _ => top = MathF.Max(top, walker.Feet.Y));
        Assert.InRange(top, 1.15f, 1.3f);
        Assert.Equal(2, walker.Feet.X, 1);
        Run(world, walker, 60, default);
        Assert.True(walker.Grounded);
        Assert.Throws<ArgumentOutOfRangeException>(() => walker.Launch(new(float.NaN, 0, 0)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(57)]
    public void ItSlidesAlongATurnedWall(float degrees)
    {
        var world = Floor();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(.2f, 2, 20))], new(2, 2, 0), Turn(Vector3.UnitY, degrees));
        var walker = new CharacterCapsule(world, default);
        Run(world, walker, 240, new(3, 0), _ => Assert.True(walker.Fits(walker.Feet)));
        // The wall runs along (sin, cos). Its near face is .2 in front of the middle.
        float a = degrees * MathF.PI / 180;
        var normal = new Vector3(-MathF.Cos(a), 0, MathF.Sin(a));
        Assert.InRange(Vector3.Dot(walker.Feet - new Vector3(2, 0, 0), normal), .5f, .52f);
        if (degrees > 0) Assert.InRange(MathF.Abs(walker.Velocity.X), 3 * MathF.Sin(a) * MathF.Sin(a) - .05f, 3 * MathF.Sin(a) * MathF.Sin(a) + .05f);
        else Assert.Equal(0, walker.Velocity.X, 3);
    }

    [Fact]
    public void ItClimbsStairsAndSlopesUpAndDownAndStopsAtSteepOnes()
    {
        var world = Floor();
        for (int i = 0; i < 12; i++)
            world.Add(RigidMotion.Static, [RigidShape.Box(new(1, .1f, 1))], new(2 + i * .28f + .86f, .1f + i * .2f, 0));
        var walker = new CharacterCapsule(world, default);
        float highest = 0;
        Run(world, walker, 110, new(3, 0), _ =>
        {
            Assert.True(walker.Grounded);
            highest = MathF.Max(highest, walker.Feet.Y);
        });
        Assert.Equal(2.4f, highest, 2);
        Run(world, walker, 130, new(-3, 0), _ => Assert.True(walker.Grounded));
        Assert.Equal(0, walker.Feet.Y, 3);

        foreach (var (degrees, climbs) in new[] { (20f, true), (40f, true), (50f, false), (65f, false), (80f, false) })
        {
            world = Floor();
            world.Add(RigidMotion.Static, [RigidShape.Box(new(10, 1, 3))], new(3, 0, 0), Turn(Vector3.UnitZ, degrees));
            walker = new CharacterCapsule(world, new(-6, 0, 0));
            Run(world, walker, 200, new(3, 0), _ => Assert.True(walker.Grounded));
            Assert.Equal(climbs, walker.Feet.Y > 1);
            if (!climbs) Assert.InRange(walker.Feet.Y, -.01f, .01f);
            // Jumping at a steep slope does not climb it either.
            float top = 0;
            if (!climbs)
                for (int i = 0; i < 400; i++)
                {
                    Run(world, walker, 1, new(3, 0), jump: true);
                    top = MathF.Max(top, walker.Feet.Y);
                }
            Assert.InRange(top, 0, 1.35f);
        }
    }

    [Fact]
    public void AStepThatIsTooHighBlocks()
    {
        foreach (float height in new[] { .24f, .27f, .35f, .5f, .6f })
        {
            var world = Floor();
            world.Add(RigidMotion.Static, [RigidShape.Box(new(1, height / 2, 3))], new(2, height / 2, 0), Turn(Vector3.UnitY, 10));
            var walker = new CharacterCapsule(world, default);
            Run(world, walker, 40, new(3, 0));
            if (height < .28f) Assert.Equal(height, walker.Feet.Y, 2);
            else Assert.InRange(walker.Feet.Y, -.01f, .01f);
        }
    }

    [Fact]
    public void SeamsOfAMeshDoNotCatch()
    {
        // The same floor as one box, as a fine mesh, as loose triangles and as many boxes side by side.
        var random = new Random(3);
        var corners = new List<Vector3>();
        var indices = new List<int>();
        for (int z = 0; z <= 24; z++)
            for (int x = 0; x <= 60; x++) corners.Add(new(x * .37f - 2 + (float)random.NextDouble() * .2f, 0, z * .37f - 4 + (float)random.NextDouble() * .2f));
        for (int z = 0; z < 24; z++)
            for (int x = 0; x < 60; x++)
            {
                int a = z * 61 + x, c = a + 61;
                indices.AddRange([a, c, a + 1, a + 1, c, c + 1]);
            }
        var smooth = new RigidWorld();
        smooth.Add(RigidMotion.Static, [RigidShape.Box(new(40, .5f, 40))], new(0, -.5f, 0));
        var mesh = new RigidWorld();
        mesh.Add(RigidMotion.Static, [RigidShape.Triangles(new(corners.ToArray(), indices.ToArray()))], default);
        var loose = new RigidWorld();
        for (int i = 0; i < indices.Count; i += 3)
            loose.Add(RigidMotion.Static, [RigidShape.Triangles(new([corners[indices[i]], corners[indices[i + 1]], corners[indices[i + 2]]], [0, 1, 2]))], default);
        var boxes = new RigidWorld();
        for (int z = 0; z < 9; z++)
            for (int x = 0; x < 24; x++) boxes.Add(RigidMotion.Static, [RigidShape.Box(new(.5f))], new(x - 2, -.5f, z - 4));
        var walkers = new[] { smooth, mesh, loose, boxes }.Select(w => (World: w, Walker: new CharacterCapsule(w, new(0, 0, 0)))).ToArray();
        for (int tick = 0; tick < 300; tick++)
        {
            var move = new Vector2(3.1f, MathF.Sin(tick * .05f) * 1.7f);
            foreach (var (world, walker) in walkers)
            {
                walker.Move(new(move));
                Assert.True(walker.Grounded);
                Assert.True(Vector3.Distance(walkers[0].Walker.Feet, walker.Feet) < 2e-3f, $"{tick} {walker.Feet} {walkers[0].Walker.Feet}");
            }
        }
    }

    private static float Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 from, Vector3 to)
    {
        // Where a segment crosses a triangle, or more than one.
        var n = Vector3.Cross(b - a, c - a);
        float d0 = Vector3.Dot(n, from - a), d1 = Vector3.Dot(n, to - a);
        if (d0 * d1 >= 0) return 2;
        float t = d0 / (d0 - d1);
        var p = Vector3.Lerp(from, to, t);
        return Vector3.Dot(n, Vector3.Cross(b - a, p - a)) >= 0 && Vector3.Dot(n, Vector3.Cross(c - b, p - b)) >= 0 && Vector3.Dot(n, Vector3.Cross(a - c, p - c)) >= 0 ? t : 2;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ItNeitherFallsThroughNorStaysStuckOnTriangleSoups(int seed)
    {
        // Random two-sided triangles in a closed box, with no shared corners.
        for (int round = 0; round < 2; round++)
        {
            var random = new Random(seed * 100 + round);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            var world = new RigidWorld();
            world.Add(RigidMotion.Static, [RigidShape.Box(new(9, .5f, 9), new(0, -.5f, 0)), RigidShape.Box(new(.5f, 9, 9), new(8.5f, 5, 0)), RigidShape.Box(new(.5f, 9, 9), new(-8.5f, 5, 0)),
                RigidShape.Box(new(9, 9, .5f), new(0, 5, 8.5f)), RigidShape.Box(new(9, 9, .5f), new(0, 5, -8.5f))], default);
            var corners = new List<Vector3>();
            for (int i = 0; i < 260; i++)
            {
                var middle = new Vector3(Range(-8, 8), Range(0, 3), Range(-8, 8));
                for (int k = 0; k < 3; k++) corners.Add(middle + new Vector3(Range(-1.6f, 1.6f), Range(-.6f, .6f), Range(-1.6f, 1.6f)));
            }
            var indices = new List<int>();
            for (int i = 0; i < corners.Count; i += 3) indices.AddRange([i, i + 1, i + 2, i, i + 2, i + 1]);
            world.Add(RigidMotion.Static, [RigidShape.Triangles(new(corners.ToArray(), indices.ToArray()))], default);
            for (int run = 0; run < 2; run++)
            {
                var walker = new CharacterCapsule(world, new(Range(-7, 7), 6, Range(-7, 7)));
                var move = Vector2.Zero;
                var low = new Vector3(0, .32f, 0);
                var high = new Vector3(0, 1.5f, 0);
                var visited = new HashSet<(int, int)>();
                int still = 0;
                var mark = walker.Feet;
                for (int tick = 0; tick < 900; tick++)
                {
                    if (tick % 45 == 0) move = default;
                    if (tick % 45 == 0) { float a = Range(0, MathF.Tau); move = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 4; }
                    var before = walker.Feet;
                    walker.Move(new(move, Jump: tick % 7 == 0));
                    var after = walker.Feet;
                    Assert.True(after.Y > -.02f);
                    for (int i = 0; i < corners.Count; i += 3)
                    {
                        // The way of both ends of the core, and the core itself.
                        Assert.True(Triangle(corners[i], corners[i + 1], corners[i + 2], before + low, after + low) > 1);
                        Assert.True(Triangle(corners[i], corners[i + 1], corners[i + 2], before + high, after + high) > 1);
                        Assert.True(Triangle(corners[i], corners[i + 1], corners[i + 2], after + low, after + high) > 1);
                    }
                    if (Vector3.Distance(mark, after) > .5f) (mark, still) = (after, 0);
                    else if (++still == 200)
                    {
                        // A random walk can stay in a pit. The capsule must get out where a way up and over is open.
                        bool open = false, left = false;
                        for (int k = 0; k < 16; k++)
                        {
                            var way = new Vector2(MathF.Cos(k * MathF.Tau / 16), MathF.Sin(k * MathF.Tau / 16));
                            for (float rise = .1f; rise <= 1.1f; rise += .1f)
                            {
                                var shape = RigidShape.Capsule(.6f, .32f);
                                Vector3 from = after + new Vector3(0, .93f, 0), up = from + new Vector3(0, rise, 0), over = up + new Vector3(way.X, 0, way.Y) * .9f;
                                if (!world.CastShape(shape, from, up, out _) && !world.CastShape(shape, up, over, out _)) { open = true; output.WriteLine($"way {k} rise {rise}"); }
                            }
                            var other = new CharacterCapsule(world, after);
                            for (int i = 0; i < 120 && !left; i++)
                            {
                                other.Move(new(way * 4, Jump: true));
                                left = Vector3.Distance(after, other.Feet) > .7f;
                            }
                        }
                        output.WriteLine($"{seed} {round} {run} {after} open {open} left {left}");
                        Assert.True(left || !open, $"{seed} {round} {run} stuck at {after}");
                        break;
                    }
                }
            }
        }
    }

    [Fact]
    public void ItRidesLiftsAndTurntables()
    {
        var world = new RigidWorld();
        int lift = world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(2, .2f, 2))], new(0, -.2f, 0));
        var rider = new CharacterCapsule(world, new(1, 0, 0));
        Run(world, rider, 5, default);
        float turned = 0;
        for (int tick = 0; tick < 240; tick++)
        {
            world.SetVelocity(lift, new(2, tick < 120 ? 3 : -3, 0), new(0, 1.5f, 0));
            Run(world, rider, 1, default, _ => Assert.True(rider.Grounded));
            turned += rider.Turned;
        }
        // The rider moves with the world up to its last step.
        world.SetVelocity(lift, default);
        Run(world, rider, 1, default);
        var local = Vector3.Transform(rider.Feet - world[lift].Position, Quaternion.Conjugate(world[lift].Orientation));
        Assert.True(Vector3.Distance(local, new(1, .2f, 0)) < .02f, $"{local}");
        Assert.InRange(turned, 1.5f * 4 - .05f, 1.5f * 4 + .05f);
        // A jump keeps the motion of the lift.
        world.SetVelocity(lift, new(2, 0, 0));
        Run(world, rider, 3, default);
        Run(world, rider, 1, default, jump: true);
        Assert.InRange(rider.Velocity.X, 1.99f, 2.01f);
        Assert.False(rider.Grounded);
    }

    [Fact]
    public void ItRidesATumblingBody()
    {
        // A slab tips over an edge and slides down while the character stands on it.
        var world = Floor();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(.5f, 1.5f, 2))], new(0, 1.5f, 0));
        int slab = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(2, .15f, 1), density: .3f)], new(.4f, 3.15f, 0));
        var rider = new CharacterCapsule(world, new(1.2f, 3.31f, 0));
        int rode = 0;
        float largest = 0;
        for (int tick = 0; tick < 400; tick++)
        {
            Run(world, rider, 1, default);
            if (rider.Ground == slab) rode++;
            if (rider.Ground == slab) largest = MathF.Max(largest, 1 - Vector3.Transform(Vector3.UnitY, world[slab].Orientation).Y);
            Assert.True(rider.Feet.Y > -.02f);
            Assert.True(rider.Squeezed < .1f);
        }
        output.WriteLine($"rode {rode} tilt {largest} at {rider.Feet}, slab {world[slab]}");
        Assert.True(rode > 20 && largest > .02f);
        Assert.True(rider.Grounded);
        Assert.True(rider.Fits(rider.Feet));
    }

    [Fact]
    public void ItsWeightTipsAPlank()
    {
        var world = Floor();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(.1f, .5f, 1))], new(0, .5f, 0));
        int plank = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(2, .05f, .5f))], new(0, 1.05f, 0));
        for (int i = 0; i < 60; i++) world.Step();
        Assert.True(MathF.Abs(world[plank].Orientation.Z) < .01f);
        var walker = new CharacterCapsule(world, new(0, 1.11f, 0));
        Run(world, walker, 120, new(.6f, 0));
        Assert.True(world[plank].Orientation.Z < -.05f, $"{world[plank]}");
    }

    [Fact]
    public void ItPushesLightBodiesAndStopsAtHeavyOnes()
    {
        float Pushed(float density, float size, float expected)
        {
            var world = Floor();
            int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(size), density: density)], new(2, size, 0), friction: .5f);
            var walker = new CharacterCapsule(world, default);
            Run(world, walker, 240, new(2, 0), _ => Assert.True(walker.Grounded && walker.Fits(walker.Feet)));
            output.WriteLine($"{density} {size}: {world[crate].Position} walker {walker.Feet}");
            return world[crate].Position.X - 2;
        }
        Assert.True(Pushed(1, .3f, 5) > 3);
        Assert.True(Pushed(1, .4f, 5) > 1);
        Assert.InRange(Pushed(4, .5f, 0), -.01f, .01f);
    }

    [Fact]
    public void AHeavyBallKnocksItAwayAndALightOneBouncesOff()
    {
        var world = Floor();
        var walker = new CharacterCapsule(world, default);
        Run(world, walker, 10, default);
        int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f, density: 1)], new(-2, 1, 0));
        world.SetVelocity(ball, new(8, 1, 0));
        Run(world, walker, 40, default);
        Assert.True(world[ball].Position.X < 0);
        float near = walker.Feet.X;
        Assert.InRange(near, 0, .3f);
        int boulder = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.7f, density: 5)], new(-3, .71f, 0));
        world.SetVelocity(boulder, new(7, 0, 0), new(0, 0, -10));
        Run(world, walker, 60, default);
        output.WriteLine($"{walker.Feet} {world[boulder]}");
        Assert.True(walker.Feet.X > 1.5f);
        Assert.True(Vector3.Distance(world[boulder].Position, walker.Center) > .7f);
    }

    [Fact]
    public void SmallThingsAreKickedAsideAndAClosingPressIsReported()
    {
        var world = Floor();
        var random = new Random(5);
        for (int i = 0; i < 40; i++) world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.07f))], new(1 + i % 8 * .3f, .07f, (i / 8 - 2) * .3f));
        var walker = new CharacterCapsule(world, default);
        Run(world, walker, 120, new(3, 0), _ => Assert.True(walker.Grounded && MathF.Abs(walker.Feet.Y) < .01f));
        Assert.True(walker.Feet.X > 5.5f);

        int press = world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(1, .2f, 1))], walker.Feet + new Vector3(0, 2.5f, 0));
        world.SetVelocity(press, new(0, -1, 0));
        float most = 0;
        Run(world, walker, 50, default, _ => most = MathF.Max(most, walker.Squeezed));
        Assert.True(most > .1f);
        Assert.True(walker.Feet.Y > -.05f, $"{walker.Feet}");
    }

    [Fact]
    public void ItCrossesTerrain()
    {
        var terrain = new Terrain((x, z) => MathF.Sin(x * .7f) * .5f + MathF.Cos(z * .9f) * .4f, .5f);
        terrain.Stream(default, 20);
        var world = new RigidWorld();
        int ground = world.AddTerrain(terrain);
        var walker = new CharacterCapsule(world, new(0, 2, 0));
        Run(world, walker, 60, default);
        var from = walker.Feet;
        Run(world, walker, 300, new(2, 1.5f), _ =>
        {
            Assert.True(walker.Grounded);
            Assert.Equal(ground, walker.Ground);
            terrain.FindSurface(walker.Feet.X, walker.Feet.Z, out float height, out var _);
            Assert.InRange(walker.Feet.Y - height, -.002f, .15f);
        });
        Assert.InRange(walker.Feet.X - from.X, 9.5f, 10.1f);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(35, 0)]
    [InlineData(-20, 12)]
    public void ItPullsItselfUpOnTurnedAndMovingLedges(float yaw, float tilt)
    {
        foreach (float height in new[] { .8f, 1.7f })
        {
            var world = Floor();
            var turn = Turn(Vector3.UnitY, yaw) * Turn(Vector3.UnitZ, tilt);
            int block = world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(1, height, 2))], new(2, 0, 0), turn);
            var walker = new CharacterCapsule(world, default);
            Run(world, walker, 45, new(2, 0));
            world.SetVelocity(block, new(.5f, .3f, .2f), new(0, .4f, 0));
            var events = new List<TraversalEvent>();
            for (int i = 0; i < 200 && !events.Contains(TraversalEvent.Mantled); i++)
                Run(world, walker, 1, new(2, 0), s =>
                {
                    if (s.Event != TraversalEvent.None) events.Add(s.Event);
                    if (s.Hands.Holding) Assert.True(Vector3.Distance((s.Hands.Left + s.Hands.Right) / 2, walker.Feet + new Vector3(0, 1.3f, 0)) < 1.1f);
                }, jump: height > 1 && i % 30 == 0, grab: true);
            output.WriteLine($"{height} {string.Join(' ', events)} {walker.Feet}");
            Assert.Contains(TraversalEvent.Mantled, events);
            Assert.DoesNotContain(TraversalEvent.Interrupted, events);
            Assert.Equal(block, walker.Ground);
            Run(world, walker, 30, default, _ => Assert.True(walker.Grounded));
            Assert.Equal(block, walker.Ground);
        }
    }

    [Fact]
    public void ABodyMakesItVisibleToRaysAndTriggers()
    {
        var world = Floor();
        world.SetLayersMeet(3, 0, false);
        int self = world.Add(RigidMotion.Kinematic, [RigidShape.Capsule(.6f, .3f)], default, layer: 3);
        int gate = world.AddTrigger([RigidShape.Box(new(.1f, 1, 1))], new(2, 1, 0), layer: 5);
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.25f))], new(4, .25f, 0));
        var walker = new CharacterCapsule(world, default) { Body = self };
        var other = new CharacterCapsule(world, new(8, 0, 0));
        bool entered = false, left = false;
        for (int i = 0; i < 200; i++)
        {
            other.Move(new(new(-1, 0)));
            Run(world, walker, 1, new(3, 0));
            foreach (var e in world.TriggerEvents)
                if (e.Trigger == gate && e.Body == self) (entered, left) = (entered | e.Entered, left | !e.Entered);
            Assert.True(MathF.Abs(other.Feet.X - walker.Feet.X) > .59f);
        }
        Assert.True(entered && left);
        Assert.True(world.CastRay(walker.Center + new Vector3(0, 0, 5), walker.Center, out var hit));
        Assert.Equal(self, hit.Body);
        Assert.True(world[crate].Position.X > 4.2f);
    }

    [Fact]
    public void ASaveContinuesBitForBit()
    {
        // A pile that falls apart under two characters who walk, jump and climb on it.
        static (RigidWorld World, CharacterCapsule[] Walkers) Build()
        {
            var world = Floor();
            var random = new Random(11);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            for (int i = 0; i < 40; i++)
                world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(Range(.3f, 1), Range(.1f, .5f), Range(.3f, 1)))], new(Range(-3, 3), .6f + i * .25f, Range(-3, 3)),
                    Quaternion.Normalize(new(Range(-1, 1), Range(-1, 1), Range(-1, 1), Range(-1, 1))));
            return (world, [new(world, new(-6, 0, 0)), new(world, new(0, 12, 1))]);
        }
        static void Tick(RigidWorld world, CharacterCapsule[] walkers, int tick)
        {
            for (int i = 0; i < walkers.Length; i++)
            {
                var to = new Vector2(MathF.Sin(tick / 90 * 2.4f + i), MathF.Cos(tick / 90 * 2.4f + i)) * 5 - new Vector2(walkers[i].Feet.X, walkers[i].Feet.Z);
                walkers[i].Move(new(to * 2 / MathF.Max(1, to.Length()), Jump: tick % 50 == i, Grab: tick % 200 > 60, Drop: tick % 200 == 0));
            }
            world.Step();
        }
        var (world, walkers) = Build();
        var (again, others) = Build();
        var modes = new HashSet<TraversalMode>();
        int rode = 0, checks = 0;
        for (int tick = 0; tick < 1200; tick++)
        {
            Tick(world, walkers, tick);
            Tick(again, others, tick);
            Assert.Equal(world.Digest(), again.Digest());
            for (int i = 0; i < 2; i++)
            {
                Assert.Equal(walkers[i].Digest(), others[i].Digest());
                modes.Add(walkers[i].Mode);
                if (walkers[i].Ground > 0) rode++;
                Assert.True(walkers[i].Feet.Y > -.1f, $"{tick} {i} {walkers[i].Feet} {walkers[i].Squeezed}");
            }
            bool holds = walkers.Any(w => w.Mode != TraversalMode.Walking);
            if (tick % 97 != 0 && !(holds && checks < 4)) continue;
            if (holds) checks++;
            var (restored, copies) = Build();
            restored.Restore(world.Save());
            for (int i = 0; i < 2; i++) copies[i].Restore(walkers[i].Save());
            (again, others) = (restored, copies);
        }
        output.WriteLine($"rode {rode} modes {string.Join(' ', modes)}");
        Assert.True(rode > 300);
        Assert.Contains(TraversalMode.Mantling, modes);
        var save = walkers[0].Save();
        ulong before = others[1].Digest();
        Assert.Throws<InvalidDataException>(() => others[1].Restore(save.AsSpan(0, save.Length - 3)));
        save[4] = 9;
        Assert.Throws<InvalidDataException>(() => others[1].Restore(save));
        Assert.Equal(before, others[1].Digest());
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(5, false)]
    [InlineData(1, true)]
    [InlineData(3, true)]
    public void RoutesOverAnyGeometryCanBeWalked(int seed, bool crowded)
    {
        var random = new Random(seed);
        float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var world = Floor();
        for (int i = 0; i < 45; i++)
            world.Add(RigidMotion.Static, [RigidShape.Box(new(Range(.3f, 2), Range(.1f, .7f), Range(.3f, 2)))], new(Range(-11, 11), Range(0, .5f), Range(-11, 11)),
                Turn(new(Range(-.3f, .3f), 1, Range(-.3f, .3f)), Range(0, 360)) * Turn(Vector3.UnitX, Range(-25, 25)));
        // A bumpy hill as a mesh and a flight of turned stairs.
        var corners = new List<Vector3>();
        var indices = new List<int>();
        for (int z = 0; z <= 14; z++)
            for (int x = 0; x <= 14; x++) corners.Add(new(x * .5f - 3.5f, (x is 0 or 14 || z is 0 or 14 ? -.3f : 1.1f * MathF.Exp(-.15f * ((x - 7) * (x - 7) + (z - 7) * (z - 7)) * .25f) + Range(0, .12f)) - .05f, z * .5f - 3.5f));
        for (int z = 0; z < 14; z++)
            for (int x = 0; x < 14; x++) indices.AddRange([z * 15 + x, z * 15 + x + 15, z * 15 + x + 1, z * 15 + x + 1, z * 15 + x + 15, z * 15 + x + 16]);
        world.Add(RigidMotion.Static, [RigidShape.Triangles(new(corners.ToArray(), indices.ToArray()))], default);
        var turn = Turn(Vector3.UnitY, 25);
        for (int i = 0; i < 9; i++) world.Add(RigidMotion.Static, [RigidShape.Box(new(.8f, .1f * (i + 1), .15f))], new Vector3(-8, .1f * (i + 1), -8) + Vector3.Transform(new(0, 0, i * .3f), turn), turn);
        var mesh = new NavMesh(world, CapsuleSettings.Default, PhysicsBox.FromBounds(new(-12, -1, -12), new(12, 4, 12)));
        var settings = CapsuleSettings.Default with { Climb = ClimbSettings.Default with { Acceleration = 60 } };
        int complete = 0, arrived = 0;
        for (int route = 0; route < 60; route++)
        {
            if (!mesh.Nearest(new(Range(-11, 11), Range(0, 2), Range(-11, 11)), 2, out var from) || !mesh.Nearest(new(Range(-11, 11), Range(0, 2), Range(-11, 11)), 2, out var to)) continue;
            if (mesh.FindPath(from, to) is not { Complete: true } path) continue;
            complete++;
            var walker = new CharacterCapsule(world, from + new Vector3(0, .02f, 0), settings);
            // Either straight from corner to corner without a new plan, or as an agent of a crowd.
            var crowd = new NavCrowd(mesh);
            crowd.Add(from, 2.5f);
            crowd.SetGoal(0, to);
            int next = 1;
            bool there = false;
            for (int i = 0; i < 120 + path.Length / 2.5f * 90 && !there; i++)
            {
                if (crowded)
                {
                    crowd.Place(0, walker.Feet);
                    crowd.Step();
                    walker.Move(new(new(crowd[0].Velocity.X, crowd[0].Velocity.Z)));
                }
                else
                {
                    var left = new Vector2(path.Points[next].X - walker.Feet.X, path.Points[next].Z - walker.Feet.Z);
                    if (left.Length() < .05f && next + 1 < path.Points.Count) next++;
                    walker.Move(new(left * MathF.Min(2.5f / left.Length(), 60)));
                }
                there = Vector3.Distance(walker.Feet, to) < .3f;
            }
            if (there) arrived++;
            else output.WriteLine($"route {route} from {from} to {to} stopped at {walker.Feet} {walker.Grounded}");
        }
        output.WriteLine($"{arrived} of {complete}, {mesh.Surfaces.Count} surfaces, highest {mesh.Surfaces.Max(s => s.Height)}");
        Assert.True(complete > 20);
        Assert.Equal(complete, arrived);
    }

    [Fact]
    public void AMeshOverAWorldFollowsItsChanges()
    {
        var world = Floor();
        int wall = world.Add(RigidMotion.Static, [RigidShape.Box(new(.2f, 1.5f, 5))], new(0, 1.5f, 0), Turn(Vector3.UnitY, 20));
        var body = CapsuleSettings.Default;
        var mesh = new NavMesh(world, body, PhysicsBox.FromBounds(new(-7, -1, -4), new(7, 3, 4)));
        Vector3 from = new(-4, 0, 0), to = new(4, 0, 0);
        var around = mesh.FindPath(from, to)!;
        Assert.True(around.Complete && around.Length > 11);
        // A save of a crowd recognizes the mesh by this.
        ulong content = mesh.Content;
        int version = mesh.Version;
        world.SetEnabled(wall, false);
        mesh.Update(new(new(0, 1.5f, 0), new(3, 2, 5)));
        Assert.NotEqual(version, mesh.Version);
        Assert.NotEqual(content, mesh.Content);
        Assert.Equal(8, mesh.FindPath(from, to)!.Length, 3);
        int cart = mesh.AddObstacle(new(new(0, .5f, 0), new(1, .5f, 1)));
        Assert.True(mesh.FindPath(from, to)!.Length > 8.2f);
        mesh.RemoveObstacle(cart);
        Assert.Equal(8, mesh.FindPath(from, to)!.Length, 3);
        Assert.Throws<InvalidOperationException>(() => mesh.Update(default, []));
        Assert.Throws<InvalidOperationException>(() => mesh.AddLink(new(NavLinkKind.Jump, from, to)));
    }
}
