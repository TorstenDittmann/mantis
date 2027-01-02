using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Xunit;
using static Mantis.Game.PlayerButtons;

namespace Mantis.Tests;

public sealed class RunCheckerTests
{
    // Dice for each shot, until the third. Aim adds the look speed, and the other buttons do what a broken game does.
    private sealed class Dice : CommandGame, IScoredGame, IRewindableGame
    {
        private SeededRandom _dice = null!;
        private int _shots, _speed;
        private int? _given;
        public int Speed = 1;
        public readonly List<ScoredRun> Ended = [];
        public Action<TimeControl>? Order;
        public RewindSettings Rewinding => new() { Seconds = 4 };
        public void Direct(TimeControl time) => Order?.Invoke(time);
        public byte[] CaptureCheckpoint() => [.. BitConverter.GetBytes(Score), (byte)_shots, .. BitConverter.GetBytes(_dice.State)];
        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            (Score, _shots) = (BitConverter.ToInt64(data), data[8]);
            _dice.State = BitConverter.ToUInt64(data[9..]);
        }
        public long Score { get; private set; }
        public void RunEnded(ScoredRun run) => Ended.Add(run);
        public JsonObject? RunSettings => new() { ["speed"] = _speed };
        public void UseRunSettings(JsonObject settings) => _given = (int?)settings["speed"] is >= 1 and <= 10 and var speed ? speed : throw new InvalidDataException("No such speed.");
        public override string Title => "Dice";
        public override bool IsComplete => _shots == 3;
        public override Replay<PlayerCommand> CommandReplay { get; } = new([new(2, new(Pressed: Fire)), new(4, new(Pressed: Fire)), new(6, new(Pressed: Fire))]);
        protected override void OnReset()
        {
            _dice = new(Seed);
            (_shots, Score, _speed) = (0, 0, _given ?? Speed);
        }
        protected override void OnCommand(PlayerCommand input)
        {
            if ((input.Pressed & Fire) != 0) (_shots, Score) = (_shots + 1, Score + _dice.Next(1, 1_000_000));
            if ((input.Pressed & Aim) != 0) Score += _speed;
            if ((input.Pressed & Vault) != 0) throw new InvalidOperationException("Fell out of the world");
            if ((input.Pressed & Reload) != 0) Thread.Sleep(30);
        }
        public override JsonObject State => new() { ["game"] = new JsonObject { ["score"] = Score } };
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    }

    private static readonly PlayerCommand Shot = new(Pressed: Fire), Idle = default;

    private static (Dice Game, GameSession Session) Live(int speed = 1)
    {
        var game = new Dice { Speed = speed };
        var session = new GameSession(game);
        session.KeepRecentInputs();
        session.ReportRuns();
        session.Seek(0);
        return (game, session);
    }

    private static ScoredRun Played(int speed = 1)
    {
        var (game, session) = Live(speed);
        foreach (var input in new[] { Idle, Shot, new(MoveX: .1, LookX: 1 / 3.0, Pressed: Aim), new(MoveX: .1), new(MoveX: .1), Shot, Idle, Shot }) session.StepCommand(input);
        return Assert.Single(game.Ended);
    }

    private static RunVerdict Check(JsonNode run, RunPolicy? policy = null) => RunChecker.Check(() => new Dice(), Encoding.UTF8.GetBytes(run.ToJsonString()), policy);
    private static JsonNode Json(ScoredRun run) => JsonNode.Parse(run.ToJson())!;

    [Fact]
    public void AcceptsWhatAPlayerPlayedAndNothingElse()
    {
        var run = Played(speed: 7);
        var verdict = RunChecker.Check(() => new Dice(), run.ToBytes());
        Assert.True(verdict.Accepted, verdict.Message);
        Assert.Equal((run.Score, 8, 0), (verdict.Score, verdict.Ticks, verdict.Seed));
        Assert.Equal(verdict.Fingerprint, Check(Json(run)).Fingerprint);

        var json = Json(run);
        json["score"] = 2_000_000_000;
        verdict = Check(json);
        Assert.Equal((RunProblem.WrongScore, run.Score, 2_000_000_000L, null), (verdict.Problem, verdict.Score, verdict.Claimed, verdict.Fingerprint));
        // Split entries and idle ones are the same run, so it cannot come back under another fingerprint.
        json = Json(run);
        var inputs = json["inputs"]!.AsArray();
        var twice = inputs.Single(i => (int)i!["ticks"]! == 2)!;
        int at = inputs.IndexOf(twice), tick = (int)twice["tick"]!;
        twice["ticks"] = 1;
        inputs.Insert(at + 1, new JsonObject { ["tick"] = tick + 1, ["ticks"] = 1, ["input"] = twice["input"]!.DeepClone() });
        inputs.Insert(0, new JsonObject { ["tick"] = 1, ["ticks"] = 1, ["input"] = new JsonObject() });
        Assert.Equal(Check(Json(run)).Fingerprint, Check(json).Fingerprint);
    }

    [Fact]
    public void RefusesRunsThatDoNotFitTheGameOrThePolicy()
    {
        RunProblem With(string key, JsonNode? value, RunPolicy? policy = null)
        {
            var json = Json(Played());
            json[key] = value;
            return Check(json, policy).Problem;
        }
        Assert.Equal(RunProblem.OtherGame, With("title", "Cards"));
        Assert.Equal(RunProblem.OtherVersion, With("version", "0.0.1-other"));
        Assert.Equal(RunProblem.WrongSeed, With("seed", 5));
        Assert.Equal(RunProblem.WrongScore, With("seed", 5, new() { Seed = null }));
        Assert.Equal(RunProblem.TooLong, With("ticks", 1000, new() { MaxTicks = 999 }));
        Assert.Equal(RunProblem.TooLong, With("ticks", int.MaxValue));
        Assert.Equal(RunProblem.GoesOn, With("ticks", 9));
        Assert.Equal(RunProblem.Invalid, With("ticks", 7));
        Assert.Equal(RunProblem.NotOver, With("inputs", new JsonArray()));
        Assert.Equal(RunProblem.Invalid, With("settings", new JsonObject { ["speed"] = 1000 }));
        Assert.Equal(RunProblem.Invalid, With("settings", new JsonObject { ["pad"] = new string('x', 5000) }));
        Assert.Equal(RunProblem.TooLarge, With("note", new string('x', 5000), new() { MaxBytes = 4000 }));
        Assert.Throws<ArgumentException>(() => RunChecker.Check(() => new Plain(), "{}"u8.ToArray()));
    }

    [Theory]
    [InlineData("""{"tick":0,"ticks":1,"input":{}}""")]
    [InlineData("""{"tick":8,"ticks":2,"input":{}}""")]
    [InlineData("""{"tick":2,"ticks":2147483647,"input":{}}""")]
    [InlineData("""{"tick":1,"ticks":0,"input":{}}""")]
    [InlineData("""{"tick":1.5,"ticks":1,"input":{}}""")]
    [InlineData("""{"tick":1,"ticks":1}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":null}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":[1]}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":"north"}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":{"moveX":2}}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":{"lookX":1e300}}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":{"moveX":1e999}}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":{"\ud800":1}}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":{"text":"\ud800"}}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":{"pressed":["fire","fire"]}}""")]
    [InlineData("""{"tick":1,"ticks":1,"input":{"moveX":0,"moveX":1}}""")]
    [InlineData("""{"tick":2,"ticks":1,"input":{}},{"tick":2,"ticks":1,"input":{}}""")]
    [InlineData("""7""")]
    public void RefusesMadeUpInputs(string inputs)
    {
        var json = Json(Played());
        json["inputs"] = new JsonArray();
        string text = json.ToJsonString().Replace("\"inputs\":[]", $"\"inputs\":[{inputs}]", StringComparison.Ordinal);
        Assert.Contains(inputs, text);
        var verdict = RunChecker.Check(() => new Dice(), Encoding.UTF8.GetBytes(text));
        Assert.Equal(RunProblem.Invalid, verdict.Problem);
        Assert.InRange(verdict.Message!.Length, 1, 200);
    }

    [Fact]
    public void RefusesDamagedData()
    {
        byte[] good = Played().ToBytes();
        RunProblem Of(byte[] data, RunPolicy? policy = null) => RunChecker.Check(() => new Dice(), data, policy).Problem;
        Assert.Equal(RunProblem.Invalid, Of([]));
        Assert.Equal(RunProblem.Invalid, Of("[]"u8.ToArray()));
        Assert.Equal(RunProblem.Invalid, Of("""{"format":"mantis.run/2"}"""u8.ToArray()));
        Assert.Equal(RunProblem.Invalid, Of(good[..^12]));
        Assert.Equal(RunProblem.Invalid, Of([0x1f, 0x8b, 1, 2, 3]));
        Assert.Equal(RunProblem.Invalid, Of(Encoding.UTF8.GetBytes(new string('[', 100_000))));
        var random = new Random(4);
        for (int i = 0; i < 500; i++)
        {
            byte[] bad = Encoding.UTF8.GetBytes(Played().ToJson());
            for (int n = random.Next(1, 4); n > 0; n--) bad[random.Next(bad.Length)] = (byte)random.Next(256);
            _ = Of(bad);
        }
        // 64 MiB of spaces in 64 KiB.
        using var bomb = new MemoryStream();
        using (var gzip = new GZipStream(bomb, CompressionLevel.SmallestSize, true))
            for (int i = 0; i < 64; i++) gzip.Write(Encoding.ASCII.GetBytes(new string(' ', 1 << 20)));
        Assert.InRange(bomb.Length, 1, 100_000);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(RunProblem.TooLarge, Of(bomb.ToArray(), new() { MaxBytes = 1 << 20 }));
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 8 << 20);
    }

    [Fact]
    public void StopsRunsThatCrashOrTakeTooLong()
    {
        JsonNode Press(string button, int ticks)
        {
            var json = Json(Played());
            json["ticks"] = ticks;
            json["inputs"] = new JsonArray(new JsonObject { ["tick"] = 1, ["ticks"] = ticks, ["input"] = new JsonObject { ["pressed"] = new JsonArray(button) } });
            return json;
        }
        var verdict = Check(Press("vault", 5));
        Assert.Equal(RunProblem.Crashed, verdict.Problem);
        Assert.Contains("Fell out of the world", verdict.Message);
        verdict = Check(Press("reload", 10_000), new() { MaxTime = TimeSpan.FromSeconds(.2) });
        Assert.Equal(RunProblem.TooSlow, verdict.Problem);
        Assert.InRange(verdict.Ticks, 0, 20);
        Assert.Throws<OperationCanceledException>(() => RunChecker.Check(() => new Dice(), Encoding.UTF8.GetBytes(Press("reload", 100).ToJsonString()), token: new(true)));
        // The longest run, with nothing in it.
        verdict = Check(Press("jump", ScoredRun.MaxTicks));
        Assert.Equal((RunProblem.NotOver, ScoredRun.MaxTicks), (verdict.Problem, verdict.Ticks));
    }

    [Fact]
    public void HostsHandOverOnlyRunsThatAPlayerPlayed()
    {
        // A recording, and play that goes on from one.
        var (game, session) = Live();
        while (session.Step()) { }
        Assert.True(game.IsComplete);
        session.Seek(3);
        session.StepCommand(Shot);
        session.StepCommand(Shot);
        Assert.True(game.IsComplete);
        Assert.Empty(game.Ended);
        // From the start again, and again.
        for (int i = 1; i <= 2; i++)
        {
            session.Seek(0);
            for (int shot = 0; shot < 3; shot++) session.StepCommand(Shot);
            Assert.Equal(i, game.Ended.Count);
            Assert.True(RunChecker.Check(() => new Dice(), game.Ended[^1].ToBytes()).Accepted);
        }
        // Without a live host nothing is sent.
        var quiet = new Dice();
        var headless = new GameSession(quiet);
        for (int shot = 0; shot < 3; shot++) headless.StepCommand(Shot);
        Assert.Empty(quiet.Ended);
    }

    [Fact]
    public void ARunAfterARewindHoldsOnlyWhatCounted()
    {
        var (game, session) = Live();
        for (int i = 0; i < 20; i++) session.StepCommand(i % 9 == 8 ? Shot : new(MoveX: .5));
        game.Order = time => time.Rewind(1);
        for (int i = 0; i < 12; i++) session.StepCommand(default);
        game.Order = null;
        int back = game.Tick;
        while (!game.IsComplete) session.StepCommand(Shot);
        var run = Assert.Single(game.Ended);
        Assert.InRange(run.Ticks, back, 19);
        var verdict = RunChecker.Check(() => new Dice(), run.ToBytes());
        Assert.True(verdict.Accepted, verdict.Message);
    }

    // Counts steps to the north, and goes back to its menu instead of ending.
    private sealed class Steps : Game.Game, IScoredGame
    {
        private int _left;
        public readonly List<ScoredRun> Ended = [];
        public long Score { get; private set; }
        public bool RunOver => _left == 0;
        public void RunEnded(ScoredRun run) => Ended.Add(run);
        public override string Title => "Steps";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([new(3, GameInput.North), new(20, GameInput.None)]);
        protected override void OnReset() => (_left, Score) = (5, 0);
        protected override void OnTick(GameInput input)
        {
            if (_left == 0) return;
            _left--;
            if (input == GameInput.North) Score++;
        }
        public override JsonObject State => [];
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    }

    private sealed class Plain : Game.Game
    {
        public override string Title => "Plain";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([]);
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
        public override JsonObject State => [];
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    }

    [Fact]
    public void AGameWithoutAnEndSaysWhenARunIsOver()
    {
        var game = new Steps();
        var session = new GameSession(game);
        session.ReportRuns();
        for (int i = 0; i < 9; i++) session.Step(i % 2 == 0 ? GameInput.North : GameInput.None);
        var run = Assert.Single(game.Ended);
        Assert.Equal((5, 3), (run.Ticks, run.Score));
        Assert.True(RunChecker.Check(() => new Steps(), run.ToBytes()).Accepted);
    }

    private sealed class Pair(int seats) : PartyGame, IScoredGame
    {
        public readonly List<ScoredRun> Ended = [];
        public long Score { get; private set; }
        public void RunEnded(ScoredRun run) => Ended.Add(run);
        public override int MaxPlayers => seats;
        public override string Title => "Pair";
        public override bool IsComplete => Tick == 4;
        public override Replay<PartyCommand> PartyReplay { get; } = new([]);
        protected override void OnReset() => Score = 0;
        protected override void OnCommands(ReadOnlySpan<PlayerCommand> players)
        {
            for (int i = 0; i < players.Length; i++) if ((players[i].Pressed & Fire) != 0) Score += i + 1;
        }
        public override JsonObject State => [];
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    }

    [Fact]
    public void ChecksSeveralPlayersAtOneScreen()
    {
        var game = new Pair(4);
        var session = new GameSession(game);
        session.ReportRuns();
        session.StepParty(new(Shot, Shot));
        session.StepParty(new PartyCommand(Shot, Shot, default, Shot) { Seats = PartySeats.Of(4) });
        session.StepParty(new(Two: Shot));
        session.StepParty(default);
        var run = Assert.Single(game.Ended);
        Assert.Equal(10, run.Score);
        Assert.True(RunChecker.Check(() => new Pair(4), run.ToBytes()).Accepted);
        Assert.Equal(RunProblem.Invalid, RunChecker.Check(() => new Pair(2), run.ToBytes()).Problem);
    }

    [Fact]
    public void TheCommandChecksAFileOrTheGamesOwnReplay()
    {
        string folder = Directory.CreateTempSubdirectory("mantis-score").FullName;
        try
        {
            string file = Path.Combine(folder, "run.json");
            (int Code, JsonNode Verdict) Run(params string[] args)
            {
                using var output = new StringWriter();
                int code = ScoreCommand.Run(args, () => new Dice(), output);
                return (code, JsonNode.Parse(output.ToString())!);
            }
            var (code, verdict) = Run("--save", file, "--seed", "9");
            Assert.Equal((0, true, 6), (code, (bool)verdict["accepted"]!, (int)verdict["ticks"]!));
            Assert.Equal(0, Run(file, "--seed", "9").Code);
            Assert.Equal(0, Run(file, "--seed", "any").Code);
            (code, verdict) = Run(file);
            Assert.Equal((1, "wrongSeed"), (code, (string?)verdict["problem"]));
            Assert.Equal("tooLong", (string?)Run(file, "--seed", "any", "--max-ticks", "5").Verdict["problem"]);
            Assert.Throws<ArgumentException>(() => Run(file, "--seed", "x"));
            Assert.Throws<ArgumentException>(() => Run(file, "--save", file));
        }
        finally { Directory.Delete(folder, true); }
    }
}
