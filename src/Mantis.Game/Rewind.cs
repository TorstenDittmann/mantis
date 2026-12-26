using System.Runtime.CompilerServices;

namespace Mantis.Game;

public sealed partial class GameSession
{
    // Null until the first live tick of a run.
    private RewindSettings? _rewind;
    // Oldest first, one every Interval ticks.
    private readonly List<Checkpoint> _kept = [];
    // Every tick between two of them, while going back through them one at a time.
    private readonly List<Checkpoint> _between = [];
    // The input of each kept tick, at the tick modulo the length.
    private PlayerCommand[] _keptCommands = [];
    private PartyCommand[] _keptParty = [];
    private GameInput[] _keptInputs = [];
    private long _rewindBytes;
    // Where play stopped for a replay.
    private Checkpoint? _live;
    // Going back, and not yet playing on. The oldest tick this rewind may reach.
    private bool _back;
    private int _floor;

    /// <summary>
    /// Whether the last Step ran a new tick of play. It is false when time went back, stood still or replayed, and when
    /// the game was over. Rumble and score posts belong to new ticks only.
    /// </summary>
    public bool Played { get; private set; }

    /// <summary>
    /// Whether the game is over for good. A live <see cref="IRewindableGame"/> can still go back after its last tick, so
    /// hosts keep stepping it.
    /// </summary>
    public bool Finished => Game.IsComplete && !CanTurnTime;

    /// <summary>
    /// Bytes the rewind buffer holds, at most <see cref="RewindSettings.MaxBytes"/>: game payloads, event structures, event
    /// text and inputs. Object overhead is separate.
    /// </summary>
    public long RewindBytes => _rewindBytes;

    /// <summary>
    /// The blend for Draw from the host's own, from 0 to 1. They are equal in ordinary play. It runs backward while time
    /// goes back, slowly in a slow replay and not at all while time stands still.
    /// </summary>
    public float Blend(float host)
    {
        if (Game is not IRewindableGame) return host;
        var time = Game.TimeControl;
        time.Blend = Math.Clamp(host, 0, 1);
        if (_rewind == null) return host;
        double at = time.From + (time.To - time.From) * time.Blend;
        return (float)Math.Clamp(at - (Game.Tick - 1), 0, 1);
    }

    private bool CanTurnTime => _rewind != null && Game is IRewindableGame;

    // The answer of Step when the game took over the tick, or null to play it.
    private bool? Direct(PlayerCommand command, GameInput input, PartyCommand party = default)
    {
        if (Game is not IRewindableGame game) return null;
        var time = Game.TimeControl;
        if (_rewind == null) StartRewind(game);
        if (_live != null && time.To >= _live.Timeline.Tick) EndReplay(game);
        (time.Command, time.Input, time.Party) = (command, input, party);
        time.Clear();
        time.Directing = true;
        try { game.Direct(time); }
        finally { time.Directing = false; }

        if (_live != null && (time.WantsStop || time.WantsRewind != null || time.WantsReplay != null)) EndReplay(game);
        if (time.WantsRewind is { } speed)
        {
            GoBack(game, speed);
            return true;
        }
        if (time.WantsReplay is { } replay) StartReplay(game, replay.Seconds, replay.Speed);
        if (time.WantsHold)
        {
            time.Mode = TimeMode.Hold;
            time.Speed = 0;
            time.From = time.To;
            return true;
        }
        if (_live != null)
        {
            time.Mode = TimeMode.Replay;
            time.Speed = _replaySpeed;
            time.From = time.To;
            time.To = Math.Min(_live.Timeline.Tick, time.To + _replaySpeed);
            while (Game.Tick < time.To && RunAgain()) { }
            return true;
        }
        FinishRewind(game);
        time.Mode = TimeMode.Play;
        time.Speed = 1;
        time.From = time.To = Game.Tick;
        if (Game.IsComplete) return false;
        time.To++;
        return null;
    }

    private float _replaySpeed;

