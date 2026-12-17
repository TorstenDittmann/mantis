using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class PhysicsTests
{
    private static readonly PhysicsBox Floor = PhysicsBox.FromBounds(new(-100, -1, -100), new(100, 0, 100));
    private static readonly PhysicsBox Wall = PhysicsBox.FromBounds(new(2, 0, -20), new(2.01f, 8, 20));
    private static readonly Vector3 Half = new(.5f);
    private static readonly Vector3 Gravity = new(0, -9.81f, 0);

    [Fact]
    public void SweptPlayerCannotTunnelThroughAThinWallAndKeepsItsTangentMotion()
    {
        Vector3 center = new(0, 1, 0), velocity = new(1800, 0, 120);
        var result = Physics3D.Move(ref center, ref velocity, Half, [Wall]);
        Assert.True(result.Blocked);
        Assert.Equal(-Vector3.UnitX, result.Normal);
        Assert.Equal(1.5f, center.X, 5);
        Assert.Equal(2, center.Z, 5);
        Assert.Equal(new Vector3(0, 0, 120), velocity);
        Assert.Equal(1800, result.ImpactSpeed);
    }

    [Fact]
    public void CollisionChoosesEarliestHitAndIntegratesTheRestOfTheStepAfterRebound()
    {
        Vector3 p = new(0, 5.5f, 0), v = new(0, -600, 0);
        var lower = new PhysicsBox(new(0, -3, 0), new(10, .1f, 10));
        var hit = Physics3D.Move(ref p, ref v, Half, [lower, Floor], restitution: .5f);
        Assert.True(hit.Grounded);
        Assert.Equal(3, p.Y, 4);
        Assert.Equal(300, v.Y);
    }

    [Fact]
    public void SlidingOnTheFloorStopsAtTheWallAndCanMoveAway()
    {
        Vector3 p = new(0, .5f, 0), v = new(240, -2, 0);
        var hit = Physics3D.Move(ref p, ref v, Half, [Wall, Floor]);
        Assert.True(hit.Grounded && hit.Blocked);
        Assert.Equal(new Vector3(1.5f, .5f, 0), p);
        Assert.Equal(Vector3.Zero, v);
        v = new Vector3(-60, 0, 0);
        Assert.False(Physics3D.Move(ref p, ref v, Half, [Wall, Floor]).Hit);
        Assert.Equal(.5f, p.X, 5);
    }

    [Fact]
    public void InitiallyOverlappingBodyIsPushedOutAndFrictionDoesNotReverseIt()
    {
        Vector3 p = new(0, .42f, 0), v = new(.1f, -1, .2f);
        var hit = Physics3D.Move(ref p, ref v, Half, [Floor], friction: .6f);
        Assert.True(hit.Grounded);
        Assert.Equal(new Vector3(0, .5f, 0), p);
        Assert.Equal(Vector3.Zero, v);
    }

    [Fact]
    public void OffCenterImpulseRotatesAndDampingSlowsTheBodyInFlight()
    {
        var body = new PhysicsBody(new Vector3(0, 4, 0), Half, mass: 2);
        body.ApplyImpulse(new(4, 0, 0), new(0, 4.5f, 0));
        Assert.Equal(2, body.Velocity.X);
        Assert.Equal(-6, body.AngularVelocity.Z, 5);
        body.Step([], Gravity, damping: .3f);
        Assert.InRange(body.Velocity.X, 1.9f, 1.999f);
        Assert.True(body.Velocity.Y < 0);
        Assert.NotEqual(Quaternion.Identity, body.Orientation);
        Assert.True(body.CollisionHalfSize.X > .5f);
    }

    [Fact]
    public void DebrisSettlesAboveTheFloorAndWakesAfterAnotherImpulse()
    {
        var body = new PhysicsBody(new(0, 2, 0), new(.3f, .1f, .2f));
        body.ApplyImpulse(new(6, 3, 4), new(.1f, 2, 0));
        for (int i = 0; i < 240; i++)
        {
            body.Step([Floor, Wall], Gravity);
            Assert.True(body.Center.Y + .0001f >= body.CollisionHalfSize.Y);
            Assert.True(body.Center.X + body.CollisionHalfSize.X <= 2.0001f);
        }
        Assert.True(body.Sleeping);
        var position = body.Center;
        body.Step([Floor], Gravity);
        Assert.Equal(position, body.Center);
        body.ApplyImpulse(new(0, 4, 0));
        Assert.False(body.Sleeping);
        body.Step([Floor], Gravity);
        Assert.True(body.Center.Y > position.Y);
    }

    [Fact]
    public void FixedStepsGiveIdenticalLongRunningResults()
    {
        var a = new PhysicsBody(new(0, 5, 0), Half);
        a.ApplyImpulse(new(4, 3, 2), new(.1f, 5.1f, 0));
        var b = a;
        for (int i = 0; i < 300; i++)
        {
            var expected = a.Step([Floor, Wall], Gravity);
            Assert.Equal(expected, b.Step([Floor, Wall], Gravity));
            Assert.Equal(a.Center, b.Center);
            Assert.Equal(a.Orientation, b.Orientation);
        }
    }
}
