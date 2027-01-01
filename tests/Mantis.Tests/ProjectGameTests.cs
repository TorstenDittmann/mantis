using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ProjectGameTests
{
    private sealed class Counter(int offset = 0) : Game.Game
    {
        public override string Title => "Counter";
        public override Replay<GameInput> Replay { get; } = new([new(2, GameInput.Use), new(4, GameInput.Use)]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override bool IsComplete => Tick == 6;
        public override bool Succeeded => IsComplete && _count == Seed + 2;
        private int _count;

        public override JsonObject State => new()
        {
            ["counter"] = new JsonObject { ["n"] = _count, ["note"] = null },
            ["left"] = Seed + 2 - _count, ["name"] = "abacus", ["target"] = null
        };
        protected override void OnReset() => _count = Seed + offset;
        protected override void OnTick(GameInput input)
        {
            if (input != GameInput.Use) return;
            _count++;
            Emit(new("increment", "counter"));
            Emit(new("clicked", "button"));
        }
    }

    private static (int Status, JsonObject Data) Run(params string[] args)
    {
        using var output = new StringWriter();
        int status = GameRunner.Run(["run", .. args], new Counter(), () => new Counter(), output, TextWriter.Null);
        return (status, JsonNode.Parse(output.ToString())!.AsObject());
    }

    [Fact]
    public void RewindClearsInputAndLiveIdleSuppressesRecordedActions()
    {
        var session = new GameSession(new Counter(), seed: -3);
        session.Seek(2);
        Assert.Equal(GameInput.Use, session.LastInput);
        session.Seek(0);
        Assert.Equal(GameInput.None, session.LastInput);
        session.Step();
        session.Step(GameInput.None);
        session.Step();
        session.Step();
        Assert.Equal(-2, (int)session.Game.State["counter"]!["n"]!);
        Assert.Equal(6, session.Seek(100));
        Assert.True(session.Game.Succeeded);
    }

    [Fact]
    public void VerificationIncludesTrailingIdleFramesAndOrderedEvents()
    {
        var (status, data) = Run("--seed", "14", "--until", "6", "--expect-complete", "--trace", "--verify");
        Assert.Equal(0, status);
        var replay = GameSession.Verify(new Counter(), data.ToJsonString());
        Assert.Equal(6, replay.LastTick);
        Assert.Equal(0, replay.Game.Tick);
        Assert.Equal(14, replay.Game.Seed);
        var events = data["frames"]![2]!["events"]!.AsArray();
        var first = events[0];
        events.RemoveAt(0);
        events.Add(first);
        var error = Assert.Throws<InvalidDataException>(() => GameSession.Verify(new Counter(), data.ToJsonString()));
        Assert.Contains("tick 2", error.Message);
    }

    [Theory]
    [InlineData("counter.n=1", 0)]
    [InlineData("counter.note=null", 0)]
    [InlineData("counter.other=null", 1)]
    [InlineData("counter.n=2", 1)]
    [InlineData("left=1", 0)]
    [InlineData("target=null", 0)]
    public void CanAssertStateAtAnEvent(string assertion, int expected)
    {
        var (status, data) = Run("--stop", "increment", "--expect", assertion);
        Assert.Equal(expected, status);
        Assert.Equal(2, (int)data["tick"]!);
        if (expected == 1) Assert.Equal("counter", (string?)data["failure"]!["objectId"]);
    }

    [Fact]
    public void VerificationReportsTheFirstMismatchedTick()
    {
        using var output = new StringWriter();
        int status = GameRunner.Run(["run", "--verify"], new Counter(), () => new Counter(1), output, TextWriter.Null);
        Assert.Equal(1, status);
        Assert.Equal(0, (int)JsonNode.Parse(output.ToString())!["tick"]!);
    }

    [Fact]
    public void ProjectTraceRejectsMissingOrMisnumberedFrames()
    {
        var (_, data) = Run("--trace");
        data["frames"]![1]!["tick"] = 2;
        Assert.Throws<InvalidDataException>(() => TraceData.Parse(data.ToJsonString()));
        data["frames"]!.AsArray().RemoveAt(0);
        Assert.Throws<InvalidDataException>(() => TraceData.Parse(data.ToJsonString()));
    }

    [Fact]
    public void PlainValuesInStateCanBeRecordedReadAndCompared()
    {
        var (_, data) = Run("--trace", "--seed", "3", "--until", "6");
        var left = Read(data);
        // The last value differs, and the equal ones before it must not be reported.
        data["frames"]![4]!["state"]!["target"] = "bead";
        var difference = ProjectTrace.Difference(left, Read(data))!;
        Assert.Equal((4, "target", "bead"), ((int)difference["tick"]!, (string)difference["objectId"]!, (string)difference["actual"]!));

        using var output = new StringWriter();
        Assert.Equal(0, left.Inspect("left", 5, output));
        var change = JsonNode.Parse(output.ToString())!["lastChange"]!;
        Assert.Equal((4, 1), ((int)change["tick"]!, (int)change["previous"]!));
        Assert.Equal(0, left.Inspect("target", 5, TextWriter.Null));

        static ProjectTrace Read(JsonObject data)
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, data.ToJsonString());
                return ProjectTrace.Read(path);
            }
            finally { File.Delete(path); }
        }
    }

    [Fact]
    public void DefeatIsTerminalWithoutSatisfyingTheSuccessExpectation()
    {
        using var output = new StringWriter();
        int status = GameRunner.Run(["run", "--until", "6", "--expect-complete"],
            new Counter(1), () => new Counter(1), output, TextWriter.Null);
        Assert.Equal(1, status);
        var result = JsonNode.Parse(output.ToString())!;
        Assert.True((bool)result["completed"]!);
        Assert.False((bool)result["succeeded"]!);
    }

    [Fact]
    public void AMissingProjectNamesTheFileItLacks()
    {
        using var error = new StringWriter();
        Assert.Equal(2, Command.Execute(["run", "--project", Path.GetRandomFileName()], TextWriter.Null, error));
        Assert.Contains("Game.csproj", error.ToString());
    }
}
