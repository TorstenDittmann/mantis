using Mantis.Game;
using MantisProject;
using Xunit;

namespace Mantis.Tests;

public class GateGameTests
{
    [Fact]
    public void IdleTickClearsPreviousEventsAndLeavesTheRoomUnchanged()
    {
        var game = Start();
        var start = new GateState(2, 2, KeyStatus.OnFloor, GatePhase.Locked, null, false);
        Assert.Equal(start, game.Room);
        Assert.Equal(0, game.Tick);
        Assert.True(game.Events.IsEmpty);

        game.Step(GameInput.Use);
        AssertEvents(game, new GameEvent("use-rejected", "gate", "missing-key"));
        Assert.True(game.Step());
        Assert.Equal(2, game.Tick);
        Assert.Equal(start, game.Room);
        Assert.True(game.Events.IsEmpty);
    }

    [Theory]
    [InlineData(GameInput.North, 2, 1, GameInput.East)]
    [InlineData(GameInput.West, 1, 2, GameInput.West)]
    public void InteriorAndOuterWallsBlockMovement(GameInput move, int x, int y, GameInput intoWall)
    {
        var game = Start();
        game.Step(move);
        Assert.Equal((x, y), (game.Room.X, game.Room.Y));

        game.Step(intoWall);
        Assert.Equal((x, y), (game.Room.X, game.Room.Y));
        AssertEvents(game, new GameEvent("move-blocked", "wall", "solid"));
    }

    [Fact]
    public void KeyCannotBeUsedDiagonallyOrCollectedTwice()
    {
        var game = Start();
        game.Step(GameInput.South);
        var onKey = new GateState(2, 3, KeyStatus.Held, GatePhase.Locked, null, false);
        Assert.Equal(onKey, game.Room);
        AssertEvents(game, new GameEvent("moved", "player"), new GameEvent("key-collected", "key"));

        game.Step(GameInput.Use);
        AssertEvents(game, new GameEvent("use-rejected", "gate", "not-adjacent"));
        Assert.Equal(onKey, game.Room);

        game.Step(GameInput.North);
        game.Step(GameInput.South);
        AssertEvents(game, new GameEvent("moved", "player"));
        Assert.Equal(onKey, game.Room);
    }

    [Fact]
    public void RepeatedUseCannotRestartTheTimerOrReopenTheGate()
    {
        var game = StartOpening(delay: 3);
        var opening = new GateState(2, 2, KeyStatus.Consumed, GatePhase.Opening, 6, false);
        Assert.Equal(opening, game.Room);
        AssertEvents(game, new GameEvent("key-consumed", "key"), new GameEvent("gate-opening", "gate"));

        game.Step(GameInput.Use);
        AssertEvents(game, new GameEvent("use-rejected", "gate", "opening"));
        Assert.Equal(opening, game.Room);
        game.Step(GameInput.East);
        AssertEvents(game, new GameEvent("move-blocked", "gate", "opening"));
        Assert.Equal(opening, game.Room);

        game.Step();
        AssertEvents(game, new GameEvent("gate-opened", "gate"));
        game.Step(GameInput.Use);
        AssertEvents(game, new GameEvent("use-rejected", "gate", "open"));
        game.Step(GameInput.South);
        AssertEvents(game, new GameEvent("moved", "player"));
        Assert.Equal(KeyStatus.Consumed, game.Room.Key);
        Assert.Equal(GatePhase.Open, game.Room.Gate);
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
        Assert.Equal(Start().Room, game.Room);
    }

    [Fact]
    public void ExitEndsRunExactlyOnceAndResetMakesTheRoomPlayableAgain()
    {
        var game = StartOpening(delay: 1);
        game.Step(GameInput.East);
        AssertEvents(game, new GameEvent("gate-opened", "gate"), new GameEvent("moved", "player"));
        game.Step(GameInput.East);
        Assert.True(game.Step(GameInput.East));
        AssertEvents(game, new GameEvent("moved", "player"), new GameEvent("completed", "exit"));
        Assert.True(game.IsComplete);
        var finished = game.Room;

        Assert.False(game.Step(GameInput.West));
        Assert.True(game.Events.IsEmpty);
        Assert.Equal(6, game.Tick);
        Assert.Equal(finished, game.Room);

        game.Reset();
        Assert.Equal(0, game.Tick);
        Assert.Equal(Start().Room, game.Room);
        Assert.False(game.IsComplete);
        Assert.True(game.Step(GameInput.South));
        Assert.Equal(KeyStatus.Held, game.Room.Key);
    }

    private static ProjectGame Start(int delay = ProjectGame.OpeningTicks)
    {
        var game = new ProjectGame(delay);
        game.Reset();
        return game;
    }

    private static ProjectGame StartOpening(int delay)
    {
        var game = Start(delay);
        game.Step(GameInput.South);
        game.Step(GameInput.North);
        game.Step(GameInput.Use);
        return game;
    }

    private static void AssertEvents(ProjectGame game, params GameEvent[] expected) =>
        Assert.Equal(expected, game.Events.ToArray());
}
