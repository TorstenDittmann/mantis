using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public class CommandTests
{
    [Fact]
    public void ReferenceReplayChecksEveryTickAndEventInOrder()
    {
        var run = Success("run", "locked-gate", "--trace", "--verify", "--expect-complete");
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
            Assert.Equal(tick switch { < 165 => 2, < 195 => 3, < 225 => 4, _ => 5 }, state["x"]!.GetValue<int>());
            Assert.Equal(tick is >= 90 and < 120 ? 3 : 2, state["y"]!.GetValue<int>());
            Assert.Equal(tick switch { < 90 => "on-floor", < 150 => "held", _ => "consumed" }, state["key"]!.GetValue<string>());
            Assert.Equal(tick switch { < 150 => "locked", < 165 => "opening", _ => "open" }, state["gate"]!.GetValue<string>());
            Assert.Equal(tick < 150 ? (int?)null : 165, state["opensAt"]?.GetValue<int>());
            Assert.Equal(tick == 225, state["completed"]!.GetValue<bool>());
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
        var result = Invoke("run", "--delay", "30", "--expect-complete", "--trace", "--verify");
        Assert.Equal(1, result.Code);
        Assert.Contains("225", result.Error);
        var frames = JsonNode.Parse(result.Output)!["frames"]!.AsArray();
        Assert.Equal(180, frames[150]!["state"]!["opensAt"]!.GetValue<int>());
        Assert.Equal("opening", frames[165]!["events"]![0]!["reason"]!.GetValue<string>());
        Assert.Equal("gate-opened", frames[180]!["events"]![0]!["kind"]!.GetValue<string>());
        Assert.Equal(3, frames[195]!["state"]!["x"]!.GetValue<int>());
        Assert.False(frames[225]!["state"]!["completed"]!.GetValue<bool>());

        var inputs = new JsonArray();
        foreach (var frame in frames)
            if (frame!["input"]!.GetValue<string>() != "none")
                inputs.Add(new JsonObject { ["tick"] = frame["tick"]!.DeepClone(), ["input"] = frame["input"]!.DeepClone() });
        inputs.Add(new JsonObject { ["tick"] = 255, ["input"] = "east" });
        using var file = new Fixture(inputs.ToJsonString());
        var run = Success("run", "--delay", "30", "--replay", file.Path, "--json", "--expect-complete");
        Assert.Equal(255, run["tick"]!.GetValue<int>());
        Assert.True(run["state"]!["completed"]!.GetValue<bool>());
    }

    [Fact]
    public void ComparesScheduleBeforeMovementAndDetectsReorderedEvents()
    {
        using var before = new Fixture(Invoke("run", "--trace").Output);
        using var after = new Fixture(Invoke("run", "--delay", "30", "--trace").Output);
        Assert.True(Success("compare", before.Path, before.Path)["equal"]!.GetValue<bool>());
        var result = Invoke("compare", before.Path, after.Path);
        Assert.Equal(1, result.Code);
        var diff = JsonNode.Parse(result.Output)!["difference"]!;
        Assert.Equal(150, diff["tick"]!.GetValue<int>());
        Assert.Equal("gate", diff["objectId"]!.GetValue<string>());
        Assert.Equal("opensAt", diff["field"]!.GetValue<string>());
        Assert.Equal(165, diff["expected"]!.GetValue<int>());
        Assert.Equal(180, diff["actual"]!.GetValue<int>());

        var run = Success("run", "--trace");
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
        var run = Success("run", "--until", "164", "--json");
        Assert.Equal(164, run["tick"]!.GetValue<int>());
        Assert.Equal(165, run["state"]!["opensAt"]!.GetValue<int>());
        Assert.Equal("opening", run["state"]!["gate"]!.GetValue<string>());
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
    [InlineData("""[{"tick":36001,"input":"use"}]""")]
    [InlineData("null")]
    public void InvalidReplayIsAUsageError(string json)
    {
        using var file = new Fixture(json);
        var result = Invoke("run", "--replay", file.Path);
        Assert.Equal(2, result.Code);
        Assert.Empty(result.Output);
        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void RejectsInvalidOptionsAndSummaryAsTrace()
    {
        Assert.Equal(2, Invoke("run", "--until", "-1").Code);
        Assert.Equal(2, Invoke("run", "--delay", "0").Code);
        Assert.Equal(2, Invoke("run", "--delay").Code);
        Assert.Equal(2, Invoke("run", "--json", "--trace").Code);
        Assert.Equal(2, Invoke("run", "--until", "15", "--until", "2").Code);
        using var file = new Fixture(Invoke("run", "--json").Output);
        Assert.Equal(2, Invoke("compare", file.Path, file.Path).Code);
    }

    private static JsonNode Success(params string[] args)
    {
        var result = Invoke(args);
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
