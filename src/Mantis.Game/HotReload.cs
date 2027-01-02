using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.Core;

namespace Mantis.Game;

/// <summary>How <see cref="GameSession.Reload"/> rebuilt the running game.</summary>
public enum ReloadMethod { Checkpoint, Replay }

/// <summary>The tick a reload preserved, how the new instance reached it and how long that took.</summary>
public readonly record struct ReloadResult(int Tick, ReloadMethod Method, double ElapsedMs);

public sealed partial class GameSession
{
    /// <summary>The non-idle ticks that <see cref="KeepRecentInputs"/> keeps once a run exceeds its limit.</summary>
    public const int RecentInputs = 600;
    private readonly Lock _historyGate = new();
    private bool _history, _historyCut;
    private int _historyLimit;
    private List<ScheduledInput<GameInput>>? _inputLog;
    private List<ScheduledInput<PlayerCommand>>? _commandLog;
    private List<ScheduledInput<PartyCommand>>? _partyLog;

    /// <summary>
    /// Keep every applied input, live or recorded, so <see cref="Reload"/> can rebuild the current tick
    /// in a new game instance. The history is complete from tick 0 or from the next <see cref="Seek"/>.
    /// Only non-idle ticks are stored.
    /// </summary>
    public void KeepInputHistory()
    {
        _historyLimit = 0;
        if (_history) return;
        _history = true;
        if (Game.Tick == 0) RestartHistory();
    }

