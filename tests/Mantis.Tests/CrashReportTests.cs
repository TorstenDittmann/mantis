using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Headless;
using Mantis.Native;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

// The reporter wraps the console, which every test class shares.
[CollectionDefinition(nameof(CrashReportTests), DisableParallelization = true)]
public sealed class CrashReportCollection;

[Collection(nameof(CrashReportTests))]
public sealed class CrashReportTests : IDisposable
{
    private readonly string _work = Directory.CreateTempSubdirectory("mantis-crash-").FullName;
    public void Dispose() => Directory.Delete(_work, true);

    // Fires until the magazine is empty, then forgets to check.
    private sealed class Trap : CommandGame
    {
        private readonly int[] _magazine = new int[3];
        private int _shots;
        public string Typed { get; private set; } = "";
        public override string Title => "Trap";
        public override bool IsComplete => false;
        public override Replay<PlayerCommand> CommandReplay { get; } = new([]);
        public override JsonObject State => new() { ["gun"] = new JsonObject { ["shots"] = _shots } };
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        protected override void OnReset() => (_shots, Typed) = (0, "");
        protected override void OnCommand(PlayerCommand command)
        {
            if (command.Text.Value != 0) Typed += command.Text;
            if ((command.Pressed & PlayerButtons.Fire) != 0) _magazine[_shots++] = 1;
        }
    }

    // The same mistake in a game with the six simple actions.
    private sealed class SimpleTrap() : Mantis.Game.Game(4)
    {
        private readonly int[] _magazine = new int[3];
        private int _shots;
        public override string Title => "Simple trap";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([]);
        public override JsonObject State => new();
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        protected override void OnReset() => _shots = 0;
        protected override void OnTick(GameInput input)
        {
            if (input == GameInput.Use) _magazine[_shots++] = 1;
        }
    }

    private static readonly PlayerCommand Fire = new(LookX: .1, Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire);

    private static GameSession Recorded(Trap game, int seed = 0)
    {
        var session = new GameSession(game, seed);
        session.KeepRecentInputs();
        return session;
    }

    [Fact]
    public void ACrashAfterALongRunStillNamesTheGame()
    {
        // .NET optimizes a method in the background after it has run often. Give it time to.
        var commands = new GameSession(new Trap());
        var simple = new GameSession(new SimpleTrap());
        for (int round = 0; round < 4; round++)
        {
            for (int i = 0; i < 50_000; i++)
            {
                commands.StepCommand(new(MoveX: 1));
                simple.Step(GameInput.North);
            }
            Thread.Sleep(250);
        }

        var error = Assert.Throws<IndexOutOfRangeException>(() =>
        {
            for (int i = 0; i < 4; i++) commands.StepCommand(Fire);
        });
        Assert.Contains("Trap.OnCommand", error.StackTrace);
        error = Assert.Throws<IndexOutOfRangeException>(() =>
        {
            for (int i = 0; i < 4; i++) simple.Step(GameInput.Use);
        });
        Assert.Contains("SimpleTrap.OnTick", error.StackTrace);
    }

