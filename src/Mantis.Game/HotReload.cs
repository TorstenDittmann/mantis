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
    private bool _history;
    private List<ScheduledInput<GameInput>>? _inputLog;
    private List<ScheduledInput<PlayerCommand>>? _commandLog;

    /// <summary>
    /// Keep every applied input, live or recorded, so <see cref="Reload"/> can rebuild the current tick
    /// in a new game instance. The history is complete from tick 0 or from the next <see cref="Seek"/>.
    /// Only non-idle ticks are stored.
    /// </summary>
    public void KeepInputHistory()
    {
        if (_history) return;
        _history = true;
        if (Game.Tick == 0) RestartHistory();
    }

    /// <summary>Whether <see cref="Reload"/> can replay to the current tick without a checkpoint.</summary>
    public bool HasInputHistory => _inputLog != null || _commandLog != null;

    partial void RestartHistory()
    {
        if (!_history) return;
        // Seek has reset the game or restored a checkpoint on the original recording.
        // Either way, the inputs consumed so far are the recording's first _next entries.
        if (_commands != null)
        {
            _commandLog = [];
            foreach (ref readonly var entry in _commands.Inputs[.._next]) _commandLog.Add(entry);
        }
        else
        {
            _inputLog = [];
            foreach (ref readonly var entry in _replay!.Inputs[.._next]) _inputLog.Add(entry);
        }
    }

    partial void RecordInput()
    {
        if (_commandLog != null && LastCommand != default) _commandLog.Add(new(Game.Tick, LastCommand));
        else if (_inputLog != null && LastInput != GameInput.None) _inputLog.Add(new(Game.Tick, LastInput));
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
        var expected = Snapshot(Game);
        fresh.Seed = Game.Seed;
        var method = ReloadMethod.Checkpoint;
        bool matched = false;
        if (Game is ICheckpointableGame running && fresh is ICheckpointableGame next)
        {
            fresh.Reset();
            Game.CaptureTimeline().RestoreTo(fresh);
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
        verify?.Invoke(fresh);
        Game = fresh;
        _checkpoints = null;
        CheckpointBytes = 0;
        return new(fresh.Tick, method, timer.Elapsed.TotalMilliseconds);
    }

    private void Replay(Game fresh, int tick)
    {
        fresh.Reset();
        int next = 0;
        if (_commandLog != null)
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
