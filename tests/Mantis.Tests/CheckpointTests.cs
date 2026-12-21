using System.Buffers.Binary;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class CheckpointTests
{
    private sealed class Counter : Game.Game, ICheckpointableGame
    {
        public override string Title => "Counter";
        public override bool IsComplete => Tick == 600;
        public override Replay<GameInput> Replay { get; } = new([
            new(2, GameInput.Use), new(3, GameInput.East), new(6, GameInput.Use), new(120, GameInput.Use),
            new(121, GameInput.North), new(241, GameInput.West), new(600, GameInput.Use)]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override JsonObject State => new() { ["player"] = new JsonObject { ["value"] = Value } };
        public int Value, Steps, Captures, RestoredTick, RestoredEvents;
        private readonly byte[] _scratch = new byte[sizeof(int)];

        protected override void OnReset() => Value = Seed;

        protected override void OnTick(GameInput input)
        {
            Steps++;
            Value += Tick + 10 * (int)input;
            if (input != GameInput.Use) return;
            Emit(new("used", "player"));
            Emit(new("opened", "box", "unlocked"));
        }

        public byte[] CaptureCheckpoint()
        {
            Captures++;
            BinaryPrimitives.WriteInt32LittleEndian(_scratch, Value);
            return _scratch; // Later captures reuse the same buffer.
        }

        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            RestoredTick = Tick;
            RestoredEvents = Events.Length;
            Value = BinaryPrimitives.ReadInt32LittleEndian(data);
        }
    }

    [Fact]
    public void BackwardSeekRestoresExactInputEventsAndSparseCursor()
    {
        var game = new Counter();
        var session = new GameSession(game, seed: 93);
        var reference = new GameSession(new Counter(), seed: 93);
        reference.ConfigureCheckpoints(maxCount: 0);
        session.Seek(600);
        Assert.Equal(5, session.CheckpointCount);
        int steps = game.Steps;
        reference.Seek(120);
        Assert.Equal(120, session.Seek(120));
        Assert.Equal(steps, game.Steps);
        Assert.Equal(120, game.RestoredTick);
        Assert.Equal(2, game.RestoredEvents);
        Assert.Equal(GameInput.Use, session.LastInput);
        Assert.True(JsonNode.DeepEquals(reference.Snapshot(), session.Snapshot()));

        reference.Step();
        session.Step();
        Assert.Equal(GameInput.North, session.LastInput);
        Assert.True(JsonNode.DeepEquals(reference.Snapshot(), session.Snapshot()));

        session.Seek(247);
        Assert.Equal(240, game.RestoredTick);
        Assert.Equal(steps + 8, game.Steps);
        reference.Seek(247);
        Assert.True(JsonNode.DeepEquals(reference.Snapshot(), session.Snapshot()));
        Assert.Equal(600, session.Seek(1000));
        Assert.False(session.Step());
        Assert.Equal(2, game.Events.Length);
        Assert.Equal(0, session.Seek(0));
        Assert.Equal(93, game.Value);
        Assert.Equal(GameInput.None, session.LastInput);
        Assert.True(game.Events.IsEmpty);
    }

    [Fact]
    public void LiveTakeoverNeverPollutesRecordedCheckpoints()
    {
        var game = new Counter();
        var session = new GameSession(game);
        session.ConfigureCheckpoints(interval: 2);
        session.Seek(2);
        session.Step(GameInput.None); // Suppress recorded east.
        session.Step();
        session.Step(GameInput.Use);
        session.Step();
        int branchValue = game.Value;
        Assert.Equal(1, session.CheckpointCount);
        Assert.Equal(1, game.Captures);

        session.Seek(6);
        Assert.Equal(2, game.RestoredTick);
        Assert.NotEqual(branchValue, game.Value);
        Assert.Equal(3, session.CheckpointCount);
        var fresh = new GameSession(new Counter());
        fresh.Seek(6);
        Assert.True(JsonNode.DeepEquals(fresh.Snapshot(), session.Snapshot()));
    }

    [Fact]
    public void RetentionHonorsBothBudgetsAndSkipsOversizedEntries()
    {
        var game = new Counter();
        var session = new GameSession(game);
        session.ConfigureCheckpoints(interval: 1, maxCount: 2, maxBytes: 8);
        session.Seek(4);
        // Tick 2 has two events. Retain only ticks 3 and 4.
        Assert.Equal(2, session.CheckpointCount);
        Assert.Equal(8, session.CheckpointBytes);
        session.Seek(3);
        Assert.Equal(3, game.RestoredTick);
        session.Seek(2);
        Assert.Equal(3, game.RestoredTick); // No restore available before tick 3.
        Assert.Equal(2, game.Events.Length);
        Assert.Equal(2, session.CheckpointCount);

        session.ConfigureCheckpoints(interval: 1, maxCount: 10, maxBytes: 4);
        Assert.Equal(0, session.CheckpointBytes);
        session.Seek(8);
        Assert.Equal(1, session.CheckpointCount);
        Assert.Equal(4, session.CheckpointBytes);
        session.ConfigureCheckpoints(interval: 1, maxCount: 2);
        session.Seek(8);
        Assert.Equal(2, session.CheckpointCount);
        Assert.Equal(8, session.CheckpointBytes);
        int captures = game.Captures;
        session.ConfigureCheckpoints(maxBytes: 0);
        session.Seek(600);
        Assert.Equal(captures, game.Captures);
        Assert.Equal(0, session.CheckpointCount);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ConfigureCheckpoints(interval: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ConfigureCheckpoints(maxCount: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ConfigureCheckpoints(maxBytes: -1));
    }

    private sealed class Walker : CommandGame, ICheckpointableGame
    {
        public double X;
        public override string Title => "Walker";
        public override bool IsComplete => false;
        public override Replay<PlayerCommand> CommandReplay { get; } = new([
            new(2, new(.25, LookY: .1, Pressed: PlayerButtons.Jump, Held: PlayerButtons.Sprint, AbsoluteLook: true)),
            new(3, new(.5, Released: PlayerButtons.Jump))]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override JsonObject State => new() { ["player"] = new JsonObject { ["x"] = X } };
        protected override void OnReset() => X = 0;
        protected override void OnCommand(PlayerCommand command)
        {
            X += command.MoveX;
            if (command.Pressed.HasFlag(PlayerButtons.Jump)) Emit(new("jump", "player"));
        }
        public byte[] CaptureCheckpoint() => BitConverter.GetBytes(X);
        public void RestoreCheckpoint(ReadOnlySpan<byte> data) => X = BitConverter.ToDouble(data);
    }

    [Fact]
    public void CommandSeekRestoresButtonEdgesAndDiscardsLiveCommands()
    {
        var game = new Walker();
        var session = new GameSession(game);
        session.ConfigureCheckpoints(interval: 2);
        session.Seek(2);
        var expected = session.Snapshot();
        session.StepCommand(new(-1));
        session.Step();
        Assert.Equal(-.75, game.X);
        Assert.Equal(1, session.CheckpointCount);
        session.Seek(2);
        Assert.True(JsonNode.DeepEquals(expected, session.Snapshot()));
        Assert.Equal(game.CommandReplay.Inputs[0].Input, session.LastCommand);
        session.Step();
        Assert.Equal(PlayerButtons.Jump, session.LastCommand.Released);
        Assert.Equal(.75, game.X);
        session.Step();
        Assert.Equal(2, session.CheckpointCount);
        session.Seek(0);
        Assert.Equal(default, session.LastCommand);
    }
}
