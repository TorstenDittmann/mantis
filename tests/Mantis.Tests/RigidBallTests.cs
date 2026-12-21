using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// ANIM-07. Ball joints, joint drives, disabled bodies and ignored pairs, which ragdolls are built from.
public class RigidBallTests
{
    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    private static int Post(RigidWorld world) => world.Add(RigidMotion.Static, [RigidShape.Box(new(.1f))], Vector3.Zero);

    // A bar that hangs one unit down from the origin.
    private static int Bar(RigidWorld world) => world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.08f, .5f, .05f))], new(0, -.5f, 0));

    private static void Place(RigidWorld world, int bar, Quaternion q) => world.SetPose(bar, Vector3.Transform(new(0, -.5f, 0), q), q);

    [Fact]
    public void SwingAndTwistAreMeasuredSeparately()
    {
        var world = new RigidWorld(Vector3.Zero);
        int bar = Bar(world), joint = world.AddBall(Post(world), bar, Vector3.Zero, -Vector3.UnitY);
        for (int s = 0; s <= 28; s++)
            for (int t = -15; t <= 15; t++)
            {
                float swing = s * .1f, twist = t * .2f;
                var side = Vector3.Normalize(new Vector3(MathF.Cos(t), 0, MathF.Sin(t)));
                Place(world, bar, Quaternion.CreateFromAxisAngle(side, swing) * Quaternion.CreateFromAxisAngle(-Vector3.UnitY, twist));
                var state = world.Joint(joint);
                Assert.Equal(swing, state.Angle, 2e-5f);
                Assert.Equal(twist, state.Twist, 2e-5f);
                Assert.InRange(state.Drift, 0, 1e-5f);
            }
    }

    [Theory]
    [InlineData(6, 0, 0)]
    [InlineData(4, 0, -5)]
    [InlineData(0, 9, 0)]
    [InlineData(0, -9, 0)]
    [InlineData(5, 7, 3)]
    public void LimitsStopTheSwingAndTheTwist(float x, float y, float z)
    {
        // The cone leans 0.4 rad toward +Z, so the reach differs between front and back.
        var world = new RigidWorld(Vector3.Zero) { AngularDamping = 0 };
        var cone = Vector3.Transform(-Vector3.UnitY, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.4f));
        int post = Post(world), bar = Bar(world);
        int joint = world.AddBall(post, bar, Vector3.Zero, -Vector3.UnitY, swing: .8f, lowerTwist: -.5f, upperTwist: .7f, cone: cone);
        foreach (float sign in (float[])[1, -1])
        {
            var spin = new Vector3(x, y, z) * sign;
            world.SetVelocity(bar, Vector3.Cross(spin, world[bar].CenterOfMass), spin);
            float widest = 0, most = 0;
            for (int i = 0; i < 180; i++)
            {
                world.Step();
                var state = world.Joint(joint);
                Assert.InRange(state.Drift, 0, .012f);
                Assert.InRange(state.AngularDrift, 0, .06f);
                widest = MathF.Max(widest, state.Angle);
                most = MathF.Max(most, MathF.Abs(state.Twist));
            }
            Assert.True(widest > .79f || most > .49f, $"swing {widest}, twist {most}");
            Assert.InRange(world.Joint(joint).AngularDrift, 0, .003f);
        }
    }

    [Fact]
    public void FreeBallJointKeepsItsEnergy()
    {
        var world = new RigidWorld { AngularDamping = 0 };
        int post = Post(world), bar = Bar(world);
        world.AddBall(post, bar, Vector3.Zero, -Vector3.UnitY);
        Place(world, bar, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.2f));
        float highest = -1;
        for (int i = 0; i < 600; i++)
        {
            world.Step();
            if (i > 500) highest = MathF.Max(highest, world[bar].CenterOfMass.Y);
        }
        // Released at -0.5·cos(1.2) = -0.181. Ten seconds later it still swings most of the way up.
        Assert.InRange(highest, -.26f, -.175f);
    }

    [Fact]
    public void DriveHoldsAPoseWithinItsTorque()
    {
        static (float Error, float Torque) Hold(float torque, bool hinge)
        {
            var world = new RigidWorld();
            int post = Post(world), bar = Bar(world);
            int joint = hinge ? world.AddHinge(post, bar, Vector3.Zero, Vector3.UnitZ)
                : world.AddBall(post, bar, Vector3.Zero, -Vector3.UnitY);
            var target = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.2f);
            world.DriveJoint(joint, target, 6, 1, torque);
            Run(world, 240);
            var q = world[bar].Orientation * Quaternion.Conjugate(target);
            return (2 * MathF.Asin(MathF.Min(1, new Vector3(q.X, q.Y, q.Z).Length())), world.Joint(joint).Torque);
        }
        // The bar weighs 0.016 · 9.81 N half a unit out, so holding it at 1.2 rad takes 0.0731 N·m.
        foreach (bool hinge in (bool[])[false, true])
        {
            var strong = Hold(1, hinge);
            Assert.InRange(strong.Error, 0, .02f);
            Assert.InRange(strong.Torque, .070f, .075f);
            var weak = Hold(.04f, hinge);
            Assert.InRange(weak.Error, .5f, 1.1f);
            Assert.InRange(weak.Torque, 0, .0401f);
        }
    }

    [Fact]
    public void BallFrictionHoldsBelowItsTorqueAndSlipsAbove()
    {
        static float Turn(float friction)
        {
            var world = new RigidWorld();
            int post = Post(world), bar = Bar(world);
            Place(world, bar, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2));
            int joint = world.AddBall(post, bar, Vector3.Zero, Vector3.UnitX, friction: friction);
            Run(world, 30);
            return world.Joint(joint).Angle;
        }
        // 0.016 · 9.81 N half a unit out: 0.0785 N·m.
        Assert.InRange(Turn(.085f), 0, .001f);
        Assert.True(Turn(.06f) > .1f);
    }

    [Fact]
    public void DisabledBodyTouchesNothingAndWakesWhatRestedOnIt()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0));
        int below = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f, 0));
        int above = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(0, 1.4f, 0));
        int hung = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.1f)], new(2, .5f, 0));
        world.AddRope(below, hung, new(0, .5f, 0), new(2, .5f, 0));
        Run(world, 120);
        Assert.True(world[below].Sleeping && world[above].Sleeping);
        world.SetEnabled(below, false);
        Assert.False(world[below].Enabled || world[above].Sleeping);
        var pose = world[below].Position;
        world.SetVelocity(below, new(3, 0, 0));
        Run(world, 120);
        Assert.Equal(pose, world[below].Position);
        Assert.Equal(.4f, world[above].Position.Y, .02f);
        Assert.True(world[above].Sleeping);
        Assert.Equal(2, world.Stats.Sleeping);

        // Back in the world somewhere else, it falls again.
        world.SetPose(below, new(0, 4, 0), Quaternion.Identity);
        world.SetVelocity(below, Vector3.Zero);
        world.SetEnabled(below, true);
        Run(world, 240);
        Assert.Equal(1.3f, world[below].Position.Y, .02f);
    }

    [Fact]
    public void IgnoredPairsPassThroughEachOther()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0));
        int a = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f, 0));
        int b = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(0, 2, 0));
        world.Ignore(a, b);
        // A joint between other bodies rebuilds the list of disabled pairs.
        world.AddRope(0, a, Vector3.Zero, new(0, .5f, 0), 3);
        Run(world, 120);
        Assert.Equal(.4f, world[b].Position.Y, .02f);
        var copy = new RigidWorld();
        copy.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0));
        copy.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f, 0));
        copy.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(0, 2, 0));
        copy.Restore(world.Save());
        Run(copy, 60);
        Assert.Equal(.4f, copy[b].Position.Y, .02f);
    }

    [Fact]
    public void SaveContinuesDrivenAndDisabledBodies()
    {
        static (RigidWorld World, int[] Bars) Build()
        {
            var world = new RigidWorld();
            int post = Post(world);
            return (world, [Bar(world), Bar(world), world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.1f))], new(0, -1.1f, 0))]);
        }
        var (world, bars) = Build();
        world.AddBall(0, bars[0], Vector3.Zero, -Vector3.UnitY, .9f, -.4f, .4f, friction: .01f);
        int hinge = world.AddHinge(bars[0], bars[2], new(0, -1, 0), Vector3.UnitX, -1, 1);
        world.DriveJoint(0, Quaternion.CreateFromYawPitchRoll(.3f, .5f, .2f), 4, .7f, .3f);
        world.DriveJoint(hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, .6f), 3, .5f, .02f);
        world.SetEnabled(bars[1], false);
        world.SetVelocity(bars[0], new(1, 0, 2), new(2, 5, 0));
        Run(world, 20);
        var (copy, _) = Build();
        copy.Restore(world.Save());
        Assert.False(copy[bars[1]].Enabled);
        for (int i = 0; i < 120; i++)
        {
            world.Step();
            copy.Step();
            Assert.Equal(world.Digest(), copy.Digest());
        }
    }

    [Fact]
    public void SaveWrittenBeforeBallJointsStillLoads()
    {
        // Fifteen ticks of a falling hinged bar, saved by the first version of the format.
        const string save = "TVJXMQIAAAB5uGr3FkwxIQ8AAAAAAAAAAAAAAMP1HMEAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAsQAAAAAAAAAAAAAAAAAAgD8AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACegDT9wYG6+tNH/sBVfZqy6VJEqQoZKvnbxej/MnTi/C3Hbv5z0PC4OGMmuOnksrmhjRsAAAAAAAAEAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAADGamRm/AAAAAAAAADEAAAAAAAAAAAAAgD8AAAAAAAAAAAAAgD8AAAAAAACAPwAAAAAAAAAAAACAPwAAAAAAAIC/AACAPwAAAAAAAAAAAAAAAArXIzwAAIB/AACAfwD//////////wB2mq26IY5yOnBe/CkJHAIssIIkLAAAAAAAAAAAAAAAAAAAAAA+wy44XN7LvgXYvT4K1yM8AAAAAAAAAAAv4jDThLCDaQ==";
        var world = new RigidWorld();
        Post(world);
        world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f, .1f, .1f))], new(.6f, 0, 0));
        world.Restore(Convert.FromBase64String(save));
        Assert.Equal((15L, 1), (world.Tick, world.JointCount));
        Run(world, 60);
        Assert.Equal(3896430654390808363UL, world.Digest());
    }

    [Fact]
    public void RaysStopAtTheFirstStaticSurface()
    {
        var world = new RigidWorld();
        var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4);
        int box = world.Add(RigidMotion.Static, [RigidShape.Box(new(1))], new(5, 0, 0), turned);
        int ball = world.Add(RigidMotion.Static, [RigidShape.Sphere(1)], new(10, 0, 0));
        world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(2, 0, 0));
        Assert.True(world.CastStatic(new(0, .1f, 0), new(20, .1f, 0), out var hit));
        Assert.Equal((box, 5 - MathF.Sqrt(2)), (hit.Body, hit.Point.X), (a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 1e-4f);
        // From inside the box, only the ball behind it counts.
        Assert.True(world.CastStatic(new(5, 0, 0), new(20, 0, 0), out hit));
        Assert.Equal(ball, hit.Body);
        Assert.Equal(9, hit.Point.X, 1e-5f);
        Assert.Equal(-1, hit.Normal.X, 1e-5f);
        Assert.False(world.CastStatic(new(0, 0, 0), new(3, 0, 0), out _));
        Assert.False(world.CastStatic(new(0, 1.1f, 0), new(20, 1.1f, 0), out _));
        world.SetEnabled(ball, false);
        Assert.False(world.CastStatic(new(5, 0, 0), new(20, 0, 0), out _));
    }

    [Fact]
    public void InvalidJointsAreRejected()
    {
        var world = new RigidWorld();
        int post = Post(world), bar = Bar(world);
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddBall(post, bar, Vector3.Zero, Vector3.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.AddBall(post, bar, Vector3.Zero, Vector3.UnitY, swing: -1));
        Assert.Throws<ArgumentException>(() => world.AddBall(post, bar, Vector3.Zero, Vector3.UnitY, lowerTwist: 1, upperTwist: 0));
        Assert.Throws<ArgumentException>(() => world.Ignore(bar, bar));
        int rope = world.AddRope(post, bar, Vector3.Zero, new(0, -.5f, 0));
        Assert.Throws<ArgumentException>(() => world.DriveJoint(rope, Quaternion.Identity, 1, 1, 1));
    }

    [Fact]
    public void AReusedBodyIdForgetsItsIgnoredPairs()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0));
        int low = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f, 0));
        int high = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, 3, 0));
        world.Ignore(low, high);
        world.SetEnabled(high, false);
        world.Remove(high);
        Assert.Equal(high, world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, 1.6f, 0)));
        Assert.True(world[high].Enabled);
        for (int i = 0; i < 120; i++) world.Step();
        Assert.InRange(world[high].Position.Y, 1.45f, 1.55f);
    }
}
