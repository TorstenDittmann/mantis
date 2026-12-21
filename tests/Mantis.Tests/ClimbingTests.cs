using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class ClimbingTests
{
    private static readonly Vector3 Half = new(.25f, .75f, .25f);
    private static readonly ClimbSettings Body = ClimbSettings.Default;
    private static readonly PhysicsBox Floor = PhysicsBox.FromBounds(new(-100, -1, -100), new(100, 0, 100));
    private const float Grip = 1e-4f;

    public enum Attempt { Success, Blocked, Cancelled, Interrupted }

    // Prescribed boxes advanced once per tick after the character, as a game would.
    private sealed class Course(PhysicsBox[] solids, MovingBox[] platforms, Func<int, int, Vector3> velocity)
    {
        public PhysicsBox[] Solids { get; } = solids;
        public MovingBox[] Platforms { get; } = platforms;

        public void Prepare(int tick)
        {
            for (int i = 0; i < Platforms.Length; i++)
                Platforms[i] = Platforms[i] with { Velocity = velocity(i, tick) };
        }

        public void Advance()
        {
            for (int i = 0; i < Platforms.Length; i++)
            {
                var p = Platforms[i];
                Platforms[i] = p with { Bounds = p.Bounds with { Center = p.Bounds.Center + p.Velocity * Physics3D.TickSeconds } };
            }
        }

        public IEnumerable<PhysicsBox> Colliders => Solids.Concat(Platforms.Select(p => p.Bounds));
    }

    private sealed record Trace(List<TraversalStep> Steps, List<Vector3> Feet, List<Vector3> Carrier, CharacterMotor Motor, Course Course)
    {
        // Feet relative to the first platform after a tick: constant while it carries the character.
        public Vector3 Offset(int tick) => Feet[tick] - Carrier[tick];

        public List<TraversalEvent> Events => Steps.Select(s => s.Event).Where(e => e != TraversalEvent.None).ToList();
    }

    private static Trace Run(Vector3 feet, Course course, int ticks, Func<int, CharacterMotor, TraversalInput> input)
    {
        var motor = new CharacterMotor(feet, Half);
        var steps = new List<TraversalStep>();
        var trace = new List<Vector3>();
        var carrier = new List<Vector3>();
        for (int tick = 0; tick < ticks; tick++)
        {
            course.Prepare(tick);
            var step = motor.Move(input(tick, motor), course.Solids, course.Platforms);
            course.Advance();
            steps.Add(step);
            trace.Add(motor.Feet);
            carrier.Add(course.Platforms.Length > 0 ? course.Platforms[0].Bounds.Center : default);
            NoOverlap(motor, course);
            AnimationAgrees(motor, step, course);
        }
        return new(steps, trace, carrier, motor, course);
    }

    private static void NoOverlap(CharacterMotor motor, Course course)
    {
        var min = motor.Feet - Half with { Y = 0 } + new Vector3(.001f);
        var max = motor.Feet + Half with { Y = 2 * Half.Y } - new Vector3(.001f);
        foreach (var box in course.Colliders)
            Assert.False(min.X < box.Max.X && max.X > box.Min.X && min.Y < box.Max.Y && max.Y > box.Min.Y &&
                         min.Z < box.Max.Z && max.Z > box.Min.Z, $"Character at {motor.Feet} overlaps {box}.");
    }

    // Pose two-bone arms from the shoulders to the reported grips. Every held grip must lie on a collider surface
    // and within reach, so the animation never shows a hand in the air or a stretched arm.
    private static void AnimationAgrees(CharacterMotor motor, TraversalStep step, Course course)
    {
        Assert.Equal(motor.Mode, step.Mode);
        Assert.Equal(motor.Hands, step.Hands);
        if (motor.Mode is TraversalMode.Hanging or TraversalMode.Climbing) Assert.True(step.Hands.Holding);
        if (!step.Hands.Holding)
        {
            if (motor.Mode == TraversalMode.Walking) Assert.Equal(default, step.Hands);
            return;
        }
        var normal = step.Hands.Normal;
        var right = Vector3.Cross(Vector3.UnitY, normal) * (Body.HandSpacing * .5f);
        var chest = motor.Feet + Vector3.UnitY * Body.ShoulderHeight;
        foreach (var (shoulder, hand) in new[] { (chest - right, step.Hands.Left), (chest + right, step.Hands.Right) })
        {
            var arm = TwoBonePose.Solve(shoulder, hand, -Vector3.UnitY, Body.ArmLength * .5f, Body.ArmLength * .5f);
            Assert.InRange(Vector3.Distance(arm.End, hand), 0, Grip);
            Assert.Contains(course.Colliders, box => OnFace(hand, normal, box));
        }
    }

    private static bool OnFace(Vector3 hand, Vector3 normal, PhysicsBox box)
    {
        int axis = normal.X != 0 ? 0 : 2, across = 2 - axis;
        float face = normal[axis] > 0 ? box.Max[axis] : box.Min[axis];
        return MathF.Abs(hand[axis] - face) <= Grip && hand.Y >= box.Min.Y - Grip && hand.Y <= box.Max.Y + Grip &&
               hand[across] >= box.Min[across] - Grip && hand[across] <= box.Max[across] + Grip;
    }

    private static void Near(float expected, float observed, float tolerance = .001f) =>
        Assert.InRange(MathF.Abs(expected - observed), 0, tolerance);

    // A hovering block whose west face the character grabs, with a crate riding on its top.
    private static Course Elevator(Attempt attempt, Vector3 drift)
    {
        var block = new PhysicsBox(new(1.5f, 1.2f, 0), new(1, .6f, 3));
        var crate = attempt switch
        {
            Attempt.Blocked => new PhysicsBox(new(1, 2.1f, 0), new(.4f, .3f, .4f)),
            Attempt.Interrupted => new PhysicsBox(new(2, 2.1f, 0), new(.4f, .3f, .4f)),
            _ => new PhysicsBox(new(1, 2.1f, 2.4f), new(.4f, .3f, .4f))
        };
        return new([Floor], [new(block, drift), new(crate, drift)], (i, tick) => i == 0 ? drift : drift + attempt switch
        {
            // The crate leaves the path only after a few refused attempts.
            Attempt.Blocked when tick >= 100 => new(0, 0, 1.5f),
            // The crate slides into the climber during the rise.
            Attempt.Interrupted when tick is >= 40 and < 90 => new(-2, 0, 0),
            _ => Vector3.Zero
        });
    }

    private static TraversalInput Script(Attempt attempt, int tick, CharacterMotor motor)
    {
        if (motor.Mode == TraversalMode.Walking && tick < 40) return new(new(3, 0), Grab: true);
        if (attempt == Attempt.Cancelled && tick == 60) return new(default, Drop: true);
        if (attempt == Attempt.Cancelled && tick is > 60 and < 90) return default;
        return tick >= 40 && motor.Mode != TraversalMode.Walking ? new(new(3, 0)) : default;
    }

    [Theory]
    [InlineData(Attempt.Success, 0, 0)]
    [InlineData(Attempt.Success, .3f, -.75f)]
    [InlineData(Attempt.Blocked, 0, 0)]
    [InlineData(Attempt.Blocked, .3f, -.75f)]
    [InlineData(Attempt.Cancelled, 0, 0)]
    [InlineData(Attempt.Cancelled, .3f, -.75f)]
    [InlineData(Attempt.Interrupted, 0, 0)]
    [InlineData(Attempt.Interrupted, .3f, -.75f)]
    public void LedgeAttemptsOnAMovingBlockAreRepeatableAndAnimatable(Attempt attempt, float rise, float slide)
    {
        var drift = new Vector3(0, rise, slide);
        var first = Run(Vector3.Zero, Elevator(attempt, drift), 240, (t, m) => Script(attempt, t, m));
        var again = Run(Vector3.Zero, Elevator(attempt, drift), 240, (t, m) => Script(attempt, t, m));
        Assert.Equal(first.Feet, again.Feet);
        Assert.Equal(first.Steps, again.Steps);

        var events = first.Events;
        Assert.Equal(TraversalEvent.Grabbed, events[0]);
        var block = first.Course.Platforms[0].Bounds;
        int grabbed = first.Steps.FindIndex(s => s.Event == TraversalEvent.Grabbed);
        int started = first.Steps.FindIndex(s => s.Event == TraversalEvent.MantleStarted);
        int finished = first.Steps.FindIndex(s => s.Event == TraversalEvent.Mantled);
        Assert.InRange(grabbed, 0, 10);
        Assert.InRange(started, 40, 239);
        switch (attempt)
        {
            case Attempt.Success:
                Assert.Equal([TraversalEvent.Grabbed, TraversalEvent.MantleStarted, TraversalEvent.Mantled], events);
                break;
            case Attempt.Blocked:
                int refused = first.Steps.Count(s => s.Event == TraversalEvent.Blocked);
                Assert.InRange(refused, 60, 100);
                // Each refusal keeps the hang. The mantle starts once the crate has slid off the path.
                Assert.All(first.Steps.Skip(grabbed).Take(started - grabbed), s => Assert.Equal(TraversalMode.Hanging, s.Mode));
                Assert.InRange(started, 100, 140);
                Assert.Equal(TraversalEvent.Mantled, events[^1]);
                break;
            case Attempt.Cancelled:
                Assert.Equal([TraversalEvent.Grabbed, TraversalEvent.MantleStarted, TraversalEvent.Cancelled,
                    TraversalEvent.MantleStarted, TraversalEvent.Mantled], events);
                // Back on the hang with both hands on the edge, still riding the block.
                Assert.All(first.Steps.Skip(61).Take(29), s => Assert.Equal(TraversalMode.Hanging, s.Mode));
                break;
            case Attempt.Interrupted:
                Assert.Equal([TraversalEvent.Grabbed, TraversalEvent.MantleStarted, TraversalEvent.Interrupted], events);
                Assert.Equal(TraversalMode.Walking, first.Motor.Mode);
                Assert.True(first.Motor.Grounded);
                Near(0, first.Motor.Feet.Y, CharacterMotor.ContactTolerance);
                Assert.True(first.Motor.Feet.X < block.Min.X);
                return;
        }

        // The hands let go part way up and the feet finish on top of the block, which keeps carrying them.
        Assert.Contains(first.Steps.Skip(started).Take(finished - started), s => !s.Hands.Holding);
        Assert.True(first.Steps[started].Hands.Holding);
        Assert.Equal(TraversalMode.Walking, first.Motor.Mode);
        Assert.True(first.Motor.Grounded);
        Near(block.Max.Y, first.Motor.Feet.Y, CharacterMotor.ContactTolerance);
        Near(block.Min.X + Half.X, first.Motor.Feet.X);
        Near(first.Offset(grabbed).Z, first.Offset(239).Z);
        Near(drift.Z, first.Motor.Velocity.Z);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(.4f)]
    public void ClimbsAWallToTheLedgeAndMantlesOntoIt(float slide)
    {
        var wall = PhysicsBox.FromBounds(new(.5f, 0, -2), new(1.5f, 4, 2));
        var course = new Course([Floor], [new(wall, default)], (_, _) => new(0, 0, slide));
        var trace = Run(Vector3.Zero, course, 260, (tick, motor) =>
            tick > 20 && motor.Mode == TraversalMode.Walking ? default : new(new(3, 0), Grab: true));
        Assert.Equal([TraversalEvent.Grabbed, TraversalEvent.ReachedLedge, TraversalEvent.MantleStarted,
            TraversalEvent.Mantled], trace.Events);
        int grabbed = trace.Steps.FindIndex(s => s.Event == TraversalEvent.Grabbed);
        int reached = trace.Steps.FindIndex(s => s.Event == TraversalEvent.ReachedLedge);
        Assert.Equal(TraversalMode.Climbing, trace.Steps[grabbed].Mode);
        // 1.2 units per second from the floor until the hands reach the top.
        float reach = Body.ShoulderHeight + MathF.Sqrt(Body.ArmLength * Body.ArmLength - Half.X * Half.X);
        Near(4 - reach, trace.Feet[reached].Y, CharacterMotor.ContactTolerance);
        Assert.InRange(reached - grabbed, (4 - reach) / Body.ClimbSpeed * 60, (4 - reach) / Body.ClimbSpeed * 60 + 2);
        Near(4, trace.Motor.Feet.Y, CharacterMotor.ContactTolerance);
        Near(.75f, trace.Motor.Feet.X);
        Near(trace.Offset(grabbed).Z, trace.Offset(259).Z);
        Assert.True(trace.Motor.Grounded);
    }

    [Fact]
    public void ClimbingStopsAtTheWallSideAndReleasesOnTheFloor()
    {
        var wall = PhysicsBox.FromBounds(new(.5f, 0, -2), new(1.5f, 4, 2));
        var trace = Run(Vector3.Zero, new([Floor, wall], [], (_, _) => default), 260, (tick, _) => tick switch
        {
            < 60 => new(new(3, 0), Grab: true),
            < 180 => new(new(0, -3)),
            _ => new(new(-3, 0))
        });
        Assert.Equal([TraversalEvent.Grabbed, TraversalEvent.Released], trace.Events);
        // Sideways along the face until the near hand reaches the corner.
        Near(-2 + Body.HandSpacing * .5f, trace.Feet[179].Z, CharacterMotor.ContactTolerance);
        Assert.True(trace.Feet[179].Y > .5f);
        Assert.Equal(TraversalMode.Walking, trace.Motor.Mode);
        Assert.True(trace.Motor.Grounded);
        Near(0, trace.Motor.Feet.Y, CharacterMotor.ContactTolerance);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LowWallIsMantledFromTheGroundUnlessTheTopIsOccupied(bool occupied)
    {
        var wall = PhysicsBox.FromBounds(new(1, 0, -3), new(3, 1, 3));
        var crate = PhysicsBox.FromBounds(new(1.2f, 1, -.5f), new(1.8f, 1.6f, .5f));
        PhysicsBox[] solids = occupied ? [Floor, wall, crate] : [Floor, wall];
        var trace = Run(Vector3.Zero, new(solids, [], (_, _) => default), 90, (_, _) => new(new(3, 0), Grab: true));
        if (occupied)
        {
            Assert.All(trace.Events, e => Assert.Equal(TraversalEvent.Blocked, e));
            Assert.True(trace.Events.Count > 60);
            Near(.75f, trace.Motor.Feet.X, CharacterMotor.ContactTolerance);
            Near(0, trace.Motor.Feet.Y, CharacterMotor.ContactTolerance);
            return;
        }
        Assert.Equal([TraversalEvent.MantleStarted, TraversalEvent.Mantled], trace.Events.Take(2));
        Assert.True(trace.Motor.Grounded);
        Near(1, trace.Motor.Feet.Y, CharacterMotor.ContactTolerance);
        Assert.True(trace.Motor.Feet.X > 1.25f);
    }

    [Fact]
    public void WalkingIntoAWallWithoutGrabStaysOnTheGround()
    {
        var wall = PhysicsBox.FromBounds(new(1, 0, -3), new(3, 1, 3));
        var trace = Run(Vector3.Zero, new([Floor, wall], [], (_, _) => default), 60, (_, _) => new(new(3, 0)));
        Assert.Empty(trace.Events);
        Near(.75f, trace.Motor.Feet.X, CharacterMotor.ContactTolerance);
    }

    [Fact]
    public void ShimmyStopsWhereTheEdgeEndsAndALedgeThatDisappearsDropsTheCharacter()
    {
        var block = new PhysicsBox(new(1.5f, 1.2f, 0), new(1, .6f, 1));
        var course = new Course([Floor], [new(block, default)], (_, _) => new(0, .25f, 0));
        var trace = Run(Vector3.Zero, course, 120, (tick, motor) =>
            motor.Mode == TraversalMode.Walking && tick < 20 ? new(new(3, 0), Grab: true) : new(new(0, 2)));
        Assert.Equal([TraversalEvent.Grabbed], trace.Events);
        Assert.Equal(TraversalMode.Hanging, trace.Motor.Mode);
        Near(1 - Body.HandSpacing * .5f, trace.Motor.Feet.Z, CharacterMotor.ContactTolerance);

        // Removing the held platform, as when it breaks, lets go and falls for the rest of the tick.
        var motor = trace.Motor;
        var step = motor.Move(new(new(0, 2)), [Floor]);
        Assert.Equal(TraversalEvent.Interrupted, step.Event);
        Assert.Equal(TraversalMode.Walking, step.Mode);
        Assert.False(step.Hands.Holding);
        Assert.True(motor.Velocity.Y < .25f);
    }

    [Fact]
    public void StepAndTraverseReleaseAnyHold()
    {
        var wall = PhysicsBox.FromBounds(new(.5f, 0, -2), new(1.5f, 4, 2));
        var motor = new CharacterMotor(Vector3.Zero, Half);
        for (int i = 0; i < 30 && motor.Mode == TraversalMode.Walking; i++)
            motor.Move(new(new(3, 0), Grab: true), [Floor, wall]);
        Assert.Equal(TraversalMode.Climbing, motor.Mode);
        Assert.True(motor.Hands.Holding);
        motor.Traverse(default, [Floor, wall]);
        Assert.Equal(TraversalMode.Walking, motor.Mode);
        Assert.Equal(default, motor.Hands);
        Assert.Equal(Vector3.Zero, motor.WallNormal);
    }

    [Fact]
    public void InvalidClimbingSettingsAreRejected()
    {
        var motor = new CharacterMotor(Vector3.Zero, Half);
        Assert.Throws<ArgumentException>(() => motor.Move(default, [], settings: Body with { ArmLength = .2f }));
        Assert.Throws<ArgumentException>(() => motor.Move(default, [], settings: Body with { MantleHeight = 3 }));
        Assert.Throws<ArgumentException>(() => motor.Move(default, [], settings: Body with { ClimbSpeed = float.NaN }));
        Assert.Throws<ArgumentException>(() => motor.Move(new(new(float.NaN, 0)), []));
        Assert.Throws<ArgumentException>(() => motor.Move(default, [], [default]));
        Assert.Equal(Vector3.Zero, motor.Feet);
    }
}
