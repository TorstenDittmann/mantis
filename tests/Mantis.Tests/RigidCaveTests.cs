using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// Rigid bodies and characters on sculpted ground: support, seams, caves, digging, streaming, saves and fast impacts.
public class RigidCaveTests
{
    private static readonly RigidShape[] Unit = [RigidShape.Box(new(.5f))];
    // A closed cave of 28 by 9 by 28 units with a bumpy floor and pillars, deep in rock.
    private static readonly Sculpture Cave = Sculpture.Everything.Carve(
        Sculpture.Box(new(28, 9, 28), 2).Carve(Sculpture.Union(0, Sculpture.Cylinder(1, 9).Move(new(5, 0, 4)), Sculpture.Cylinder(1.4f, 9).Move(new(-6, 0, -3))), 1.5f).Rough(.7f, 4, 3, 8));

    private static (RigidWorld World, SculptedGround Ground, int Body) Land(Sculpture shape, float cell = .5f, float friction = .6f)
    {
        var ground = new SculptedGround(shape, cell);
        var world = new RigidWorld();
        return (world, ground, world.AddGround(ground, friction));
    }

    private static int Drop(RigidWorld world, RigidShape shape, Vector3 at, Quaternion? turn = null, float friction = .6f) => world.Add(RigidMotion.Dynamic, [shape], at, turn, friction: friction);

    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(.25f, .3f)]
    [InlineData(.5f, .7f)]
    public void AFlatFloorHoldsLikeABox(float cell, float yaw)
    {
        var (world, _, ground) = Land(Sculpture.Below(3), cell);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        int box = Drop(world, Unit[0], new(.3f, 4, .2f), turn), ball = Drop(world, RigidShape.Sphere(.5f), new(5.2f, 4, .1f));
        int[] stack = [.. Enumerable.Range(0, 6).Select(i => Drop(world, Unit[0], new(-5.1f, 3.5f + i, .4f), turn))];
        Run(world, 200);
        Assert.InRange(world[box].Position.Y, 3.49f, 3.505f);
        Assert.InRange(world[ball].Position.Y, 3.49f, 3.505f);
        Assert.InRange(world[stack[5]].Position.Y, 8.47f, 8.51f);
        Assert.All(stack.Append(box).Append(ball), id => Assert.True(world[id].Sleeping));
        Assert.True(Vector3.Distance(world[box].Position with { Y = 0 }, new(.3f, 0, .2f)) < .01f);
        Assert.Contains(Enumerable.Range(0, world.ContactCount).Select(world.Contact), c => c.BodyA == ground && c.BodyB == box && c.Normal.Y > .999f);
    }

    // The box crosses chunk borders as well as triangles, and stops where friction says.
    [Theory]
    [InlineData(1, 0)]
    [InlineData(.25f, .2f)]
    [InlineData(.5f, .785f)]
    public void SeamsDoNotTripASlidingBox(float cell, float yaw)
    {
        var (world, _, _) = Land(Sculpture.Below(0), cell);
        int box = Drop(world, RigidShape.Box(new(.5f, .25f, .5f)), new(-12, .25f, .13f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
        world.SetVelocity(box, new(12, 0, 0));
        float high = 0, tilt = 0;
        for (int i = 0; i < 240; i++)
        {
            world.Step();
            high = MathF.Max(high, world[box].Position.Y);
            tilt = MathF.Max(tilt, 1 - Vector3.Transform(Vector3.UnitY, world[box].Orientation).Y);
        }
        float expected = 12 * 12 / (2 * .6f * 9.81f);
        Assert.InRange(world[box].Position.X + 12, expected * .97f, expected * 1.03f);
        Assert.InRange(high, .2f, .256f);
        Assert.InRange(tilt, 0, 1e-4f);
    }

    [Fact]
    public void ARollingBallKeepsItsSpeedAcrossSeams()
    {
        var world = new RigidWorld { RollingResistance = 0, AngularDamping = 0 };
        world.AddGround(new(Sculpture.Below(0), .5f));
        int ball = Drop(world, RigidShape.Sphere(.3f), new(0, .3f, .2f));
        world.SetVelocity(ball, new(10, 0, 3), new(3 / .3f, 0, -10 / .3f));
        for (int i = 0; i < 120; i++)
        {
            world.Step();
            Assert.InRange(world[ball].Position.Y, .29f, .306f);
        }
        Assert.InRange(world[ball].Position.X, 19.8f, 20.05f);
        Assert.InRange(world[ball].Position.Z, 6.1f, 6.3f);
    }

    [Fact]
    public void AMixedPileComesToRestInsideACave()
    {
        var (world, ground, _) = Land(Cave);
        var random = new Random(5);
        float Next(float low, float high) => low + (high - low) * random.NextSingle();
        var rock = new Vector3[12];
        for (int i = 0; i < rock.Length; i++) rock[i] = new(Next(-.6f, .6f), Next(-.4f, .4f), Next(-.5f, .5f));
        RigidShape[] kinds = [RigidShape.Box(new(.4f)), RigidShape.Sphere(.35f), RigidShape.Convex(ConvexHull.FromPoints(rock)), RigidShape.Box(new(1.2f, .1f, .3f))];
        var bodies = new List<int>();
        for (int i = 0; i < 64; i++)
        {
            Vector3 at = new(i % 8 * 2.6f - 9.1f, i % 3 - 1, i / 8 * 2.6f - 9.1f);
            if (ground.Distance(at) < 1.5f) continue;
            bodies.Add(Drop(world, kinds[i % kinds.Length], at, Quaternion.Normalize(new(Next(-1, 1), Next(-1, 1), Next(-1, 1), Next(-1, 1))), .8f));
        }
        Assert.True(bodies.Count > 40);
        float deepest = 0;
        for (int i = 0; i < 1800; i++)
        {
            world.Step();
            deepest = MathF.Max(deepest, world.Stats.MaxPenetration);
            foreach (int id in bodies) Assert.True(ground.Distance(world[id].CenterOfMass) > 0, $"{id} sank at {i}");
        }
        int awake = bodies.Count(id => !world[id].Sleeping);
        Assert.True(awake <= 2 && world.Stats.MaxPenetration < .03f && deepest < .25f, $"awake {awake}, resting depth {world.Stats.MaxPenetration}, deepest {deepest}");
    }

    // In every direction at once: floor, walls, ceiling and pillars.
    [Fact]
    public void FastBodiesStayInsideACave()
    {
        var (world, ground, _) = Land(Cave);
        world.Gravity = Vector3.Zero;
        var bodies = new List<int>();
        RigidShape[] shapes = [RigidShape.Sphere(.05f), RigidShape.Box(new(.05f)), RigidShape.Box(new(.4f, .02f, .05f))];
        for (int i = 0; i < 60; i++)
        {
            var way = Vector3.Normalize(new(MathF.Cos(i), MathF.Sin(i * 2.3f), MathF.Sin(i)));
            int id = Drop(world, shapes[i % 3], new(i % 5 * .8f - 1.6f, i / 5 % 4 * .8f - 1.2f, i / 20 * .8f - .8f));
            world.SetVelocity(id, way * (i % 5) switch { 0 => 60, 1 => 150, 2 => 400, 3 => 900, _ => 1800 }, i % 3 == 2 ? new(0, 80, 40) : default);
            bodies.Add(id);
        }
        for (int i = 0; i < 90; i++)
        {
            world.Step();
            foreach (int id in bodies) Assert.True(ground.Distance(world[id].CenterOfMass) > -.03f, $"{id} went through at {i}: {ground.Distance(world[id].CenterOfMass)}");
        }
    }

    [Fact]
    public void DiggingDropsAndFillingLiftsWhatRestsThere()
    {
        var (world, ground, _) = Land(Sculpture.Below(0));
        int near = Drop(world, Unit[0], new(0, .5f, 0)), far = Drop(world, Unit[0], new(15, .5f, 0));
        Run(world, 120);
        Assert.True(world[near].Sleeping && world[far].Sleeping);
        ground.Dig(Sculpture.Box(new(4, 6, 4)));
        world.Step();
        Assert.False(world[near].Sleeping);
        Assert.True(world[far].Sleeping);
        Run(world, 200);
        Assert.InRange(world[near].Position.Y, -2.505f, -2.48f);
        Assert.True(world[near].Sleeping);
        ground.Fill(Sculpture.Box(new(6, 6, 6)));
        Run(world, 400);
        // Pushed out of the ground on some side, and at rest on it.
        Assert.InRange(world[near].Position.Y, .45f, 3.6f);
        Assert.True(ground.Distance(world[near].Position) > .3f);
        Assert.True(world[near].Sleeping && world[far].Sleeping);
    }

    [Fact]
    public void AnUndercutLedgeStillHoldsAndFallsAwayWhenDug()
    {
        // A thin shelf over a hole.
        var (world, ground, _) = Land(Sculpture.Below(0).Carve(Sculpture.Box(new(8, 4, 8)).Move(new(0, -3, 0))));
        int box = Drop(world, Unit[0], new(0, .5f, 0));
        Run(world, 120);
        Assert.InRange(world[box].Position.Y, .47f, .505f);
        ground.Dig(Sculpture.Cylinder(1.2f, 3).Move(new(0, -.5f, 0)));
        Run(world, 200);
        Assert.InRange(world[box].Position.Y, -4.53f, -4.48f);
    }

    // The ground is a function and its edits, so the set of resident chunks must not show in any bit.
    [Fact]
    public void StreamingNeverChangesASimulation()
    {
        ulong Digest(int mode)
        {
            var (world, ground, _) = Land(Cave);
            if (mode != 1) ground.Stream(default, 20);
            for (int i = 0; i < 12; i++) Drop(world, i % 3 == 0 ? RigidShape.Sphere(.4f) : Unit[0], new(i % 4 * 2.7f - 4, 0, i / 4 * 2.9f - 1));
            for (int i = 0; i < 400; i++)
            {
                if (mode == 2 && i % 50 == 0) ground.Stream(new(i % 100 == 0 ? 0 : 500, 0, 0), 20);
                if (i == 200) ground.Dig(Sculpture.Sphere(2.5f).Rough(.5f, 1).Move(new(1, -4, 1)), .4f);
                world.Step();
            }
            return world.Digest();
        }
        ulong expected = Digest(0);
        Assert.Equal(expected, Digest(1));
        Assert.Equal(expected, Digest(2));
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(330, false)]
    [InlineData(400, true)] // Dug, and nothing has stepped since.
    public void ASaveContinuesBitForBit(int at, bool groundFirst)
    {
        static (RigidWorld, SculptedGround) Build(float cell = .5f)
        {
            var (world, ground, _) = Land(Cave, cell);
            for (int i = 0; i < 12; i++) Drop(world, i % 3 == 0 ? RigidShape.Sphere(.4f) : Unit[0], new(i % 4 * 2.7f - 4, 0, i / 4 * 2.9f - 1));
            return (world, ground);
        }
        static void Dig(SculptedGround ground, int tick)
        {
            if (tick == 60) ground.Dig(Sculpture.Sphere(2).Move(new(-4, -4, -1)));
            if (tick == 400) ground.Dig(Sculpture.Sphere(2.5f).Move(new(1, -4, 1)), .3f);
        }
        var (world, ground) = Build();
        for (int i = 0; i < at; i++)
        {
            Dig(ground, i);
            world.Step();
        }
        Dig(ground, at);
        byte[] save = world.Save(), edits = ground.CaptureEdits();
        var (again, land) = Build();
        if (groundFirst) land.RestoreEdits(edits);
        again.Restore(save);
        if (!groundFirst) land.RestoreEdits(edits);
        Assert.Equal(save, again.Save());
        for (int i = at; i < 550; i++)
        {
            if (i > at)
            {
                Dig(ground, i);
                Dig(land, i);
            }
            world.Step();
            again.Step();
            Assert.Equal(world.Digest(), again.Digest());
        }
        // Rewind the running world as well.
        land.RestoreEdits(edits);
        again.Restore(save);
        Assert.Equal(save, again.Save());
        Assert.Throws<InvalidDataException>(() => Build(.25f).Item1.Restore(save));
    }

    [Fact]
    public void GroundIsAStaticBody()
    {
        var (world, ground, body) = Land(Sculpture.Below(0));
        Assert.Equal(RigidMotion.Static, world[body].Motion);
        Assert.Throws<InvalidOperationException>(() => world.SetMotion(body, RigidMotion.Dynamic));
        Assert.Throws<InvalidOperationException>(() => world.SetPose(body, Vector3.UnitY, Quaternion.Identity));
        int box = Drop(world, Unit[0], new(0, .5f, 0)), ghost = Drop(world, Unit[0], new(5, .5f, 0));
        world.Ignore(body, ghost);
        Run(world, 120);
        Assert.InRange(world[box].Position.Y, .49f, .505f);
        Assert.True(world[ghost].Position.Y < -10);
        world.SetEnabled(body, false);
        Run(world, 30);
        Assert.True(world[box].Position.Y < 0);
        world.SetPose(box, new(0, .5f, 0), Quaternion.Identity);
        world.SetVelocity(box, default);
        world.SetEnabled(body, true);
        Run(world, 120);
        Assert.True(world[box].Sleeping);
        world.Remove(body);
        Run(world, 30);
        Assert.True(world[box].Position.Y < 0);
        // The slot can become the other kind of ground and back.
        Assert.Equal(body, world.AddTerrain(new((_, _) => 0, 1)));
        world.SetPose(box, new(0, 2, 0), Quaternion.Identity);
        world.SetVelocity(box, default);
        Run(world, 120);
        Assert.InRange(world[box].Position.Y, .49f, .505f);
        world.Remove(body);
        Assert.Equal(body, world.AddGround(ground));
        // A position far outside the extent has no ground, and none that overflows.
        world.SetPose(box, new(3e9f, 5, -3e9f), Quaternion.Identity);
        Run(world, 60);
        Assert.True(world[box].Position.Y < 1);
    }

    [Fact]
    public void CastsAndOverlapsMeetTheSurface()
    {
        var (world, ground, body) = Land(Cave);
        var random = new Random(9);
        for (int i = 0; i < 200; i++)
        {
            var way = Vector3.Normalize(new(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f));
            Assert.True(world.CastRay(default, way * 40, out var hit));
            Assert.True(world.TestRay(default, way * 40));
            Assert.Equal(body, hit.Body);
            Assert.InRange(ground.Distance(hit.Point), -.12f, .12f);
            Assert.True(world.CastShape(RigidShape.Sphere(.4f), default, way * 40, out var ball));
            Assert.True(world.TestShape(RigidShape.Sphere(.4f), default, way * 40));
            Assert.True(ball.Fraction < hit.Fraction);
            var center = way * 40 * ball.Fraction;
            Assert.False(world.Overlaps(RigidShape.Sphere(.38f), center));
            Assert.True(world.Overlaps(RigidShape.Sphere(.42f), center));
        }
        // Inside the rock.
        Assert.True(world.Overlaps(RigidShape.Sphere(.1f), new(0, 12, 0)));
        Assert.False(world.Overlaps(RigidShape.Sphere(1), default));
    }

    [Fact]
    public void ACharacterWalksThroughATunnelAndDigsOn()
    {
        // A tunnel of radius 1.5 that rises, and ends at x = 10.
        var (world, ground, _) = Land(Sculpture.Everything.Carve(Sculpture.Capsule(new(-6, 0, 0), new(10, 3, 0), 1.5f).Rough(.15f, 2)), .25f);
        var walker = new CharacterCapsule(world, new(-6, -1.2f, 0));
        void Walk(int ticks, float speed)
        {
            for (int i = 0; i < ticks; i++)
            {
                walker.Move(new(new Vector2(speed, 0), false, false));
                world.Step();
                Assert.True(ground.Distance(walker.Feet + new Vector3(0, .3f, 0)) > .2f, $"in the ground at {i}: {walker.Feet}");
                Assert.True(ground.Distance(walker.Feet + new Vector3(0, 1.5f, 0)) > .2f, $"in the ceiling at {i}: {walker.Feet}");
            }
        }
        Walk(60, 0);
        Assert.True(walker.Grounded);
        Walk(420, 3);
        Assert.InRange(walker.Feet.X, 9.5f, 11.5f);
        float end = walker.Feet.X;
        ground.Dig(Sculpture.Capsule(new(10, 3, 0), new(18, 3, 0), 1.5f));
        Walk(180, 3);
        Assert.InRange(walker.Feet.X, end + 5, end + 9.5f);
        Assert.True(walker.Grounded);
    }

    [Fact]
    public void ANavMeshFindsTheWayThroughADugTunnel()
    {
        // Two rooms with rock between them.
        var room = Sculpture.Box(new(6, 3, 6));
        var (world, ground, _) = Land(Sculpture.Everything.Carve(room.Move(new(-6, 0, 0)).Join(room.Move(new(6, 0, 0)))), .25f);
        using var nav = new NavMesh(world, CapsuleSettings.Default, new(new(-10, -2, -4), new(10, 2, 4)));
        Vector3 from = new(-6, -1.5f, 0), to = new(6, -1.5f, 0);
        Assert.False(nav.FindPath(from, to) is { Complete: true });
        var dig = ground.Dig(Sculpture.Box(new(8, 2.6f, 2)).Move(new(0, -.2f, 0)));
        nav.Update(dig.Bounds);
        Assert.True(nav.FindPath(from, to) is { Complete: true } path && path.Length < 12.5f);
    }
}
