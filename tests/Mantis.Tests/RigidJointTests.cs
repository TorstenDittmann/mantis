using System.Numerics;
using Mantis.Core;
using Mantis.TestSupport;
using Xunit;

namespace Mantis.Tests;

// PHYS-02. Hinges, springs, ropes, limits, breakage and saved constraints.
public class RigidJointTests
{
    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    private static int Post(RigidWorld world, Vector3 position, RigidMotion motion = RigidMotion.Static) =>
        world.Add(motion, [RigidShape.Box(new(.1f))], position);

    private static int Ball(RigidWorld world, Vector3 position, float density = 1) =>
        world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f, density: density)], position);

    [Fact]
    public void HingeMeasuresItsAngleInEveryQuadrant()
    {
        var world = new RigidWorld(Vector3.Zero);
        int post = Post(world, Vector3.Zero), ball = Ball(world, Vector3.Zero);
        var axis = Vector3.Normalize(new(1, 2, -.5f));
        int hinge = world.AddHinge(post, ball, Vector3.Zero, axis);
        for (int i = -99; i <= 99; i++)
        {
            float angle = i * MathF.PI / 100;
            world.SetPose(ball, Vector3.Zero, Quaternion.CreateFromAxisAngle(axis, angle));
            Assert.Equal(angle, world.Joint(hinge).Angle, 2e-6f);
        }
    }

    [Fact]
    public void PendulumKeepsItsLengthPlaneAndPeriod()
    {
        var world = new RigidWorld { AngularDamping = 0 };
        int post = Post(world, Vector3.Zero);
        // A small ball two units out, released 0.2 rad from hanging.
        var start = new Vector3(2 * MathF.Sin(.2f), -2 * MathF.Cos(.2f), 0);
        int ball = Ball(world, start);
        int hinge = world.AddHinge(post, ball, Vector3.Zero, Vector3.UnitZ);
        int crossings = 0, first = 0, last = 0;
        for (int i = 1; i <= 1200; i++)
        {
            float before = world[ball].Position.X;
            world.Step();
            var joint = world.Joint(hinge);
            Assert.InRange(joint.Drift, 0, .001f);
            Assert.InRange(joint.AngularDrift, 0, .001f);
            Assert.InRange(MathF.Abs(world[ball].Position.Z), 0, .001f);
            if (before < 0 == world[ball].Position.X < 0) continue;
            if (crossings++ == 0) first = i;
            last = i;
        }
        // T = 2π·sqrt(L/g), longer by the ball's own inertia (0.2 %) and the swing's amplitude (0.25 %).
        double period = 2.0 * (last - first) / (crossings - 1) / 60;
        Assert.InRange(period, 2.837 * .99, 2.837 * 1.02);
    }

    [Fact]
    public void HingeStopsAtItsLimitsAndCountsFullTurns()
    {
        var world = new RigidWorld(Vector3.Zero);
        int post = Post(world, Vector3.Zero);
        int arm = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f, .1f, .1f))], new(.6f, 0, 0));
        int hinge = world.AddHinge(post, arm, Vector3.Zero, Vector3.UnitY, lower: -1, upper: 7.5f);
        world.SetVelocity(arm, Vector3.Cross(new(0, 5, 0), new(.6f, 0, 0)), new(0, 5, 0));
        float highest = 0;
        for (int i = 0; i < 240; i++)
        {
            world.Step();
            highest = MathF.Max(highest, world.Joint(hinge).Angle);
        }
        // More than one full turn, then a stop without a bounce.
        Assert.InRange(highest, 7.49f, 7.51f);
        world.SetVelocity(arm, Vector3.Cross(new(0, -5, 0), world[arm].CenterOfMass), new(0, -5, 0));
        Run(world, 240);
        Assert.InRange(world.Joint(hinge).Angle, -1.01f, -.99f);
        Assert.InRange(world.Joint(hinge).Drift, 0, .001f);
    }

    [Fact]
    public void HingeFrictionHoldsBelowItsTorqueAndSlipsAbove()
    {
        static float Turn(float friction)
        {
            var world = new RigidWorld();
            int post = Post(world, Vector3.Zero);
            int arm = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f, .1f, .1f))], new(.5f, 0, 0));
            int hinge = world.AddHinge(post, arm, Vector3.Zero, Vector3.UnitZ, friction: friction);
            Run(world, 30);
            return world.Joint(hinge).Angle;
        }
        // The arm weighs 0.04 · 9.81 N half a unit out: 0.196 N·m.
        Assert.InRange(Turn(.21f), -.001f, .001f);
        Assert.True(Turn(.15f) < -.1f);
    }

    [Fact]
    public void SpringSagsAndOscillatesAtItsFrequency()
    {
        const float hertz = 1.5f;
        var world = new RigidWorld { AngularDamping = 0, SleepSeconds = 1e6f };
        int post = Post(world, Vector3.Zero);
        int load = Ball(world, new(0, -2, 0), density: 5);
        int spring = world.AddSpring(post, load, Vector3.Zero, new(0, -2, 0), hertz, dampingRatio: .02f);
        float sag = 9.81f / (2 * MathF.PI * hertz * (2 * MathF.PI * hertz)), lowest = 0;
        int crossings = 0, first = 0, last = 0;
        for (int i = 1; i <= 300; i++)
        {
            bool before = world[load].Position.Y < -2 - sag;
            world.Step();
            lowest = MathF.Max(lowest, world.Joint(spring).Length);
            if (before == world[load].Position.Y < -2 - sag) continue;
            if (crossings++ == 0) first = i;
            last = i;
        }
        Assert.Equal(1 / hertz, 2.0 * (last - first) / (crossings - 1) / 60, .02);
        // An undamped release overshoots to twice the static sag.
        Assert.InRange(lowest, 2 + 1.6f * sag, 2 + 2 * sag);
        Run(world, 3600);
        Assert.Equal(2 + sag, world.Joint(spring).Length, .002f);
        Assert.Equal(9.81f * world[load].Mass, world.Joint(spring).Force, .05f);
    }

    [Fact]
    public void SpringRespectsItsLengthLimits()
    {
        var world = new RigidWorld(Vector3.Zero);
        int post = Post(world, Vector3.Zero);
        int load = Ball(world, new(2, 0, 0));
        int spring = world.AddSpring(post, load, Vector3.Zero, new(2, 0, 0), 1, .5f, minLength: 1.5f, maxLength: 2.5f);
        foreach (float push in (float[])[40, -40])
        {
            world.SetVelocity(load, new(push, 0, 0));
            for (int i = 0; i < 60; i++)
            {
                world.Step();
                Assert.InRange(world.Joint(spring).Length, 1.49f, 2.51f);
            }
        }
    }

    [Fact]
    public void RopeIsSlackBelowItsLengthAndHoldsAtIt()
    {
        var world = new RigidWorld();
        int post = Post(world, Vector3.Zero);
        int load = Ball(world, new(.5f, 0, 0));
        int rope = world.AddRope(post, load, Vector3.Zero, new(.5f, 0, 0), length: 3);
        Run(world, 20);
        // Free fall while slack: h²·g·n(n+1)/2 over sub-steps, close to ½·g·t².
        Assert.Equal(0, world.Joint(rope).Force);
        Assert.InRange(world[load].Position.Y, -.57f, -.54f);
        float longest = 0;
        for (int i = 0; i < 600; i++)
        {
            world.Step();
            longest = MathF.Max(longest, world.Joint(rope).Length);
        }
        Assert.InRange(longest, 2.99f, 3.01f);
    }

    [Fact]
    public void HeavyLoadOnALightChainStaysTogether()
    {
        var world = new RigidWorld { LinearDamping = .5f };
        int previous = Post(world, Vector3.Zero);
        var top = Vector3.Zero;
        for (int i = 0; i < 8; i++)
        {
            var at = top - new Vector3(0, .5f, 0);
            int bead = i < 7 ? Ball(world, at) : Ball(world, at, density: 50);
            world.AddRope(previous, bead, top, at);
            (previous, top) = (bead, at);
        }
        Run(world, 600);
        // Fifty times a bead's weight stretches four units of chain by less than 5 %.
        Assert.InRange(world[previous].Position.Y, -4.2f, -4);
        Assert.True(world[previous].Velocity.Length() < .05f);
    }

    [Fact]
    public void OverloadedRopeBreaksOnceAndRepairHoistsTheLoad()
    {
        var world = new RigidWorld { LinearDamping = .2f };
        world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -5.5f, 0));
        int post = Post(world, Vector3.Zero);
        int load = Ball(world, new(0, -2, 0));
        float weight = 9.81f * world[load].Mass;
        int rope = world.AddRope(post, load, Vector3.Zero, new(0, -2, 0), breakForce: 3 * weight);
        Run(world, 120);
        Assert.Equal(weight, world.Joint(rope).Force, .01f * weight);
        Assert.False(world.Joint(rope).Broken);
        Assert.True(world[load].Sleeping);

        world.ApplyImpulse(load, new(0, -world[load].Mass, 0));
        world.Step();
        Assert.True(world.Joint(rope).Broken);
        Assert.Equal(world.Tick, world.Joint(rope).BrokenTick);
        Run(world, 180);
        Assert.Equal(-4.8f, world[load].Position.Y, .01f);
        Assert.Equal(0, world.Joint(rope).Force);

        world.RepairJoint(rope);
        Assert.True(world.Joint(rope).Reseating);
        for (int i = 0; i < 240; i++)
        {
            world.Step();
            Assert.True(world[load].Velocity.Length() < world.MaxJointCorrection + 1);
        }
        Assert.False(world.Joint(rope).Reseating);
        Assert.InRange(world.Joint(rope).Drift, 0, .005f);
    }

    [Fact]
    public void HingeBreaksUnderTorque()
    {
        var world = new RigidWorld();
        int post = Post(world, Vector3.Zero);
        // A bar held at one end by a hinge along the bar cannot swing down, so the hinge carries the moment.
        int bar = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1, .1f, .1f))], new(1.2f, 0, 0));
        float moment = 9.81f * world[bar].Mass * 1.2f;
        int hinge = world.AddHinge(post, bar, Vector3.Zero, Vector3.UnitX, breakTorque: 2 * moment);
        Run(world, 60);
        Assert.Equal(moment, world.Joint(hinge).Torque, .02f * moment);
        Assert.False(world.Joint(hinge).Broken);
        for (int i = 0; i < 60 && !world.Joint(hinge).Broken; i++)
        {
            world.ApplyImpulse(bar, new(0, -.02f * i * world[bar].Mass, 0));
            world.Step();
        }
        Assert.True(world.Joint(hinge).Broken);
    }

    [Fact]
    public void HingedBodiesCollideOnlyAfterTheHingeBreaks()
    {
        var world = new RigidWorld(Vector3.Zero);
        int a = world.Add(RigidMotion.Static, [RigidShape.Box(new(.5f))], Vector3.Zero);
        int b = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(.8f, 0, 0));
        int hinge = world.AddHinge(a, b, new(.4f, 0, 0), Vector3.UnitY);
        Run(world, 30);
        Assert.Equal(0, world.Stats.Points);
        Assert.Equal(new Vector3(.8f, 0, 0), world[b].Position);
        world.BreakJoint(hinge);
        Run(world, 60);
        Assert.InRange(world[b].Position.X, .99f, 1.3f);
    }

    [Fact]
    public void JointsSleepAndWakeAsOneIsland()
    {
        var world = new RigidWorld();
        int post = Post(world, Vector3.Zero);
        int upper = Ball(world, new(0, -1, 0)), lower = Ball(world, new(0, -2, 0));
        world.AddRope(post, upper, Vector3.Zero, new(0, -1, 0));
        world.AddRope(upper, lower, new(0, -1, 0), new(0, -2, 0));
        Run(world, 120);
        Assert.True(world[upper].Sleeping && world[lower].Sleeping);
        world.ApplyImpulse(lower, new(.01f, 0, 0));
        world.Step();
        Assert.False(world[upper].Sleeping);

        // Moving the anchor wakes the load, whether it is driven or teleported.
        world = new RigidWorld();
        int hook = Post(world, Vector3.Zero, RigidMotion.Kinematic);
        int load = Ball(world, new(0, -1, 0));
        world.AddRope(hook, load, Vector3.Zero, new(0, -1, 0));
        Run(world, 120);
        Assert.True(world[load].Sleeping);
        world.SetVelocity(hook, new(0, 1, 0));
        Run(world, 60);
        Assert.InRange(world[load].Position.Y, -.01f, .01f);
        world.SetVelocity(hook, Vector3.Zero);
        Run(world, 120);
        Assert.True(world[load].Sleeping);
        world.SetPose(hook, new(0, 1.5f, 0), Quaternion.Identity);
        Assert.False(world[load].Sleeping);
    }

    [Theory]
    // Swinging, at the break, broken, during the repair, recovered and asleep.
    [InlineData("load", new[] { 60, 200, 379, 380, 381, 600, 721, 760, 1000, 1750 })]
    [InlineData("door", new[] { 30, 100, 310, 311, 312, 500, 721, 800, 910, 1400 })]
    // Contacts alone, with sleeping and awake islands.
    [InlineData("hulls", new[] { 40, 300, 800 })]
    public void SavedWorldContinuesBitForBitInAFreshWorld(string scene, int[] ticks)
    {
        var original = RigidStress.Create(scene);
        var resumed = new List<RigidStress>();
        while (!original.IsComplete)
        {
            original.Step();
            foreach (var run in resumed)
            {
                run.Step();
                Assert.Equal(original.World.Digest(), run.World.Digest());
            }
            if (!ticks.Contains(original.Tick)) continue;
            var save = original.World.Save();
            var copy = RigidStress.Resume(scene, original.Tick, save);
            // Restoring loses nothing that a save keeps.
            Assert.Equal(save, copy.World.Save());
            for (int i = 0; i < original.World.JointCount; i++) Assert.Equal(original.World.Joint(i), copy.World.Joint(i));
            resumed.Add(copy);
        }
        Assert.Equal(ticks.Length, resumed.Count);
        var end = original.World.Save();
        Assert.All(resumed, run => Assert.Equal(end, run.World.Save()));
    }

    [Fact]
    public void RewindRemovesLaterBodiesAndJoints()
    {
        var world = new RigidWorld();
        int post = Post(world, Vector3.Zero);
        int load = Ball(world, new(1, 0, 0));
        world.AddRope(post, load, Vector3.Zero, new(1, 0, 0));
        Run(world, 30);
        var save = world.Save();
        Run(world, 30);
        ulong expected = world.Digest();

        int extra = Ball(world, new(1, 1, 0));
        world.AddRope(load, extra, world[load].Position, new(1, 1, 0));
        Run(world, 30);
        world.Restore(save);
        Assert.Equal((2, 1, 30L), (world.Count, world.JointCount, world.Tick));
        Run(world, 30);
        Assert.Equal(expected, world.Digest());
        Assert.Equal(2, Ball(world, new(5, 0, 0)));
    }

    [Fact]
    public void ForeignAndDamagedSavesLeaveTheWorldAlone()
    {
        static RigidWorld Build(float radius, int substeps = 4)
        {
            var world = new RigidWorld { Substeps = substeps };
            int post = Post(world, Vector3.Zero);
            int load = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(radius)], new(1, 0, 0));
            world.AddRope(post, load, Vector3.Zero, new(1, 0, 0));
            Run(world, 10);
            return world;
        }
        var world = Build(.2f);
        var save = world.Save();
        Run(world, 10);
        ulong digest = world.Digest();
        Assert.Throws<InvalidDataException>(() => world.Restore(Build(.3f).Save()));
        Assert.Throws<InvalidDataException>(() => world.Restore(Build(.2f, substeps: 8).Save()));
        Assert.Throws<InvalidDataException>(() => new RigidWorld().Restore(save));
        Assert.Throws<InvalidDataException>(() => world.Restore([]));
        Assert.Throws<InvalidDataException>(() => world.Restore(save.AsSpan(0, save.Length - 1)));
        for (int i = 0; i < save.Length; i += 7)
        {
            var damaged = save.ToArray();
            damaged[i] ^= 0x10;
            Assert.Throws<InvalidDataException>(() => world.Restore(damaged));
        }
        Assert.Equal((digest, 20L), (world.Digest(), world.Tick));
    }

    [Fact]
    public void InvalidJointsAreRejected()
    {
        var world = new RigidWorld();
        int a = Post(world, Vector3.Zero), b = Post(world, Vector3.One), ball = Ball(world, new(0, 2, 0));
        Assert.Throws<ArgumentException>(() => world.AddRope(a, b, Vector3.Zero, Vector3.One));
        Assert.Throws<ArgumentException>(() => world.AddRope(ball, ball, Vector3.Zero, Vector3.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddRope(a, 9, Vector3.Zero, Vector3.One));
        Assert.Throws<ArgumentException>(() => world.AddRope(a, ball, Vector3.Zero, Vector3.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddRope(a, ball, Vector3.Zero, Vector3.One, length: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddRope(a, ball, Vector3.Zero, Vector3.One, breakForce: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddHinge(a, ball, Vector3.Zero, Vector3.Zero));
        Assert.Throws<ArgumentException>(() => world.AddHinge(a, ball, Vector3.Zero, Vector3.UnitY, lower: 1, upper: 0));
        Assert.Throws<ArgumentException>(() => world.AddHinge(a, ball, new(float.NaN, 0, 0), Vector3.UnitY));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddSpring(a, ball, Vector3.Zero, Vector3.One, hertz: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddSpring(a, ball, Vector3.Zero, Vector3.One, 1, minLength: 2, maxLength: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Joint(0));
        Assert.Equal(0, world.JointCount);
    }
}