    // Following the recording and reloading need the tick that play is really at.
    private void FinishTimeControl()
    {
        if (_rewind == null || Game is not IRewindableGame game) return;
        if (_live != null) EndReplay(game);
        FinishRewind(game);
        var time = Game.TimeControl;
        time.Mode = TimeMode.Play;
        time.Speed = 1;
        (time.From, time.To) = (Game.Tick, Game.Tick + (Game.IsComplete ? 0 : 1));
    }

    private void StartRewind(IRewindableGame game)
    {
        var settings = game.Rewinding;
        settings.Validate();
        _rewind = settings;
        int count = settings.Ticks + settings.Interval;
        long bytes = (long)count * (_party != null ? Unsafe.SizeOf<PartyCommand>() : _commands != null ? Unsafe.SizeOf<PlayerCommand>() : Unsafe.SizeOf<GameInput>());
        if (bytes <= settings.MaxBytes)
        {
            if (_party != null) _keptParty = new PartyCommand[count];
            else if (_commands != null) _keptCommands = new PlayerCommand[count];
            else _keptInputs = new GameInput[count];
            _rewindBytes = bytes;
            Keep(game);
        }
        Game.TimeControl.Restart(Game.Tick);
    }

    private void ForgetRewind()
    {
        _rewind = null;
        _kept.Clear();
        _between.Clear();
        _keptCommands = [];
        _keptParty = [];
        _keptInputs = [];
        _live = null;
        _back = false;
        _rewindBytes = 0;
    }

    private void KeepForRewind()
    {
        if (_rewind is not { } settings || Game is not IRewindableGame game) return;
        int tick = Game.Tick;
        if (_keptParty.Length > 0) _keptParty[tick % _keptParty.Length] = LastParty;
        else if (_keptCommands.Length > 0) _keptCommands[tick % _keptCommands.Length] = LastCommand;
        else if (_keptInputs.Length > 0) _keptInputs[tick % _keptInputs.Length] = LastInput;
        else return;
        if (tick % settings.Interval == 0) Keep(game);
        // Keep one checkpoint at or before the oldest tick that play can reach.
        while (_kept.Count > 1 && _kept[1].Timeline.Tick <= tick - settings.Ticks) DropOldest();
        Game.TimeControl.Available = tick - Oldest(tick);
    }

    private int Oldest(int tick) => _kept.Count == 0 ? tick : Math.Max(_kept[0].Timeline.Tick, tick - _rewind!.Ticks);

    private void Keep(IRewindableGame game)
    {
        byte[]? basis = null;
        if (game is IDeltaRewindGame && _kept.Count != 0 && Game.Tick / _rewind!.Interval % _rewind.FullEvery != 0)
            basis = _kept[^1].Basis ?? _kept[^1].Payload;
        var taken = Take(game, basis);
        if (taken.Basis != null)
        {
            if (MakeRoom(taken.Bytes) && _kept.Count != 0)
            {
                Hoard(_kept, taken);
                return;
            }
            // The last base was evicted. Start a new full group instead of keeping an orphan delta.
            taken = Take(game);
        }
        // Without room for a single one there is no way back past this tick.
        if (MakeRoom(taken.Bytes)) Hoard(_kept, taken);
    }

    private bool MakeRoom(long bytes)
    {
        while (_rewindBytes + bytes > _rewind!.MaxBytes && _kept.Count > 0) DropOldest();
        return _rewindBytes + bytes <= _rewind.MaxBytes;
    }

    private void Hoard(List<Checkpoint> list, Checkpoint taken)
    {
        list.Add(taken);
        _rewindBytes += taken.Bytes;
    }

    private void DropOldest()
    {
        _rewindBytes -= _kept[0].Bytes;
        _kept.RemoveAt(0);
        // The first remaining delta now owns the shared bytes, even if the base tick expired.
        if (_kept.Count > 0 && _kept[0].Basis is { } basis)
        {
            _kept[0] = _kept[0] with { Bytes = _kept[0].Bytes + basis.LongLength };
            _rewindBytes += basis.LongLength;
        }
    }

    private void DropBetween()
    {
        foreach (var item in _between) _rewindBytes -= item.Bytes;
        _between.Clear();
    }

