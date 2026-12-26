using System.Text.Json.Nodes;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// A pile of boxes that a player pushes. Hold Use to go back, press Vault for a slow replay and hold Pause to stand still.
// The state carries digests of a scripted run with rewinds, so a recording compares them between runtimes.
public sealed class ProjectGame(bool scripted) : CommandGame, IDeltaRewindGame
{
    private static readonly SoundClip Bell = new([.. Enumerable.Range(0, 24_000).Select(i => .3f - i / 100_000f)]);
    private static readonly SoundClip Bed = new([.. Enumerable.Range(0, 96_000).Select(i => .1f)]);
    private static readonly ParticleEffect Sparks = new() { Rate = 40, Lifetime = new(.2f, .8f), Speed = new(1, 3), Capacity = 40, Drag = .5f };
    private static readonly Lazy<JsonObject> Script = new(RunScript);

    public ProjectGame() : this(false) { }

    public override string Title => "Rewind";
    public override bool IsComplete => !scripted && Tick == 240;
    public override Replay<PlayerCommand> CommandReplay { get; } =
        new([.. Enumerable.Range(1, 240).Select(t => new ScheduledInput<PlayerCommand>(t, Input(t, 0)))]);
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new() { ClearColor = new(0, 0, (float)(Tick % 60) / 60, 1) };

    private RigidWorld _world = null!;
    private SeededRandom _dice = null!;
    private ParticleEmitter _trail = null!;
    private readonly GhostRecorder _ghost = new();
    private int _score, _deltaRestores;

    public static PlayerCommand Input(int tick, int variant)
    {
        uint h = (uint)(tick / 7 * 2654435761 + variant * 97);
        var fire = tick % 45 == 20 ? PlayerButtons.Fire : 0;
        return new((h % 5 - 2.0) / 2, (h / 5 % 5 - 2.0) / 2, Held: fire, Pressed: fire);
    }

    public RewindSettings Rewinding { get; } = new() { Seconds = 3 };

    public void Direct(TimeControl time)
    {
        if ((time.Command.Pressed & PlayerButtons.Vault) != 0) time.Replay(1, .5f);
        if ((time.Command.Held & PlayerButtons.Use) != 0) time.Rewind();
        if ((time.Command.Held & PlayerButtons.Pause) != 0) time.Hold();
    }

    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(20, 1, 20))], new(0, -1, 0));
        for (int i = 0; i < 12; i++) _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(i % 3 * .7f, 1 + i, i % 2 * .3f));
        _dice = new(Seed);
        _trail = new(Sparks, 3, default, 0) { Memory = 4 };
        _score = 0;
        _ghost.Record(0, _world[1].Position, _world[1].Orientation);
    }

    protected override void OnCommand(PlayerCommand command)
    {
        if ((command.Pressed & PlayerButtons.Fire) != 0)
        {
            _score += _dice.Next(1, 100);
            Emit(new("shot", "player"));
        }
        _world.ApplyImpulse(1, new Vector3((float)command.MoveX, 0, (float)command.MoveY) * .3f, _world[1].Position);
        _world.Step();
        _trail.Position = _world[1].Position;
        _trail.Advance(Tick / 60f);
        _ghost.Record(Tick, _world[1].Position, _world[1].Orientation);
    }

    public override SoundClip? SoundFor(GameEvent item) => Bell;
    public override void Loops(AudioLoops loops) => loops.Add("bed", new(Bed));

    public byte[] CaptureCheckpoint()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(_dice.State);
        writer.Write(_score);
        writer.Write(_world.Save());
        return stream.ToArray();
    }

    public byte[]? CaptureDelta(ReadOnlySpan<byte> basis) => CheckpointDelta.Encode(basis, CaptureCheckpoint());

    public void RestoreDelta(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> changes)
    {
        byte[] restored = new byte[basis.Length];
        CheckpointDelta.Apply(basis, changes, restored);
        RestoreCheckpoint(restored);
        _deltaRestores++;
    }

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        _dice.State = BitConverter.ToUInt64(data);
        _score = BitConverter.ToInt32(data[8..]);
        _world.Restore(data[12..]);
        _trail.Return(Tick / 60f);
        _ghost.Return(Tick);
    }

    private string Digest()
    {
        ulong digest = 14695981039346656037;
        void Add(ReadOnlySpan<byte> bytes) { foreach (byte b in bytes) digest = (digest ^ b) * 1099511628211; }
        Add(_world.Save());
        Add(BitConverter.GetBytes(_score));
        Add(_ghost.Finish().Save());
        return $"{digest:x16}";
    }

    public override JsonObject State => scripted
        ? new() { ["world"] = new JsonObject { ["digest"] = Digest(), ["score"] = _score } }
        : new() { ["world"] = new JsonObject { ["digest"] = Digest(), ["score"] = _score, ["sparks"] = _trail.Alive(Tick / 60f) }, ["script"] = Script.Value.DeepClone() };

    // Play, go back and replay in turns next to a run that only gets the inputs that counted.
    private static JsonObject RunScript()
    {
        var result = new JsonObject();
        var game = new ProjectGame(true);
        var session = new GameSession(game, 7);
        session.KeepInputHistory();
        for (int round = 0; round < 5; round++)
        {
            for (int i = 0; i < 80; i++) session.StepCommand(Input(game.Tick + 1, round));
            for (int i = 0; i < 25 + 9 * round; i++) session.StepCommand(new(Held: PlayerButtons.Use));
            session.StepCommand(Input(game.Tick, round + 50));
            session.StepCommand(new(Pressed: PlayerButtons.Vault));
            while (game.TimeControl.Mode == TimeMode.Replay) session.StepCommand(Input(game.Tick + 1, round));
            var inputs = session.CaptureInputs()!["inputs"]!.AsArray()
                .Select(i => new ScheduledInput<PlayerCommand>((int)i!["tick"]!, PlayerCommand.Parse(i["input"]))).ToArray();
            var fresh = new ProjectGame(true);
            new GameSession(fresh, 7, commands: new(inputs)).Seek(game.Tick);
            result[$"round{round}"] = $"{game.Tick} {game.Digest()} {fresh.Digest() == game.Digest()} {session.RewindBytes}";
        }
        if (game._deltaRestores == 0) throw new Exception("The script did not restore a delta.");
        return result;
    }
}
