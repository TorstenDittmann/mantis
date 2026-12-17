using Mantis.Core;
using Mantis.LockedGate;
using Xunit;

namespace Mantis.Tests;

public class SessionTests
{
    [Theory]
    [InlineData(24)]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(90)]
    [InlineData(144)]
    [InlineData(240)]
    public void FrameRateDoesNotAffectStatesOrOrderedEvents(int fps)
    {
        var expected = new List<(GateState State, GateEvent[] Events)>();
        GateSession.Reference.Play(new GateGame(), 225,
            (world, _) => expected.Add((world.State, world.Events.ToArray())));

        var session = new GateSession();
        var clock = new FixedClock(GateGame.TicksPerSecond);
        long last = 0;
        int simulated = 0;
        for (int frame = 1; frame <= fps * 4; frame++)
        {
            long now = frame * TimeSpan.TicksPerSecond / fps;
            int ticks = clock.Advance(TimeSpan.FromTicks(now - last));
            simulated += ticks;
            last = now;
            while (ticks-- > 0 && session.Step())
            {
                var current = expected[session.Game.Tick];
                Assert.Equal(current.State, session.Game.State);
                Assert.Equal(current.Events, session.Game.Events.ToArray());
            }
        }
        Assert.Equal(240, simulated);
        Assert.True(session.Game.IsComplete);
        Assert.Equal(225, session.Game.Tick);
    }

    [Fact]
    public void TakeoverReplacesUpcomingInputsUntilSeekingBack()
    {
        var session = new GateSession();
        session.Seek(164);
        Assert.Equal("opening", session.Feedback);
        session.Step(GateInput.None);
        Assert.Null(session.Feedback);
        Assert.Equal(2, session.Game.State.X);
        Assert.Equal(GatePhase.Open, session.Game.State.Gate);
        session.Seek(165);
        Assert.Equal(3, session.Game.State.X);
        session.SetReplay([new(1, GateInput.South), new(3, GateInput.North)]);
        Assert.Equal(0, session.Game.Tick);
        session.Seek(session.LastTick);
        Assert.Equal(3, session.Game.Tick);
        Assert.Equal(KeyStatus.Held, session.Game.State.Key);
    }

    [Fact]
    public void StopOnEventKeepsAllEventsFromItsTick()
    {
        var game = new GateGame();
        GateSession.Reference.Play(game, 225, stopOn: ev => ev.Kind == "gate-opened");
        Assert.Equal(165, game.Tick);
        Assert.Equal(["gate-opened", "moved"], game.Events.ToArray().Select(e => e.Kind));
    }
}