    // Play a kept tick with the input it had.
    private bool RunAgain()
    {
        int tick = Game.Tick + 1;
        if (_party != null)
        {
            var party = _keptParty[tick % _keptParty.Length];
            return Run(party.One, GameInput.None, party);
        }
        return _commands != null ? Run(_keptCommands[tick % _keptCommands.Length], GameInput.None, default)
            : Run(default, _keptInputs[tick % _keptInputs.Length], default);
    }

    private void GoBack(IRewindableGame game, float speed)
    {
        var time = Game.TimeControl;
        if (!_back)
        {
            time.To = Game.Tick;
            _floor = Oldest(Game.Tick);
            _back = true;
            if (_floor < Game.Tick) time.Rewinds++;
        }
        time.Mode = TimeMode.Rewind;
        time.Speed = speed;
        time.From = time.To;
        time.To = Math.Max(_floor, time.To - speed);
        time.Available = (int)Math.Ceiling(time.To) - _floor;
        // The picture moves from the later moment to the earlier one, so the game stands at the end of that tick.
        GoTo(game, Math.Min(Game.Tick, (int)Math.Floor(time.To) + 1), fill: speed < _rewind!.Interval);
    }

    private void FinishRewind(IRewindableGame game)
    {
        if (!_back) return;
        _back = false;
        int tick = (int)Math.Ceiling(Game.TimeControl.To);
        GoTo(game, tick, fill: false);
        DropBetween();
        while (_kept.Count > 0 && _kept[^1].Timeline.Tick > tick)
        {
            _rewindBytes -= _kept[^1].Bytes;
            _kept.RemoveAt(_kept.Count - 1);
        }
        ForgetInputsAfter(tick);
    }

    // Go to an earlier tick. With fill, the ticks around it stay ready for the next steps back.
    private void GoTo(IRewindableGame game, int tick, bool fill)
    {
        if (tick >= Game.Tick) return;
        int from = Game.Tick;
        Game.DebugDraw?.Restart();
        var start = _kept.FindLast(item => item.Timeline.Tick <= tick)!;
        if (start.Timeline.Tick != tick && _between.Find(item => item.Timeline.Tick == tick) is { } ready) start = ready;
        Put(start, game);
        if (Game.Tick == tick) return;
        DropBetween();
        int end = fill ? Math.Min(from, start.Timeline.Tick + _rewind!.Interval) - 1 : tick;
        while (Game.Tick < end && RunAgain())
        {
            if (!fill) continue;
            var taken = Take(game);
            if (_rewindBytes + taken.Bytes <= _rewind!.MaxBytes) Hoard(_between, taken);
            else if (Game.Tick == tick) return; // No room for the ticks after it.
        }
        if (Game.Tick == tick) return;
        Put(_between.Find(item => item.Timeline.Tick == tick) ?? start, game);
        while (Game.Tick < tick && RunAgain()) { }
    }

    private void StartReplay(IRewindableGame game, float seconds, float speed)
    {
        FinishRewind(game);
        var time = Game.TimeControl;
        int tick = Game.Tick;
        var live = Take(game);
        if (!MakeRoom(live.Bytes)) return;
        int start = Math.Max(Oldest(tick), tick - (int)Math.Min(tick, MathF.Round(seconds * Game.TicksPerSecond)));
        if (start >= tick) return;
        _live = live;
        _rewindBytes += live.Bytes;
        _replaySpeed = speed;
        GoTo(game, start, fill: false);
        (time.ReplayStart, time.ReplayEnd) = (start, tick);
        time.To = start;
        time.Cuts++;
    }

    private void EndReplay(IRewindableGame game)
    {
        var live = _live!;
        _live = null;
        _rewindBytes -= live.Bytes;
        // Run the ticks that an early end skips. What a game keeps outside of its checkpoints, such as the path of an
        // emitter, can return to an earlier tick but not jump ahead.
        while (Game.Tick < live.Timeline.Tick && RunAgain()) { }
        Put(live, game);
        var time = Game.TimeControl;
        time.From = time.To = Game.Tick;
        time.Cuts++;
    }
}
