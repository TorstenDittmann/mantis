using Mantis.Game;
using MantisProject;
using Xunit;

namespace Mantis.Tests;

public class TraceTests
{
    [Fact]
    public void ValidatedReplayCanBeResumedAtTheFirstBlockedMove()
    {
        var game = new ProjectGame(30);
        var session = GameSession.Verify(game, LockedGate.Trace(30).ToJsonString());
        Assert.Equal(225, session.LastTick);
        session.Seek(165);
        Assert.Equal("opening", game.Feedback);
        Assert.Equal(180, game.Room.OpensAt);
        session.Seek(225);
        Assert.False(game.IsComplete);
        session.Step(GameInput.East);
        Assert.True(game.IsComplete);
    }

    [Fact]
    public void VisualHostsCheckIdleFramesAndOrderedEventsBeforeTakeover()
    {
        var trace = LockedGate.Trace();
        var frames = trace["frames"]!;
        frames[101]!["state"]!["player"]!["x"] = 99;
        var badState = Assert.Throws<InvalidDataException>(() => GameSession.Verify(new ProjectGame(), trace.ToJsonString()));
        Assert.Contains("101", badState.Message);

        var events = frames[90]!["events"]!.AsArray();
        events.Add(events[0]!.DeepClone());
        events.RemoveAt(0);
        var badEvents = Assert.Throws<InvalidDataException>(() => GameSession.Verify(new ProjectGame(), trace.ToJsonString()));
        Assert.Contains("90", badEvents.Message);
    }

    [Fact]
    public void StoppingOnIdleEventIncludesTheTickButNoLaterInputs()
    {
        var trace = LockedGate.Trace(30, "--stop", "gate-opened");
        Assert.Equal(180, trace["tick"]!.GetValue<int>());
        Assert.Equal(181, trace["frames"]!.AsArray().Count);
        Assert.Equal("none", trace["frames"]![180]!["input"]!.GetValue<string>());
    }
}
