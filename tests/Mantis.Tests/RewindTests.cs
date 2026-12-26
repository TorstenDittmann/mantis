using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class RewindTests
{
    // Bodies that a player pushes around, dice, a slowed clock, a camera and sparks behind the player.
    private sealed class Yard(RewindSettings? settings = null, int end = 100_000) : CommandGame, IRewindableGame
    {
        public static readonly SoundClip Bell = new([.. Enumerable.Range(0, 48_000).Select(i => .5f - i / 100_000f)]);
        public static readonly SoundClip Bed = new([.. Enumerable.Range(0, 240_000).Select(i => .25f)]);
        public static readonly SoundClip Hiss = new(new float[2400]);
        public static readonly ParticleEffect Sparks = new() { Rate = 40, Lifetime = new(.2f, .8f), Speed = new(1, 3), Capacity = 40, Drag = .5f };

        public Action<TimeControl>? Order;
        public RewindSettings Rewinding => settings ?? new() { Seconds = 4 };
        public void Direct(TimeControl time) => Order?.Invoke(time);
        public void TimeLoops(AudioLoops loops) { if (TimeControl.Mode == TimeMode.Rewind) loops.Add("hiss", new(Hiss)); }

        public override string Title => "Yard";
        public override bool IsComplete => Tick >= end;
        public override Replay<PlayerCommand> CommandReplay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

        public RigidWorld World = null!;
        public SeededRandom Dice = null!;
        public readonly GameClock Clock = new();
        public CameraDirector Camera = null!;
        public ParticleEmitter Trail = null!;
        public readonly ParticleSet Bursts = new() { Memory = 10 };
        public readonly GhostRecorder Ghost = new();
        public int Ticks, Score;

        protected override void OnReset()
        {
            World = new();
            World.Add(RigidMotion.Static, [RigidShape.Box(new(20, 1, 20))], new(0, -1, 0));
            for (int i = 0; i < 5; i++) World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(i * .1f, 1 + i, 0));
            Dice = new(Seed);
            Clock.Reset();
            Camera = new(CameraRig.Orbit(5), new(default));
            Trail = new(Sparks, 3, default, 0) { Memory = 10 };
            Bursts.Clear();
            Score = 0;
            Ghost.Record(0, World[1].Position, World[1].Orientation);
        }

        protected override void OnCommand(PlayerCommand command)
        {
            Ticks++;
            Clock.Advance();
            Audio.Speed = Clock.SoundSpeed;
            if ((command.Pressed & PlayerButtons.Fire) != 0)
            {
                Clock.SlowMotion(.5f, 20);
                Emit(new("shot", "player"));
                Bursts.Start(Sparks with { Duration = .2f }, (uint)Tick, World[1].Position, Tick / 60f);
                Score += Dice.Next(1, 100);
            }
            for (int i = 0; i < Clock.Ticks; i++)
            {
                World.ApplyImpulse(1, new Vector3((float)command.MoveX, 0, (float)command.MoveY) * .3f, World[1].Position);
                World.Step();
            }
            var at = World[1].Position;
            Camera.Turn((float)command.LookX, 0);
            Camera.Tick(new(at));
            Trail.Position = at;
            Trail.Advance(Tick / 60f);
            Bursts.Advance(Tick / 60f);
            Ghost.Record(Tick, at, World[1].Orientation);
        }

        public override SoundClip? SoundFor(GameEvent item) => Bell;
        public override void Loops(AudioLoops loops) => loops.Add("bed", new(Bed));

        public override JsonObject State => new()
        {
            ["world"] = new JsonObject { ["hash"] = Convert.ToHexString(World.Save()), ["score"] = Score },
            ["view"] = new JsonObject { ["eye"] = Camera.Pose.ToString(), ["reach"] = Camera.Reach, ["clock"] = Clock.Capture().ToString() }
        };

        // What a player sees and hears of the particles, down to the slot of each one.
        public string Particles() => string.Join('|', new[] { Trail }.Concat(Bursts.Emitters).SelectMany(e =>
            Enumerable.Range(0, e.Capacity).Select(i => e.Sample(i, Tick / 60f)?.ToString() ?? "-")));

        private CameraDirectorState? _saved;
        private readonly Dictionary<int, CameraDirectorState> _cameras = [];

        public byte[] CaptureCheckpoint()
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            var save = World.Save();
            writer.Write(save.Length);
            writer.Write(save);
            writer.Write(Dice.State);
            writer.Write(Score);
            var c = Clock.Capture();
            foreach (long v in new long[] { c.Units, c.Before, c.Rate, c.Sound, c.StopLeft, c.SlowEnter, c.SlowHold, c.SlowLeave, c.SlowAge }) writer.Write(v);
            foreach (float v in new[] { c.Speed, c.StopSpeed, c.SlowFrom, c.SlowTo }) writer.Write(v);
            _cameras[Tick] = Camera.Capture();
            return stream.ToArray();
        }

        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            using var reader = new BinaryReader(new MemoryStream(data.ToArray()));
            World.Restore(reader.ReadBytes(reader.ReadInt32()));
            Dice.State = reader.ReadUInt64();
            Score = reader.ReadInt32();
            var v = Enumerable.Range(0, 9).Select(_ => reader.ReadInt64()).ToArray();
            var f = Enumerable.Range(0, 4).Select(_ => reader.ReadSingle()).ToArray();
            Clock.Restore(new(v[0], v[1], (int)v[2], (int)v[3], f[0], (int)v[4], f[1], f[2], f[3], (int)v[5], (int)v[6], (int)v[7], (int)v[8]));
            Camera.Restore(_saved = _cameras[Tick]);
            Trail.Return(Tick / 60f);
            Bursts.Return(Tick / 60f);
            Ghost.Return(Tick);
        }
    }

    // Uneven input that never repeats.
    private static PlayerCommand Input(int tick, int variant = 0)
    {
        uint h = (uint)(tick / 7 * 2654435761 + variant * 97);
        var fire = tick % 45 == 20 ? PlayerButtons.Fire : 0;
        return new((h % 5 - 2.0) / 2, (h / 5 % 5 - 2.0) / 2, tick % 3 * .01, Held: fire, Pressed: fire);
    }

    private static string Everything(GameSession session) => session.Snapshot().ToJsonString() + ((Yard)session.Game).Particles();

    private static void Play(GameSession session, int until, int variant = 0)
    {
        while (session.Game.Tick < until) Assert.True(session.StepCommand(Input(session.Game.Tick + 1, variant)));
    }

    // The first tick of play after a rewind. Until then the game stands at the end of the tick that runs backward.
    private static void Resume(GameSession session, int tick, int variant = 0)
    {
        Assert.True(session.StepCommand(Input(tick, variant)));
        Assert.True(session.Played);
        Assert.Equal(tick, session.Game.Tick);
    }

    private static void Times(GameSession session, int ticks, Action<TimeControl> order)
    {
        var game = (Yard)session.Game;
        game.Order = order;
        for (int i = 0; i < ticks; i++) Assert.True(session.StepCommand(Input(9999 + i)));
        game.Order = null;
    }

    [Theory]
    [InlineData(1, 10, 1)]
    [InlineData(1, 10, 37)]
    [InlineData(1, 7, 120)]
    [InlineData(2, 10, 55)]
    [InlineData(.5f, 10, 31)]
    [InlineData(12, 10, 9)]
    [InlineData(1, 60, 80)]
    public void PlayAfterARewindMatchesAFreshRunWithTheSameInput(float speed, int interval, int held)
    {
        var session = new GameSession(new Yard(new() { Seconds = 4, Interval = interval }), 5);
        session.KeepInputHistory();
        Play(session, 263);
        Times(session, held, time => time.Rewind(speed));
        int back = 263 - (int)MathF.Floor(speed * held);
        Resume(session, back + 1, 1);

        var fresh = new GameSession(new Yard(), 5);
        Play(fresh, back);
        Play(fresh, back + 1, 1);
        Assert.Equal(Everything(fresh), Everything(session));
        for (int tick = back + 2; tick <= back + 150; tick++)
        {
            Play(session, tick, 1);
            Play(fresh, tick, 1);
            Assert.Equal(Everything(fresh), Everything(session));
        }
        Assert.Equal(1, session.Game.TimeControl.Rewinds);
        Assert.Equal(((Yard)fresh.Game).Ghost.Finish().Save(), ((Yard)session.Game).Ghost.Finish().Save());

        // The recording holds the way that counted, so it plays from the start like any other.
        var recorded = session.CaptureInputs()!;
        Assert.True((bool)recorded["complete"]!);
        var replay = new Replay<PlayerCommand>(recorded["inputs"]!.AsArray()
            .Select(i => new ScheduledInput<PlayerCommand>((int)i!["tick"]!, PlayerCommand.Parse(i["input"]))).ToArray());
        var again = new GameSession(new Yard(), 5, commands: replay);
        again.Seek((int)recorded["tick"]!);
        Assert.Equal(Everything(session), Everything(again));
    }

    [Fact]
    public void ManyRewindsInOneRunKeepMatching()
    {
        var session = new GameSession(new Yard(), 2);
        var fresh = new GameSession(new Yard(), 2);
        int tick = 0;
        for (int round = 0; round < 6; round++)
        {
            Play(session, tick + 90, round);
            Times(session, 20 + round * 7, time => time.Rewind());
            Times(session, 4, time => time.Hold());
            Times(session, 3, time => time.Rewind());
            int back = tick + 90 - 23 - round * 7;
            Resume(session, back + 1, round);
            Play(fresh, back + 1, round);
            Assert.Equal(Everything(fresh), Everything(session));
            tick = back + 1;
        }
        Assert.Equal(6, session.Game.TimeControl.Rewinds);
    }

    [Fact]
    public void ThePictureRunsBackwardWithoutAJump()
    {
        var session = new GameSession(new Yard());
        Play(session, 100);
        double Shown(float host) => session.Game.Tick - 1 + session.Blend(host);
        Assert.Equal(100, Shown(1), 5);
        double last = 100;
        foreach (float speed in new[] { 1f, 1, .25f, 0, 1.5f, 1, 3, 1 })
        {
            Times(session, 1, time => time.Rewind(speed));
            foreach (float host in new[] { 0f, .3f, .7f, 1f })
            {
                double now = Shown(host);
                Assert.InRange(now, last - Math.Max(1, speed) - 1e-4, last + 1e-4);
                last = now;
            }
            Assert.Equal(session.Game.TimeControl.To, last, 4);
        }
        Times(session, 1, time => time.Hold());
        Assert.Equal(last, Shown(0), 4);
        Assert.Equal(last, Shown(1), 4);
        Assert.Equal(.5f, Blend(.5f));
        float Blend(float host) { session.Blend(host); return session.Game.TimeControl.Blend; }
        Resume(session, (int)Math.Ceiling(last) + 1);
        Assert.InRange(Shown(0) - last, 0, 1);
        Assert.Equal(session.Game.Tick, Shown(1), 4);
    }

    [Fact]
    public void AReplayShowsTheSameTicksAndEndsWhereItBegan()
    {
        var session = new GameSession(new Yard());
        session.KeepInputHistory();
        var states = new Dictionary<int, string>();
        while (session.Game.Tick < 200)
        {
            Play(session, session.Game.Tick + 1);
            states[session.Game.Tick] = Everything(session);
        }
        var time = session.Game.TimeControl;
        string inputs = session.CaptureInputs()!.ToJsonString();
        Times(session, 1, t => t.Replay(1.5f, .5f));
        Assert.Equal((TimeMode.Replay, 110, 200, 1), (time.Mode, time.ReplayStart, time.ReplayEnd, time.Cuts));
        int steps = 1;
        double last = session.Game.Tick - 1 + session.Blend(1);
        while (session.Game.Tick < 200 || time.To < 200)
        {
            Assert.Equal(states[session.Game.Tick], Everything(session));
            Assert.False(session.Played);
            Times(session, 1, _ => { });
            double from = session.Game.Tick - 1 + session.Blend(0), to = session.Game.Tick - 1 + session.Blend(1);
            Assert.Equal(last, from, 4);
            Assert.Equal(last + .5, to, 4);
            last = to;
            steps++;
        }
        Assert.Equal(180, steps);
        Assert.Equal(states[200], Everything(session));
        Assert.Equal(inputs, session.CaptureInputs()!.ToJsonString());
        Play(session, 201);
        Assert.Equal((TimeMode.Play, 2, 0), (time.Mode, time.Cuts, time.Rewinds));

        // Ending early, pausing and starting over return to the same tick too.
        Times(session, 30, t => { if (t.Mode == TimeMode.Play) t.Replay(2); });
        Assert.Equal(TimeMode.Replay, time.Mode);
        Times(session, 5, t => t.Hold());
        Times(session, 5, _ => { });
        ((Yard)session.Game).Order = t => t.EndReplay();
        session.StepCommand(Input(202));
        ((Yard)session.Game).Order = null;
        var fresh = new GameSession(new Yard());
        Play(fresh, 202);
        Assert.Equal(Everything(fresh), Everything(session));
        Assert.True(((Yard)session.Game).Ghost.Complete);
    }

    [Fact]
    public void ARewindDuringAReplayStartsAtTheLiveTick()
    {
        var session = new GameSession(new Yard());
        Play(session, 150);
        Times(session, 10, t => { if (t.Mode == TimeMode.Play) t.Replay(2); });
        Times(session, 5, t => t.Rewind());
        Resume(session, 146, 3);
        var fresh = new GameSession(new Yard());
        Play(fresh, 145);
        Play(fresh, 146, 3);
        Assert.Equal(Everything(fresh), Everything(session));
        // Following the recording and seeking leave no trace of it.
        Times(session, 3, t => t.Rewind());
        session.Seek(10);
        Assert.Equal((10, TimeMode.Play, 0, 0), (session.Game.Tick, session.Game.TimeControl.Mode, session.Game.TimeControl.Available, session.Game.TimeControl.Rewinds));
        Assert.Equal(0, session.RewindBytes);
    }

    [Fact]
    public void MemoryStaysInsideTheBudgetAndTheWayBackGetsShorter()
    {
        var roomy = new GameSession(new Yard(new() { Seconds = 4 }));
        Play(roomy, 600);
        Assert.Equal(240, roomy.Game.TimeControl.Available);
        long needed = roomy.RewindBytes;

        long budget = needed * 2 / 3;
        var session = new GameSession(new Yard(new() { Seconds = 4, MaxBytes = budget }));
        long most = 0;
        void Order(TimeControl _) => most = Math.Max(most, session.RewindBytes);
        ((Yard)session.Game).Order = Order;
        while (session.Game.Tick < 600)
        {
            session.StepCommand(Input(session.Game.Tick + 1));
            Assert.InRange(session.RewindBytes, 1, budget);
        }
        int available = session.Game.TimeControl.Available;
        Assert.InRange(available, 30, 200);
        for (int i = 0; i < 300; i++)
        {
            Times(session, 1, t => t.Rewind());
            Assert.InRange(session.RewindBytes, 1, budget);
        }
        Assert.Equal(0, session.Game.TimeControl.Available);
        Resume(session, 601 - available);
        var fresh = new GameSession(new Yard());
        Play(fresh, 601 - available);
        Assert.Equal(Everything(fresh), Everything(session));
        Times(session, 20, t => { if (t.Mode == TimeMode.Play) t.Replay(1); });
        Assert.InRange(session.RewindBytes, 1, budget);

        // No room at all: play goes on without a way back.
        var none = new GameSession(new Yard(new() { MaxBytes = 100 }));
        Play(none, 50);
        Times(none, 5, t => t.Rewind());
        Assert.Equal((50, 0, 0), (none.Game.Tick, none.Game.TimeControl.Rewinds, (int)none.RewindBytes));
        Times(none, 5, t => t.Replay(3));
        Assert.Equal(55, none.Game.Tick);
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameSession(new Yard(new() { Interval = 0 })).StepCommand(default));
    }

    [Fact]
    public void AFinishedGameCanGoBack()
    {
        var game = new Yard(end: 120);
        var session = new GameSession(game);
        Play(session, 120);
        Assert.True(game.IsComplete);
        Assert.False(session.Finished);
        Assert.False(session.StepCommand(default));
        Assert.Equal(1, session.Blend(1));
        Times(session, 30, t => t.Rewind());
        Assert.False(game.IsComplete);
        Resume(session, 91, 2);
        Play(session, 120, 2);
        var fresh = new GameSession(new Yard());
        Play(fresh, 90);
        Play(fresh, 120, 2);
        Assert.Equal(((Yard)fresh.Game).World.Save(), game.World.Save());
        // Without a live tick nobody can direct time.
        session.Seek(500);
        Assert.True(session.Finished);
        Assert.False(session.Step());
    }

    [Fact]
    public void SparseChangesAcrossVariableGapsRestoreEveryByte()
    {
        var random = new Random(349);
        for (int length = 1; length < 4096; length += 13)
        {
            var original = new byte[length];
            random.NextBytes(original);
            var data = (byte[])original.Clone();
            for (int j = 0; j < length / 80; j++) data[random.Next(length)] ^= 0xff;
            byte[] delta = CheckpointDelta.Encode(original, data)!;
            Assert.True(delta.Length < length);
            var copy = new byte[length];
            CheckpointDelta.Apply(original, delta, copy);
            Assert.Equal(data, copy);
        }
    }

    [Fact]
    public void BlockDeltasHandleDeletedSlotsPartialTailsAndDenseFallback()
    {
        var basis = Enumerable.Repeat((byte)10, 259).ToArray();
        byte[] current = (byte[])basis.Clone(), result = new byte[259];
        current[32] = 0;
        current[258] = 11;
        var changes = CheckpointDelta.Encode(basis, current)!;
        Assert.Equal(43, changes.Length);
        CheckpointDelta.Apply(basis, changes, result);
        Assert.Equal(current, result);
        Assert.Empty(CheckpointDelta.Encode(basis, basis)!);
        Assert.Null(CheckpointDelta.Encode(basis, new byte[259]));
        Assert.Null(CheckpointDelta.Encode(basis, new byte[100]));
        Assert.Throws<InvalidDataException>(() => CheckpointDelta.Apply(basis, changes[..^1], result));
    }

    // One mutable slot in a much larger table. Zero means empty, other values are generations.
    private sealed class Table(int every, long budget = 1_000_000) : Game.Game, IDeltaRewindGame
    {
        public readonly byte[] Slots = new byte[1024];
        public int Full, Deltas;
        public override string Title => "Table";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override JsonObject State => new() { ["slot"] = Slots[0] };
        protected override void OnReset() => Array.Clear(Slots);
        protected override void OnTick(GameInput input) => Slots[0] = (byte)(Tick % 3);
        public RewindSettings Rewinding => new() { Interval = 1, Seconds = 1, FullEvery = every, MaxBytes = budget };
        public byte[] CaptureCheckpoint() { Full++; return Slots; }
        public void RestoreCheckpoint(ReadOnlySpan<byte> data) => data.CopyTo(Slots);
        public byte[]? CaptureDelta(ReadOnlySpan<byte> basis) => Tick == 41 ? null : [(byte)(Slots[0] ^ basis[0])];
        public void RestoreDelta(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> changes)
        {
            Deltas++;
            basis.CopyTo(Slots);
            Slots[0] ^= changes[0];
        }
        public void Direct(TimeControl time) { if (time.Input == GameInput.Use) time.Rewind(); }
    }

    [Fact]
    public void DeltasSurviveBaseTickExpiryDeletionReuseAndBranchingWithinTheByteLimit()
    {
        var table = new Table(8);
        var session = new GameSession(table);
        var reference = new GameSession(new Table(1));
        for (int i = 0; i < 93; i++)
        {
            session.Step(GameInput.None);
            reference.Step(GameInput.None);
        }
        Assert.True(session.RewindBytes * 4 < reference.RewindBytes);
        Assert.Equal(13, table.Full); // tick zero, 11 periodic and an explicit fallback
        for (int i = 0; i < 60; i++)
        {
            session.Step(GameInput.Use);
            reference.Step(GameInput.Use);
            // The game stands at the later end of the tick being shown in reverse.
            Assert.Equal(93 - i, table.Tick);
            Assert.Equal(((Table)reference.Game).Slots, table.Slots);
        }
        Assert.True(table.Deltas > 45);
        // Resuming commits the older endpoint (33), then simulates 34 on a new branch.
        session.Step(GameInput.None);
        reference.Step(GameInput.None);
        Assert.Equal(34, table.Tick);
        Assert.Equal(((Table)reference.Game).Slots, table.Slots);
        for (int i = 0; i < 9; i++) session.Step(GameInput.None);
        for (int i = 0; i < 8; i++) session.Step(GameInput.Use);
        Assert.Equal(36, table.Tick);
        Assert.Equal(0, table.Slots[0]);

        // Room for the input ring and only one full snapshot plus a few deltas.
        var tight = new Table(256, 1280);
        var small = new GameSession(tight);
        for (int i = 0; i < 120; i++)
        {
            small.Step(GameInput.None);
            Assert.InRange(small.RewindBytes, 1024, 1280);
        }
        Assert.Equal(2, tight.Full); // Every surviving delta still holds its base, even after the tick is gone.
        for (int i = 0; i < 8; i++)
        {
            small.Step(GameInput.Use);
            Assert.Equal(tight.Tick % 3, tight.Slots[0]);
        }
        Assert.Equal(113, tight.Tick);

        // Exactly one full snapshot and 61 input slots. Even a one-byte delta evicts its own base.
        var single = new Table(256, 1024 + 61 * sizeof(int));
        var fallback = new GameSession(single);
        for (int i = 0; i < 10; i++) fallback.Step(GameInput.None);
        Assert.Equal(11, single.Full);
        Assert.Equal(0, single.TimeControl.Available);
    }

    private sealed class Counter : Game.Game, IRewindableGame
    {
        public int Value;

        public override string Title => "Counter";
        public override bool IsComplete => false;
        public override Replay<GameInput> Replay { get; } = new([new(5, GameInput.Use), new(20, GameInput.East), new(40, GameInput.West)]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        public override JsonObject State => new() { ["player"] = new JsonObject { ["value"] = Value } };
        protected override void OnReset() => Value = 1;
        protected override void OnTick(GameInput input) => Value = Value * 31 + Tick + (int)input * 7;
        public byte[] CaptureCheckpoint() => BitConverter.GetBytes(Value);
        public void RestoreCheckpoint(ReadOnlySpan<byte> data) => Value = BitConverter.ToInt32(data);
        public void Direct(TimeControl time) { if (time.Input == GameInput.Use) time.Rewind(); }
    }

    [Fact]
    public void SimpleInputsRewindAndARecordingNeverAsks()
    {
        var followed = new GameSession(new Counter());
        followed.Seek(30);
        Assert.Equal(30, followed.Game.Tick); // The recorded Use at tick 5 is an input like any other.

        // Take over in the middle, go back, and the rest of the recording is still in its place.
        for (int i = 0; i < 12; i++) followed.Step(GameInput.North);
        for (int i = 0; i < 9; i++) followed.Step(GameInput.Use);
        followed.Step(GameInput.South);
        Assert.Equal(34, followed.Game.Tick);
        while (followed.Game.Tick < 45) followed.Step();
        var fresh = new GameSession(new Counter(), replay: new([new(5, GameInput.Use), new(20, GameInput.East),
            new(31, GameInput.North), new(32, GameInput.North), new(33, GameInput.North), new(34, GameInput.South), new(40, GameInput.West)]));
        fresh.Seek(45);
        Assert.Equal(((Counter)fresh.Game).Value, ((Counter)followed.Game).Value);
        // It cannot go back past the takeover.
        for (int i = 0; i < 40; i++) followed.Step(GameInput.Use);
        followed.Step(GameInput.None);
        Assert.Equal(31, followed.Game.Tick);
    }

    [Fact]
    public void AReloadInTheMiddleOfAReplayKeepsTheLiveTick()
    {
        var session = new GameSession(new Counter());
        session.KeepInputHistory();
        for (int i = 0; i < 50; i++) session.Step(GameInput.North);
        for (int i = 0; i < 10; i++) session.Step(GameInput.Use);
        int tick = session.Reload(new Counter()).Tick;
        Assert.Equal(40, tick);
        session.Step(GameInput.North);
        Assert.Equal(41, session.Game.Tick);
        Assert.Equal(1, session.Game.TimeControl.Available);
    }

    [Fact]
    public void OrdersOutsideOfDirectThrow()
    {
        var time = new Counter().TimeControl;
        Assert.Throws<InvalidOperationException>(() => time.Rewind());
        Assert.Throws<InvalidOperationException>(() => time.Hold());
        Assert.Throws<InvalidOperationException>(() => time.Replay(3));
    }

    // Slots with the seconds each clip has played, as a device would have them.
    private sealed class Device : IAudioHost
    {
        public readonly Dictionary<int, (SoundClip Clip, double At, float Pitch)> Voices = [];
        public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
        {
            Voices[slot] = (clip, offset / (double)clip.Rate, mix.Pitch);
            return true;
        }
        public bool Update(int slot, VoiceMix mix)
        {
            if (!Voices.TryGetValue(slot, out var v)) return false;
            Voices[slot] = v with { Pitch = mix.Pitch };
            return true;
        }
        public void Stop(int slot) => Voices.Remove(slot);
        public void Configure(AudioMixer settings) { }
        public void Tick()
        {
            foreach (var (slot, v) in Voices.ToArray())
            {
                double at = v.At + v.Pitch / 60;
                if (slot < AudioPlayer.MaxVoices && at >= v.Clip.Duration) Voices.Remove(slot);
                else Voices[slot] = v with { At = at };
            }
        }
        public (SoundClip Clip, double At)[] Heard() => [.. Voices.Values.Select(v => (v.Clip, Math.Round(v.At, 2))).OrderBy(v => v.Item2)];
    }

    private static void Listen(GameSession session, AudioPlayer player, Device device, Func<bool> step)
    {
        device.Tick();
        if (step()) player.Advance(session);
    }

    private static void AssertSameSound(Device expected, Device actual)
    {
        var (a, b) = (expected.Heard(), actual.Heard());
        Assert.Equal(a.Select(v => v.Clip.Frames), b.Select(v => v.Clip.Frames));
        foreach (var (x, y) in a.Zip(b)) Assert.InRange(y.At - x.At, -.05, .05);
    }

    [Fact]
    public void SoundReturnsToTheRightMoment()
    {
        var (session, device) = (new GameSession(new Yard()), new Device());
        var player = new AudioPlayer(device);
        void Go(GameSession s, AudioPlayer p, Device d, int until, int variant)
        {
            while (s.Game.Tick < until) Listen(s, p, d, () => s.StepCommand(Input(s.Game.Tick + 1, variant)));
        }
        Go(session, player, device, 220, 0);
        var yard = (Yard)session.Game;
        yard.Order = t => t.Rewind();
        for (int i = 0; i < 70; i++)
        {
            Listen(session, player, device, () => session.StepCommand(default));
            Assert.Equal([Yard.Hiss.Frames], device.Voices.Values.Select(v => v.Clip.Frames));
        }
        yard.Order = null;
        Listen(session, player, device, () => session.StepCommand(Input(151)));
        var (fresh, other) = (new GameSession(new Yard()), new Device());
        var second = new AudioPlayer(other);
        Go(fresh, second, other, 150, 0);
        for (int tick = 151; tick < 260; tick += 9)
        {
            Go(session, player, device, tick, 0);
            Go(fresh, second, other, tick, 0);
            Assert.True(device.Voices.Count >= 2);
            AssertSameSound(other, device);
        }

        // A slow replay sounds slow, and the live sound is back after it.
        int live = session.Game.Tick;
        yard.Order = t => { if (t.Mode == TimeMode.Play && t.Cuts == 0) t.Replay(1, .5f); };
        Listen(session, player, device, () => session.StepCommand(default));
        Assert.Contains(device.Voices.Values, v => v.Clip == Yard.Bed && v.Pitch is > .2f and < .6f);
        while (session.Game.TimeControl.Mode == TimeMode.Replay) Listen(session, player, device, () => session.StepCommand(Input(live + 1)));
        Go(fresh, second, other, live + 1, 0);
        AssertSameSound(other, device);
        Assert.All(device.Voices.Values, v => Assert.True(v.Pitch > .45f));
    }

    [Fact]
    public void AMovingEmitterReturnsExactly()
    {
        var effect = Yard.Sparks with { Collision = new(Vector3.UnitY, -1), Bursts = [new(.5f, 7), new(2, 9)] };
        ParticleEmitter Run(int ticks)
        {
            var emitter = new ParticleEmitter(effect, 9, default, 0) { Memory = 3 };
            Continue(emitter, 0, ticks);
            return emitter;
        }
        static void Continue(ParticleEmitter e, int from, int to)
        {
            for (int t = from + 1; t <= to; t++)
            {
                e.Position = new(MathF.Sin(t * .1f) * 4, t * .01f, 0);
                e.Wind = new(0, 0, t * .02f);
                e.Advance(t / 60f);
            }
        }
        string Look(ParticleEmitter e, int tick) => string.Join('|', Enumerable.Range(0, e.Capacity).Select(i => e.Sample(i, tick / 60f)?.ToString() ?? "-"));
        foreach (int back in new[] { 0, 20, 299, 300, 420 })
        {
            // Short runs still reach the start. Long ones only remember a part.
            int length = back < 100 ? 150 : 460;
            var emitter = Run(length);
            emitter.Stop((length - 10) / 60f);
            emitter.Return(back / 60f);
            Assert.Null(emitter.Stopped);
            var fresh = Run(back);
            Assert.Equal(Look(fresh, back), Look(emitter, back));
            Continue(emitter, back, back + 80);
            Continue(fresh, back, back + 80);
            Assert.Equal(Look(fresh, back + 80), Look(emitter, back + 80));
        }
    }

    [Fact]
    public void AGhostSurvivesSavingAndStaysOnItsWay()
    {
        var recorder = new GhostRecorder();
        for (int t = 0; t <= 100; t++) recorder.Record(t, new(t * .1f, 0, MathF.Sin(t * .05f)), Quaternion.CreateFromYawPitchRoll(t * .02f, 0, 0));
        Assert.True(recorder.Complete);
        var ghost = GhostTrack.Load(recorder.Finish(3).Save());
        Assert.Equal(100, ghost.LastTick);
        Assert.Equal(12 + 35 * 20, ghost.Save().Length);
        for (double t = 0; t <= 100; t += .37)
        {
            var pose = ghost.At(t);
            Assert.InRange(Vector3.Distance(pose.Position, new((float)t * .1f, 0, MathF.Sin((float)t * .05f))), 0, .005f);
        }
        Assert.Equal(ghost.At(100), ghost.At(1e9));
        Assert.Equal(ghost.At(0), ghost.At(-5));

        // Going back replaces the way after it. Coming back to a tick that is known does not lose it.
        recorder.Return(40);
        Assert.Equal(40, recorder.Finish().LastTick);
        recorder.Return(100);
        recorder.Record(101, default, Quaternion.Identity);
        Assert.True(recorder.Complete);
        recorder.Return(50);
        recorder.Record(51, new(9, 9, 9), Quaternion.Identity);
        Assert.Equal((51, true), (recorder.LastTick, recorder.Complete));
        Assert.Equal(new(9, 9, 9), recorder.Finish().At(51).Position);
        recorder.Record(110, default, Quaternion.Identity);
        Assert.False(recorder.Complete);

        var bytes = ghost.Save();
        Assert.Throws<InvalidDataException>(() => GhostTrack.Load(bytes.AsSpan(..^1)));
        Assert.Throws<InvalidDataException>(() => GhostTrack.Load(new byte[40]));
        bytes.AsSpan(12, 4).Fill(255);
        Assert.Throws<InvalidDataException>(() => GhostTrack.Load(bytes));
    }

    [Fact]
    public void AFreeCameraStartsAtTheGamesAndFlies()
    {
        var start = new CameraPose(new(1, 2, 3), new(4, 1, -2), .9f, .1f);
        var camera = new FreeCamera(start) { Range = 5 };
        var pose = camera.Pose();
        Assert.True(Vector3.Distance(Vector3.Normalize(start.Target - start.Eye), Vector3.Normalize(pose.Target - pose.Eye)) < 1e-4f);
        Assert.Equal((start.Eye, start.FieldOfView, start.Roll), (pose.Eye, pose.FieldOfView, pose.Roll));
        for (int i = 0; i < 30; i++) camera.Fly(new PlayerCommand(MoveY: 1));
        var ahead = Vector3.Normalize(camera.Eye - start.Eye);
        Assert.True(Vector3.Dot(ahead, Vector3.Normalize(start.Target - start.Eye)) > .999f);
        var before = camera.Pose();
        camera.Fly(new PlayerCommand(LookX: .2, LookY: 5));
        Assert.Equal(before, camera.Pose(0));
        Assert.Equal(FreeCamera.MaxPitch, camera.Pitch);
        for (int i = 0; i < 600; i++) camera.Fly(new PlayerCommand(MoveX: 1, Held: PlayerButtons.Sprint));
        Assert.InRange(Vector3.Distance(camera.Eye, start.Eye), 4.9f, 5.01f);
        Assert.Equal(6, camera.Speed);
        // Looking right turns toward the camera's right side.
        var plain = new FreeCamera(new(default, -Vector3.UnitZ, 1));
        plain.Move(default, yaw: .5f);
        Assert.True(plain.Pose().Target.X > .4f);
        plain.Constrain = (from, _) => from;
        plain.Move(Vector3.One);
        Assert.Equal(default, plain.Eye);
    }
}
