using Mantis.Core;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Shares replay, reset, seek and takeover behavior between every host.</summary>
public sealed partial class GameSession
{
    // The recording to follow. A game's own can take seconds to make, and whoever plays never needs it, so it is only
    // made when something asks for it. How far it has been followed counts from then on.
    private readonly bool _byParty, _byCommand;
    private Replay<GameInput>? _replay;
    private Replay<PlayerCommand>? _commands;
    private Replay<PartyCommand>? _party;
    private int? _last;
    private int _next;
    private bool _branched;
    // Left set by a tick that threw, whose input is not in the history yet.
    private bool _stepping;
    public Game Game { get; private set; }
    /// <summary>The last tick of the recording.</summary>
    public int LastTick
    {
        get => _last ??= _byParty ? Party.LastTick : _byCommand ? Commands.LastTick : Inputs.LastTick;
        private set => _last = value;
    }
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
        if (game is PartyGame)
        {
            if (replay != null || commands != null)
                throw new ArgumentException("A party game requires inputs with seats and players.", nameof(party));
            _byParty = true;
            if (party != null) _party = Checked(party);
        }
        else if (game is CommandGame)
        {
            if (replay != null) throw new ArgumentException("A command game requires command inputs.", nameof(replay));
            _byCommand = true;
            if (commands != null) _commands = Checked(commands);
        }
        else
        {
            if (commands != null) throw new ArgumentException("This game requires simple inputs.", nameof(commands));
            _replay = replay;
        }
    }

    private static Replay<PartyCommand> Checked(Replay<PartyCommand> replay)
    {
        foreach (ref readonly var entry in replay.Inputs) entry.Input.Validate();
        return replay;
    }

    private static Replay<PlayerCommand> Checked(Replay<PlayerCommand> replay)
    {
        foreach (ref readonly var entry in replay.Inputs) entry.Input.Validate();
        return replay;
    }

    private Replay<PartyCommand> Party => _party ??= Reached(Checked(((PartyGame)Game).PartyReplay));
    private Replay<PlayerCommand> Commands => _commands ??= Reached(Checked(((CommandGame)Game).CommandReplay));
    private Replay<GameInput> Inputs => _replay ??= Reached(Game.Replay);

    // Skip what lies behind the game when the recording comes in the middle of play.
    private Replay<T> Reached<T>(Replay<T> replay) where T : struct
    {
        for (_next = 0; _next < replay.Inputs.Length && replay.Inputs[_next].Tick <= Game.Tick; _next++) { }
        return replay;
    }

    private void ResetGame()
    {
        Game.DebugDraw?.Restart();
        Game.Reset();
    }

    /// <summary>
    /// What a host prepares while the game loads: the current picture, then the game's <see cref="Game.Looks"/>. Showing
    /// one complete frame does not prepare the picture. The frames after it have a history and moving shadows and draw
    /// with other shaders.
    /// </summary>
    public IEnumerable<Mantis.Rendering.Scene> Opening(bool is3D, float aspect)
    {
        yield return Game.DrawFrame(is3D, aspect, 0);
        foreach (var look in Game.Looks(is3D, aspect)) yield return look;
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
        ForgetRewind();
        while (Game.Tick < tick && Step()) { }
        if (Game is IRewindableGame) Game.TimeControl.Restart(Game.Tick);
        return Game.Tick;
    }

    /// <summary>
    /// Null follows the recording. Explicit None advances a live idle tick. A game that implements
    /// <see cref="IRewindableGame"/> decides first whether a live tick plays, goes back, replays or stands still. Returns
    /// false once nothing more happens.
    /// </summary>
    public bool Step(GameInput? input = null)
    {
        Played = false;
        if (_byParty || _byCommand)
        {
            if (Game.IsComplete && !CanTurnTime) return false;
            if (input is not (null or GameInput.None))
                throw new InvalidOperationException("Use StepCommand with a command game.");
            if (input.HasValue) return _byParty ? StepParty(default) : StepCommand(default);
        }
        else if (input.HasValue && Direct(default, input.Value) is { } directed) return directed;
        if (!input.HasValue)
        {
            FinishTimeControl();
            _followed = true;
        }
        if (Game.IsComplete) return false;
        if (_byParty) return AdvanceParty(null);
        if (_byCommand) return AdvanceCommand(null);
        _branched |= input.HasValue;
        return Advance(default, input ?? Next(Inputs));
    }

    /// <summary>Replace exactly one replay tick with a live command, including an explicitly idle one.</summary>
    public bool StepCommand(PlayerCommand command)
    {
        if (_byParty) return StepParty(new(command));
        Played = false;
        if (!_byCommand) throw new InvalidOperationException("Use Step with a simple-input game.");
        if (Game.IsComplete && !CanTurnTime) return false;
        command.Validate();
        if (Direct(command, GameInput.None) is { } directed) return directed;
        return !Game.IsComplete && AdvanceCommand(command);
    }

    /// <summary>Replace exactly one replay tick with everyone's live commands and, when they change, their seats.</summary>
    public bool StepParty(PartyCommand command)
    {
        Played = false;
        if (!_byParty) throw new InvalidOperationException("Use StepCommand or Step with a game for one player.");
        if (Game.IsComplete && !CanTurnTime) return false;
        command.Validate();
        if (Direct(command.One, GameInput.None, command) is { } directed) return directed;
        return !Game.IsComplete && AdvanceParty(command);
    }

    private bool AdvanceParty(PartyCommand? command)
    {
        _branched |= command.HasValue;
        var party = ((PartyGame)Game).Normalize(command ?? Next(Party));
        return Advance(party.One, GameInput.None, party);
    }

    private bool AdvanceCommand(PlayerCommand? command)
    {
        _branched |= command.HasValue;
        return Advance(command ?? Next(Commands), GameInput.None);
    }

    // What the recording does in the next tick.
    private T Next<T>(Replay<T> replay) where T : struct =>
        _next < replay.Inputs.Length && replay.Inputs[_next].Tick == Game.Tick + 1 ? replay.Inputs[_next].Input : default;

    private bool Advance(PlayerCommand command, GameInput input, PartyCommand party = default)
    {
        bool stepped = Run(command, input, party);
        if (!stepped) return false;
        RecordInput();
        if (!_branched) RememberCheckpoint();
        KeepForRewind();
        Played = true;
        ReportRun();
        return true;
    }

    // Run one tick of the game without remembering it. A tick that runs again after going back uses this too.
    private bool Run(PlayerCommand command, GameInput input, PartyCommand party)
    {
        int next = Game.Tick + 1;
        if (_party != null ? _next < _party.Inputs.Length && _party.Inputs[_next].Tick == next
            : _commands != null ? _next < _commands.Inputs.Length && _commands.Inputs[_next].Tick == next
            : _replay != null && _next < _replay.Inputs.Length && _replay.Inputs[_next].Tick == next) _next++;
        LastCommand = command;
        LastInput = input;
        LastParty = party;
        _stepping = true;
        Game.DebugDraw?.BeginTick(next);
        bool stepped = Game is PartyGame together ? together.StepValidated(party)
            : _byCommand ? ((CommandGame)Game).StepValidated(command) : Game.Step(input);
        Game.DebugDraw?.EndTick();
        _stepping = false;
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
            ["input"] = _byParty ? LastParty.ToJson() : _byCommand ? LastCommand.ToJson() : JsonValue.Create(TraceData.Name(LastInput)),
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
                throw new InvalidDataException($"Replay disagrees with game state or events at tick {game.Tick}."
                    + ((string?)data["build"] != game.Build ? " The run comes from another build of the game. If this one is older, leave out --no-build (noBuild), otherwise record the run again." : ""));
            if (game.Tick < session.LastTick && !session.Step())
                throw new InvalidDataException($"Replay continued after completion at tick {game.Tick}.");
        }
        session.Seek(0);
        return session;
    }
}