    [Fact]
    public void ACrashInATickIsReportedAndHappensAgainFromTheReport()
    {
        var session = Recorded(new Trap(), seed: 7);
        string? path = null;
        using (var reporter = new CrashReporter("Trap", typeof(Trap).Assembly, _work) { Session = session })
        {
            Console.Error.WriteLine("Loaded the range");
            reporter.Details = () => new JsonObject { ["level"] = "range", ["file"] = "/home/jane/maps/range.map" };
            var frames = reporter.Trace = new Mantis.Graphics.FrameTrace(0);
            for (int i = 0; i < 5; i++)
            {
                reporter.Frame(i);
                frames.Stepped(i, 1);
                frames.End(new() { Result = Mantis.Graphics.FrameTrace.Result.Presented });
            }
            var error = Assert.Throws<IndexOutOfRangeException>(() =>
            {
                for (int i = 1; i < 100; i++) session.StepCommand(i % 5 == 0 ? Fire : default);
            });
            path = reporter.Report(error);
            Assert.Equal(path, reporter.Report(new InvalidOperationException("A later error")));
        }

        var report = JsonNode.Parse(File.ReadAllText(path!))!;
        Assert.Equal("System.IndexOutOfRangeException", (string?)report["error"]!["type"]);
        Assert.Contains(report["error"]!["stack"]!.AsArray(), line => ((string)line!).Contains("OnCommand"));
        Assert.Equal("main", (string?)report["thread"]!["name"]);
        Assert.True((bool)report["fatal"]!);
        Assert.Equal(20, (int)report["tick"]!);
        Assert.Equal(session.Game.Build, (string?)report["game"]!["build"]);
        Assert.StartsWith("0.", (string?)report["mantis"]!["version"]);
        Assert.Equal("~/maps/range.map", (string?)report["details"]!["file"]);
        Assert.Equal(5, (int)report["frames"]!["drawn"]!);
        Assert.Equal([0, 1, 2, 3, 4], report["frames"]!["recent"]!.AsArray().Select(f => (int)f!["tick"]!));
        Assert.Contains("Loaded the range", report["log"]!.AsArray().Select(line => (string)line!));
        Assert.Equal([5, 10, 15, 20], report["replay"]!["inputs"]!.AsArray().Select(i => (int)i!["tick"]!));

        using var output = new StringWriter();
        using var errors = new StringWriter();
        int code = GameRunner.Run(["run", "--replay", path!], new Trap(), () => new Trap(), output, errors);
        var result = JsonNode.Parse(output.ToString())!;
        Assert.Equal(1, code);
        Assert.True((bool)result["reproduced"]!);
        Assert.Equal(20, (int)result["tick"]!);
        Assert.Equal(7, (int)result["seed"]!);
        Assert.Equal("", errors.ToString().Split('\n')[1]);

        // Stopping short of the crash gives an ordinary run, such as to save a trace and look at it.
        using var before = new StringWriter();
        Assert.Equal(0, GameRunner.Run(["run", "--replay", path!, "--until", "19"], new Trap(), () => new Trap(), before, errors));
        Assert.False((bool)JsonNode.Parse(before.ToString())!["reproduced"]!);
    }

    private sealed class Faulty(Exception fault) : Mantis.Game.Game(4)
    {
        public override string Title => "Faulty";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([]);
        public override JsonObject State => new();
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        protected override void OnReset() { }
        protected override void OnTick(GameInput input)
        {
            if (Tick == 3) throw fault;
        }
    }

    [Fact]
    public void AFaultInTheGameSaysWhereItHappened()
    {
        string Explain(Exception fault, string until)
        {
            using var text = new StringWriter();
            Faulty? game = null;
            var error = Assert.ThrowsAny<Exception>(() => GameRunner.Run(["run", "--until", until], game = new(fault), () => game = new(fault), TextWriter.Null, TextWriter.Null));
            GameRunner.Explain(error, game, text);
            return text.ToString();
        }
        string text = Explain(new InvalidOperationException("No road"), "9");
        Assert.StartsWith("No road", text);
        Assert.Contains("System.InvalidOperationException at tick 3", text);
        Assert.Contains("Faulty.OnTick", text);
        // An argument the game got wrong is a fault of the game too. One on the command line is not.
        Assert.Contains("Faulty.OnTick", Explain(new ArgumentException("Bad speed"), "9"));
        using var plain = new StringWriter();
        GameRunner.Explain(new ArgumentException("Expected integer for --until."), null, plain);
        Assert.Equal("Expected integer for --until.", plain.ToString().Trim());
    }

