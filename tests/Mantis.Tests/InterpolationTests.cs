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
    public void GamesDrawWholeTicksUnlessTheyInterpolate()
    {
        var plain = new Probe(interpolates: false);
        Assert.False(plain.Interpolates);
        Assert.Equal(1, plain.Draw(true, 1, 0, .25f).HdrExposure);

        var smooth = new Probe(interpolates: true);
        Assert.True(smooth.Interpolates);
        Assert.Equal(.25f, smooth.Draw(true, 1, 0, .25f).HdrExposure);
    }

    // Reports the blend it drew through an otherwise unused scene field.
    private sealed class Probe(bool interpolates) : Game.Game
    {
        public override string Title => "Interpolation probe";
        public override bool IsComplete => false;
        public override JsonObject State => new();
        public override Replay<GameInput> Replay { get; } = new([]);
        public override bool Interpolates => interpolates;
        public override Scene Draw(bool is3D, float aspect, float yaw) => new() { HdrExposure = 1 };
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
            interpolates ? new() { HdrExposure = blend } : base.Draw(is3D, aspect, yaw, blend);
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
    }
}
