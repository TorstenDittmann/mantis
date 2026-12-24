using System.Numerics;
using Mantis.Core;
using Mantis.TestSupport;
using Xunit;

namespace Mantis.Tests;

public class RigidWorldTests
{
    private static int Ground(RigidWorld world, float top = 0) =>
        world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, top - .5f, 0));

    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    [Fact]
    public void BoxHullHasSixQuadsAndTwelveEdges()
    {
        var box = ConvexHull.Box(new(1, 2, 3));
        Assert.Equal(8, box.Points.Length);
        Assert.Equal(6, box.FaceCount);
        Assert.Equal(12, box.EdgeCount);
    }

    [Fact]
    public void PointCloudHullMergesCoplanarFacesAndDropsInteriorPoints()
    {
        var points = new List<Vector3>();
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
                for (int z = -2; z <= 2; z++)
                    points.Add(new(x * .25f, y * .25f, z * .25f));
        var hull = ConvexHull.FromPoints([.. points]);
        Assert.Equal(8, hull.Points.Length);
        Assert.Equal(6, hull.FaceCount);
        Assert.Equal(12, hull.EdgeCount);

        var octahedron = ConvexHull.FromPoints([Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ, default]);
        Assert.Equal(6, octahedron.Points.Length);
        Assert.Equal(8, octahedron.FaceCount);
        Assert.Equal(12, octahedron.EdgeCount);
        Assert.Throws<ArgumentException>(() => ConvexHull.FromPoints([default, Vector3.UnitX, Vector3.UnitY, Vector3.One with { Z = 0 }]));
    }

    [Fact]
    public void MassFollowsShapesAndDensity()
    {
        var world = new RigidWorld();
        int box = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f, 1, 1.5f), density: 2)], Vector3.Zero);
        Assert.Equal(12, world[box].Mass, 4);
        int sphere = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(1)], Vector3.Zero);
        Assert.Equal(4f / 3 * MathF.PI, world[sphere].Mass, 4);

        // A heavy end moves the center of mass of a compound body.
        int dumbbell = world.Add(RigidMotion.Dynamic,
            [RigidShape.Sphere(.5f, new(-1, 0, 0), density: 3), RigidShape.Sphere(.5f, new(1, 0, 0))], new(10, 0, 0));
        Assert.Equal(9.5f, world[dumbbell].CenterOfMass.X, 4);
        Assert.Equal(new Vector3(10, 0, 0), world[dumbbell].Position);
    }

    [Fact]
    public void SphereAndBoxComeToRestOnTheGroundAndSleep()
    {
        var world = new RigidWorld();
        Ground(world);
        int sphere = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f)], new(-2, 3, 0));
        int box = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(2, 3, 0),
            Quaternion.Normalize(new(.3f, .2f, .1f, 1)));
        Run(world, 300);
        Assert.True(world[sphere].Sleeping);
        Assert.True(world[box].Sleeping);
        Assert.InRange(world[sphere].Position.Y, .5f - RigidWorld.LinearSlop, .5f + .001f);
        Assert.InRange(world[box].Position.Y, .5f - RigidWorld.LinearSlop, .5f + .001f);
        // The box settles on a face.
        var up = Vector3.Transform(Vector3.UnitY, world[box].Orientation);
        Assert.True(MathF.Max(MathF.Abs(up.X), MathF.Max(MathF.Abs(up.Y), MathF.Abs(up.Z))) > .999f);
    }

    [Fact]
    public void ImpulseWakesTheWholeIslandAndItSleepsAgain()
    {
        var world = new RigidWorld();
        Ground(world);
        var ids = Enumerable.Range(0, 4)
            .Select(i => world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f + i, 0))).ToArray();
        Run(world, 120);
        Assert.All(ids, id => Assert.True(world[id].Sleeping));
        var top = world[ids[^1]].Position;

        world.ApplyImpulse(ids[0], new(.5f, 0, 0), world[ids[0]].CenterOfMass);
        Assert.False(world[ids[0]].Sleeping);
        world.Step();
        Assert.All(ids, id => Assert.False(world[id].Sleeping));
        Run(world, 300);
        Assert.All(ids, id => Assert.True(world[id].Sleeping));
        Assert.True(Vector3.Distance(top, world[ids[^1]].Position) < .1f);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(1800)]
    [InlineData(6000)]
    public void FastSmallBodiesStopAtAThinWall(float speed)
    {
        var world = new RigidWorld(Vector3.Zero);
        world.Add(RigidMotion.Static, [RigidShape.Box(new(.005f, 5, 5))], new(10, 0, 0));
        int sphere = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.02f)], new(0, 1, 0));
        int box = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.02f))], new(0, -1, 0),
            Quaternion.Normalize(new(.1f, .4f, .2f, 1)));
        world.SetVelocity(sphere, new(speed, 0, 0));
        world.SetVelocity(box, new(speed, 0, speed * .2f), new(0, 50, 0));
        for (int i = 0; i < 60; i++)
        {
            world.Step();
            Assert.True(world[sphere].CenterOfMass.X < 10, $"sphere at tick {i}");
            Assert.True(world[box].CenterOfMass.X < 10, $"box at tick {i}");
        }
        Assert.True(world[sphere].Velocity.X <= 0);
    }

    [Fact]
    public void FastBodiesPassingEachOtherDoNotCollideWithPhantoms()
    {
        var world = new RigidWorld(Vector3.Zero);
        int a = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.1f)], new(0, 0, 0));
        int b = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.1f)], new(30, .5f, 0));
        world.SetVelocity(a, new(1200, 0, 0));
        world.SetVelocity(b, new(-1200, 0, 0));
        Run(world, 3);
        Assert.Equal(new Vector3(1200, 0, 0), world[a].Velocity);
        Assert.Equal(new Vector3(-1200, 0, 0), world[b].Velocity);
    }

    [Fact]
    public void RestitutionBouncesAndFrictionStopsSliding()
    {
        var world = new RigidWorld();
        Ground(world);
        int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.25f)], new(0, 2.25f, 0), restitution: .8f);
        float best = 0;
        bool landed = false;
        for (int i = 0; i < 120; i++)
        {
            world.Step();
            landed |= world[ball].Velocity.Y > 0;
            if (landed) best = MathF.Max(best, world[ball].Position.Y);
        }
        // An elastic drop of two units rebounds to roughly 0.8² of its height.
        Assert.InRange(best - .25f, 1.0f, 1.5f);

        int slider = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(5, .5f, 0));
        world.SetVelocity(slider, new(3, 0, 0));
        Run(world, 120);
        // μ = 0.6 stops 3 units/s within 3²/(2·0.6·9.81) ≈ 0.76 units.
        Assert.InRange(world[slider].Position.X, 5.6f, 5.9f);
        Assert.True(world[slider].Velocity.Length() < .01f);
    }

    [Fact]
    public void KinematicPlatformCarriesAndWakesARestingBox()
    {
        var world = new RigidWorld();
        Ground(world, -5);
        int deck = world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(2, .25f, 2))], new(0, -.25f, 0));
        int box = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f, 0));
        Run(world, 90);
        Assert.True(world[box].Sleeping);
        world.SetVelocity(deck, new(1, 0, 0));
        Run(world, 60);
        Assert.False(world[box].Sleeping);
        Assert.InRange(world[box].Position.X, .9f, 1.05f);
        Assert.Equal(1, world[deck].Position.X, 3);
    }

    [Fact]
    public void CompoundBodyRestsOnItsLegs()
    {
        var world = new RigidWorld();
        Ground(world);
        RigidShape[] stool =
        [
            RigidShape.Box(new(.5f, .05f, .5f), new(0, .5f, 0)),
            RigidShape.Box(new(.05f, .25f, .05f), new(-.4f, .2f, -.4f)), RigidShape.Box(new(.05f, .25f, .05f), new(.4f, .2f, -.4f)),
            RigidShape.Box(new(.05f, .25f, .05f), new(-.4f, .2f, .4f)), RigidShape.Box(new(.05f, .25f, .05f), new(.4f, .2f, .4f))
        ];
        int id = world.Add(RigidMotion.Dynamic, stool, new(0, 1, 0));
        Run(world, 240);
        Assert.True(world[id].Sleeping);
        // The legs reach 0.05 below the origin.
        Assert.InRange(world[id].Position.Y, .05f - RigidWorld.LinearSlop, .05f + .001f);
        Assert.True(Vector3.Transform(Vector3.UnitY, world[id].Orientation).Y > .9999f);
    }

    [Fact]
    public void SameInputsGiveIdenticalDigests()
    {
        static ulong Simulate()
        {
            var run = RigidStress.Create("hulls");
            for (int i = 0; i < 240; i++) run.Step();
            return run.World.Digest();
        }
        Assert.Equal(Simulate(), Simulate());
    }

    [Fact]
    public void InvalidInputsAreRejected()
    {
        var world = new RigidWorld();
        Assert.Throws<ArgumentException>(() => world.Add(RigidMotion.Dynamic, [], Vector3.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => RigidShape.Sphere(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => RigidShape.Box(new(1, 0, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(1)], new(float.NaN, 0, 0)));
        int id = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(1)], Vector3.Zero);
        Assert.Throws<ArgumentException>(() => world.SetVelocity(id, new(float.PositiveInfinity, 0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => world[5]);
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Step(0));
    }
}
