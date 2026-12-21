using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Xunit;
using static Mantis.Game.PlayerButtons;

namespace Mantis.Tests;

public sealed class CommandReplayTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("mantis-commands").FullName;

    private sealed class Flight : CommandGame, ICheckpointableGame
    {
        public override string Title => "Flight recorder";
        public override bool IsComplete => false;
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override Replay<PlayerCommand> CommandReplay { get; } = new([
            new(1, new(MoveX: .7, MoveY: 1, LookX: .0625, Lean: -.25,
                Held: Aim | Sprint, Pressed: Interact | Jump, Released: Jump)),
            new(3, new(MoveY: -1, LookX: -1.2345678901234567, AbsoluteLook: true, Pressed: Interact)),
            new(600, new(Released: Aim)),
            new(1200, new(Pressed: Interact))]);
        private double _yaw;
        private int _actions;
        protected override void OnReset() => (_yaw, _actions) = (0, Seed);
        protected override void OnCommand(PlayerCommand input)
        {
            _yaw = input.AbsoluteLook ? input.LookX : _yaw + input.LookX;
            if ((input.Pressed & Interact) == 0) return;
            _actions++;
            Emit(new("used", "ship"));
        }
        public int RestoredTick { get; private set; }
        public byte[] CaptureCheckpoint() => [.. BitConverter.GetBytes(_yaw), .. BitConverter.GetBytes(_actions)];
        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            RestoredTick = Tick;
            _yaw = BitConverter.ToDouble(data);
            _actions = BitConverter.ToInt32(data[sizeof(double)..]);
        }
        public override JsonObject State => new()
        {
            ["ship"] = new JsonObject { ["yaw"] = _yaw, ["actions"] = _actions }
        };
    }

    private static JsonObject Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, GameRunner.Run(["run", .. args], new Flight(), () => new Flight(), output, error));
        return JsonNode.Parse(output.ToString())!.AsObject();
    }

    [Fact]
    public void CommandTracePreservesPrecisionButtonEdgesIdleGapsAndTakeover()
    {
        var trace = Run("--trace", "--seed", "12", "--verify", "--until", "4");
        Assert.Equal("mantis.game/2", (string?)trace["format"]);
        var session = GameSession.Verify(new Flight(), trace.ToJsonString());
        Assert.Equal(4, session.LastTick);
        Assert.True(session.Step());
        Assert.Equal(Aim | Sprint, session.LastCommand.Held);
        Assert.Equal(Interact | Jump, session.LastCommand.Pressed);
        Assert.Equal(Jump, session.LastCommand.Released);
        Assert.Equal(1, session.LastCommand.MoveY);
        Assert.Equal(.7, session.LastCommand.MoveX);
        Assert.Equal(-.25, session.LastCommand.Lean);
        Assert.True(session.Step());
        Assert.Equal(default, session.LastCommand);
        Assert.Throws<InvalidDataException>(() => session.StepCommand(new(LookY: double.NaN)));
        Assert.Equal(2, session.Game.Tick);
        Assert.True(session.StepCommand(new(LookX: .125)));
        Assert.Equal(.1875, (double)session.Game.State["ship"]!["yaw"]!);
        Assert.Equal(4, session.Seek(4));
        Assert.Equal(-1.2345678901234567, (double)session.Game.State["ship"]!["yaw"]!);
        Assert.Equal(14, (int)session.Game.State["ship"]!["actions"]!);
        trace["frames"]![2]!["state"]!["ship"]!["actions"] = 9;
        Assert.Contains("tick 2", Assert.Throws<InvalidDataException>(
            () => GameSession.Verify(new Flight(), trace.ToJsonString())).Message);
    }

    [Fact]
    public void CustomCommandTimelineRunsThroughProjectHost()
    {
        string source = Path.Combine(_root, "flight.json");
        File.WriteAllText(source, """
            [{"tick":3,"input":{"moveY":1,"lookY":0.007,"pressed":["interact"],"held":["crouch","aim"]}},
             {"tick":9,"input":{"lookX":0.0125,"released":["aim"]}}]
            """);
        var data = Run("--replay", source, "--verify", "--trace", "--expect", "ship.actions=1");
        Assert.Equal(9, (int)data["tick"]!);
        var session = GameSession.Verify(new Flight(), data.ToJsonString());
        session.Seek(3);
        Assert.Equal(.007, session.LastCommand.LookY);
        Assert.Equal(Crouch | Aim, session.LastCommand.Held);
        Assert.Throws<ArgumentException>(() => new GameSession(new Flight(), replay: new([])));
        Assert.Throws<InvalidOperationException>(() => session.Step(GameInput.East));
    }

    [Fact]
    public void CheckpointKeepsCommandEdgesAndDoesNotCacheLiveTakeover()
    {
        var flight = new Flight();
        var session = new GameSession(flight);
        session.ConfigureCheckpoints(interval: 3);
        session.Seek(5);
        session.StepCommand(new(Pressed: Interact));
        Assert.Equal(1, session.CheckpointCount);
        Assert.Equal(3, session.Seek(3));
        Assert.Equal(3, flight.RestoredTick);
        Assert.Equal(Interact, session.LastCommand.Pressed);
        Assert.Equal("used", flight.Events[0].Kind);
        Assert.True(session.Step());
        Assert.Equal(default, session.LastCommand);
        Assert.Empty(flight.Events.ToArray());
        session.Seek(6);
        Assert.Equal(2, (int)flight.State["ship"]!["actions"]!);
    }

    [Fact]
    public void CommandsAcceptTypedJsonNumbers()
    {
        var command = PlayerCommand.Parse(new JsonObject { ["moveX"] = -1, ["lookX"] = .25f, ["lean"] = .125m });
        Assert.Equal(new PlayerCommand(MoveX: -1, LookX: .25, Lean: .125), command);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("\"none\"")]
    [InlineData("{\"moveX\":1.1}")]
    [InlineData("{\"moveY\":-2}")]
    [InlineData("{\"moveY\":\"fast\"}")]
    [InlineData("{\"lean\":-1.1}")]
    [InlineData("{\"absoluteLook\":0}")]
    [InlineData("{\"hidden\":0}")]
    [InlineData("{\"held\":[\"jump\",\"jump\"]}")]
    [InlineData("{\"pressed\":[\"invalid\"]}")]
    [InlineData("{\"released\":32}")]
    public void RejectsInvalidCommands(string value) =>
        Assert.Throws<InvalidDataException>(() => PlayerCommand.Parse(JsonNode.Parse(value)));

    [Fact]
    public void SegmentsCrossBoundariesWithMatchingCliInspectionAndVerification()
    {
        string folder = Path.Combine(_root, "flight");
        string file = Path.Combine(_root, "flat.json");
        Run("--save", file, "--until", "1205");
        var summary = Run("--segments", folder, "--until", "1205", "--verify");
        Assert.Null(summary["frames"]);
        var archive = new TraceArchive(folder);
        Assert.Equal(3, Directory.GetFiles(folder, "0*.json").Length);
        Assert.False(archive.MayContain(600, "ship", true, true));
        Assert.True(archive.MayContain(119, "ship", true, false));
        Assert.True(archive.MayContain(1200, "ship", true, false));
        Assert.False(archive.MayContain(119, "ship", false, true));
        using var history = new StringWriter();
        Assert.Equal(0, Command.Execute(["inspect", folder, "ship", "--tick", "1199"], history, TextWriter.Null));
        Assert.Equal(3, (int)JsonNode.Parse(history.ToString())!["lastChange"]!["tick"]!);
        Assert.Equal("aim", (string?)archive.Frame(600)["input"]!["released"]![0]);
        var verified = GameSession.Verify(new Flight(), archive);
        Assert.Equal(1205, verified.LastTick);
        verified.Seek(1200);
        Assert.Equal(3, (int)verified.Game.State["ship"]!["actions"]!);
        Assert.Equal(1, verified.Game.Events.Length);
        using var compare = new StringWriter();
        Assert.Equal(0, Command.Execute(["compare", file, folder], compare, TextWriter.Null));
        using var step = new StringWriter();
        Assert.Equal(0, Command.Execute(["step", "--from", folder, "--tick", "1199", "--by", "2"], step, TextWriter.Null));
        Assert.Equal(1200, (int)JsonNode.Parse(step.ToString())!["events"]![0]!["tick"]!);
        Assert.Throws<IOException>(() => Run("--segments", folder));
        string manifest = Path.Combine(folder, "manifest.json");
        var metadata = JsonNode.Parse(File.ReadAllText(manifest))!.AsObject();
        metadata.Remove("activity");
        File.WriteAllText(manifest, metadata.ToJsonString());
        Assert.True(new TraceArchive(folder).MayContain(600, "ship", true, true));
        File.AppendAllText(Path.Combine(folder, "000001.json"), " ");
        var bad = new TraceArchive(folder);
        Assert.Contains("Checksum", Assert.Throws<InvalidDataException>(() => bad.Frame(600)).Message);
    }

    [Fact]
    public void LongRunsDoNotRequireAMonolithicTrace()
    {
        string folder = Path.Combine(_root, "long");
        var summary = Run("--until", "36001", "--segments", folder);
        Assert.Equal(36001, (int)summary["tick"]!);
        using var output = new StringWriter();
        Assert.Equal(0, Command.Execute(["inspect", folder, "ship", "--tick", "36001"], output, TextWriter.Null));
        Assert.Equal(3, (int)JsonNode.Parse(output.ToString())!["fields"]!["actions"]!);
        Assert.Throws<ArgumentException>(() => Run("--until", "36001", "--trace"));
        Assert.Throws<ArgumentException>(() => Run("--segments", Path.Combine(_root, "bad"), "--trace"));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
