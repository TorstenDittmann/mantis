# Rewind, instant replays, ghosts and photo mode

[Checkpoints](checkpoints.md) · [Commands](commands.md) · [Camera rigs](cameras.md) · [Shake and slow motion](game-feel.md) · [Tests](../tests/Mantis.Tests/RewindTests.cs)

[![A stunt car leaps through rings of fire between two rocks](switchback.jpg)](../samples/Switchback)

A running game can go back a few seconds and play on from there, show its last seconds again from another camera, stand still while the player flies a camera around, and race against a recorded run. Rewinds work in both hosts and in headless code, because the `GameSession` does them. The stunt race [Switchback](../samples/Switchback) uses all of it.

```csharp
public sealed class ProjectGame : CommandGame, IRewindableGame
{
    public RewindSettings Rewinding { get; } = new() { Seconds = 8 };

    public void Direct(TimeControl time)
    {
        if ((time.Command.Held & PlayerButtons.Use) != 0) time.Rewind();              // As long as the button is held.
        if ((time.Command.Pressed & PlayerButtons.Vault) != 0) time.Replay(4, .5f);   // Four seconds at half speed.
    }

    public byte[] CaptureCheckpoint() { /* ... */ }
    public void RestoreCheckpoint(ReadOnlySpan<byte> data) { /* ... */ }
}
```

