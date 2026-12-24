using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// PHYS-06. Sliders, welds and motors.
public class RigidHeldTests
{
    private static readonly RigidShape Unit = RigidShape.Box(new(.5f));

    private static (RigidWorld World, int Base) Start(Vector3? gravity = null)
    {
        var world = new RigidWorld(gravity);
        return (world, world.Add(RigidMotion.Static, [Unit], new(0, 10, 0)));
    }

    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    [Fact]
    public void ASliderMovesAlongItsAxisAndStopsAtItsLimits()
    {
        var (world, frame) = Start();
        int box = world.Add(RigidMotion.Dynamic, [Unit], new(3, 5, 0));
        var axis = Vector3.Normalize(new(1, 1, 0));
        int slide = world.AddSlider(frame, box, new(3.4f, 5, .3f), axis, -2, 1);
        world.SetVelocity(box, new(4, 4, 3), new(1, 2, 3));
        float drift = 0, turn = 0;
        for (int i = 0; i < 400; i++)
        {
            world.Step();
            if (i > 5) (drift, turn) = (MathF.Max(drift, world.Joint(slide).Drift), MathF.Max(turn, world.Joint(slide).AngularDrift));
        }
        var state = world.Joint(slide);
        Assert.Equal(RigidJointKind.Slider, state.Kind);
        Assert.Equal(-2, state.Length, .01f);
        Assert.True(drift < .02f && turn < .01f, $"{drift} {turn}");
        Assert.True(Vector3.Distance(world[box].Position, new Vector3(3, 5, 0) - 2 * axis) < .01f);
        // The stop carries the weight along the axis, and the rails the rest.
        Assert.Equal(world[box].Mass * 9.81f, state.Force, .1f);
        Assert.True(world[box].Sleeping);
    }

