using Mantis.Core;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Shares replay, reset, seek and takeover behavior between every host.</summary>
public sealed partial class GameSession
{
    private readonly Replay<GameInput>? _replay;
    private readonly Replay<PlayerCommand>? _commands;
    private readonly Replay<PartyCommand>? _party;
    private int _next;
    private bool _branched;
    // Left set by a tick that threw, whose input is not in the history yet.
    private bool _stepping;
    public Game Game { get; private set; }
    public int LastTick { get; private set; }
    public GameInput LastInput { get; private set; }
    /// <summary>The last tick's command. In a <see cref="PartyGame"/>, the first player's.</summary>
    public PlayerCommand LastCommand { get; private set; }
    /// <summary>What everyone did in the last tick of a <see cref="PartyGame"/>.</summary>
    public PartyCommand LastParty { get; private set; }

    public GameSession(Game game, int seed = 0, Replay<GameInput>? replay = null, Replay<PlayerCommand>? commands = null,
        Replay<PartyCommand>? party = null)
    {
        Game = game;
        game.Seed = seed;
        ResetGame();
        if (party != null && game is not PartyGame)
            throw new ArgumentException("Only a party game takes inputs of several players.", nameof(party));
        if (game is PartyGame partyGame)
        {
            if (replay != null || commands != null)
                throw new ArgumentException("A party game requires inputs with seats and players.", nameof(party));
            _party = party ?? partyGame.PartyReplay;
            foreach (ref readonly var entry in _party.Inputs) entry.Input.Validate();
            LastTick = _party.LastTick;
        }
        else if (game is CommandGame commandGame)
        {
            if (replay != null) throw new ArgumentException("A command game requires command inputs.", nameof(replay));
            _commands = commands ?? commandGame.CommandReplay;
            foreach (ref readonly var entry in _commands.Inputs) entry.Input.Validate();
            LastTick = _commands.LastTick;
        }
        else
        {
            if (commands != null) throw new ArgumentException("This game requires simple inputs.", nameof(commands));
            _replay = replay ?? game.Replay;
            LastTick = _replay.LastTick;
        }
    }

    private void ResetGame()
    {
        Game.DebugDraw?.Restart();
        Game.Reset();
    }

    partial void RestoreCheckpoint(int tick, ref bool restored);
    partial void RememberCheckpoint();
    partial void RestartHistory();
    partial void RecordInput();

    public int Seek(int tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        bool restored = false;
        RestoreCheckpoint(tick, ref restored);
        if (!restored)
        {
            ResetGame();
            _next = 0;
            LastInput = GameInput.None;
            LastCommand = default;
            LastParty = default;
        }
        _branched = _stepping = false;
        RestartHistory();
        while (Game.Tick < tick && Step()) { }
        return Game.Tick;
    }

    /// <summary>Null follows the recording. Explicit None advances a live idle tick.</summary>
    public bool Step(GameInput? input = null)
    {
        if (Game.IsComplete) return false;
        if (_party != null || _commands != null)
        {
            if (input is not (null or GameInput.None))
                throw new InvalidOperationException("Use StepCommand with a command game.");
            return _party != null ? AdvanceParty(input.HasValue ? new PartyCommand() : null)
                : AdvanceCommand(input.HasValue ? new PlayerCommand() : null);
        }
        _branched |= input.HasValue;
        var inputs = _replay!.Inputs;
        if (_next < inputs.Length && inputs[_next].Tick == Game.Tick + 1)
        {
            input ??= inputs[_next].Input;
            _next++;
        }
        LastInput = input ?? GameInput.None;
        _stepping = true;
        Game.DebugDraw?.BeginTick(Game.Tick + 1);
        bool stepped = Game.Step(LastInput);
        Game.DebugDraw?.EndTick();
        _stepping = false;
        if (stepped) RecordInput();
        if (stepped && !_branched) RememberCheckpoint();
        return stepped;
    }

    /// <summary>Replace exactly one replay tick with a live command, including an explicitly idle one.</summary>
    public bool StepCommand(PlayerCommand command)
    {
        if (_party != null) return StepParty(new(command));
        if (_commands == null) throw new InvalidOperationException("Use Step with a simple-input game.");
        if (Game.IsComplete) return false;
        command.Validate();
        return AdvanceCommand(command);
    }

    /// <summary>Replace exactly one replay tick with everyone's live commands and, when they change, their seats.</summary>
    public bool StepParty(PartyCommand command)
    {
        if (_party == null) throw new InvalidOperationException("Use StepCommand or Step with a game for one player.");
        if (Game.IsComplete) return false;
        command.Validate();
        return AdvanceParty(command);
    }

