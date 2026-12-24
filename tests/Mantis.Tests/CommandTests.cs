using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public class CommandTests
{
    [Fact]
    public void ReferenceReplayChecksEveryTickAndEventInOrder()
    {
        var run = Success(LockedGate.Run(15, "--trace", "--verify", "--expect-complete"));
        Assert.True(run["verified"]!.GetValue<bool>());
        Assert.Equal(60, run["ticksPerSecond"]!.GetValue<int>());
        var frames = run["frames"]!.AsArray();
        Assert.Equal(226, frames.Count);
        var events = new List<string>();
        for (int tick = 0; tick <= 225; tick++)
        {
            var frame = frames[tick]!;
            var state = frame["state"]!;
            Assert.Equal(tick, frame["tick"]!.GetValue<int>());
            var (player, gate) = (state["player"]!, state["gate"]!);
            Assert.Equal(tick switch { < 165 => 2, < 195 => 3, < 225 => 4, _ => 5 }, player["x"]!.GetValue<int>());
            Assert.Equal(tick is >= 90 and < 120 ? 3 : 2, player["y"]!.GetValue<int>());
            Assert.Equal(tick switch { < 90 => "on-floor", < 150 => "held", _ => "consumed" }, state["key"]!["status"]!.GetValue<string>());
            Assert.Equal(tick switch { < 150 => "locked", < 165 => "opening", _ => "open" }, gate["phase"]!.GetValue<string>());
            Assert.Equal(tick < 150 ? (int?)null : 165, gate["opensAt"]?.GetValue<int>());
            Assert.Equal(tick == 225, frame["completed"]!.GetValue<bool>());
            Assert.Equal(tick == 225, state["exit"]!["reached"]!.GetValue<bool>());
            foreach (var item in frame["events"]!.AsArray())
                events.Add($"{tick} {item!["kind"]} {item["objectId"]}" + (item["reason"] is { } reason ? $" {reason}" : ""));
        }

        Assert.Equal([
            "30 use-rejected gate missing-key", "60 move-blocked gate locked",
            "90 moved player", "90 key-collected key", "120 moved player",
            "150 key-consumed key", "150 gate-opening gate", "164 move-blocked gate opening",
            "165 gate-opened gate", "165 moved player", "195 moved player",
            "225 moved player", "225 completed exit"
        ], events);
    }

    [Theory]
    [InlineData("new", "--help")]
    [InlineData("run", "-h")]
    [InlineData("prepare", "--target", "web", "--help")]
    public void AnyCommandShowsHelp(params string[] args)
    {
        var result = Invoke(args);
        Assert.Equal(0, result.Code);
        Assert.Equal(Invoke("--help").Output, result.Output);
    }

    [Fact]
    public void AnOptionIsNotTheFolderOfANewProject()
    {
        var result = Invoke("new", "--titel");
        Assert.Equal(2, result.Code);
        Assert.Contains("--titel", result.Error);
        Assert.False(Directory.Exists("--titel"));
    }

    [Fact]
    public void DelayedGateRejectsTheOriginalCrossingAndOneExtraActionFinishes()
    {
        var result = LockedGate.Run(30, "--expect-complete", "--trace", "--verify");
        Assert.Equal(1, result.Code);
        Assert.Contains("225", result.Error);
        var frames = JsonNode.Parse(result.Output)!["frames"]!.AsArray();
        Assert.Equal(180, frames[150]!["state"]!["gate"]!["opensAt"]!.GetValue<int>());
        Assert.Equal("opening", frames[165]!["events"]![0]!["reason"]!.GetValue<string>());
        Assert.Equal("gate-opened", frames[180]!["events"]![0]!["kind"]!.GetValue<string>());
        Assert.Equal(3, frames[195]!["state"]!["player"]!["x"]!.GetValue<int>());
        Assert.False(frames[225]!["completed"]!.GetValue<bool>());

        var inputs = new JsonArray();
        foreach (var frame in frames)
            if (frame!["input"]!.GetValue<string>() != "none")
                inputs.Add(new JsonObject { ["tick"] = frame["tick"]!.DeepClone(), ["input"] = frame["input"]!.DeepClone() });
        inputs.Add(new JsonObject { ["tick"] = 255, ["input"] = "east" });
        using var file = new Fixture(inputs.ToJsonString());
        var run = Success(LockedGate.Run(30, "--replay", file.Path, "--json", "--expect-complete"));
        Assert.Equal(255, run["tick"]!.GetValue<int>());
        Assert.True(run["completed"]!.GetValue<bool>());
    }

    [Fact]
    public void ComparesScheduleBeforeMovementAndDetectsReorderedEvents()
    {
        using var before = new Fixture(LockedGate.Trace().ToJsonString());
        using var after = new Fixture(LockedGate.Trace(30).ToJsonString());
        Assert.True(Success(Invoke("compare", before.Path, before.Path))["equal"]!.GetValue<bool>());
        var result = Invoke("compare", before.Path, after.Path);
        Assert.Equal(1, result.Code);
        var diff = JsonNode.Parse(result.Output)!["difference"]!;
        Assert.Equal(150, diff["tick"]!.GetValue<int>());
        Assert.Equal("gate", diff["objectId"]!.GetValue<string>());
        Assert.Equal("opensAt", diff["field"]!.GetValue<string>());
        Assert.Equal(165, diff["expected"]!.GetValue<int>());
        Assert.Equal(180, diff["actual"]!.GetValue<int>());

        var run = LockedGate.Trace();
        var events = run["frames"]![165]!["events"]!.AsArray();
        events.Add(events[0]!.DeepClone());
        events.RemoveAt(0);
        using var reordered = new Fixture(run.ToJsonString());
        var changed = Invoke("compare", before.Path, reordered.Path);
        Assert.Equal(1, changed.Code);
        Assert.Equal("events[0]", JsonNode.Parse(changed.Output)!["difference"]!["field"]!.GetValue<string>());
    }

    [Fact]
    public void StopsAtTheRequestedTickWithoutRescheduling()
    {
        var run = Success(LockedGate.Run(15, "--until", "164", "--json"));
        Assert.Equal(164, run["tick"]!.GetValue<int>());
        Assert.Equal(165, run["state"]!["gate"]!["opensAt"]!.GetValue<int>());
        Assert.Equal("opening", run["state"]!["gate"]!["phase"]!.GetValue<string>());
        Assert.Null(run["frames"]);
    }

    [Theory]
    [InlineData("""[{"tick":0,"input":"use"}]""")]
    [InlineData("""[{"tick":2,"input":"use"},{"tick":1,"input":"east"}]""")]
    [InlineData("""[{"tick":2,"input":"use"},{"tick":2,"input":"east"}]""")]
    [InlineData("""[{"tick":2,"input":"teleport"}]""")]
    [InlineData("""[{"tick":1,"input":"north,east"}]""")]
    [InlineData("""[{"tick":2,"input":3}]""")]
    [InlineData("""[{"tick":2}]""")]
    [InlineData("""[{"tick":216001,"input":"use"}]""")]
    [InlineData("null")]
    public void InvalidReplayIsAUsageError(string json)
    {
        using var file = new Fixture(json);
        var result = LockedGate.Run(15, "--replay", file.Path);
        Assert.Equal(2, result.Code);
        Assert.Empty(result.Output);
        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void RejectsInvalidOptionsAndSummaryAsTrace()
    {
        Assert.Equal(2, LockedGate.Run(15, "--until", "-1").Code);
        Assert.Equal(2, LockedGate.Run(15, "--delay", "30").Code);
        Assert.Equal(2, LockedGate.Run(15, "--seed").Code);
        Assert.Equal(2, LockedGate.Run(15, "--json", "--trace").Code);
        Assert.Equal(2, LockedGate.Run(15, "--until", "15", "--until", "2").Code);
        using var file = new Fixture(LockedGate.Run(15, "--json").Output);
        Assert.Equal(2, Invoke("compare", file.Path, file.Path).Code);
    }

    [Theory]
    [InlineData("run")]
    [InlineData("play")]
    [InlineData("capture", "locked-gate", "--out", "gate.png")]
    [InlineData("benchmark", "--actors", "100")]
    [InlineData("export", "web", "--out", "site")]
    [InlineData("mcp")]
    public void ACommandWithoutAGameSaysHowToNameOne(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, Command.Execute(args, output, error, discover: false));
        Assert.Empty(output.ToString());
        Assert.Contains("--project DIR", error.ToString());
        Assert.Contains("mantis new", error.ToString());
    }

    [Fact]
    public void ARecordingOfTheOldBuiltInGameNamesTheVersionThatReadsIt()
    {
        using var file = new Fixture("""{"scenario":"locked-gate","build":"b","ticksPerSecond":60,"delay":15,"tick":0,"state":{},"frames":[]}""");
        foreach (var args in new string[][] { ["compare", file.Path, file.Path], ["inspect", file.Path, "gate", "--tick", "0"], ["step", "--from", file.Path, "--tick", "0"] })
        {
            var result = Invoke(args);
            Assert.Equal(2, result.Code);
            Assert.Contains("Mantis 0.4", result.Error);
            Assert.Contains("samples/LockedGate", result.Error);
        }
    }

    private static JsonNode Success((int Code, string Output, string Error) result)
    {
        Assert.Equal(0, result.Code);
        Assert.Empty(result.Error);
        return JsonNode.Parse(result.Output)!;
    }

    private static (int Code, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Command.Execute(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private sealed class Fixture : IDisposable
    {
        public string Path { get; } = System.IO.Path.GetTempFileName();
        public Fixture(string contents) => File.WriteAllText(Path, contents);
        public void Dispose() => File.Delete(Path);
    }
}
