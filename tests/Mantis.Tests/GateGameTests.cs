using Mantis.LockedGate;
using Xunit;

namespace Mantis.Tests;

public class GateGameTests
{
    [Fact]
    public void IdleTickClearsPreviousEventsAndLeavesTheRoomUnchanged()
    {
        var game = new GateGame();
        var start = new GateState(2, 2, KeyStatus.OnFloor, GatePhase.Locked, null, false);
        Assert.Equal(start, game.State);
        Assert.Equal(0, game.Tick);
        Assert.True(game.Events.IsEmpty);

        game.Step(GateInput.Use);
        AssertEvents(game, new GateEvent("use-rejected", "gate", "missing-key"));
        Assert.True(game.Step());
        Assert.Equal(2, game.Tick);
        Assert.Equal(start, game.State);
        Assert.True(game.Events.IsEmpty);
    }

    [Theory]
    [InlineData(GateInput.North, 2, 1, GateInput.East)]
    [InlineData(GateInput.West, 1, 2, GateInput.West)]
    public void InteriorAndOuterWallsBlockMovement(GateInput move, int x, int y, GateInput intoWall)
    {
        var game = new GateGame();
        game.Step(move);
        Assert.Equal((x, y), (game.State.X, game.State.Y));

        game.Step(intoWall);
        Assert.Equal((x, y), (game.State.X, game.State.Y));
        AssertEvents(game, new GateEvent("move-blocked", "wall", "solid"));
    }

    [Fact]
    public void KeyCannotBeUsedDiagonallyOrCollectedTwice()
    {
        var game = new GateGame();
        game.Step(GateInput.South);
        var onKey = new GateState(2, 3, KeyStatus.Held, GatePhase.Locked, null, false);
        Assert.Equal(onKey, game.State);
        AssertEvents(game, new GateEvent("moved", "player"), new GateEvent("key-collected", "key"));

        game.Step(GateInput.Use);
        AssertEvents(game, new GateEvent("use-rejected", "gate", "not-adjacent"));
        Assert.Equal(onKey, game.State);

        game.Step(GateInput.North);
        game.Step(GateInput.South);
        AssertEvents(game, new GateEvent("moved", "player"));
        Assert.Equal(onKey, game.State);
    }

    [Fact]
    public void RepeatedUseCannotRestartTheTimerOrReopenTheGate()
    {
        var game = StartOpening(delay: 3);
        var opening = new GateState(2, 2, KeyStatus.Consumed, GatePhase.Opening, 6, false);
        Assert.Equal(opening, game.State);
        AssertEvents(game, new GateEvent("key-consumed", "key"), new GateEvent("gate-opening", "gate"));

        game.Step(GateInput.Use);
        AssertEvents(game, new GateEvent("use-rejected", "gate", "opening"));
        Assert.Equal(opening, game.State);
        game.Step(GateInput.East);
        AssertEvents(game, new GateEvent("move-blocked", "gate", "opening"));
        Assert.Equal(opening, game.State);

        game.Step();
        AssertEvents(game, new GateEvent("gate-opened", "gate"));
        game.Step(GateInput.Use);
        AssertEvents(game, new GateEvent("use-rejected", "gate", "open"));
        game.Step(GateInput.South);
        AssertEvents(game, new GateEvent("moved", "player"));
        Assert.Equal(KeyStatus.Consumed, game.State.Key);
        Assert.Equal(GatePhase.Open, game.State.Gate);
    }

    [Fact]
    public void ResetCancelsAPendingOpeningAndClearsItsEvents()
    {
        var game = StartOpening(delay: 2);
        game.Reset();
        Assert.True(game.Events.IsEmpty);

        // Pass the original opening tick without issuing another use action.
        for (int i = 0; i < 6; i++)
        {
            game.Step();
            Assert.True(game.Events.IsEmpty);
        }
        Assert.Equal(new GateGame().State, game.State);
    }

    [Fact]
    public void ExitEndsRunExactlyOnceAndResetMakesTheRoomPlayableAgain()
    {
        var game = StartOpening(delay: 1);
        game.Step(GateInput.East);
        AssertEvents(game, new GateEvent("gate-opened", "gate"), new GateEvent("moved", "player"));
        game.Step(GateInput.East);
        Assert.True(game.Step(GateInput.East));
        AssertEvents(game, new GateEvent("moved", "player"), new GateEvent("completed", "exit"));
        Assert.True(game.IsComplete);
        var finished = game.State;

        Assert.False(game.Step(GateInput.West));
        Assert.True(game.Events.IsEmpty);
        Assert.Equal(6, game.Tick);
        Assert.Equal(finished, game.State);

        game.Reset();
        Assert.Equal(0, game.Tick);
        Assert.Equal(new GateGame().State, game.State);
        Assert.False(game.IsComplete);
        Assert.True(game.Step(GateInput.South));
        Assert.Equal(KeyStatus.Held, game.State.Key);
    }

    private static GateGame StartOpening(int delay)
    {
        var game = new GateGame(delay);
        game.Step(GateInput.South);
        game.Step(GateInput.North);
        game.Step(GateInput.Use);
        return game;
    }

    private static void AssertEvents(GateGame game, params GateEvent[] expected) =>
        Assert.Equal(expected, game.Events.ToArray());
}
