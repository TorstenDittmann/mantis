using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class RecordedPlayTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("mantis-play").FullName;
    public void Dispose() => Directory.Delete(_root, true);

    // A floor with a wall across the middle, a door that opens with a button, and a camera behind the walker.
    private sealed class Room : CommandGame
    {
        private float _x, _z, _yaw, _pitch;
        private bool _open;
        public float Speed = .1f;
        public override string Title => "Room";
        public override bool IsComplete => _z < -9;
        public override Replay<PlayerCommand> CommandReplay => throw new InvalidOperationException("There is no recording yet.");
        protected override void OnReset() => (_x, _z, _yaw, _pitch, _open) = (0, 5, 0, 0, false);
        protected override void OnCommand(PlayerCommand input)
        {
            (_yaw, _pitch) = (_yaw + (float)input.LookX, _pitch + (float)input.LookY);
            float right = (float)input.MoveX, ahead = (float)input.MoveY;
            float x = _x + (MathF.Cos(_yaw) * right + MathF.Sin(_yaw) * ahead) * Speed, z = _z + (MathF.Sin(_yaw) * right - MathF.Cos(_yaw) * ahead) * Speed;
            if (z < 0 && _z >= 0 && !(_open && MathF.Abs(x) < 1)) z = _z;
            (_x, _z) = (x, z);
            if ((input.Pressed & PlayerButtons.Interact) == 0) return;
            _open = true;
            Emit(new("opened", "door"));
        }
        public override JsonObject State => new()
        {
            ["player"] = new JsonObject { ["x"] = _x, ["y"] = 0, ["z"] = _z }, ["door"] = new JsonObject { ["x"] = 0, ["y"] = 0, ["z"] = 0, ["open"] = _open },
            ["lamp"] = new JsonObject { ["x"] = 6, ["y"] = 2, ["z"] = 5 }
        };
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            var eye = new Vector3(_x, 1.6f, _z);
            var way = new Vector3(MathF.Sin(_yaw) * MathF.Cos(_pitch), MathF.Sin(_pitch), -MathF.Cos(_yaw) * MathF.Cos(_pitch));
            return new() { ViewProjection = Matrix4x4.CreateLookAt(eye, eye + way, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, .1f, 50) };
        }
    }

    private static JsonNode Play(CommandGame game, params string[] args)
    {
        using var output = new StringWriter();
        Assert.Equal(0, PlayCommand.Run(args, game, output));
        return JsonNode.Parse(output.ToString())!;
    }
    private static string[] Ends(JsonNode result) => [.. result["steps"]!.AsArray().Select(s => (string)s!["ended"]!)];

    [Fact]
    public void StepsWalkLookAndPressAndSayWhatStoppedThem()
    {
        var result = Play(new Room(), "--steps", """[{"walkTo":[3,-4]},{"press":["interact"]}]""");
        Assert.Equal(["blocked"], Ends(result));
        Assert.Contains("in the way", (string?)result["steps"]![0]!["reason"]);
        Assert.Contains("Steps 2 to 2 were not played", (string?)result["notPlayed"]);

        result = Play(new Room(), "--steps", """[{"lookAt":"lamp"},{"walkTo":"lamp","within":1},{"turn":[-90,0],"ticks":30},{"move":[0,1],"ticks":10}]""");
        Assert.Equal(["arrived", "arrived", "time", "time"], Ends(result));
        Assert.InRange((double)result["state"]!["player"]!["x"]!, 4.9, 6.2);

        result = Play(new Room(), "--steps", """[{"press":["interact"],"ticks":60,"until":"opened"},{"walkTo":"door"},{"move":[0,1],"ticks":600},{"ticks":5}]""");
        Assert.Equal(["event", "arrived", "completed"], Ends(result));
        Assert.True((bool)result["completed"]!);
        Assert.Equal("opened", (string?)result["events"]![0]!["kind"]);
    }

    [Theory]
    [InlineData("""[{"fly":1}]""", "Unknown field 'fly'")]
    [InlineData("""[{"walkTo":"cellar"}]""", "door, lamp")]
    [InlineData("""[{"press":["kick"]}]""", "interact")]
    [InlineData("""[{"move":[2,0]}]""", "-1 to 1")]
    [InlineData("""[]""", "1 to 1000")]
    [InlineData("[{", "valid JSON")]
    public void AWrongStepSaysWhatIsRight(string steps, string part) =>
        Assert.Contains(part, Assert.ThrowsAny<ArgumentException>(() => Play(new Room(), "--steps", steps)).Message);

    [Fact]
    public void AWayIsContinuedBranchedSavedAndPlayedAgainInAChangedGame()
    {
        string a = Path.Combine(_root, "a.json"), b = Path.Combine(_root, "b.json"), route = Path.Combine(_root, "route.json");
        Play(new Room(), "--steps", """[{"press":["interact"]},{"walkTo":"door"}]""", "--save", a, "--seed", "7");
        var end = Play(new Room(), "--steps", """[{"move":[0,1],"ticks":600}]""", "--from", a, "--save", b, "--route", route);
        Assert.True((bool)end["completed"]! && (bool)end["saved"]!);
        Assert.Equal(7, (int)end["seed"]!);

        // Earlier in the same run something else is possible.
        var branch = Play(new Room(), "--steps", """[{"ticks":4}]""", "--from", b, "--tick", "10");
        Assert.Equal((10, 14), ((int)branch["from"]!, (int)branch["tick"]!));

        // The file gives the same inputs as the run and leads to the same end.
        var data = RecordedPlay.Parse(File.ReadAllText(route));
        Assert.Equal(3, data["steps"]!.AsArray().Count);
        var replay = new Replay<PlayerCommand>([.. RecordedPlay.Entries(data, PlayerCommand.Parse)]);
        Assert.Equal((int)end["tick"]!, replay.Inputs[^1].Tick);
        var again = new Room();
        again.Reset();
        foreach (var entry in replay.Inputs)
        {
            while (again.Tick < entry.Tick - 1) again.StepCommand(default);
            again.StepCommand(entry.Input);
        }
        Assert.True(JsonNode.DeepEquals(end["state"], again.State));

        // The steps still fit a game with another speed, where the inputs would not.
        string kept = File.ReadAllText(route);
        Assert.True((bool)Play(new Room { Speed = .07f }, "--steps", route, "--route", route)["completed"]!);
        Assert.NotEqual(kept, File.ReadAllText(route));
        kept = File.ReadAllText(route);
        // A blocked way never replaces a good one.
        Assert.False((bool)Play(new Room(), "--steps", """[{"walkTo":[3,-4]}]""", "--route", route)["saved"]!);
        Assert.Equal(kept, File.ReadAllText(route));
    }

    [Theory]
    [InlineData("""{"format":"mantis.play/2","seed":0,"ticks":1,"steps":[],"inputs":[]}""")]
    [InlineData("""{"format":"mantis.play/1","seed":0,"ticks":-1,"steps":[],"inputs":[]}""")]
    [InlineData("""{"format":"mantis.play/1","seed":0,"ticks":3,"steps":[],"inputs":[{"tick":3,"ticks":2,"input":{}}]}""")]
    [InlineData("""{"format":"mantis.play/1","seed":0,"ticks":9,"steps":[],"inputs":[{"tick":3,"ticks":2,"input":{}},{"tick":4,"ticks":1,"input":{}}]}""")]
    public void ADamagedFileIsRefused(string text) => Assert.Throws<InvalidDataException>(() => RecordedPlay.Entries(RecordedPlay.Parse(text), PlayerCommand.Parse).ToArray());
}