    private bool AdvanceParty(PartyCommand? command)
    {
        var game = (PartyGame)Game;
        _branched |= command.HasValue;
        var inputs = _party!.Inputs;
        if (_next < inputs.Length && inputs[_next].Tick == Game.Tick + 1)
        {
            command ??= inputs[_next].Input;
            _next++;
        }
        LastParty = game.Normalize(command.GetValueOrDefault());
        LastCommand = LastParty.One;
        _stepping = true;
        Game.DebugDraw?.BeginTick(Game.Tick + 1);
        bool stepped = game.StepValidated(LastParty);
        Game.DebugDraw?.EndTick();
        _stepping = false;
        if (stepped) RecordInput();
        if (stepped && !_branched) RememberCheckpoint();
        return stepped;
    }

    private bool AdvanceCommand(PlayerCommand? command)
    {
        _branched |= command.HasValue;
        var inputs = _commands!.Inputs;
        if (_next < inputs.Length && inputs[_next].Tick == Game.Tick + 1)
        {
            command ??= inputs[_next].Input;
            _next++;
        }
        LastCommand = command.GetValueOrDefault();
        _stepping = true;
        Game.DebugDraw?.BeginTick(Game.Tick + 1);
        bool stepped = ((CommandGame)Game).StepValidated(LastCommand);
        Game.DebugDraw?.EndTick();
        _stepping = false;
        if (stepped) RecordInput();
        if (stepped && !_branched) RememberCheckpoint();
        return stepped;
    }

    public JsonObject Snapshot() => Snapshot(Game);

    private JsonObject Snapshot(Game game)
    {
        var events = new JsonArray();
        foreach (var item in game.Events)
            events.Add((JsonNode)TraceData.Event(item));
        var snapshot = new JsonObject
        {
            ["tick"] = game.Tick,
            ["input"] = _party != null ? LastParty.ToJson() : _commands != null ? LastCommand.ToJson() : JsonValue.Create(TraceData.Name(LastInput)),
            ["state"] = game.State,
            ["completed"] = game.IsComplete,
            ["events"] = events
        };
        if (game is PartyGame party) snapshot["seats"] = party.Seats.ToJson();
        return snapshot;
    }

    public static GameSession Verify(Game game, string trace)
    {
        var data = TraceData.Parse(trace);
        return VerifyFrames(game, data, tick => data["frames"]![tick]!.AsObject());
    }

    public static GameSession Verify(Game game, TraceArchive trace) => VerifyFrames(game, trace.Summary, trace.Frame);

    /// <summary>Verify a saved trace or segmented directory, returning its ID from the same parsed data.</summary>
    public static GameSession VerifyRecording(Game game, string path, out string runId)
    {
        if (Directory.Exists(path))
        {
            var archive = new TraceArchive(path);
            runId = TraceData.Required<string>(archive.Summary["runId"], "runId");
            return Verify(game, archive);
        }
        var data = TraceData.Parse(File.ReadAllText(path));
        runId = TraceData.Required<string>(data["runId"], "runId");
        return VerifyFrames(game, data, tick => data["frames"]![tick]!.AsObject());
    }

    private static GameSession VerifyFrames(Game game, JsonObject data, Func<int, JsonObject> frameAt)
    {
        if (data["scenario"]!.GetValue<string>() != game.Title)
            throw new InvalidDataException($"Replay is for a different game. Expected '{game.Title}'.");
        if (data["format"]!.GetValue<string>() != TraceData.FormatFor(game))
            throw new InvalidDataException($"Wrong input format for '{game.Title}'.");
        int last = data["tick"]!.GetValue<int>();
        var inputs = new List<ScheduledInput<GameInput>>();
        var commands = new List<ScheduledInput<PlayerCommand>>();
        var party = new List<ScheduledInput<PartyCommand>>();
        for (int i = 1; i <= last; i++)
        {
            var value = frameAt(i)["input"];
            if (game is PartyGame)
            {
                var command = PartyCommand.Parse(value);
                if (command != default) party.Add(new(i, command));
            }
            else if (game is CommandGame)
            {
                var command = PlayerCommand.Parse(value);
                if (command != default) commands.Add(new(i, command));
            }
            else
            {
                var input = TraceData.Input(value);
                if (input != GameInput.None) inputs.Add(new(i, input));
            }
        }
        var session = new GameSession(game, data["seed"]!.GetValue<int>(),
            game is CommandGame ? null : new(inputs.ToArray()),
            game is CommandGame and not PartyGame ? new(commands.ToArray()) : null,
            game is PartyGame ? new(party.ToArray()) : null) { LastTick = last };
        for (int i = 0; i <= last; i++)
        {
            if (!JsonNode.DeepEquals(frameAt(i), session.Snapshot()))
                throw new InvalidDataException($"Replay disagrees with game state or events at tick {game.Tick}.");
            if (game.Tick < session.LastTick && !session.Step())
                throw new InvalidDataException($"Replay continued after completion at tick {game.Tick}.");
        }
        session.Seek(0);
        return session;
    }
}
