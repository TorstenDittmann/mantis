# What Mantis can learn from two Unreal games

**Start with interaction targeting.** A player looking at a row of pickups and an enemy deciding whom to attack both need to find a visible candidate. The [engine source follow-up](unreal-engine-review.md) implements this as [`Perception.Focus`](ai.md#choose-a-visible-target).

This review covers the public C++ sources of Tom Looman's Action Roguelike and Epic Survival Game, linked below at the revisions inspected. The initial lookup at `EpicGames/UnrealEngine` was unavailable. The follow-up uses the public [UnrealEngine/UnrealEngine](https://github.com/UnrealEngine/UnrealEngine) source. Epic's [UWorld reference](https://dev.epicgames.com/documentation/unreal-engine/API/Runtime/Engine/UWorld) documents the trace and sweep contracts. All measurements below compare Mantis builds. The fixtures use only Mantis code and synthetic inputs.

## Primitives added

| Game need | Mantis implementation | When to use it |
| --- | --- | --- |
| Visibility and clearance | [`RigidWorld.TestRay` and `TestShape`](physics.md#ask-the-world) mirror the distinction between Unreal's test and single-hit queries. | Use a test when any blocker will do. Use a cast for the nearest body or surface. A target's own body can block a ray, so select the layers that obstruct sight. |
| Cooldowns and periodic effects | [`TickTimer`](game-feel.md#cooldowns-and-repeating-timers) covers the timing in [actions](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/ActionSystem/RogueAction.cpp#L21-L90) and [periodic effects](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/ActionSystem/RogueActionEffect.cpp#L16-L77). | Advance by `GameClock.Ticks` to follow hit stops and slow motion. The return value counts all expirations. A game can apply every damage pulse or coalesce several requests to scan the same scene. |
| Third-person camera collision | Survival Game puts the camera on a [spring arm](https://github.com/tomlooman/EpicSurvivalGame/blob/23159c1c856054278119c6694093930abf9ebdfc/SurvivalGame/Source/SurvivalGame/Private/Player/SCharacter.cpp#L41-L48). [`CameraProbes.Rigid`](cameras.md) extracts the sphere sweep already used by [Holdfast](../samples/Holdfast/Game.cs). | Keep the existing camera rig's framing and smoothing. Filter out the subject or debris. The probe needs the nearest hit distance, so it uses `CastShape`. |

## Six opportunities from the games

The first proposal is now implemented. Projectile contacts and surface responses also have small, testable interfaces. The others need a second use case or a workload that establishes the cost.

### 1. Interaction and AI targeting

Action Roguelike [scores nearby objects by view direction](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/Player/RogueInteractionComponent.cpp#L69-L124). Its [attack check](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/AI/RogueBTService_CheckAttackRange.cpp#L46-L69) tests distance before visibility. Mantis can combine these two ideas.

Use `Overlap` to fill a reusable candidate list. `Focus` shares the range and cone checks from [`Perception.Look`](../src/Mantis.Core/Perception.cs) and only tests the line of sight when a candidate can beat the current visible choice. Distance and stable ID break ties. [Madness](../samples/Madness/Level.cs) already discards hit details in `Sees` and could adopt `TestRay` independently.

The [targeting tests](../tests/Mantis.Tests/BehaviorTests.cs) block the centered pickup and leave two equally good ones in view. Reversing candidate order still selects the same one.

### 2. Projectile contacts up to a blocker

The [projectile subsystem](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/Projectiles/RogueProjectilesSubsystem.cpp#L172-L260) sweeps from the previous position and applies ownership and team rules. [`CastShapeAll`](../src/Mantis.Core/RigidQueries.cs) returns every eligible body along the path. Add a helper that consumes sorted hits through the first blocking layer, keeping team policy in game code.

**First test.** Sweep through a sensor, a wall and a second sensor in one tick. Only the first sensor and wall should register. Specify ties at the wall before optimizing traversal.

### 3. Surface responses for sound and effects

Survival Game [selects particles and sound from the physical surface](https://github.com/tomlooman/EpicSurvivalGame/blob/23159c1c856054278119c6694093930abf9ebdfc/SurvivalGame/Source/SurvivalGame/Private/Items/SImpactEffect.cpp#L24-L61). Let a game map a surface ID to a decal, effect and spatial sound. Use [`ImpactEffects.Record`](../src/Mantis.Rendering/ImpactEffects.cs) to recognize a repeated event and [spatial audio](../src/Mantis.Game/SpatialAudio.cs) for playback.

**First test.** Replay a confirmed impact twice. Expect one sound, a fallback for unknown materials and silent visual reconstruction after seeking.

### 4. Action state and animation

[Granted and blocked tags](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/ActionSystem/RogueAction.cpp#L21-L90) describe gameplay rules separate from [input bindings](../src/Mantis.Game/InputActions.cs). Prototype counted status grants in a game so ending one stun leaves a second active. For [melee windows](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/Animation/RogueAnimNotifyState_Melee.cpp#L23-L66), run the attack test on fixed ticks. Keep a per-swing set of hit IDs, as [`Blade`](../src/Mantis.Core/Blade.cs) does for cuts.

**First test.** Save during a swing, hit stop and restore. Drawing an extra frame must never deal damage.

### 5. Rendering and geometry

[`Solid`](shapes.md) already covers rounded boxes, capsules, cones, sweeps, extrusions and cutouts. [Batched pickups](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/Pickups/RoguePickupItemReplication.cpp#L9-L50) suggest a more useful experiment for repeated shapes. Measure upload bytes for thousands of [instances](../src/Mantis.Rendering/DynamicInstances.cs) where only a few change each tick before adding partial uploads.

For crowded views, try [grouping detail levels](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/Performance/RogueSignificanceManager.cpp#L15-L48) and reuse [`ScreenWeight`](../src/Mantis.Rendering/ScreenWeight.cs) to cap optional effects per view. Verify that changing the cap leaves gameplay digests identical.

### 6. Networking and saves

Compare [one-time projectile impacts](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/Projectiles/RogueProjectileReplication.cpp#L6-L29) and [actor save records](https://github.com/tomlooman/ActionRoguelike/blob/42a9f05f678373fddc86346b1470e3147d14ace9/Source/ActionRoguelike/SaveSystem/RogueSaveGameSubsystem.cpp#L84-L130) with Mantis's [command replay](../src/Mantis.Game/NetworkSession.cs) and [versioned saves](../src/Mantis.Game/SaveStore.cs). Prototype stable game IDs with a generation for reused slots.

**First test.** Reconcile a predicted pickup and reuse its slot. A delayed removal for the old pickup must leave the new one alone. Restore an earlier save and verify that pending events refer only to the restored generation.

## Where CPU time went

The [benchmark](../benchmarks/primitives.cs) measures one operation at a time in a Linux x64 Release build. Each cell shows the median time **before → after**, in microseconds. The first run let Linux choose a core. A second run pinned both builds to the same core after builds and browser tests finished.

| Workload | Default (µs) | Pinned (µs) | What changed |
| --- | ---: | ---: | --- |
| Ray, nearest hit | 7.68 → 6.81 | 7.26 → 8.05 | Control case with the same search and ordering |
| Blocked ray, yes or no | 7.20 → 2.61 | 6.75 → 3.06 | Skip sorting and stop testing after a hit |
| Clear ray, yes or no | 3.53 → 2.73 | 3.17 → 3.55 | Skip sorting, no hit to stop on |
| Blocked sphere sweep, yes or no | 41.36 → 2.65 | 38.68 → 2.78 | Stop testing after a hit |
| Sphere sweep, nearest hit | 38.56 → 30.98 | 40.24 → 37.10 | Keep the best hit and limit subsequent convex sweeps |
| Sphere overlap, yes or no | 4.26 → 2.07 | 3.46 → 2.11 | Skip sorting candidates |
| Cylinder hull mesh | 13.20 → 11.42 | 20.39 → 10.83 | Fill the final arrays directly |
| Advance one tick on a long timeline | 4.84 → 0.017 | 5.82 → 0.017 | Remember the next cue |
| Sample a long track | 4.16 → 0.123 | 5.13 → 0.113 | Skip clips that have all ended |
| Mix silence, 6 buses | 10.04 → 5.66 | 10.92 → 6.03 | Skip unused dry buses |
| Mix one voice, 6 buses | 21.72 → 18.21 | 25.49 → 20.05 | Same |
| Mix one voice, 32 buses | 44.83 → 18.77 | 57.88 → 17.95 | Same |

**The largest query gain requires a boolean answer.** The blocked sphere test used about 93% less time in the pinned run. When a camera needs the nearest point, the saving was about 8%.

Clear and nearest rays were 12% and 11% slower in the pinned run and faster in the first run. To check how much time the calling thread spent running, a separate Linux probe timed just those two cases with `CLOCK_THREAD_CPUTIME_ID`. Median thread time fell from 3.21 to 2.77 µs for a clear ray and changed from 6.49 to 6.58 µs for the nearest hit. It used five alternating pairs on the same core, each with two warmups and 12 batches of 4,096 rays. Neither case showed a consistent elapsed-time improvement on this shared host.

The [mesh builder](../src/Mantis.Rendering/Geometry.cs) cut managed allocations from **43,272 to 8,496 bytes** for a 24-sided cylinder. Other measured loops allocated zero bytes per operation after warmup. For tracks with more than 16 clips the [index](../src/Mantis.Rendering/TimelineTrack.cs) costs one integer per clip. If a clip spans the whole track, later samples may still scan every earlier clip. The [mixer](../src/Mantis.Game/SoundMixer.cs) keeps processing effects on silence so delays and reverb can ring out.

### Reproduce

Run `DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/primitives.cs` from the checkout root. The script warms each workload once and prints the median of seven batches, allocations per call and a checksum. For the baseline, copy the script into `benchmarks/` at `40de48b81` and replace the two `TestRay` calls and one `TestShape` call with the equivalent `CastRay` and `CastShape` calls passing `out _`.

The default column uses three pairs of processes. The pinned column uses five pairs, alternating which build ran first. For that run, build each version with `dotnet build -c Release benchmarks/primitives.cs -o <output>` and run `DOTNET_TieredCompilation=0 taskset --cpu-list 1 dotnet <output>/primitives.dll` on Linux. Use an available logical CPU on your machine. All checksums matched.

The query fixture alternates directions on a 64 × 64 grid of boxes, crossing 64 obstacles or the gap between rows. The timeline has 4,096 ordered cues and the track has 4,096 two-tick clips. Audio blocks contain 512 stereo frames at 48 kHz. These cases favor early exits, long sequences and sparse mixes. Measure the calling game before projecting a frame-time gain.
