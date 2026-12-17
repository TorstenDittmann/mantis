using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.LockedGate;
using Xunit;

namespace Mantis.Tests;

public class TraceTests
{
    [Fact]
    public void ValidatedReplayCanBeResumedAtTheFirstBlockedMove()
    {
        var trace = Record("--delay", "30");
        var session = GateTrace.Verify(trace.ToJsonString(), 0, out int last);
        Assert.Equal(225, last);
        session.Seek(165);
        Assert.Equal("opening", session.Feedback);
        Assert.Equal(180, session.Game.State.OpensAt);
        session.Seek(last);
        Assert.False(session.Game.IsComplete);
        session.Step(GateInput.East);
        Assert.True(session.Game.IsComplete);
    }

    [Fact]
    public void VisualHostsCheckIdleFramesAndOrderedEventsBeforeTakeover()
    {
        var trace = Record();
        var frames = trace["frames"]!;
        frames[101]!["state"]!["x"] = 99;
        var badState = Assert.Throws<InvalidDataException>(() => GateTrace.Verify(trace.ToJsonString(), 0, out _));
        Assert.Contains("101", badState.Message);

        var events = frames[90]!["events"]!.AsArray();
        events.Add(events[0]!.DeepClone());
        events.RemoveAt(0);
        var badEvents = Assert.Throws<InvalidDataException>(() => GateTrace.Verify(trace.ToJsonString(), 0, out _));
        Assert.Contains("90", badEvents.Message);
    }

    [Fact]
    public void StoppingOnIdleEventIncludesTheTickButNoLaterInputs()
    {
        var trace = Record("--delay", "30", "--stop", "gate-opened");
        Assert.Equal(180, trace["tick"]!.GetValue<int>());
        Assert.Equal(181, trace["frames"]!.AsArray().Count);
        Assert.Equal("none", trace["frames"]![180]!["input"]!.GetValue<string>());
    }

    private static JsonNode Record(params string[] options)
    {
        using var output = new StringWriter();
        Assert.Equal(0, Command.Execute(["run", "--trace", "--verify", .. options], output, TextWriter.Null));
        return JsonNode.Parse(output.ToString())!;
    }
}