    [Fact]
    public void ASliderRunsAtASpeedAndHoldsAPosition()
    {
        var (world, frame) = Start();
        int lift = world.Add(RigidMotion.Dynamic, [Unit], new(0, 0, 0));
        int load = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f))], new(0, .8f, 0));
        int slide = world.AddSlider(frame, lift, default, Vector3.UnitY, 0, 5);
        // Slower than the speed at which bodies fall asleep.
        world.RunJoint(slide, .04f, 100);
        Run(world, 600);
        Assert.Equal(.4f, world.Joint(slide).Length, .01f);
        world.RunJoint(slide, 2, 100);
        Run(world, 60);
        Assert.Equal(2, world[lift].Velocity.Y, .02f);
        world.DriveSlider(slide, 4, 3, 1, 200);
        Run(world, 400);
        Assert.Equal(4, world.Joint(slide).Length, .05f);
        Assert.Equal(world[lift].Position.Y + .8f, world[load].Position.Y, .01f);
        Assert.True(world[lift].Sleeping);
        // Too weak to hold the load.
        world.DriveSlider(slide, 4, 3, 1, 5);
        Run(world, 400);
        Assert.Equal(0, world.Joint(slide).Length, .01f);
        // Friction alone holds it.
        world.DriveSlider(slide, 0, 0, 0, 0);
        int stiff = world.AddSlider(frame, world.Add(RigidMotion.Dynamic, [Unit], new(5, 0, 0)), new(5, 0, 0), Vector3.UnitY, friction: 12);
        Run(world, 200);
        Assert.Equal(0, world.Joint(stiff).Length, .01f);
    }

    [Fact]
    public void AHingeRunsAtASpeedUntilItStalls()
    {
        var (world, frame) = Start(Vector3.Zero);
        int blade = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1, .1f, .2f))], new(0, 8, 0));
        int hinge = world.AddHinge(frame, blade, new(0, 8, 0), Vector3.UnitZ);
        world.RunJoint(hinge, 3, 50);
        Run(world, 120);
        Assert.Equal(3, world[blade].AngularVelocity.Z, .01f);
        Assert.InRange(world.Joint(hinge).Angle, 5.5f, 6.01f);
        world.Add(RigidMotion.Static, [Unit], new(.9f, 9, 0));
        Run(world, 200);
        Assert.InRange(MathF.Abs(world[blade].AngularVelocity.Z), 0, .01f);
        // A pose replaces the speed.
        world.DriveJoint(hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.5f), 4, 1, 100);
        Run(world, 300);
        Assert.Equal(-.5f, MathF.IEEERemainder(world.Joint(hinge).Angle, 2 * MathF.PI), .02f);
        Assert.Throws<ArgumentException>(() => world.DriveSlider(hinge, 0, 1, 1, 1));
    }

    [Fact]
    public void AWeldHoldsABeamAndBreaksUnderLoad()
    {
        var (world, frame) = Start();
        int last = frame;
        int root = -1;
        for (int i = 0; i < 4; i++)
        {
            int next = world.Add(RigidMotion.Dynamic, [Unit], new(i + 1, 10, 0));
            int weld = world.AddWeld(last, next, new(i + .5f, 10, 0), breakTorque: i == 0 ? 140 : float.PositiveInfinity);
            if (i == 0) root = weld;
            last = next;
        }
        Run(world, 300);
        // The load arrives at once and swings to 125 before it settles. Four blocks of mass one: a moment of 0.5 + 1.5 + 2.5 + 3.5 lengths at the wall.
        Assert.Equal(8 * 9.81f, world.Joint(root).Torque, 1.5f);
        Assert.Equal(4 * 9.81f, world.Joint(root).Force, .2f);
        Assert.True(world[last].Position.Y > 9.93f, $"{world[last].Position}");
        int weight = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: 4)], new(4, 11, 0));
        Run(world, 60);
        Assert.True(world.Joint(root).Broken && world[weight].Position.Y < 9);
    }

    [Fact]
    public void AMotorCarriesABodyToItsTargetWithinItsStrength()
    {
        var (world, _) = Start();
        int hand = world.Add(RigidMotion.Kinematic, [RigidShape.Sphere(.1f)], new(0, 2, 0));
        int crate = world.Add(RigidMotion.Dynamic, [Unit], new(2, 2, 0));
        int grip = world.AddMotor(hand, crate, 60, 20);
        world.MoveMotor(grip, new(1, 1, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1));
        Run(world, 200);
        // The spring sags by g / (2π · hertz)².
        Assert.True(Vector3.Distance(new(1, 3 - 9.81f / 631.7f, 0), world[crate].Position) < .01f, $"{world[crate].Position}");
        Assert.Equal(MathF.Cos(.5f), world[crate].Orientation.W, .01f);
        Assert.Equal(9.81f, world.Joint(grip).Force, .1f);
        world.SetVelocity(hand, new(1, 0, 0));
        Run(world, 120);
        Assert.Equal(3, world[crate].Position.X, .1f);
        // A wall in the way holds the crate, and the hand goes on.
        world.Add(RigidMotion.Static, [RigidShape.Box(new(.5f, 4, 4))], new(5, 2, 0));
        Run(world, 240);
        Assert.InRange(world[crate].Position.X, 3.5f, 4.1f);
        Assert.InRange(world.Joint(grip).Force, 0, 60.1f);
        // Too heavy to lift.
        world.SetVelocity(hand, default);
        int rock = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f, density: 20)], new(-5, 5, 0));
        world.AddMotor(hand, rock, 60, 20);
        Run(world, 60);
        Assert.True(world[rock].Position.Y < 3);
    }

    [Fact]
    public void ABrokenWeldAndSliderPullBackIntoPlace()
    {
        var (world, frame) = Start(Vector3.Zero);
        int a = world.Add(RigidMotion.Dynamic, [Unit], new(1, 10, 0)), b = world.Add(RigidMotion.Dynamic, [Unit], new(-1, 10, 0));
        int weld = world.AddWeld(frame, a, new(.5f, 10, 0)), slide = world.AddSlider(frame, b, new(-.5f, 10, 0), Vector3.UnitZ, -1, 1);
        world.BreakJoint(weld);
        world.BreakJoint(slide);
        world.SetVelocity(a, new(1, 1, 0), new(0, 1, 1));
        world.SetVelocity(b, new(-1, 1, 0), new(1, 0, 1));
        Run(world, 40);
        Assert.True(world.Joint(weld).Drift > .5f);
        world.SetVelocity(a, default);
        world.SetVelocity(b, default);
        world.RepairJoint(weld);
        world.RepairJoint(slide);
        Run(world, 200);
        foreach (int id in new[] { weld, slide })
        {
            var state = world.Joint(id);
            Assert.True(state is { Reseating: false, Drift: < .01f, AngularDrift: < .01f }, $"{state}");
        }
    }

    // Light rods on long levers. A solver that treats the point and the turn apart makes them shake.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LongWeldedArmsStayStill(bool lift)
    {
        var (world, last) = Start();
        int slide = -1;
        for (int i = 0; i < 5; i++)
        {
            bool up = i % 2 == 0;
            var at = new Vector3(.5f + (i + 1) / 2 * 1.2f, 10 + (i + 2) / 2 * 1.2f, 0) + (up ? new Vector3(0, -.6f, 0) : new Vector3(-.6f, 0, 0));
            int rod = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.5f, .1f, rotation: up ? null : Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2))], at);
            var joint = at - (up ? new Vector3(0, .6f, 0) : new Vector3(.6f, 0, 0));
            if (i == 0 && lift)
            {
                slide = world.AddSlider(last, rod, joint, Vector3.UnitY, -1, 1);
                world.DriveSlider(slide, .5f, 3, 1, 100);
            }
            else world.AddWeld(last, rod, joint);
            last = rod;
        }
        Run(world, 240);
        float shake = 0;
        for (int i = 0; i < 240; i++)
        {
            world.Step();
            shake = MathF.Max(shake, world[last].Velocity.Length());
        }
        Assert.True(shake < .02f, $"{shake}");
        for (int i = 0; i < world.JointCount; i++)
        {
            var state = world.Joint(i);
            Assert.True(state is { Drift: < .005f, AngularDrift: < .01f }, $"{state}");
        }
        // The spring sags by g / (2π · hertz)² for one rod, and it carries five.
        if (lift) Assert.Equal(.5f - 5 * .0276f, world.Joint(slide).Length, .005f);
    }
}
