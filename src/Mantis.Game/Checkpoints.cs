namespace Mantis.Game;

/// <summary>
/// Opt in to accelerated replay seeking. Capture all mutable game state needed to resume
/// deterministically. The session handles the tick, events, inputs and replay cursor.
/// </summary>
public interface ICheckpointableGame
{
    /// <summary>Return a snapshot without changing the simulation. The session copies the bytes.</summary>
    byte[] CaptureCheckpoint();

    /// <summary>Replace game state after the saved tick and events have been restored.</summary>
    void RestoreCheckpoint(ReadOnlySpan<byte> data);
}

public sealed partial class GameSession
{
    private const int DefaultInterval = 120, DefaultCount = 32, DefaultBytes = 8 * 1024 * 1024;
    // Three references of a desktop. WebAssembly has smaller ones, and a budget should last as long there.
    private const int EventBytes = 24;
    private int _checkpointInterval = DefaultInterval;
    private int _checkpointCapacity = DefaultCount;
    private long _checkpointBudget = DefaultBytes;

    private sealed record Checkpoint(Game.TimelineCheckpoint Timeline, int Next, GameInput Input,
        PlayerCommand Command, PartyCommand Party, PartySeats Seats, byte[] Payload, long Bytes, byte[]? Basis = null);

    // Least recently used first. No allocation for games that don't implement the interface.
    private List<Checkpoint>? _checkpoints;

    public int CheckpointCount => _checkpoints?.Count ?? 0;

    /// <summary>Retained game payload, event structures and UTF-16 event text, excluding object overhead.</summary>
    public long CheckpointBytes { get; private set; }

    /// <summary>Clear the cache and set sampling and retention limits. Zero count or bytes disables capture.</summary>
    public void ConfigureCheckpoints(int interval = DefaultInterval, int maxCount = DefaultCount, long maxBytes = DefaultBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(interval);
        ArgumentOutOfRangeException.ThrowIfNegative(maxCount);
        ArgumentOutOfRangeException.ThrowIfNegative(maxBytes);
        _checkpointInterval = interval;
        _checkpointCapacity = maxCount;
        _checkpointBudget = maxBytes;
        _checkpoints = null;
        CheckpointBytes = 0;
    }

    partial void RememberCheckpoint()
    {
        if (Game is not ICheckpointableGame game || _checkpointCapacity == 0 || _checkpointBudget == 0
            || Game.Tick % _checkpointInterval != 0) return;

        var entries = _checkpoints ??= [];
        foreach (var saved in entries)
            if (saved.Timeline.Tick == Game.Tick) return;

        var taken = Take(game);
        long bytes = taken.Bytes;
        if (bytes > _checkpointBudget) return;
        while (entries.Count >= _checkpointCapacity || CheckpointBytes > _checkpointBudget - bytes)
        {
            CheckpointBytes -= entries[0].Bytes;
            entries.RemoveAt(0);
        }
        entries.Add(taken);
        CheckpointBytes += bytes;
    }

    private Checkpoint Take(ICheckpointableGame game, byte[]? basis = null)
    {
        byte[]? payload = basis != null && game is IDeltaRewindGame delta ? delta.CaptureDelta(basis) : null;
        if (payload == null || payload.Length >= basis!.Length)
        {
            basis = null;
            payload = game.CaptureCheckpoint();
        }
        long bytes = payload.LongLength;
        foreach (var item in Game.Events)
        {
            bytes += EventBytes + sizeof(char) *
                ((long)(item.Kind?.Length ?? 0) + (item.ObjectId?.Length ?? 0) + (item.Reason?.Length ?? 0));
        }
        return new(Game.CaptureTimeline(), _next, LastInput, LastCommand, LastParty, (Game as PartyGame)?.Seats ?? default,
            payload.ToArray(), bytes, basis);
    }

    private void Put(Checkpoint saved, ICheckpointableGame game)
    {
        saved.Timeline.Restore();
        _next = saved.Next;
        LastInput = saved.Input;
        LastCommand = saved.Command;
        LastParty = saved.Party;
        if (Game is PartyGame party) party.Seats = saved.Seats;
        if (saved.Basis is { } basis) ((IDeltaRewindGame)game).RestoreDelta(basis, saved.Payload);
        else game.RestoreCheckpoint(saved.Payload);
    }

    partial void RestoreCheckpoint(int tick, ref bool restored)
    {
        if (_checkpoints is not { Count: > 0 } entries || Game is not ICheckpointableGame game) return;
        // Shapes that an earlier tick drew for several ticks come back only by running that tick again.
        if (Game.DebugDraw != null) return;
        int index = -1;
        for (int i = 0; i < entries.Count; i++)
        {
            int candidate = entries[i].Timeline.Tick;
            if (candidate <= tick && (index < 0 || candidate > entries[index].Timeline.Tick))
                index = i;
        }
        if (index < 0) return;

        var saved = entries[index];
        Put(saved, game);
        entries.RemoveAt(index);
        entries.Add(saved);
        restored = true;
    }
}
