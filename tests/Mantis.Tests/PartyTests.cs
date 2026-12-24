using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Rendering;
using Xunit;
using static Mantis.Game.PlayerButtons;
using static Mantis.Game.SeatState;

namespace Mantis.Tests;

public sealed class PartyTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("mantis-party").FullName;
    public void Dispose() => Directory.Delete(_root, true);

    // Everyone walks on a line. A race whose driver is away stands still, but nobody else's does.
    private class Walk : PartyGame, ICheckpointableGame
    {
        protected readonly double[] X = new double[4];
        private readonly int[] _used = new int[4];
        private readonly List<string> _log = [];
        public override string Title => "Walk";
        public override bool IsComplete => false;
        public override Replay<PartyCommand> PartyReplay { get; } = new([
            new(1, new(new(MoveX: 1)) { Seats = PartySeats.Of(2) }),
            new(4, new(new(MoveX: .5), new(MoveX: -1, Pressed: Interact)))]);
        protected override void OnReset()
        {
            Array.Clear(X);
            Array.Clear(_used);
            _log.Clear();
        }
        protected override void OnCommands(ReadOnlySpan<PlayerCommand> players)
        {
            for (int i = 0; i < players.Length; i++)
            {
                X[i] += players[i].MoveX;
                if ((players[i].Pressed & Interact) != 0) _used[i]++;
                if ((players[i].Pressed & Inventory) != 0) RemovePlayer(i);
            }
        }
        protected override void OnSeat(int player, SeatState before, SeatState after)
        {
            _log.Add($"{Tick} {player} {before} {after}");
            if (before == Empty) X[player] = 100 * player;
        }
        public byte[] CaptureCheckpoint() => System.Text.Encoding.UTF8.GetBytes(new JsonObject
        {
            ["x"] = new JsonArray([.. X.Select(v => (JsonNode)v)]), ["used"] = new JsonArray([.. _used.Select(v => (JsonNode)v)]),
            ["log"] = new JsonArray([.. _log.Select(v => (JsonNode)v)])
        }.ToJsonString());
        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            var saved = JsonNode.Parse(data)!;
            for (int i = 0; i < 4; i++) (X[i], _used[i]) = ((double)saved["x"]![i]!, (int)saved["used"]![i]!);
            _log.Clear();
            _log.AddRange(saved["log"]!.AsArray().Select(l => (string)l!));
        }
        public override JsonObject State => new()
        {
            ["players"] = new JsonObject { ["x"] = new JsonArray([.. X.Select(v => (JsonNode)v)]), ["used"] = new JsonArray([.. _used.Select(v => (JsonNode)v)]) },
            ["seats"] = new JsonObject { ["log"] = new JsonArray([.. _log.Select(l => (JsonNode)l)]) }
        };
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    }

    private sealed class Couch : Walk
    {
        public override int MaxPlayers => 2;
        public bool Closed;
        public override bool CanJoin => !Closed;
        public override CommandBindings BindingsFor(int player) => player == 0 ? CommandBindings.LeftHand : CommandBindings.RightHand;
    }

    // What four people do on two controllers, a shared keyboard and a phone, tick by tick.
    private static List<PartyCommand> Evening()
    {
        var ticks = new List<PartyCommand>();
        var random = new Random(5);
        var seats = PartySeats.Of(1);
        for (int tick = 1; tick <= 400; tick++)
        {
            var before = seats;
            seats = tick switch
            {
                20 => seats.With(1, Playing), 45 => seats.With(2, Playing).With(3, Playing),
                120 => seats.With(2, Away), 180 => seats.With(2, Playing),
                200 => seats.With(1, Empty), 260 => seats.With(1, Playing), 390 => seats.With(3, Away),
                _ => seats
            };
            var command = new PartyCommand { Seats = seats };
            for (int i = 0; i < 4; i++)
                if (random.Next(3) != 0)
                    command = command.With(i, new(Math.Round(random.NextDouble() * 2 - 1, 3), 0, random.NextDouble(), Pressed: random.Next(9) == 0 ? Interact : 0));
            ticks.Add(command);
        }
        return ticks;
    }

    // Play the inputs of a live session as a recording, the way `mantis run --replay` does.
    private GameSession Recorded(GameSession live)
    {
        string source = Path.Combine(_root, "live.json");
        File.WriteAllText(source, live.CaptureInputs()!["inputs"]!.ToJsonString());
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, GameRunner.Run(["run", "--replay", source, "--until", $"{live.Game.Tick}", "--verify", "--trace"], new Walk(), () => new Walk(), output, error));
        _trace = output.ToString();
        var session = GameSession.Verify(new Walk(), _trace);
        session.Seek(live.Game.Tick);
        return session;
    }
    private string _trace = "";

    [Fact]
    public void FourPlayerRecordingReplaysToTheSameState()
    {
        var live = new GameSession(new Walk());
        live.KeepInputHistory();
        live.Seek(0);
        var states = new List<(string, PartySeats)> { (live.Game.State.ToJsonString(), ((PartyGame)live.Game).Seats) };
        foreach (var command in Evening())
        {
            Assert.True(live.StepParty(command));
            states.Add((live.Game.State.ToJsonString(), ((PartyGame)live.Game).Seats));
        }
        Assert.Contains("120 2 Playing Away", states[^1].Item1);
        Assert.Contains("200 1 Playing Empty", states[^1].Item1);

        var replayed = Recorded(live);
        Assert.Equal("mantis.game/3", (string?)JsonNode.Parse(_trace)!["format"]);
        // Backwards too, first from the start and then from a checkpoint with its seats.
        foreach (bool checkpoints in new[] { false, true })
        {
            if (checkpoints) replayed.ConfigureCheckpoints(interval: 50);
            foreach (int tick in new[] { 400, 150, 399, 21, 199, 230, 0, 200, 130, 400 })
            {
                Assert.Equal(tick, replayed.Seek(tick));
                Assert.Equal(states[tick], (replayed.Game.State.ToJsonString(), ((PartyGame)replayed.Game).Seats));
            }
        }
        // A new build of the game continues with everyone in place.
        live.Reload(new Walk());
        Assert.Equal(states[^1], (live.Game.State.ToJsonString(), ((PartyGame)live.Game).Seats));

        var changed = JsonNode.Parse(_trace)!;
        changed["frames"]![300]!["state"]!["players"]!["x"]![2] = 9000;
        Assert.Contains("tick 300", Assert.Throws<InvalidDataException>(() => GameSession.Verify(new Walk(), changed.ToJsonString())).Message);
    }

    [Fact]
    public void ScriptedReplayRunsThroughTheProjectHost()
    {
        string source = Path.Combine(_root, "party.json");
        File.WriteAllText(source, """
            [{"tick":2,"input":{"seats":["playing","empty","playing"],"players":[{"moveX":1},{"moveX":1},{"moveX":0.25}]}},
             {"tick":5,"input":{"seats":["away","empty","playing"],"players":[{"moveX":1},{},{"moveX":0.25}]}}]
            """);
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, GameRunner.Run(["run", "--replay", source, "--verify", "--trace"], new Walk(), () => new Walk(), output, error));
        var session = GameSession.Verify(new Walk(), output.ToString());
        session.Seek(5);
        // Input at an empty seat or from someone who is away does nothing.
        Assert.Equal([1, 0, 200.5, 0], Positions(session.Game));
        Assert.Contains("seats", Assert.Throws<InvalidDataException>(() => PartyCommand.Parse(JsonNode.Parse("""{"moveX":1}"""))).Message);
        Assert.Throws<InvalidDataException>(() => PartySeats.Parse(JsonNode.Parse("""["asleep"]""")));
        Assert.Throws<InvalidDataException>(() => PartySeats.Parse(JsonNode.Parse("""["away","away","away","away","away"]""")));
    }

    private static double[] Positions(Mantis.Game.Game game) => [.. game.State["players"]!["x"]!.AsArray().Select(x => (double)x!)];

    [Fact]
    public void CommandsSurviveJson()
    {
        foreach (var command in Evening().Append(default))
            Assert.Equal(command, PartyCommand.Parse(JsonNode.Parse(command.ToJson().ToJsonString())));
        Assert.Equal("""{"seats":["playing","empty","away"],"players":[{},{"moveY":1}]}""",
            new PartyCommand(Two: new(MoveY: 1)) { Seats = PartySeats.Of(1).With(2, Away) }.ToJson().ToJsonString());
        Assert.Equal(2, PartySeats.Of(1).With(3, Away).Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PartyCommand()[4]);
        Assert.Throws<InvalidDataException>(() => new GameSession(new Couch()).StepParty(new() { Seats = PartySeats.Of(3) }));
    }

    [Fact]
    public void AGameWithoutPlayersKeepsItsOwnFormat() =>
        Assert.Throws<ArgumentException>(() => new GameSession(new Walk(), replay: new([])));

    // Devices and players of a party game in a live session.
    private sealed class Live
    {
        public readonly GameSession Session;
        public readonly PartyControls Controls;
        public PartyGame Game => (PartyGame)Session.Game;
        public Live(PartyGame game)
        {
            (Session, Controls) = (new(game), new(game));
            Session.KeepInputHistory();
            Session.Seek(0);
        }
        public bool Set(int device, string control, double value) => Controls.Set(Game, device, control, value);
        public PartyCommand Step()
        {
            var command = Controls.Take(Game);
            Session.StepParty(command);
            return command;
        }
        public string Seats => string.Join(' ', Enumerable.Range(0, Game.MaxPlayers).Select(i => $"{Game.Seats[i]}:{Controls.DeviceOf(i)}"));
    }

    [Fact]
    public void ControllersJoinLeaveAndComeBackWithoutTouchingOthers()
    {
        var live = new Live(new Walk());
        live.Step();
        Assert.Equal("Playing: Empty: Empty: Empty:", live.Seats);
        // The first controller belongs to the first player, stick and all. The next ones ask for a seat with a button.
        Assert.True(live.Set(7, "PadLeftX", 1));
        Assert.False(live.Set(8, "PadLeftX", 1));
        Assert.True(live.Set(8, "PadSouth", 1));
        live.Set(9, "PadStart", 1);
        live.Step();
        Assert.Equal("Playing:7 Playing:8 Playing:9 Empty:", live.Seats);
        live.Set(8, "PadSouth", 0);
        live.Set(8, "PadLeftX", 1);
        live.Set(9, "PadLeftX", -1);
        live.Step();
        var before = Positions(live.Game);

        live.Controls.Disconnect(8);
        live.Step();
        live.Step();
        Assert.Equal("Playing:7 Away: Playing:9 Empty:", live.Seats);
        var after = Positions(live.Game);
        Assert.Equal([before[0] + 2, before[1], before[2] - 2, 0], after);

        // A stick at rest does not claim the seat, and a button on another free controller does.
        live.Set(12, "PadLeftX", 1);
        live.Step();
        Assert.Equal(Away, live.Game.Seats[1]);
        Assert.True(live.Set(12, "PadEast", 1));
        // The stick that they already hold counts from there on.
        Assert.Equal(1, live.Step()[1].MoveX);
        Assert.Equal("Playing:7 Playing:12 Playing:9 Empty:", live.Seats);

        // The game lets someone go. Their controller can join again.
        live.Session.StepParty(new(Three: new(Pressed: Inventory)));
        live.Step();
        Assert.Equal("Playing:7 Playing:12 Empty: Empty:", live.Seats);
        live.Set(9, "PadSouth", 1);
        live.Step();
        Assert.Equal("Playing:7 Playing:12 Playing:9 Empty:", live.Seats);

        Assert.Equal(live.Game.State.ToJsonString(), Recorded(live.Session).Game.State.ToJsonString());
    }

    // Anyone turns back time with Use, and Vault shows the last second again.
    private sealed class Undo : Walk, IRewindableGame
    {
        public RewindSettings Rewinding { get; } = new() { Seconds = 4 };
        public void Direct(TimeControl time)
        {
            bool back = false, again = false;
            for (int i = 0; i < 4; i++)
                (back, again) = (back || (time.Party[i].Held & Use) != 0, again || (time.Party[i].Pressed & Vault) != 0);
            if (back) time.Rewind();
            if (again) time.Replay(1);
        }
    }

    [Fact]
    public void RewindsAndReplaysKeepEveryoneSeated()
    {
        var live = new Live(new Undo());
        live.Set(1, "PadLeftX", 1);
        for (int i = 0; i < 40; i++) live.Step();
        live.Set(2, "PadSouth", 1);
        live.Set(2, "PadSouth", 0);
        live.Set(2, "PadLeftX", -1);
        for (int i = 0; i < 20; i++) live.Step();
        string now = live.Game.State.ToJsonString();
        var seats = live.Game.Seats;

        // A replay starts before the second player joined. They are still there afterwards.
        live.Set(2, "PadDPadUp", 1);
        live.Step();
        live.Set(2, "PadDPadUp", 0);
        Assert.Equal(TimeMode.Replay, live.Game.TimeControl.Mode);
        while (live.Game.TimeControl.Mode == TimeMode.Replay && live.Game.TimeControl.To < 60) live.Step();
        Assert.Equal((now, seats), (live.Game.State.ToJsonString(), live.Game.Seats));
        live.Step();
        Assert.Equal((61, seats), (live.Game.Tick, live.Game.Seats));

        // So they are when time goes back past that moment and play goes on.
        live.Set(2, "PadDPadDown", 1);
        for (int i = 0; i < 31; i++) live.Step();
        Assert.Equal(PartySeats.Of(1), live.Game.Seats);
        live.Set(2, "PadDPadDown", 0);
        live.Step();
        live.Step();
        Assert.Equal((32, "Playing:1 Playing:2 Empty: Empty:"), (live.Game.Tick, live.Seats));

        // What was undone is not in the recording.
        var inputs = live.Session.CaptureInputs()!["inputs"]!.AsArray();
        var ticks = inputs.Select(i => (int)i!["tick"]!).ToArray();
        Assert.Equal(ticks.Order().Distinct(), ticks);
        var played = new GameSession(new Undo(), party: new([.. inputs.Select(i => new ScheduledInput<PartyCommand>((int)i!["tick"]!, PartyCommand.Parse(i["input"])))]));
        played.Seek(live.Game.Tick);
        Assert.Equal(live.Game.State.ToJsonString(), played.Game.State.ToJsonString());
        Assert.Equal(live.Game.Seats, ((PartyGame)played.Game).Seats);
    }

    [Fact]
    public void TwoPlayersShareAKeyboard()
    {
        var live = new Live(new Couch());
        live.Set(PartyControls.Keyboard, "KeyD", 1);
        live.Step();
        Assert.Equal("Playing:0 Empty:", live.Seats);
        // The other half of the keyboard joins with its Jump key and moves only its player.
        string jump = CommandBindings.RightHand.Map.First(b => b.Value == "Jump" && !b.Key.StartsWith("Pad")).Key;
        string left = CommandBindings.RightHand.Map.First(b => b.Value == "Left" && !b.Key.StartsWith("Pad")).Key;
        Assert.True(live.Set(PartyControls.Keyboard, jump, 1));
        live.Step();
        live.Set(PartyControls.Keyboard, left, 1);
        var command = live.Step();
        Assert.Equal((1, -1), (command[0].MoveX, command[1].MoveX));
        live.Controls.Release();
        command = live.Step();
        Assert.Equal((0, 0), (command[0].MoveX, command[1].MoveX));
        Assert.Equal("Playing:0 Playing:0", live.Seats);
        // Nobody else fits.
        Assert.False(live.Set(3, "PadSouth", 1));
    }

    [Fact]
    public void ClosedGameSeatsNobodyNew()
    {
        var live = new Live(new Couch { Closed = true });
        live.Set(1, "PadSouth", 1);
        live.Step();
        live.Set(2, "PadSouth", 1);
        live.Step();
        Assert.Equal("Playing:1 Empty:", live.Seats);
        // But whoever lost a controller comes back, and a restart keeps the devices.
        live.Controls.Disconnect(1);
        live.Step();
        live.Set(2, "PadSouth", 1);
        live.Step();
        Assert.Equal("Playing:2 Empty:", live.Seats);
        live.Session.Seek(0);
        live.Controls.Restart();
        live.Step();
        Assert.Equal("Playing:2 Empty:", live.Seats);
    }

    [Fact]
    public void EachPlayerHasBindingsAndAPlaceToKeepThem()
    {
        var one = CommandBindings.LeftHand;
        var two = CommandBindings.RightHand;
        Assert.DoesNotContain(one.Map.Keys, k => !k.StartsWith("Pad") && two.Map.ContainsKey(k));
        Assert.NotEqual(CommandBindings.StorageKey("party", 0), CommandBindings.StorageKey("party", 1));

        var live = new Live(new Couch());
        live.Set(PartyControls.Keyboard, "KeyD", 1);
        live.Step();
        live.Controls.Bind(0, two);
        Assert.Equal(0, live.Step()[0].MoveX);
        live.Set(PartyControls.Keyboard, "KeyD", 0);
        live.Set(PartyControls.Keyboard, "KeyD", 1);
        Assert.Equal(0, live.Step()[0].MoveX);
    }

    [Theory]
    [InlineData(1, false, new[] { 0, 0, 321, 181 })]
    [InlineData(2, false, new[] { 0, 0, 321, 91, 0, 91, 321, 90 })]
    [InlineData(2, true, new[] { 0, 0, 161, 181, 161, 0, 160, 181 })]
    [InlineData(4, false, new[] { 0, 0, 161, 91, 161, 0, 160, 91, 0, 91, 161, 90, 161, 91, 160, 90 })]
    public void PanesMeetWithoutGaps(int players, bool sideBySide, int[] expected)
    {
        var pixels = PaneArea.Split(players, sideBySide).Select(a => a.Pixels(321, 181)).SelectMany(p => new[] { p.X, p.Y, p.Width, p.Height });
        Assert.Equal(expected, pixels);
    }

    [Fact]
    public void PanesAreChecked()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PaneArea.Split(5));
        Assert.Equal(.8f, PaneArea.Split(2, true)[0].Aspect(1.6f));
        Scene With(params ScenePane[] panes)
        {
            var scene = new Scene();
            scene.Panes.AddRange(panes);
            return scene;
        }
        var view = new Scene();
        With(new ScenePane(view, PaneArea.Full)).CheckPanes();
        Assert.Throws<ArgumentException>(With(new ScenePane(view, PaneArea.Full), new ScenePane(view, PaneArea.Full)).CheckPanes);
        Assert.Throws<ArgumentException>(With(new ScenePane(With(new ScenePane(view, PaneArea.Full)), PaneArea.Full)).CheckPanes);
        Assert.Throws<ArgumentOutOfRangeException>(With(new ScenePane(view, new(.5f, 0, .6f, 1))).CheckPanes);
        Assert.Throws<ArgumentException>(With([.. Enumerable.Range(0, 5).Select(_ => new ScenePane(new(), PaneArea.Full))]).CheckPanes);
    }

    [Fact]
    public void PicksReachIntoPanes()
    {
        Scene View(string id, float x)
        {
            var scene = new Scene();
            scene.Batches.Add(new(Square(), [new(Matrix4x4.CreateScale(.5f) * Matrix4x4.CreateTranslation(x, 0, .5f), Vector4.One)]) { Id = id });
            return scene;
        }
        var frame = new Scene();
        var areas = PaneArea.Split(2, true);
        frame.Panes.Add(new(View("left", 0), areas[0]));
        frame.Panes.Add(new(View("right", 0), areas[1]));
        frame.Batches.Add(new(Square(), [new(Matrix4x4.CreateScale(2) * Matrix4x4.CreateTranslation(0, 0, .9f), Vector4.One)]) { Id = "hidden" });
        frame.Batches.Add(new(Square(), [new(Matrix4x4.CreateScale(.05f, 1, 1) * Matrix4x4.CreateTranslation(0, 0, 0), Vector4.One)])
            { Id = "border", Passes = RenderPass.Overlay });

        var left = ScenePicker.Pick(frame, 80, 40, 20, 20);
        Assert.Equal(("left", 0), (left.Hit!.Object.ObjectId, left.Hit.Object.Pane));
        Assert.Equal(("right", 1), (ScenePicker.Pick(frame, 80, 40, 60, 20).Hit!.Object.ObjectId, 1));
        var middle = ScenePicker.Pick(frame, 80, 40, 40, 20);
        Assert.Equal(("border", null), (middle.Hit!.Object.ObjectId, middle.Hit.Object.Pane));
        Assert.Null(ScenePicker.Pick(frame, 80, 40, 1, 1).Hit);

        var map = ScenePicker.Map(frame, 80, 40);
        for (int y = 0; y < 40; y++)
            for (int x = 0; x < 80; x++)
            {
                int index = map.Pixels[y * 80 + x];
                var pick = ScenePicker.Pick(frame, 80, 40, x, y);
                var layers = index < 0 ? [] : map.Signatures[index].Layers;
                Assert.Equal(pick.Layers.Select(l => (l.Object.ObjectId, l.Object.Pane, l.Decision)), layers.Select(l => (l.Object.ObjectId, l.Object.Pane, l.Decision)));
            }
    }

    private static Mesh Square() => new(
        [.. new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }.Select(c => new Vertex(new(c.Item1, c.Item2, 0), Vector3.UnitZ, Vector4.One, default))],
        [0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0]);
}
