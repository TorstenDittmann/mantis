using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class InterpolationTests
{
    [Fact]
    public void BlendTracksTimeBetweenTicksOnAFastDisplay()
    {
        var clock = new FixedClock(60);
        var frame = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 144);
        Assert.Equal(0, clock.Blend);
        Assert.Equal(0, clock.Advance(frame));
        Assert.Equal(60 / 144f, clock.Blend, 3);
        Assert.Equal(0, clock.Advance(frame));
        Assert.Equal(120 / 144f, clock.Blend, 3);
        Assert.Equal(1, clock.Advance(frame));
        Assert.Equal(36 / 144f, clock.Blend, 3);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(165)]
    [InlineData(240)]
    public void BlendStaysWithinOneTickAndKeepsTheTickCount(int hz)
    {
        var clock = new FixedClock(60);
        long last = 0;
        int ticks = 0;
        for (int frame = 1; frame <= hz * 4; frame++)
        {
            long now = frame * TimeSpan.TicksPerSecond / hz;
            ticks += clock.Advance(TimeSpan.FromTicks(now - last));
            last = now;
            Assert.InRange(clock.Blend, 0, 1);
            Assert.NotEqual(1, clock.Blend);
        }
        Assert.Equal(240, ticks);
    }

    [Fact]
    public void AGameAlwaysReceivesTheBlendAndACaptureDrawsTheWholeTick()
    {
        var game = new Probe();
        Assert.Equal(.25f, game.Draw(true, 1, 0, .25f).HdrExposure);
        Assert.Equal(1, game.Draw(true, 1, 0).HdrExposure);
    }

    [Fact]
    public void TheClockOfAPictureRunsFromThePreviousTickToTheCurrentOne()
    {
        var game = new Probe();
        game.Reset();
        // Before the first tick there is no earlier moment to show.
        Assert.Equal(0, game.At(0));
        Assert.Equal(0, game.At(1));
        for (int i = 0; i < 3; i++) game.Step(GameInput.None);
        Assert.Equal(2, game.At(0));
        Assert.Equal(2.25, game.At(.25f));
        Assert.Equal(3, game.At(1));
    }

    [Fact]
    public void BonesAndPosesBlendBetweenTicksAndKeepTheEndsExact()
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1);
        Bone a = new("hip", -1, new(0, 1, 0), Quaternion.Identity, Vector3.One), b = new("hip", -1, new(2, 1, 0), turn, new(3));
        Assert.Equal(a, Bone.Lerp(a, b, 0));
        Assert.Equal(b, Bone.Lerp(a, b, 1));
        // A quaternion and its negative are the same turn. The blend takes the short way.
        foreach (var end in new[] { b, b with { Rotation = -turn } })
        {
            var half = Bone.Lerp(a, end, .5f);
            Assert.Equal(new Vector3(1, 1, 0), half.Translation);
            Assert.Equal(new Vector3(2), half.Scale);
            Assert.Equal(1, MathF.Abs(Quaternion.Dot(half.Rotation, Quaternion.CreateFromAxisAngle(Vector3.UnitY, .5f))), 4);
        }

        JointPose from = new(Vector3.Zero, Quaternion.Identity), to = new(new(0, 4, 0), turn);
        Assert.Equal(from, JointPose.Lerp(from, to, 0));
        Assert.Equal(to, JointPose.Lerp(from, to, 1));
        Assert.Equal(new Vector3(0, 1, 0), JointPose.Lerp(from, to, .25f).Position);
    }

    // Reports the blend it drew through an otherwise unused scene field.
    private sealed class Probe : Game.Game
    {
        public double At(float blend) => TickAt(blend);
        public override string Title => "Interpolation probe";
        public override bool IsComplete => false;
        public override JsonObject State => new();
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new() { HdrExposure = blend };
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
    }
}