    [Fact]
    public void TheNextStartHearsAboutACrashOnce()
    {
        using (var first = new CrashReporter("Trap", folder: _work))
        {
            Assert.Null(first.TakePrevious());
            // An audio error the game survived is not a crash.
            Assert.NotNull(first.Report(new AudioFault("Delay effect on bus 2", new InvalidOperationException("Broken"))));
            Assert.Null(first.TakePrevious());
            first.Frame(42);
            Assert.NotNull(first.Report(new InvalidOperationException("Out of road")));
        }
        using var second = new CrashReporter("Trap", folder: _work);
        var crash = second.TakePrevious();
        Assert.Equal(("System.InvalidOperationException", "Out of road", "main", 42L), (crash!.Error, crash.Message, crash.Thread, crash.Tick!.Value));
        Assert.True(File.Exists(crash.Path));
        Assert.InRange(crash.Time, DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Null(second.TakePrevious());
    }

    [Fact]
    public void ABrokenGameStillLeavesAReport()
    {
        using var reporter = new CrashReporter("Trap", folder: _work) { Details = () => throw new NullReferenceException("No level") };
        string path = reporter.Report(new InvalidOperationException("First"))!;
        var report = JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Equal("First", (string?)report["error"]!["message"]);
        Assert.Contains("No level", (string?)report["details"]!["unavailable"]);
        Assert.Null(report["replay"]);
        Assert.Equal([path], Directory.GetFiles(_work));
    }

    [Fact]
    public void OldReportsAndRepeatedFaultsDoNotPileUp()
    {
        for (int i = 0; i < CrashReporter.KeptReports + 3; i++)
        {
            using var run = new CrashReporter("Trap", folder: _work);
            Assert.NotNull(run.Report(new InvalidOperationException($"Crash {i}")));
            Thread.Sleep(2);
        }
        Assert.Equal(CrashReporter.KeptReports, Directory.GetFiles(_work, "crash-*").Length);
        Assert.Contains("Crash 12", File.ReadAllText(Directory.GetFiles(_work, "crash-*").Order(StringComparer.Ordinal).Last()));

        using var reporter = new CrashReporter("Trap", folder: _work);
        for (int i = 0; i < 20; i++) reporter.Report(new AudioFault("voice", new InvalidOperationException("Same")));
        Assert.Single(Directory.GetFiles(_work, "audio-*"));
        for (int i = 0; i < 20; i++) reporter.Report(new AudioFault($"effect {i}", new InvalidOperationException("Other")));
        Assert.Equal(3, Directory.GetFiles(_work, "audio-*").Length);
    }

    [Fact]
    public void FaultsInTheSameMillisecondEachKeepTheirReport()
    {
        for (int run = 0; run < 50; run++)
        {
            string folder = Path.Combine(_work, $"{run}");
            using var reporter = new CrashReporter("Trap", folder: folder);
            for (int i = 0; i < 3; i++)
                Assert.NotNull(reporter.Report(new AudioFault($"effect {i}", new InvalidOperationException("Burst"))));
            Assert.Equal(3, Directory.GetFiles(folder, "audio-*.json").Length);
        }
    }

    [Theory]
    [InlineData("/home/jane", "Missing '/home/jane/Games/a.png'", "Missing '~/Games/a.png'")]
    [InlineData("/home/jane", "/home/janet/x and /home/jane", "~/x and ~")]
    [InlineData("/Users/jane", "at Game.Run() in /Users/build agent/src/Game.cs:line 4", "at Game.Run() in ~/src/Game.cs:line 4")]
    [InlineData(@"C:\Users\Jane Doe", @"Missing 'C:\Users\Jane Doe\AppData\x.sav' or c:/users/jane doe/y", @"Missing '~\AppData\x.sav' or ~/y")]
    [InlineData(@"C:\Users\jane", @"D:\Users\bob\x, ""C:\\Users\\jane\\y""", @"~\x, ""~\\y""")]
    [InlineData("/", "assets/home/door.glb at /opt/game", "assets/home/door.glb at /opt/game")]
    public void UserFoldersNeverReachAReport(string home, string text, string expected) =>
        Assert.Equal(expected, CrashReporter.Scrub(text, home));

    [Fact]
    public void TypedTextIsHiddenAndLongRunsKeepOnlyTheirEnd()
    {
        var game = new Trap();
        var session = Recorded(game);
        foreach (char c in "Jo 1\n") session.StepCommand(new PlayerCommand { Text = new Rune(c) });
        Assert.Equal("Jo 1\n", game.Typed);
        var inputs = session.CaptureInputs()!;
        Assert.Equal("xx x\n", string.Concat(inputs["inputs"]!.AsArray().Select(i => (string)i!["input"]!["text"]!)));
        Assert.True((bool)inputs["textHidden"]!);

        session = new GameSession(new Trap());
        session.KeepRecentInputs(limit: 1000);
        for (int i = 0; i < 1000; i++) session.StepCommand(new(MoveX: 1));
        Assert.True((bool)session.CaptureInputs()!["complete"]!);
        Assert.True(session.HasInputHistory);
        for (int i = 0; i < 5000; i++) session.StepCommand(new(MoveX: 1));
        inputs = session.CaptureInputs()!;
        Assert.False((bool)inputs["complete"]!);
        // Reload must not mistake the tail for the whole run.
        Assert.False(session.HasInputHistory);
        var ticks = inputs["inputs"]!.AsArray().Select(i => (int)i!["tick"]!).ToArray();
        Assert.InRange(ticks.Length, GameSession.RecentInputs, 2 * GameSession.RecentInputs);
        Assert.Equal(Enumerable.Range(6000 - ticks.Length + 1, ticks.Length), ticks);
        session.Seek(0);
        Assert.True((bool)session.CaptureInputs()!["complete"]!);
    }

    [Fact]
    public void ABrokenEffectIsBypassedAndTheRestKeepsPlaying()
    {
        var settings = new AudioMixer();
        var room = settings.AddBus("room");
        var delay = new Delay { Dry = .5f };
        // No setter allows this value. It stands for a bug in the effect, like the one that once crashed a game.
        typeof(Delay).GetField("_time", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(delay, 1e9f);
        room.Effects.Add(delay);
        settings.Buses[0].Effects.Clear();
        var mixer = new SoundMixer(48_000);
        mixer.Configure(settings);
        var clip = new SoundClip([.. Enumerable.Repeat(.25f, 48_000)], 48_000, 1);
        mixer.Start(0, clip, true, new(1, 1) { Bus = room.Index }, 0);

        var output = new float[2 * SoundMixer.BlockFrames];
        for (int i = 0; i < 4; i++)
        {
            mixer.Mix(output);
            mixer.Configure(settings);
            Assert.Equal(.25f, output[100], 3);
        }
        Assert.Equal(1, mixer.Faults);
        Assert.True(mixer.TryTakeFault(out var fault));
        Assert.Equal($"Delay effect on bus {room.Index}", fault.Source);
        Assert.IsType<IndexOutOfRangeException>(fault.Error);
        Assert.False(mixer.TryTakeFault(out _));

        // A replacement works again.
        room.Effects[0] = new Delay { Dry = .5f, Wet = 0 };
        mixer.Configure(settings);
        mixer.Mix(output);
        mixer.Mix(output);
        Assert.Equal(.125f, output[100], 3);
        Assert.Equal(1, mixer.Faults);
    }

    [Fact]
    public void AFullDiskEndsTheRecordingAndNotTheGame()
    {
        var mixer = new SoundMixer(48_000);
        using var stream = new FullDisk();
        mixer.Capture = new WaveRecorder(stream, 48_000, leaveOpen: true);
        stream.Full = true;
        var output = new float[2 * SoundMixer.BlockFrames];
        mixer.Mix(output);
        mixer.Mix(output);
        Assert.Null(mixer.Capture);
        Assert.True(mixer.TryTakeFault(out var fault));
        Assert.Equal("recording", fault.Source);
        Assert.Equal(1, mixer.Faults);
        Assert.Equal(2 * SoundMixer.BlockFrames, mixer.FramesMixed);
    }

    private sealed class FullDisk : MemoryStream
    {
        public bool Full;
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (Full) throw new IOException("No space left on device");
            base.Write(buffer, offset, count);
        }
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (Full) throw new IOException("No space left on device");
            base.Write(buffer);
        }
    }
}