    /// <summary>
    /// Keep applied inputs for <see cref="CaptureInputs"/>, such as in a crash report. The history is complete from
    /// tick 0 until it holds more than <paramref name="limit"/> non-idle ticks. From then on it keeps only the
    /// latest <see cref="RecentInputs"/>, so a long session never grows. <see cref="KeepInputHistory"/> has no limit
    /// and wins when both are called.
    /// </summary>
    public void KeepRecentInputs(int limit = TraceData.MaxTick)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, RecentInputs);
        if (_history) return;
        _historyLimit = limit;
        _history = true;
        if (Game.Tick == 0) RestartHistory();
    }

    /// <summary>
    /// The inputs applied so far, including those of a tick that threw, as an object with <c>format</c>,
    /// <c>seed</c>, <c>tick</c>, <c>complete</c>, <c>textHidden</c> and <c>inputs</c>. Typed letters and digits
    /// become x, because text can be personal. Returns null without a history. Safe to call from another thread
    /// than the one that steps.
    /// </summary>
    public JsonObject? CaptureInputs()
    {
        lock (_historyGate)
        {
            if (_inputLog == null && _commandLog == null && _partyLog == null) return null;
            var inputs = new JsonArray();
            bool hidden = false;
            int last = 0;
            void Add(int tick, JsonNode input)
            {
                inputs.Add((JsonNode)new JsonObject { ["tick"] = tick, ["input"] = input });
                last = tick;
            }
            PlayerCommand Hide(PlayerCommand command)
            {
                if (!System.Text.Rune.IsLetterOrDigit(command.Text) || command.Text.Value == 'x') return command;
                hidden = true;
                return command with { Text = new('x') };
            }
            void AddCommand(int tick, PlayerCommand command) => Add(tick, Hide(command).ToJson());
            void AddParty(int tick, PartyCommand party)
            {
                for (int i = 0; i < PartyCommand.MaxPlayers; i++) party = party.With(i, Hide(party[i]));
                Add(tick, party.ToJson());
            }
            // While play goes back or replays, the log still holds the ticks after the current one.
            foreach (var (tick, party) in _partyLog ?? [])
                if (tick <= Game.Tick) AddParty(tick, party);
            foreach (var (tick, command) in _commandLog ?? [])
                if (tick <= Game.Tick) AddCommand(tick, command);
            foreach (var (tick, input) in _inputLog ?? [])
                if (tick <= Game.Tick) Add(tick, TraceData.Name(input));
            if (_stepping && Game.Tick > last)
            {
                if (_partyLog != null && LastParty != default) AddParty(Game.Tick, LastParty);
                else if (_commandLog != null && LastCommand != default) AddCommand(Game.Tick, LastCommand);
                else if (_inputLog != null && LastInput != GameInput.None) Add(Game.Tick, TraceData.Name(LastInput));
            }
            return new JsonObject
            {
                ["format"] = TraceData.FormatFor(Game), ["seed"] = Game.Seed, ["tick"] = Game.Tick,
                ["complete"] = !_historyCut, ["textHidden"] = hidden, ["inputs"] = inputs
            };
        }
    }

    /// <summary>Whether <see cref="Reload"/> can replay to the current tick without a checkpoint.</summary>
    public bool HasInputHistory => (_inputLog != null || _commandLog != null || _partyLog != null) && !_historyCut;

    partial void RestartHistory()
    {
        if (!_history) return;
        StartRun();
        lock (_historyGate) Restart();
    }

    private void Restart()
    {
        _historyCut = false;
        // Seek has reset the game or restored a checkpoint on the original recording.
        // Either way, the inputs consumed so far are the recording's first _next entries.
        if (_byParty)
        {
            _partyLog = [];
            if (_party != null) foreach (ref readonly var entry in _party.Inputs[.._next]) _partyLog.Add(entry);
        }
        else if (_byCommand)
        {
            _commandLog = [];
            if (_commands != null) foreach (ref readonly var entry in _commands.Inputs[.._next]) _commandLog.Add(entry);
        }
        else
        {
            _inputLog = [];
            if (_replay != null) foreach (ref readonly var entry in _replay.Inputs[.._next]) _inputLog.Add(entry);
        }
    }

    partial void RecordInput()
    {
        if (_partyLog != null && LastParty != default) Append(_partyLog, new(Game.Tick, LastParty));
        else if (_commandLog != null && LastCommand != default) Append(_commandLog, new(Game.Tick, LastCommand));
        else if (_inputLog != null && LastInput != GameInput.None) Append(_inputLog, new(Game.Tick, LastInput));
    }

    // The player went back. What they did after this tick never happened.
    private void ForgetInputsAfter(int tick)
    {
        _over = false;
        lock (_historyGate)
        {
            _inputLog?.RemoveAll(entry => entry.Tick > tick);
            _partyLog?.RemoveAll(entry => entry.Tick > tick);
            _commandLog?.RemoveAll(entry => entry.Tick > tick);
        }
    }

    private void Append<T>(List<ScheduledInput<T>> log, ScheduledInput<T> entry) where T : struct
    {
        lock (_historyGate)
        {
            log.Add(entry);
            if (_historyLimit == 0 || log.Count <= (_historyCut ? 2 * RecentInputs : _historyLimit)) return;
            log.RemoveRange(0, log.Count - RecentInputs);
            _historyCut = true;
        }
    }

    /// <summary>
    /// Continue with a new instance of the same game at the current tick, for example after its
    /// assets changed. A game implementing <see cref="ICheckpointableGame"/> receives the running
    /// game's checkpoint. Otherwise, or when the checkpoint does not reproduce the snapshot, the new
    /// instance replays the input history from tick 0. The new snapshot, including state and the
    /// current tick's events, must equal the running one. If it does not, this throws and the
    /// session keeps the running game. Pass verify to try the new instance first, such as drawing
    /// one frame; an exception from it also leaves the running game in place. Checkpoints sampled
    /// from the old instance are discarded.
    /// </summary>
    public ReloadResult Reload(Game fresh, Action<Game>? verify = null)
    {
        ArgumentNullException.ThrowIfNull(fresh);
        if (ReferenceEquals(fresh, Game) || fresh.GetType() != Game.GetType())
            throw new ArgumentException("Reload needs a new instance of the running game's type.", nameof(fresh));
        var timer = Stopwatch.StartNew();
        FinishTimeControl();
        var expected = Snapshot(Game);
        fresh.Seed = Game.Seed;
        var method = ReloadMethod.Checkpoint;
        bool matched = false;
        if (Game is ICheckpointableGame running && fresh is ICheckpointableGame next)
        {
            fresh.Reset();
            Game.CaptureTimeline().RestoreTo(fresh);
            if (fresh is PartyGame party) party.Seats = ((PartyGame)Game).Seats;
            next.RestoreCheckpoint(running.CaptureCheckpoint());
            matched = JsonNode.DeepEquals(expected, Snapshot(fresh));
        }
        if (!matched)
        {
            if (!HasInputHistory)
                throw new InvalidOperationException(
                    "Call KeepInputHistory before seeking, or implement ICheckpointableGame, to reload this game.");
            method = ReloadMethod.Replay;
            Replay(fresh, Game.Tick);
            var actual = Snapshot(fresh);
            if (!JsonNode.DeepEquals(expected, actual))
                throw new InvalidDataException(
                    $"The reloaded game disagrees with the running game at tick {Game.Tick}. Keep gameplay state out of " +
                    "asset loading and drawing, and derive it only from the seed and inputs.");
        }
        // Set after the replay, so the ticks it ran again do not draw their shapes a second time.
        fresh.DebugDraw = Game.DebugDraw;
        verify?.Invoke(fresh);
        Game = fresh;
        _checkpoints = null;
        CheckpointBytes = 0;
        ForgetRewind();
        if (fresh is IRewindableGame) fresh.TimeControl.Restart(fresh.Tick);
        return new(fresh.Tick, method, timer.Elapsed.TotalMilliseconds);
    }

    private void Replay(Game fresh, int tick)
    {
        fresh.Reset();
        int next = 0;
        if (_partyLog != null)
        {
            var game = (PartyGame)fresh;
            while (fresh.Tick < tick)
            {
                var command = next < _partyLog.Count && _partyLog[next].Tick == fresh.Tick + 1
                    ? _partyLog[next++].Input : default;
                if (!game.StepValidated(command)) return;
            }
        }
        else if (_commandLog != null)
        {
            var game = (CommandGame)fresh;
            while (fresh.Tick < tick)
            {
                var command = next < _commandLog.Count && _commandLog[next].Tick == fresh.Tick + 1
                    ? _commandLog[next++].Input : default;
                if (!game.StepValidated(command)) return;
            }
        }
        else
        {
            var log = _inputLog!;
            while (fresh.Tick < tick)
            {
                var input = next < log.Count && log[next].Tick == fresh.Tick + 1 ? log[next++].Input : GameInput.None;
                if (!fresh.Step(input)) return;
            }
        }
    }
}
