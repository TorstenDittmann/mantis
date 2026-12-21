using System.Buffers.Binary;
using System.Numerics;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class HotReloadTests
{
    // A cursor moves over three crates and marks them. The camera would follow the selection,
    // so preserving it across a reload keeps both the view and the selection.
    private class Yard : Game.Game
    {
        public override string Title => "Yard";
        public override bool IsComplete => Tick >= 900;
        public override Replay<GameInput> Replay { get; } = new([
            new(10, GameInput.East), new(20, GameInput.Use), new(200, GameInput.East), new(400, GameInput.Use)]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public int Selected;
        public readonly bool[] Marked = new bool[3];
        protected override void OnReset() => (Selected, Marked[0], Marked[1], Marked[2]) = (Seed % 3, false, false, false);
        protected override void OnTick(GameInput input)
        {
            switch (input)
            {
                case GameInput.East: Selected = Math.Min(2, Selected + 1); Emit(new("selected", $"crate-{Selected}")); break;
                case GameInput.West: Selected = Math.Max(0, Selected - 1); Emit(new("selected", $"crate-{Selected}")); break;
                case GameInput.Use: Marked[Selected] ^= true; Emit(new("marked", $"crate-{Selected}")); break;
            }
        }
        public override JsonObject State => new()
        {
            ["selection"] = new JsonObject
            {
                ["index"] = Selected, ["marked"] = new JsonArray(Marked.Select(m => (JsonNode)m).ToArray())
            }
        };
    }

    private sealed class SavedYard : Yard, ICheckpointableGame
    {
        public bool Restored, Corrupt;
        public byte[] CaptureCheckpoint() => [(byte)Selected, .. Marked.Select(m => (byte)(m ? 1 : 0))];
        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            Restored = true;
            Selected = Corrupt ? 0 : data[0];
            for (int i = 0; i < Marked.Length; i++) Marked[i] = data[i + 1] != 0;
        }
    }

    // Each instance counts from a shared counter, so a second instance cannot reproduce the first.
    private sealed class Drifting : Yard
    {
        private static int _instances;
        private readonly int _offset = Interlocked.Increment(ref _instances);
        public override JsonObject State => new() { ["offset"] = _offset, ["selection"] = base.State["selection"]!.DeepClone() };
    }

    private sealed class Pilot : CommandGame
    {
        public override string Title => "Pilot";
        public override bool IsComplete => false;
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override Replay<PlayerCommand> CommandReplay { get; } = new([
            new(3, new(MoveX: .5, Pressed: PlayerButtons.Use)), new(50, new(LookX: .25))]);
        private double _x, _yaw;
        private int _uses;
        protected override void OnReset() => (_x, _yaw, _uses) = (0, 0, 0);
        protected override void OnCommand(PlayerCommand command)
        {
            _x += command.MoveX;
            _yaw += command.LookX;
            if ((command.Pressed & PlayerButtons.Use) == 0) return;
            _uses++;
            Emit(new("used", "pilot"));
        }
        public override JsonObject State => new() { ["pilot"] = new JsonObject { ["x"] = _x, ["yaw"] = _yaw, ["uses"] = _uses } };
    }

    private static void Live(GameSession session, params GameInput[] inputs)
    {
        foreach (var input in inputs) Assert.True(session.Step(input));
    }

    [Fact]
    public void ReplayRebuildsLiveSelectionAtTheSameTickAndKeepsRunning()
    {
        var session = new GameSession(new Yard(), seed: 4);
        session.KeepInputHistory();
        session.Seek(25);
        Live(session, GameInput.West, GameInput.None, GameInput.Use, GameInput.West, GameInput.None, GameInput.None);
        var before = session.Snapshot();
        var running = session.Game;
        var fresh = new Yard();

        var result = session.Reload(fresh);

        Assert.Same(fresh, session.Game);
        Assert.Equal(ReloadMethod.Replay, result.Method);
        Assert.Equal(31, result.Tick);
        Assert.True(JsonNode.DeepEquals(before, session.Snapshot()), session.Snapshot().ToJsonString());
        Assert.Equal(0, fresh.Selected);
        Assert.Equal([false, true, true], fresh.Marked);

        // Both continue identically, including the recording's later inputs.
        var reference = new GameSession(new Yard(), seed: 4);
        reference.Seek(25);
        Live(reference, GameInput.West, GameInput.None, GameInput.Use, GameInput.West, GameInput.None, GameInput.None);
        for (int i = 0; i < 400; i++)
        {
            Assert.Equal(reference.Step(), session.Step());
            Assert.True(JsonNode.DeepEquals(reference.Snapshot(), session.Snapshot()));
        }
        Assert.Equal(31, running.Tick); // The previous instance is left where it was.
    }

    [Fact]
    public void CheckpointsTransferStateAndEventsWithoutReplaying()
    {
        var session = new GameSession(new SavedYard(), seed: 1);
        session.Seek(400);
        Assert.True(session.CheckpointCount > 0);
        var before = session.Snapshot();
        Assert.Single(before["events"]!.AsArray()); // The Use at tick 400 marks a crate.
        var fresh = new SavedYard();

        var result = session.Reload(fresh);

        Assert.Equal(ReloadMethod.Checkpoint, result.Method);
        Assert.True(fresh.Restored);
        Assert.True(JsonNode.DeepEquals(before, session.Snapshot()));
        Assert.Equal(0, session.CheckpointCount); // Samples of the old instance are discarded.
        Assert.Equal(400, session.Seek(400));
        Assert.True(JsonNode.DeepEquals(before, session.Snapshot()));
    }

    [Fact]
    public void AnIncompleteCheckpointFallsBackToTheInputHistory()
    {
        var session = new GameSession(new SavedYard(), seed: 1);
        session.KeepInputHistory();
        session.Seek(210);
        var before = session.Snapshot();
        var fresh = new SavedYard { Corrupt = true };

        Assert.Equal(ReloadMethod.Replay, session.Reload(fresh).Method);
        Assert.True(JsonNode.DeepEquals(before, session.Snapshot()));
    }

    [Fact]
    public void HistoryAfterACheckpointSeekStartsFromTheRecording()
    {
        var session = new GameSession(new SavedYard(), seed: 2);
        session.KeepInputHistory();
        session.Seek(480);
        session.Seek(250); // Restores the checkpoint at 240 and replays ten ticks.
        Live(session, GameInput.West, GameInput.Use);
        var before = session.Snapshot();
        var fresh = new Yard();
        Assert.Throws<ArgumentException>(() => session.Reload(fresh)); // A different game type.
        var saved = new SavedYard { Corrupt = true };

        Assert.Equal(ReloadMethod.Replay, session.Reload(saved).Method);
        Assert.True(JsonNode.DeepEquals(before, session.Snapshot()));
    }

    [Fact]
    public void CommandHistoryReplaysLiveCommands()
    {
        var session = new GameSession(new Pilot());
        session.KeepInputHistory();
        session.Seek(10);
        Assert.True(session.StepCommand(new(MoveX: -1, Pressed: PlayerButtons.Use)));
        Assert.True(session.StepCommand(new(LookX: 1.5)));
        Assert.True(session.StepCommand(default));
        var before = session.Snapshot();

        Assert.Equal(ReloadMethod.Replay, session.Reload(new Pilot()).Method);
        Assert.True(JsonNode.DeepEquals(before, session.Snapshot()), session.Snapshot().ToJsonString());
        Assert.Equal(-.5, before["state"]!["pilot"]!["x"]!.GetValue<double>());
    }

    [Fact]
    public void DisagreementAndFailedChecksKeepTheRunningGame()
    {
        var session = new GameSession(new Drifting());
        session.KeepInputHistory();
        session.Seek(30);
        var running = session.Game;
        var error = Assert.Throws<InvalidDataException>(() => session.Reload(new Drifting()));
        Assert.Contains("tick 30", error.Message);
        Assert.Same(running, session.Game);

        var yard = new GameSession(new Yard());
        yard.KeepInputHistory();
        yard.Seek(30);
        var original = yard.Game;
        Assert.Throws<InvalidDataException>(() => yard.Reload(new Yard(), _ => throw new InvalidDataException("draw failed")));
        Assert.Same(original, yard.Game);
        Assert.Equal(30, yard.Game.Tick);
        // The running instance can come back after a rejected version.
        var next = new Yard();
        yard.Reload(next);
        Assert.Equal(ReloadMethod.Replay, yard.Reload(original).Method);
        Assert.Same(original, yard.Game);
    }

    [Fact]
    public void ReloadNeedsHistoryOrCheckpoints()
    {
        var session = new GameSession(new Yard());
        session.Seek(5);
        Assert.False(session.HasInputHistory);
        Assert.Throws<InvalidOperationException>(() => session.Reload(new Yard()));
        // Enabling midway takes effect at the next seek.
        session.KeepInputHistory();
        Assert.False(session.HasInputHistory);
        session.Seek(5);
        Assert.True(session.HasInputHistory);
        Assert.Equal(5, session.Reload(new Yard()).Tick);
    }

    [Fact]
    public void TimelinesRestoreIntoAnotherInstance()
    {
        var source = new Yard();
        source.Reset();
        for (int i = 0; i < 20; i++) source.Step(i == 19 ? GameInput.Use : GameInput.None);
        var target = new Yard();
        target.Reset();
        source.CaptureTimeline().RestoreTo(target);
        Assert.Equal(20, target.Tick);
        Assert.Equal(source.Events.ToArray(), target.Events.ToArray());
        Assert.Throws<InvalidOperationException>(() => source.CaptureTimeline().RestoreTo(new Tiny()));
    }

    private sealed class Tiny() : Game.Game(0)
    {
        public override string Title => "Tiny";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override JsonObject State => [];
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
    }

    [Fact]
    public void AssetsLoadFromADirectoryAndReplaceAnAssemblysVersion()
    {
        var dir = Directory.CreateTempSubdirectory("mantis-reload-");
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, "manifest.json"), """{"materials":{"paint":"#ff8000"}}""");
            var first = Assets.LoadDirectory(dir.FullName);
            Assert.Equal(new Vector4(1, 128 / 255f, 0, 1), first.Material("paint"));

            // A dynamic assembly has no embedded Assets/manifest.json of its own.
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ReloadProbe"), AssemblyBuilderAccess.Run);
            Assets.Replace(assembly, first);
            Assert.Same(first, Assets.Load(assembly));
            File.WriteAllText(Path.Combine(dir.FullName, "manifest.json"), """{"materials":{"paint":"#0000ff"}}""");
            var second = Assets.LoadDirectory(dir.FullName);
            Assets.Replace(assembly, second);
            Assert.Same(second, Assets.Load(assembly));
            Assert.Equal(new Vector4(0, 0, 1, 1), Assets.Load(assembly).Material("paint"));

            File.WriteAllText(Path.Combine(dir.FullName, "manifest.json"), """{"meshes":{"crate":"Prepared/crate.obj"}}""");
            var missing = Assert.Throws<InvalidDataException>(() => Assets.LoadDirectory(dir.FullName));
            Assert.Contains("Asset 'crate' (Assets/Prepared/crate.obj)", missing.Message);
            File.Delete(Path.Combine(dir.FullName, "manifest.json"));
            Assert.Throws<InvalidDataException>(() => Assets.LoadDirectory(dir.FullName));
            Assert.Same(second, Assets.Load(assembly));
        }
        finally { dir.Delete(recursive: true); }
    }

    [Fact]
    public void WatchPublishesPreparedSnapshotsAndFailures()
    {
        var dir = Directory.CreateTempSubdirectory("mantis-watch-");
        try
        {
            string At(string path) => Path.Combine(dir.FullName, path);
            Directory.CreateDirectory(At("Art"));
            Directory.CreateDirectory(At("Assets"));
            File.WriteAllText(At("Game.csproj"), "<Project/>");
            File.WriteAllText(At("Assets/manifest.json"), "{}\n");
            File.WriteAllText(At("Art/crate.obj"), "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n");
            File.WriteAllText(At("Art/prepare.json"), """{"meshes":{"crate":"crate.obj"},"materials":{"paint":"#ff0000"}}""");
            var watch = new AssetWatch(dir.FullName);
            JsonNode Signal() => JsonNode.Parse(File.ReadAllText(watch.SignalPath))!;

            watch.Rebuild(CancellationToken.None);
            var ready = Signal();
            Assert.Equal(1, ready["revision"]!.GetValue<long>());
            Assert.Equal("ready", ready["status"]!.GetValue<string>());
            string first = ready["assets"]!.GetValue<string>();
            Assert.Equal(new Vector4(1, 0, 0, 1), Assets.LoadDirectory(first).Material("paint"));

            // Unchanged outputs publish nothing new.
            watch.Rebuild(CancellationToken.None);
            Assert.Equal(1, Signal()["revision"]!.GetValue<long>());

            File.WriteAllText(At("Art/crate.obj"), "v 0 0 0\nv 1 0 0\nf 1 2 9\n");
            watch.Rebuild(CancellationToken.None);
            var failed = Signal();
            Assert.Equal("failed", failed["status"]!.GetValue<string>());
            Assert.Contains("crate.obj", failed["error"]!.GetValue<string>());
            // The project keeps the last good preparation and its snapshot.
            Assert.Equal(3, Assets.LoadDirectory(At("Assets")).Mesh("crate").Vertices.Length);
            Assert.True(Directory.Exists(first));

            // A repair publishes again, even when it restores identical outputs.
            File.WriteAllText(At("Art/crate.obj"), "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n");
            watch.Rebuild(CancellationToken.None);
            Assert.Equal("ready", Signal()["status"]!.GetValue<string>());
            Assert.Equal(3, Signal()["revision"]!.GetValue<long>());

            File.WriteAllText(At("Art/prepare.json"), """{"meshes":{"crate":"crate.obj"},"materials":{"paint":"#00ff00"}}""");
            watch.Rebuild(CancellationToken.None);
            var latest = Signal();
            Assert.Equal(4, latest["revision"]!.GetValue<long>());
            Assert.Equal(new Vector4(0, 1, 0, 1), Assets.LoadDirectory(latest["assets"]!.GetValue<string>()).Material("paint"));
            // The previous snapshot stays for a host that is still loading it. Older ones go.
            Assert.False(Directory.Exists(first));
            Assert.Equal(2, Directory.GetDirectories(Path.GetDirectoryName(watch.SignalPath)!).Length);
        }
        finally { dir.Delete(recursive: true); }
    }
}
