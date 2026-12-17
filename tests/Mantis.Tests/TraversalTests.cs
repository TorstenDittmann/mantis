using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class TraversalTests
{
    private static readonly Vector3 Half = new(.25f, .75f, .25f);
    private static readonly PhysicsBox Floor = PhysicsBox.FromBounds(new(-100, -1, -100), new(100, 0, 100));
    private static readonly WalkRamp Ramp = new(new(0, -2), new(4, 2), 0, new(.5f, 0));
    private static void Near(float expected, float observed) =>
        Assert.InRange(MathF.Abs(expected - observed), 0, CharacterMotor.ContactTolerance);

    [Theory]
    [InlineData(1, 1, 1, -900, 900)]
    [InlineData(1, 2, .5, -900, 0)]
    [InlineData(1, 1, 0, 0, 0)]
    public void OpposingBoxesCannotCrossAndPreserveMomentum(float m1, float m2, float bounce, float vx, float other)
    {
        for (int i = 0; i < 300; i++)
        {
            var a = new MovingBox(new(new(-7, 0, 0), Half), new(900, 0, 5));
            var b = new MovingBox(new(new(7, 0, 0), Half), new(-900, 0, 5));
            var c = Physics3D.MovePair(ref a, m1, ref b, m2, restitution: bounce);
            Assert.True(c.Blocked);
            Assert.Equal(1800, c.ImpactSpeed);
            Assert.Equal(-Vector3.UnitX, c.Normal);
            Near(vx, a.Velocity.X);
            Near(other, b.Velocity.X);
            Near(5, a.Velocity.Z);
            Near(5 * Physics3D.TickSeconds, b.Bounds.Center.Z);
            Near(900 * (m1 - m2), a.Velocity.X * m1 + b.Velocity.X * m2);
            Assert.True(a.Bounds.Max.X <= b.Bounds.Min.X + CharacterMotor.ContactTolerance);
        }
    }

    [Fact]
    public void SeparatingOverlapCorrectsPositionWithoutPullingTheBodiesTogether()
    {
        var a = new MovingBox(new(new(.25f, 0, 0), Half), new(1, 0, 0));
        var b = new MovingBox(new(Vector3.Zero, Half), new(-1, 0, 0));
        var contact = Physics3D.MovePair(ref a, 1, ref b, 3, seconds: .125f);
        Assert.Equal(0, contact.ImpactSpeed);
        Near(.25f + .1875f + .125f, a.Bounds.Center.X);
        Near(-.0625f - .125f, b.Bounds.Center.X);
    }

    [Fact]
    public void ThinMovingWallPushesAStationaryActorOverTheRemainingTime()
    {
        var wall = new MovingBox(new(new(-10, 0, 0), new(.01f, 4, 4)), new(1200, 0, 0));
        var p = Vector3.Zero;
        var v = Vector3.Zero;
        var c = Physics3D.MoveWithPlatforms(ref p, ref v, Half, [], [wall]);
        Assert.True(c.Blocked);
        Near(10.26f, p.X);
        Near(1200, v.X);
        Assert.Equal(Vector3.UnitX, c.Normal);
    }

    [Fact]
    public void ReversingElevatorCarriesAStationaryRiderWithoutAccumulatingSpeed()
    {
        var rider = new CharacterMotor(Vector3.Zero, Half);
        var deck = new PhysicsBox(new(0, -.25f, 0), new(2, .25f, 2));
        Assert.True(rider.Traverse(default, [], [new(deck, Vector3.Zero)]).Grounded);
        for (int i = 0; i < 240; i++)
        {
            var v = new Vector3(3.75f, i % 60 < 30 ? 7.5f : -7.5f, 0);
            var h = rider.Traverse(default, [], [new(deck, v)]);
            deck = deck with { Center = deck.Center + v * Physics3D.TickSeconds };
            Assert.True(h.Grounded);
            Near(deck.Center.X, rider.Feet.X);
            Near(deck.Max.Y, rider.Feet.Y);
            Near(v.X, rider.Velocity.X);
            Near(v.Y, rider.Velocity.Y);
        }
        rider.Traverse(default, [], [new(deck, Vector3.UnitX)], jumpSpeed: 5);
        Assert.False(rider.Grounded);
        Near(1, rider.Velocity.X);
        Assert.True(rider.Feet.Y > deck.Max.Y);
    }

    [Theory]
    [InlineData(.25f, false, true)]
    [InlineData(.375f, false, false)]
    [InlineData(.25f, true, false)]
    public void ClimbingRespectsRiserHeightAndOverheadClearance(float rise, bool ceiling, bool climbs)
    {
        var walker = new CharacterMotor(Vector3.Zero, Half);
        var ledge = PhysicsBox.FromBounds(new(1, 0, -5), new(3, rise, 5));
        var roof = PhysicsBox.FromBounds(new(-1, 1.6f, -5), new(4, 2, 5));
        PhysicsBox[] solids = ceiling ? [Floor, ledge, roof] : [Floor, ledge];
        walker.Traverse(default, solids);
        for (int i = 0; i < 30; i++)
            walker.Traverse(new(3, 0), solids, stepHeight: .25f, acceleration: 300);
        Near(climbs ? rise : 0, walker.Feet.Y);
        Near(climbs ? 1.5f : .75f, walker.Feet.X);
        Assert.True(walker.Grounded);
    }

    [Fact]
    public void WalksAPlaneBothWaysAndStaysStillAtRest()
    {
        var walker = new CharacterMotor(new(1, .5f, 0), Half);
        var contact = walker.Traverse(default, [], ramps: [Ramp]);
        Assert.True(contact.Grounded);
        Assert.Equal(Ramp.Normal, contact.Normal);
        for (int i = 0; i < 120; i++)
        {
            float vx = i < 30 ? 3 : i < 90 ? 0 : -3;
            var h = walker.Traverse(new(vx, 0), [], ramps: [Ramp], acceleration: 300);
            Assert.True(h.Grounded);
            Near(walker.Feet.X * .5f, walker.Feet.Y);
        }
        Near(1, walker.Feet.X);
        Near(.5f, walker.Feet.Y);
    }

    [Fact]
    public void FastFallRespectsTheRampFootprintAndPermitsPassageFromBelow()
    {
        foreach (float z in new[] { 0, 3 })
        {
            var walker = new CharacterMotor(new(2, 10, z), Half);
            var hit = walker.Traverse(default, [], ramps: [Ramp], gravity: 60000);
            Assert.Equal(z == 0, hit.Grounded);
            if (z == 0) Near(1, walker.Feet.Y);
            else Assert.True(walker.Feet.Y < 0);
        }
        var jumper = new CharacterMotor(new(2, 0, 0), Half);
        jumper.Traverse(default, [Floor]);
        jumper.Traverse(default, [Floor], ramps: [Ramp], jumpSpeed: 90);
        Assert.True(jumper.Feet.Y > 1 && !jumper.Grounded);
    }

    [Fact]
    public void StairLiftUsesTheRiserHeightUnderAnOverhang()
    {
        var ledge = PhysicsBox.FromBounds(new(1, 0, -5), new(3, .125f, 5));
        var roof = PhysicsBox.FromBounds(new(1, 1.75f, -5), new(3, 2, 5));
        var walker = new CharacterMotor(Vector3.Zero, Half);
        walker.Traverse(default, [Floor]);
        for (int i = 0; i < 30; i++)
            walker.Traverse(new(3, 0), [Floor, ledge, roof], stepHeight: .5f, acceleration: 300);
        Near(.125f, walker.Feet.Y);
        Near(1.5f, walker.Feet.X);
    }

    [Fact]
    public void RampEntranceAndExitCanFallBetweenTicks()
    {
        var walker = new CharacterMotor(new(-.03f, 0, 0), Half);
        walker.Traverse(default, [Floor]);
        for (int i = 0; i < 81; i++)
        {
            walker.Traverse(new(3, 0), [Floor], ramps: [Ramp], acceleration: 300);
            Near(MathF.Min(2, walker.Feet.X * .5f), walker.Feet.Y);
        }
        walker.Traverse(new(3, 0), [Floor], ramps: [Ramp], acceleration: 300);
        Assert.False(walker.Grounded);
        Assert.True(walker.Feet.Y < 2);
    }

    [Fact]
    public void StoppingAtAWallOnARampRemovesUpwardSpeed()
    {
        var walker = new CharacterMotor(new(.74f, .37f, 0), Half);
        var wall = PhysicsBox.FromBounds(new(1, 0, -2), new(2, 4, 2));
        walker.Traverse(default, [wall], ramps: [Ramp]);
        for (int i = 0; i < 3; i++)
        {
            walker.Traverse(new(3, 0), [wall], ramps: [Ramp], acceleration: 300);
            Near(.75f, walker.Feet.X);
            Near(.375f, walker.Feet.Y);
            Near(0, walker.Velocity.Y);
            Assert.True(walker.Grounded);
        }
    }

    [Fact]
    public void GrazingCornersTransferNoMomentumButEndOfTickImpactsDo()
    {
        var a = new MovingBox(new(new(-1, 0, 0), Half), new(60, 0, 60));
        var b = new MovingBox(new(Vector3.Zero, Half), Vector3.Zero);
        Assert.False(Physics3D.MovePair(ref a, 1, ref b, 1).Hit);
        Assert.Equal(Vector3.Zero, b.Velocity);
        a = new(new(new(-1, 0, 0), Half), new(1, 0, 0));
        Assert.True(Physics3D.MovePair(ref a, 1, ref b, 1, seconds: .5f).Hit);
        Near(.5f, b.Velocity.X);
    }

    [Fact]
    public void InvalidGeometryAndParametersAreRejectedBeforeMovement()
    {
        var motor = new CharacterMotor(Vector3.Zero, Half);
        Assert.Throws<ArgumentOutOfRangeException>(() => motor.Traverse(default, [], stepHeight: -1));
        Assert.Throws<ArgumentException>(() => motor.Traverse(default, [], platforms: [default]));
        Assert.Throws<ArgumentException>(() => motor.Traverse(default, [], ramps: [default]));
        Assert.Throws<ArgumentException>(() => new WalkRamp(default, Vector2.One, 0, new(2, 0)));
        Assert.Equal(Vector3.Zero, motor.Feet);
    }
}