`IRewindableGame` adds to [`ICheckpointableGame`](checkpoints.md#opt-in), so write the two checkpoint methods first. Everything that `OnTick` or `OnCommand` changes belongs in them. A field that is missing keeps its later value after a rewind.

The session calls `Direct` before every live tick, also once the game is complete, so a player can go back from a crash or a defeat. If it gives no order, the tick plays. Do not change the simulation there.

| Order | Effect |
| --- | --- |
| `Rewind(speed)` | Goes back in this tick. Call it in every tick while the button is held. The speed goes from 0, which waits, to 16. |
| `Replay(seconds, speed)` | One call shows the last seconds again and returns to the same tick. The speed goes from 1/16 to 1. |
| `EndReplay()` | Ends the replay early. Its other ticks run at once, unseen, so a long rest can cost a frame. |
| `Hold()` | The world stands still in this tick. It also pauses a replay. |

Read the rest from `Game.TimeControl` in `Draw`: `Mode`, `Speed`, `Available` (ticks that play can still go back), `Rewinds` (how often the player went back), `ReplayStart` and `ReplayEnd`. Ticks must not read it. A limit on rewinds goes into `Direct`, because `Rewinds` is not undone by going back:

```csharp
if (held && (time.Rewinds < 3 || time.Mode == TimeMode.Rewind)) time.Rewind();
```

`Draw` needs no change. While time goes back, its blend runs from 1 to 0, and in a slow replay it takes several ticks to go from 0 to 1.

## Recordings

A rewind removes the undone ticks from the input history. What stays is one straight run that plays from the start, [verifies](replay.md) and ends in the same state, as if the player had never gone back. Crash reports hold it too. Following a recording never calls `Direct`.

## Memory

The session keeps one checkpoint every `Interval` ticks and every input.

| Setting | Default | Meaning |
| --- | --- | --- |
| `Seconds` | 10 | The longest way back |
| `Interval` | 10 | Ticks between checkpoints. Going back runs up to this many ticks at once to rebuild the ones in between. |
| `FullEvery` | 8 | For `IDeltaRewindGame`, take a full snapshot every N checkpoints. Use 1 for full snapshots throughout. |
| `MaxBytes` | 32 MiB | When it is full, the oldest checkpoints go and the way back gets shorter. |

`GameSession.RewindBytes` tells how much is in use, counted like [checkpoint bytes](checkpoints.md#retention-and-takeover). Nothing is kept before the first live tick or in games without the interface. Use a smaller `Interval` when a tick is expensive, and a larger one when a checkpoint is big.

### Keep sparse changes

Implement `IDeltaRewindGame` in place of `IRewindableGame` to supply game-owned changes to the live rewind buffer. Each delta refers directly to a full snapshot. Keep the complete checkpoint methods for ordinary seeks and fallback. For a fixed-size byte table called `Slots` that holds the entire mutable game state, the two extra methods can be this small.

```csharp
public byte[]? CaptureDelta(ReadOnlySpan<byte> basis) => CheckpointDelta.Encode(basis, Slots);

public void RestoreDelta(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> changes) =>
    CheckpointDelta.Apply(basis, changes, Slots);
```

The helper records changed 32-byte blocks, including cleared slots. Include each entity's generation in those bytes so resuming before ID reuse restores the former owner. For another format, return null when the state needs a full capture. When the original tick expires, the oldest dependent delta still accounts for the full base. If even that base cannot stay in the budget, the next capture starts a new group. See the [retention and seek measurements](engine-systems.md#measurements).

## Sound

A rewind is silent. Return loops for it from `TimeLoops`, such as a tape hiss. When play goes on, loops continue from where they were at that tick, and one-shots that were still playing then go on in the middle. A slow replay slows effects, ambience and dialogue down, and music keeps its pitch. Doppler and a loop's changing pitch are not part of the calculation, so an engine hum returns at the right pitch but not at the exact phase.

Games with their own host call `AudioPlayer.Advance(session)` instead of `Advance(game)`, draw with `session.Blend(blend)`, stop at `session.Finished` instead of `IsComplete`, and rumble only when `session.Played` is true.

## Particles and other effects

Effects that are a function of the tick need nothing. For the others, call `Return` in `RestoreCheckpoint`:

```csharp
// OnReset
dust = new ParticleEmitter(Dust, seed, wheel, 0) { Memory = 8 };   // Seconds of its own path to remember.
sparks = new ParticleSet { Memory = 8 };

// RestoreCheckpoint
dust.Return(Tick / 60f);
sparks.Return(Tick / 60f);
```

The same particles come back in the same places. `Memory` should be at least `RewindSettings.Seconds`. Advance these emitters in ticks, not in `Draw`. `VisualEmitter` has the same two members. For [impacts](impacts.md), call `ImpactEffects.RemoveWhere` with the events that were recorded after the tick.

`CameraDirector.Capture` and `Restore` save a follow camera, next to those of `CameraShake`, `GameClock`, `Animator` and the others. Leaving it out makes the camera swing back into place after a rewind.

## Change the camera for a replay

```csharp
var time = TimeControl;
if (time.Mode == TimeMode.Replay)
{
    var pose = new CameraPose(trackside, Vector3.Lerp(_carBefore, _car, blend), .5f);
    scene.ViewProjection = pose.ViewProjection(aspect);
    scene.CameraShot = camera.Shot + time.Cuts;
}
else camera.Apply(scene, aspect, blend);
```

`Cuts` counts the start and the end of every replay. Hosts start temporal effects over at those moments. If a replay has several cameras, advance `CameraShot` for each of them.

## Photo mode

`FreeCamera` flies through the frozen world. It is not part of the simulation, so keep it out of checkpoints.

```csharp
public void Direct(TimeControl time)
{
    if ((time.Command.Pressed & PlayerButtons.Pause) != 0)
        _photo = _photo == null ? new FreeCamera(camera.Pose) { Range = 30 } : null;
    if (_photo == null) return;
    _photo.Fly(time.Command);
    time.Hold();
}

// Draw. TimeControl.Blend moves on while the world's own blend stands still.
var pose = _photo?.Pose(TimeControl.Blend) ?? camera.PoseAt(blend);
```

`Fly` moves and looks as on foot. Jump and Crouch go up and down, lean tilts, Sprint is four times as fast, Aim narrows the view and Prone widens it. Use `Move` for other controls and `Constrain` to keep the camera out of walls.

## Race against a ghost

```csharp
readonly GhostRecorder recorder = new();

// OnReset and at the end of every tick
recorder.Record(Tick, car.Position, car.Orientation);
// RestoreCheckpoint
recorder.Return(Tick);
// When the run is over and faster than the best one
if (recorder.Complete) best = recorder.Finish();
// Draw
var ghost = best.At(TickAt(blend));
```

A `GhostTrack` keeps a pose every three ticks and takes 400 bytes per second. `Save` and `Load` turn it into bytes for a [profile](saves.md) or a file. A loaded track is not in the recording, so draw it, but do not let ticks read it. Rewinds leave no trace in a ghost, since the recorder forgets the undone way.

## Check a game

Play some ticks, go back, play on with the same input and compare with a run that never went back. `State` should hold enough to notice a missing field.

```csharp
var session = new GameSession(new ProjectGame());
for (int i = 1; i <= 300; i++) session.StepCommand(Input(i));
game.Back = true;                                   // Makes Direct call Rewind.
for (int i = 0; i < 100; i++) session.StepCommand(default);
game.Back = false;
for (int i = 201; i <= 300; i++) session.StepCommand(Input(i));
// session.Snapshot() equals the one of a fresh run through tick 300.
```

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~RewindTests
dotnet run tests/rewind-web-smoke.cs
```

The browser test runs a script with five rewinds and five replays on .NET and in WebAssembly and compares every bit. Then it rewinds a live game through the page's own host.
