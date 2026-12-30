using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class FirstTimerTests
{
    // A yard seen from above with a wall across it. Each trap is one switch.
    private sealed class Yard(string trap) : CommandGame
    {
        private static readonly Mesh Slab = Solid.Box(Vector3.One).With(new(Vector4.One, 0, .9f));
        // The way goes around the left end of the wall.
        private static readonly (Vector2 Low, Vector2 High)[] Walls = [(new(-4, -.5f), new(20, .5f))];
        private static readonly Vector2[] Flags = [new(6, 3), new(0, -6), new(-9, 8)];
        private Vector2 _at;
        private int _next, _tries, _wait;

        public override string Title => "Yard";
        public override bool SupportsViewSwitch => false;
        public override bool IsComplete => _next == Flags.Length;
        public override Replay<PlayerCommand> CommandReplay { get; } = new([new(60, default)]);
        public override JsonObject State => new() { ["hero"] = new JsonObject { ["x"] = _at.X, ["y"] = 0, ["z"] = _at.Y } };

        public override PlayerGoal? CurrentGoal => trap switch
        {
            "nothing" => null,
            "silent" when _next > 0 => null,
            "hidden" => new("Find the bell and ring it"),
            _ => new($"Reach the flag: {_next + 1} of {Flags.Length}", new(Flags[_next].X, 0, Flags[_next].Y))
        };

        protected override void OnReset() => (_at, _next, _tries, _wait) = (new(0, 6), 0, 0, 0);

        protected override void OnCommand(PlayerCommand input)
        {
            if (trap == "crash" && input.Pressed != 0) throw new InvalidOperationException("No such button.");
            if (trap == "hole" && _next == 1 && _at.Y < 2) return;
            var next = _at + new Vector2((float)input.MoveX, -(float)input.MoveY) * (trap == "far" ? .01f : .07f);
            next = Vector2.Clamp(next, new(-12, -10), new(20, 10));
            if (!Walls.Any(w => next.X > w.Low.X && next.X < w.High.X && next.Y > w.Low.Y && next.Y < w.High.Y)) _at = next;
            if (_next == Flags.Length || Vector2.Distance(_at, Flags[_next]) > 1) return;
            if (trap == "hidden") return;
            // All of it again, once, just before the end.
            if (trap == "far" && _next == 1 && _tries++ == 0) (_at, _next) = (new(0, 6), 0);
            else _next++;
        }

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(new(_at.X, 18, _at.Y + 6), new(_at.X, 0, _at.Y), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, .1f, 80),
                Lighting = new()
            };
            Instance[] blocks = [Block(new(4, -.5f, 0), new(32, 1, 20)), .. Walls.Select(w => Block(new((w.Low.X + w.High.X) / 2, 1, (w.Low.Y + w.High.Y) / 2), new(w.High.X - w.Low.X, 2, w.High.Y - w.Low.Y)))];
            scene.Batches.Add(new(Slab, blocks));
            return scene;
        }

        private static Instance Block(Vector3 center, Vector3 size) => new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), Vector4.One);
    }

    // A boat with two lamps to reach. It goes where its bow points, and looking around does not turn it.
    private sealed class Bay(int tiller) : CommandGame
    {
        private static readonly Mesh Slab = Solid.Box(Vector3.One).With(new(Vector4.One, 0, .9f));
        private static readonly Vector2[] Lamps = [new(25, -30), new(-30, 10)];
        private Vector2 _at;
        private float _turn, _speed, _spin;
        private double _yaw;
        private int _next;

        public override string Title => "Bay";
        public override bool SupportsViewSwitch => false;
        public override bool IsComplete => _next == Lamps.Length;
        public override Replay<PlayerCommand> CommandReplay { get; } = new([new(60, default)]);
        public override JsonObject State => new() { ["hero"] = new JsonObject { ["x"] = _at.X, ["y"] = 0, ["z"] = _at.Y } };
        public override PlayerGoal? CurrentGoal => IsComplete ? null : new($"Row to the lamp: {_next + 1} of {Lamps.Length}", new(Lamps[_next].X, 0, Lamps[_next].Y), Reach: 4);
        private Vector2 Bow => new(MathF.Sin(_turn), -MathF.Cos(_turn));

        protected override void OnReset() => (_at, _turn, _speed, _spin, _yaw, _next) = (default, 0, 0, 0, 0, 0);

        protected override void OnCommand(PlayerCommand input)
        {
            _yaw += input.LookX;
            _speed += ((float)input.MoveY * .05f - _speed) * .02f;
            _spin += ((float)input.MoveX * tiller * .012f * Math.Clamp(_speed / .05f, -1, 1) - _spin) * .05f;
            _turn += _spin;
            _at += Bow * _speed;
            if (!IsComplete && Vector2.Distance(_at, Lamps[_next]) < 4) _next++;
        }

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            var eye = new Vector3(_at.X, 2, _at.Y);
            float look = _turn - (float)_yaw;
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(MathF.Sin(look), 0, -MathF.Cos(look)), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, .1f, 200),
                Lighting = new()
            };
            scene.Batches.Add(new(Slab, new Instance[] { new(Matrix4x4.CreateScale(200, 1, 200) * Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One) }));
            return scene;
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void ThreePlayersFindOutHowToSteerABoat(int tiller)
    {
        using var output = new StringWriter();
        PlaytestCommand.Run(["--pictures", "2"], new Bay(tiller), output);
        var report = JsonNode.Parse(output.ToString())!.AsObject();
        Assert.Empty(First(report));
        Assert.Equal(3, (int)report["measurements"]!["firstTime"]!["finished"]!);
    }

    private static JsonObject Play(string trap, params string[] options)
    {
        using var output = new StringWriter();
        Assert.Equal(0, PlaytestCommand.Run(["--pictures", "2", .. options], new Yard(trap), output));
        return JsonNode.Parse(output.ToString())!.AsObject();
    }

    private static JsonNode[] First(JsonObject report) =>
        [.. report["faults"]!.AsArray().Where(f => ((string)f!["code"]!).StartsWith("firstTime", StringComparison.Ordinal)).Select(f => f!)];

    [Fact]
    public void ThreePlayersFindTheirWayWhenTheGameShowsIt()
    {
        var report = Play("");
        Assert.Empty(First(report));
        Assert.Empty(report["skipped"]!.AsArray());
        var first = report["measurements"]!["firstTime"]!;
        Assert.Equal((3, 3), ((int)first["players"]!, (int)first["finished"]!));
        Assert.Equal(first.ToJsonString(), Play("")["measurements"]!["firstTime"]!.ToJsonString());
    }

    [Theory]
    [InlineData("hidden", "firstTimeLost", "fault")]
    [InlineData("hole", "firstTimeCannotLeave", "fault")]
    [InlineData("silent", "firstTimeNoGoalShown", "warning")]
    [InlineData("far", "firstTimeThrownBack", "fault")]
    public void EachTrapIsNamed(string trap, string code, string severity)
    {
        var fault = Assert.Single(First(Play(trap)));
        Assert.Equal((code, severity), ((string)fault["code"]!, (string)fault["severity"]!));
        Assert.Equal(3, fault["evidence"]!["players"]!.AsArray().Count);
        // The tick belongs to that player, so it must not be mistaken for one of the replay.
        Assert.Null(fault["tick"]);
        Assert.True((int)fault["evidence"]!["playerTick"]! > 0);
    }

    [Fact]
    public void AGameWithoutAGoalIsSkippedWithTheReason()
    {
        var report = Play("nothing");
        Assert.Empty(First(report));
        var part = Assert.Single(report["skipped"]!.AsArray())!;
        Assert.Equal("firstTime", (string?)part["part"]);
        Assert.Contains("CurrentGoal", (string?)part["reason"]);
        Assert.Contains("players is 0", (string?)Play("", "--players", "0")["skipped"]![0]!["reason"]);
    }

    [Fact]
    public void ARunCanBePlayedAgainFromItsFile()
    {
        string folder = Directory.CreateTempSubdirectory("mantis-first-").FullName;
        try
        {
            var run = Play("", "--players", "1", "--files", folder)["measurements"]!["firstTime"]!["runs"]![0]!;
            using var output = new StringWriter();
            Assert.Equal(0, PlayCommand.Run(["--steps", (string)run["file"]!], new Yard(""), output));
            var again = JsonNode.Parse(output.ToString())!;
            Assert.True((bool)again["completed"]!);
            Assert.Equal((double)run["seconds"]!, (int)again["tick"]! / 60.0, 1);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void ACrashNamesThePlayer()
    {
        var crash = Play("crash", "--players", "1")["faults"]!.AsArray().Single(f => (string?)f!["code"] == "crash")!;
        Assert.Contains("for the first time", (string?)crash["message"]);
        Assert.Equal(1, (int)crash["evidence"]!["player"]!);
    }
}
