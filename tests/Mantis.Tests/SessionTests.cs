using Mantis.Core;
using Mantis.Game;
using MantisProject;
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
        var expected = new List<(GateState State, GameEvent[] Events)>();
        var reference = new ProjectGame();
        reference.Replay.Play(reference, 225, (_, _) => expected.Add((reference.Room, reference.Events.ToArray())));

        var game = new ProjectGame();
        var session = new GameSession(game);
        var clock = new FixedClock(Simulation<GameInput, GateState, GameEvent>.TicksPerSecond);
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
                var current = expected[game.Tick];
                Assert.Equal(current.State, game.Room);
                Assert.Equal(current.Events, game.Events.ToArray());
            }
        }
        Assert.Equal(240, simulated);
        Assert.True(game.IsComplete);
        Assert.Equal(225, game.Tick);
    }

    [Fact]
    public void TakeoverReplacesUpcomingInputsUntilSeekingBack()
    {
        var game = new ProjectGame();
        var session = new GameSession(game);
        session.Seek(164);
        Assert.Equal("opening", game.Feedback);
        session.Step(GameInput.None);
        Assert.Equal(2, game.Room.X);
        Assert.Equal(GatePhase.Open, game.Room.Gate);
        session.Seek(165);
        Assert.Null(game.Feedback);
        Assert.Equal(3, game.Room.X);
    }

    [Fact]
    public void StopOnEventKeepsAllEventsFromItsTick()
    {
        var game = new ProjectGame();
        game.Replay.Play(game, 225, stopOn: ev => ev.Kind == "gate-opened");
        Assert.Equal(165, game.Tick);
        Assert.Equal(["gate-opened", "moved"], game.Events.ToArray().Select(e => e.Kind));
    }
}
