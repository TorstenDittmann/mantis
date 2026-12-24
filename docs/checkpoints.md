# Seek a replay with checkpoints

A checkpoint lets a `GameSession` return to a previously visited tick without simulating the entire replay again. Use this for scrubbing a recording or repeatedly testing a change in player input. The first pass still runs the simulation. Checkpoints stay in memory for that session and leave trace files unchanged.

For example, a session with checkpoints every 30 ticks can return to tick 135 by restoring tick 120 and running 15 steps.

```csharp
var session = new GameSession(new ProjectGame());
session.ConfigureCheckpoints(interval: 30, maxCount: 8, maxBytes: 65536);
session.Seek(210);
session.Seek(135);
Console.WriteLine(session.Snapshot());
```

## Opt in

Add `ICheckpointableGame` to a `Game` or `CommandGame` subclass. The session stores the tick, ordered events, last input or command, and position in the recording. Your two methods handle the rest of the mutable game state. Include hidden timers, random generator state, pending effects, the [camera](cameras.md) and any data needed to draw that exact frame.

For the [starter boat game](../templates/game/Game.cs), add `, ICheckpointableGame` after `Game` in the class declaration, import `System.IO`, and add these methods.

```csharp
public byte[] CaptureCheckpoint()
{
    using var stream = new MemoryStream();
    using var writer = new BinaryWriter(stream);
    writer.Write(_boat.X);
    writer.Write(_boat.Y);
    foreach (bool saved in _saved) writer.Write(saved);
    writer.Write(_rescued);
    writer.Write(_signalUntil);
    writer.Write(_signal);
    writer.Flush();
    return stream.ToArray();
}

public void RestoreCheckpoint(ReadOnlySpan<byte> data)
{
    using var reader = new BinaryReader(new MemoryStream(data.ToArray()));
    _boat = (reader.ReadInt32(), reader.ReadInt32());
    for (int i = 0; i < _saved.Length; i++) _saved[i] = reader.ReadBoolean();
    _rescued = reader.ReadInt32();
    _signalUntil = reader.ReadInt32();
    _signal = reader.ReadString();
}
```

Capture runs after a recorded step. It must leave the game unchanged. The session copies retained payloads, so a game can reuse a scratch buffer. Restore receives the same game instance and seed, with `Tick` and `Events` already restored. Replace prior state directly, including fields that may have changed during live play. A cache hit skips `OnReset`. Keep GPU resources, audio handles and immutable assets outside the payload.

## Retention and takeover

By default, the session samples every 120 ticks and keeps up to 32 entries and 8 MiB. `ConfigureCheckpoints` clears existing entries and sets new limits. Zero `maxCount` or `maxBytes` disables capture. Inspect `CheckpointCount` and `CheckpointBytes` for current usage. Bytes include game payloads, event structures and UTF-16 event text. Fixed metadata, object overhead and temporary allocations during capture or restore are separate.

The session skips oversized entries and evicts the least recently used entries to fit new samples. `Seek` restores the nearest retained checkpoint at or before the target, then replays the remaining inputs. If none is available, or the game has not opted in, it resets to tick zero. Completion can end a seek before the requested tick.

Use `session.Step()` to follow the recording. An explicit input, even `session.Step(GameInput.None)` or `session.StepCommand(default)`, starts a live branch. That branch never writes these checkpoints. A game that should go back in live play uses [rewind](rewind.md), which keeps its own. The next `Seek` returns to the original recording and resumes sampling. Drive each game through a single session so it can track every change.

To check a new implementation, compare snapshots from a warmed session and a fresh session with capture disabled. Compare the exact sampled tick and several subsequent ticks, including sparse input changes and live takeovers. [CheckpointTests](../tests/Mantis.Tests/CheckpointTests.cs) exercises both input formats.
