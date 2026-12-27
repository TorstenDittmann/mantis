# Shake, hit stop, slow motion, easing and random numbers

[Camera rigs](cameras.md) · [Cinematic timeline](timeline.md) · [Audio](audio.md) · [Checkpoints](checkpoints.md) · [Haymaker sample](../samples/Haymaker) · [Tests](../tests/Mantis.Tests/GameFeelTests.cs)

These are small tools for weight and variety: a shaken camera, a clock that slows down or stops, curves, springs, random numbers and noise. All of them run on the fixed tick and give the same bits on the desktop and in the browser, so a replay repeats them. [Your own math](projects.md#keep-ticks-the-same-on-every-machine) needs a little care for that.

[![A mannequin cuts a roll of straw by firelight, and the top flies off in slow motion](haymaker.jpg)](../samples/Haymaker)

[Haymaker](../samples/Haymaker) cuts one roll of straw twice, plain and then with everything on this page.

```csharp
using Mantis.Core;
using Mantis.Rendering;

readonly GameClock world = new();
readonly CameraShake shake = new();
SeededRandom dice = null!;

protected override void OnReset()
{
    world.Reset();
    shake.Clear();
    dice = new SeededRandom(Seed);
}

protected override void OnCommand(PlayerCommand input)
{
    world.Advance();                                    // Once per tick, before anything that uses it.
    Audio.Speed = world.SoundSpeed;
    if (blowLands)
    {
        world.HitStop(5);
        shake.Add(Shake.Hit, .7f, push: blow * .05f);
        if (dice.Chance(.2f)) DropCoin();
    }
    animator.Update(world.Seconds);
    for (int i = 0; i < world.Ticks; i++) physics.Step();
    camera.Tick(new CameraFocus(player.Position));
    shake.Tick();
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    // ...
    camera.Apply(scene, aspect, blend, shake, settings.CameraShake);
}
```

## Shake the camera

`CameraShake` moves the picture on top of any camera. The rig underneath does not feel it, so aim and wall avoidance stay steady.

| Call | Effect |
| --- | --- |
| `Add(kind, strength, push)` | A shake that fades out. `strength` is from 0 to 1, and more is an error. `push` is a shove in world space, in metres, that comes back at once. |
| `AddAt(kind, place, eye, reach, strength)` | The same, weaker with distance and gone at `reach` metres |
| `Sustain(kind, strength)` | Lasts as long as you call it in every tick, for an engine or an earthquake |
| `Tick()` | Once per tick, after the calls above |
| `Clear()` | Drops everything, for a reset or a respawn |

`Shake.Hit`, `Shake.Blast` and `Shake.Tremor` are ready to use. Change one with `with`, for example `Shake.Blast with { Seconds = 1.5f }`. `Move` is in metres and `Turn` in radians. Keep `Move` below the rig's `Radius`, or the eye may enter a wall.

Shakes that overlap mix. Together they never exceed one shake at full strength, so ten hits at once do not throw the camera around.

**Let players turn it down.** Shake makes some people sick. Put a slider from 0 to 1 in the settings and pass it as the last argument of `Apply`. It changes the picture only, so a replay plays the same with every setting. For a camera without a director, call `shake.Apply(pose, blend, amount)`.

## Stop and slow time

A game always advances 60 ticks per second. A `GameClock` says how much game time each tick covers.

```csharp
world.HitStop(ticks: 5);                                // From the next tick, five ticks stand still.
world.SlowMotion(.25f, hold: 40, enter: 6, leave: 20);  // Down to a quarter and back.
world.Speed = .5f;                                      // Lasts until you change it.
```

All lengths are ticks of the game, not slowed ones. If a hit stop is running, a second one makes it longer only if it ends later. A second `SlowMotion` goes on from the current speed.

| Read in a tick | Use it for |
| --- | --- |
| `Seconds` | Anything that takes a step: animators, springs, your own movement |
| `Ticks` | Things that need whole steps, such as a `RigidWorld`, a character motor or a timer. In slow motion it is 1 now and then, and otherwise 0. |
| `Time` | The clock's own ticks since the start, for motion that is a function of time |
| `SoundSpeed` | `AudioMixer.Speed` |

In `Draw`, `TimeAt(blend)` is the moment to show. For something that runs whole `Ticks`, keep its state from before its last step and draw it at `Blend(blend)`, or slow motion looks like 15 frames per second:

```csharp
for (int i = 0; i < world.Ticks; i++) { before = after; physics.Step(); after = physics[crate]; }
// Draw
var position = Vector3.Lerp(before.Position, after.Position, world.Blend(blend));
```

### Slow only some parts

Give a part its own clock with the world's as its parent. It runs at its own speed times the parent's.

```csharp
hero = new GameClock(world);
foe = new GameClock(world);
// OnTick
world.Advance(); hero.Advance(); foe.Advance();         // The parent first.
hero.HitStop(4); foe.HitStop(7);                        // The wind and the crowd go on.
```

The camera and its shake usually run in real time. To freeze the shake too, pass `world.Seconds` to `shake.Tick`.

### Cooldowns and repeating timers

Keep a `TickTimer` in a field. Give it the delay to its first expiration and, for a repeating timer, the period after that. Both are in whole ticks. Start timers in a reset or a tick.

```csharp
// OnReset
cooldown = default;
scan = new TickTimer(delay: 3, period: 12);

// OnTick, after world.Advance()
cooldown.Advance(world.Ticks);
if (dashPressed && !cooldown.Active)
{
    Dash();
    cooldown = new TickTimer(45);
}
if (scan.Advance(world.Ticks) > 0) CheckSight();
```

`Advance()` counts one tick. With `world.Ticks` the timer pauses during a hit stop and counts every expiration during fast forward. One sight check is enough for the current scene. For a periodic effect such as healing, multiply the amount by the number of expirations.

`Remaining` gives the delay to the next expiration. Set the timer to `default` to cancel it. A checkpoint can copy the timer. To save it as numbers, store `Remaining` and `Period`, then use `remaining == 0 ? default : new TickTimer(remaining, period)` to restore it.

### Sound

Set `Audio.Speed` to the clock's `SoundSpeed` in every tick. Effects, ambience and dialogue then slow down and drop in pitch, also those that already play. Music and interface sounds stay as they are, and so does a sound with `KeepSpeed = true`. No voice goes below an eighth of its speed.

`SoundSpeed` leaves hit stops out. They last a few hundredths of a second, and the sound of the blow should ring through them.

### Cutscenes

`cutscene.Advance(world)` plays a [timeline](timeline.md#slow-motion) on a clock.

## Curves and springs

`Easing` has `Smooth`, `Smoother` and In, Out and InOut versions of `Quad`, `Cubic`, `Expo`, `Back`, `Elastic` and `Bounce`. Each takes progress from 0 to 1. `Progress` works it out from a start, an end and the current time:

```csharp
float open = Easing.OutBack(Easing.Progress(openedAt, openedAt + 30, Tick));
```

`CameraEase` has the same curves for [camera blends](cameras.md) and timeline keys.

A `Spring` follows a target that moves. It keeps its speed when the target jumps, which a curve cannot. The value and its velocity are your own fields:

```csharp
static readonly Spring Recoil = new(Hertz: 6, Damping: .5f);
Recoil.Step(ref kick, ref kickSpeed, target: 0, world.Seconds);
```

`Damping` 1 arrives without passing the target. Less swings past it.

## Random numbers

`SeededRandom` gives whole numbers with `Next`, fractions with `Value` and `Range`, and has `Chance`, `Pick`, `PickWeighted`, `Shuffle`, `InCircle`, `InSphere` and `Direction`.

- Draw from it in ticks only. A draw in `Draw` or in a sound would change what the next tick gets.
- Use one per job, such as `new SeededRandom(Seed, stream: 1)` for loot, so more weather does not change the loot.
- `State` is all it remembers. In JSON, save it as text, because many readers round numbers this large.

`System.Random` cannot save its state, so a checkpoint cannot restore it.

## Noise

`SeededNoise` is a function of a place and a seed. It keeps no state, so `Draw` may use it too.

| Call | Gives |
| --- | --- |
| `Value(p, seed)` | Smooth blobs from 0 to 1 |
| `Gradient(p, seed)` | Smoother hills and valleys from -1 to 1 |
| `Fractal(p, octaves, seed, gain)` | Gradient noise with finer detail, from -1 to 1 |
| `Cells(p, seed, jitter)` | Distances to the two nearest scattered points, and a random number for the nearest, for pebbles, cracks and flagstones |
| `At(x, y, z, seed)`, `Hash(...)` | One random number for a grid point |

One cell is one unit, so scale the position for larger or smaller noise. `period` repeats the noise after that many units, for a texture whose edges match. For the height of [terrain](terrain.md), use `TerrainNoise`.

## Checkpoints

If the game implements [`ICheckpointableGame`](checkpoints.md), save `GameClock.Capture()`, `CameraShake.Capture()` and `SeededRandom.State`. Restore the parent clock too. Other games need nothing.

## Limits

- One shake at a time can be sustained.
- A clock cannot run backwards.
- `RigidWorld.Step` accepts a shorter step, but its results then depend on the speed. Run whole `Ticks` to get the same collisions in slow motion.
- An animator, a spring or a timer that takes `Seconds` can end a little differently at another speed, as with any other step length.

## Test

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~GameFeelTests
dotnet run tests/game-feel-web-smoke.cs
```

The unit tests seek a game with slow motion, a hit stop and shake to 300 ticks and compare each with an uninterrupted run. The smoke test compares the bits of every feature on 240 ticks with WebAssembly in Chromium.
