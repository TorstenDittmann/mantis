# Engine systems and benchmarks

The [Unreal Engine review](unreal-engine-review.md) motivated 19 changes in Mantis. The examples and benchmarks use original Mantis code and synthetic scenes. Existing games get the navigation and renderer changes automatically. Most other features have an explicit opt-in because a game decides when it can defer work, reuse a result or drop a sound.

## Simulation

| # | Primitive | How to use it |
| --- | --- | --- |
| 1 | [InteractionSlots](../src/Mantis.Core/InteractionSlots.cs) | Call `Request` during the tick, then `Resolve` once into a reusable list. Higher priority wins, followed by lower owner ID. Grants come back in slot order. Hold the complete `SlotClaim` to release it. A new occupant gets a new generation, even when the same agent returns. |
| 2 | [StatusEffects](../src/Mantis.Core/StatusEffects.cs) | Keep a collection per character. Each `Grant` returns a separate handle. Call `Expire(tick)` at a chosen point and consume `Changes` before `ClearChanges()`. Only transitions between zero and a positive count emit changes. |
| 3 | [SightBudget](../src/Mantis.Core/PerceptionSchedule.cs) | Submit a fixed roster and take a span of guard IDs each tick. Spend one ray per ID. Save and restore the cursor with the same roster and budget. Rebuild the budget on roster changes. With 200 guards and 20 rays, a newly visible target may wait nine more ticks. |
| 4 | [Navigation edits](../src/Mantis.Core/NavMeshChanges.cs) | Above 32 dirty tiles, the mesh now records tight bounds in up to 16 spatial bins. This reduces needless path invalidation between distant edits. Agents in a touched bin can still replan, as can agents that missed the bounded history. |
| 5 | [Solid.SpiralStairs](../src/Mantis.Rendering/SolidStairs.cs) | Pass tread count, inner radius, radial width, rise per tread and total signed degrees. A partial turn makes a curved stair. Each step spans at most 90 degrees and gets a matching convex hull. Check the space under the next turn against character height. |
| 6 | [ProjectileStep.Sweep](../src/Mantis.Core/ProjectileStep.cs) | Sweep one fixed-orientation shape for a tick. Reflect by default or supply a velocity response for each hit. Stop on zero velocity, repeated zero progress or the impact cap. The result reports unused seconds. |
| 7 | [InputContext](../src/Mantis.Game/InputContext.cs) | Process the menu first. Pass consumed action indices to `Filter` using a separate output frame per layer. The previous hold and its release stay hidden. A fresh press after release reaches the next layer even within the same tick. Use the filtered frame for commands and payloads. Reset after replacing the action map. |
| 8 | [Perception.SendNoise](../src/Mantis.Core/PerceptionSchedule.cs) | Call `Listen` at emission and queue its result with a unique delivery ID per listener. Arrival uses distance divided by speed, rounded up to whole 60 Hz ticks. Doors moving during flight do not change that observation. |
| 9 | [Emitter limits](../src/Mantis.Game/SpatialAudio.cs) | Give related one-shots the same `Emitter` and a positive `EmitterLimit`. A full emitter rejects another sound before mixing or global voice selection. `EmitterDrops` is included in `Dropped`. Loops and gameplay noise events are independent. |
| 10 | [CachedCondition](../src/Mantis.Core/BehaviorTree.cs) | Assign each pure condition a nonzero mask of facts. Pass the union of changed bits to `Tick(context, tick, changedFacts)`, including changes on inactive branches. The two-argument overload rechecks every fact. Actions and ordinary conditions stay live. Reset and restore invalidate the cache. |
| 11 | [TickQueue<T>](../src/Mantis.Core/TickQueue.cs) | Schedule a unique ID, absolute tick, payload and optional repeat period. Drain with `TryTake` in deadline and ID order until empty or early. It delivers each missed period. Cancellation searches the heap. Keep payloads immutable when saving snapshots. |
| 12 | [TickCommands<T>](../src/Mantis.Core/TickCommands.cs) | Enqueue during simulation, then consume `Drain()` in phase, entity, generation, issuer and emission order. Check the generation against the game store. Observer writes wait until the next drain. The span lasts until the next drain or reset. |

For a replayable game, save the claims, status state, scheduled deliveries, sight cursor and input masks along with the game. A good point for a checkpoint is after the command batch has been consumed. Include any pending game-owned commands if carrying work across ticks.

## Streaming, presentation and rewind

| # | Primitive | How to use it |
| --- | --- | --- |
| 13 | [VoxelStream.RequestWindowsAsync](../src/Mantis.Core/VoxelStream.cs) | Stage the union of player windows and an optional horizontal preload margin. Both sets together must fit the capacity. Commit with `TryApply` on the owner thread at an explicit tick. Warm chunks stay invisible until promoted. Local edits take precedence. |
| 14 | [Assets.AcquireGroup](../src/Mantis.Game/Assets.Groups.cs) | Each consumer holds an `AssetLease` until it no longer needs the group. Await its `Task` or poll progress. Cancelling a lease withdraws only that consumer. Manual `LoadGroup` pins the group until `Unload` and its `Cancel` still stops the shared load. Use leases consistently for independently cancellable owners. |
| 15 | [RootMotion.Approach](../src/Mantis.Rendering/RootMotion.cs) | For a travelling clip, pass the normalized interval within one cycle, remaining target displacement in local XZ and a correction limit in metres per step. Subtract the hand offset for a ledge. Recompute from the actual position after `motor.Follow` handles obstacles. A blocked or capped step can miss the target. |
| 16 | [VisualPose](../src/Mantis.Rendering/VisualPose.cs) | Update the animator at full rate for root travel, hit detection and gameplay. `Sample(tick, 4, agentId % 4)` staggers visual work. Call `Apply` only when it returns true. First samples and state changes update immediately. Optional seconds per bone decay the last visible pose's offset. Reset after seeking. |
| 17 | [DynamicInstances](../src/Mantis.Rendering/DynamicInstances.cs) | Edit through the indexer. Each consumer can call `ChangesSince` with its own saved revision. The [renderer](../src/Mantis.Graphics/Uploads.cs) merges adjacent edits. For 64–255 instances it tracks up to 64 edits and copies up to four runs. At 256 or more it tracks the last 512 edits exactly and uses one revision per 64 instances for older readers. It bridges the smallest gaps to stay within 128 copies. The renderer uploads the whole buffer when at least half would be copied, when the previous pose is missing or for untracked changes. Check `InstanceUploadCopies` and `InstanceUploadBytes` for traffic. |
| 18 | [UiScreen.CacheMeasurements](../src/Mantis.Rendering/Ui/UiScreen.cs) | Opt in on a retained tree. Built-in layout setters invalidate affected ancestors. Custom widgets call `InvalidateMeasure()` after a size-affecting change. Resize and theme changes remeasure as needed. Arrangement, scrolling, hit testing and painting still run. |
| 19 | [IDeltaRewindGame](../src/Mantis.Game/TimeControl.cs) | Each live rewind delta refers directly to one full snapshot. `FullEvery` defaults to eight checkpoints. One disables deltas. Return null for a full snapshot. Encode removals and generations. [CheckpointDelta](../src/Mantis.Game/CheckpointDelta.cs) can replace changed 32-byte blocks of a fixed-size table. A missing base forces a full capture. Regular recording seeks and network formats are unchanged. |

See the [gameplay tests](../tests/Mantis.Tests/EngineSystemsTests.cs), [animation tests](../tests/Mantis.Tests/AnimatorTests.cs), [widget tests](../tests/Mantis.Tests/UiTests.cs), [lease tests](../tests/Mantis.Tests/AssetPackTests.cs) and [rewind fixture](../tests/rewind-fixture.cs) for complete calls.

## Follow-up measurements

This pass compares [84be76c10](https://github.com/TorstenDittmann/mantis/commit/84be76c10) with the changes to input, command batching and particle uploads. The CPU tests used the same Release benchmark executables on both revisions, with tiered compilation off and one pinned CPU on the Linux machine described below. Each number is the median of five process medians, alternating which revision ran first. All benchmark checksums matched.

| Workload | Before | After | Reduction |
| --- | ---: | ---: | ---: |
| Filter 64 actions with 32 triggers, consuming four | 0.404 µs | 0.185 µs | 54.2% |
| Enqueue and drain 500 shuffled commands | 87.824 µs | 37.221 µs | 57.6% |
| Enqueue and drain 500 ordered commands | 19.872 µs | 4.962 µs | 75.0% |
| Desktop particle review, nine samples over 12 seconds | 1,884,760 B | 1,512,440 B | 19.8% |

The filter copies one frame and adjusts only blocked or consumed actions. The [input benchmark](../benchmarks/engine-queries.cs) also measures individual button changes. Medians rose from 385.2 to 389.6 ns for eight actions and 359.0 to 372.0 ns for 64. Picket's complete sample and command went from 1.423 to 1.321 µs. The ranges overlap for these three measurements, so small differences may be noise.

Ordered commands swap buffers on drain. Shuffled commands sort indices and copy each payload once. The command tests check all keys, stable ties and writes during consumption against the expected sequence.

The [particle test](../tests/particles-smoke.cs) sums `UploadedBytes` at quarter detail. Full detail took 3,659,640 bytes in both runs. To reproduce the baseline total, use the same test script on both revisions so the earlier build also prints exact byte counts. The [geometry test](../tests/geometry-smoke.cs) independently checks actual browser copies and pixels. Two edits across the ends of a 75-slot pool copied 160 of 6,000 bytes. Five separate runs copied all 6,000 bytes to limit command overhead. See the [verification record](progress/2026-12-27-engine-systems-follow-up.md) for coverage.

## Measurements

These numbers record the original implementation of the 19 systems. See the [follow-up](#follow-up-measurements) for updated costs for input and command batches.

Linux x86-64, Intel Xeon Platinum 8573C cloud VM, .NET SDK 11.0.101, Release, tiered compilation off. Each process warmed one batch and took seven samples. CPU times are medians of three process medians on one pinned CPU, in microseconds per workload. Rendering tests used software Vulkan and Chromium WebGPU. The GPU measurements count transfer bytes. Actual frame rate and hardware GPU time depend on the game and device.

### Comparable workloads

| # | Workload | Reference | New path | What changed |
| --- | --- | ---: | ---: | --- |
| 4 | Two distant edits, 20 stationary agents per tick | 806.51 µs | 684.54 µs | 15.1% less time including tile rebuilds. 800 replans fell to zero in 40 ticks. All 800 route lengths per run matched independent fresh searches. |
| 10 | Behavior tree tick, one visibility condition changing every 20 ticks | 0.117 µs | 0.061 µs | 400,000 condition evaluations fell to 20,000 with matching status and transition checksums. The game must report changed facts. |
| 11 | 10,000 periodic timers, 20 due per tick | 23.386 µs | 3.465 µs | 6.75× faster than advancing each `TickTimer`. Matching event checksums. Setup and cancellations are outside the timed loop. |
| 13 | Two cold 7×7 windows, centers two chunks apart | 137.720 µs | 68.432 µs | Two independent worlds and streams read 98 chunks. A single union read 63. Includes creation and commit with an in-memory source. |
| 17 | 100 scattered edits to 10,000 transforms | 800,000 B | 8,000 B | 99% less instance traffic than a full upload. A second view transferred zero additional bytes. Checked the host counter against browser GPU copies. |
| 18 | Static 20×20 inventory, one input update | 112.356 µs | 87.871 µs | 21.8% less CPU time. After warmup, measured cells fell from 800 to zero. Arrangement and hit testing remain enabled. |
| 19 | 600 ticks, 16 KiB table, one slot changing or clearing each tick | 9,849,188 B | 1,261,088 B | 87.2% less retained by `GameSession.RewindBytes`, including inputs. Same 600 reverse states with a checkpoint every tick and a full snapshot every eighth checkpoint. |

Navigation used the same file-app assembly with the Mantis.Core binary from immediately before this implementation and the new one. Per-process times were 806.51, 792.30 and 944.88 µs before, then 688.10, 645.67 and 684.54 µs after, alternating which build ran first. Other CPU comparisons select the reference and new paths in the same build.

**Rewind costs.** With full snapshots, forward ticks took 6.80 µs versus 1.90 µs with deltas. The first encoder checked every block and took 4.82 µs per tick in an earlier run. Skipping common spans made the sparse case cheaper. The median of the per-process median peak reverse steps fell from 109.46 to 83.90 µs. Worst observed steps across all runs were 3,055.36 and 241.54 µs respectively. Individual peaks varied widely and include runtime pauses. Dense data can require a full capture after the comparison, so measure your own checkpoint format.

### Work budgets and visible tradeoffs

| # | Workload | Unrestricted | With the option | Effect |
| --- | --- | ---: | ---: | --- |
| 3 | 200 guards, one target each | 15.275 µs | 1.421 µs | Twenty guards per tick, all served in ten ticks. Sight information can age. |
| 9 | Dialogue followed by 100 equal-priority impacts, three voice slots | 13.196 µs | 3.170 µs | Two impact voices per emitter. 101 starts fell to three and the dialogue survived. This measures voice selection with callbacks. |
| 16 | Update 100 animators with 32 bones and sample visual poses | 145.064 µs | 43.333 µs | Staggering every fourth tick reduced evaluations from 96,000 to 24,075 including initial samples. Matching root travel. Skin deformation and GPU draws excluded. |

A separate transition test switched a moving bone to rest. Over ten ticks, the largest local translation step fell from 50.0 to 12.04 mm with 100 ms of decay. This measures one abrupt transition. Distant characters still show fewer distinct poses when throttled.

### Cost of new capabilities

These operations have no directly equivalent previous API. Each number is the cost of a complete call or batch.

| # | Operation | Median |
| --- | --- | ---: |
| 1 | Arbitrate 200 requests and release 50 claims | 3.993 µs |
| 2 | Grant and expire 100 effects on ten statuses | 15.507 µs |
| 5 | Generate a two-turn stair mesh and 32 convex hulls | 520.416 µs |
| 6 | Sweep a sphere through two rebounds and the remaining travel | 1.862 µs |
| 7 | Filter a 64-action frame with 32 triggers, consuming four actions | 0.419 µs |
| 8 | Schedule and drain 100 deliveries with a previously computed hearing result | 9.209 µs |
| 12 | Enqueue and drain 500 commands | 83.618 µs shuffled, 19.099 µs already ordered |
| 14 | Acquire, inspect and dispose a lease while another owner holds the group | 0.157 µs |
| 15 | Steer one root motion interval, before collision | 0.168 µs |

The lease workload confirmed a single shared load task, no premature unload when an owner left and no group left after the last release. Cold asset decoding is outside the lease timing.

### Reproduce

Run from the repository root. On Linux, prefix the benchmark commands with `taskset --cpu-list 1` to use the same affinity if that CPU is available. Run each three times for the original measurements or five times per revision for the follow-up on an otherwise idle host. For navigation, use the [same workload](../benchmarks/navigation-edits.cs) on both revisions. CPU timings vary between machines.

```sh
export DOTNET_TieredCompilation=0
dotnet run -c Release benchmarks/engine-systems.cs
dotnet run -c Release benchmarks/engine-queries.cs
dotnet run -c Release benchmarks/navigation-edits.cs
unset DOTNET_TieredCompilation
dotnet run -c Release tests/emitter-cap-smoke.cs
dotnet run -c Release tests/geometry-smoke.cs
dotnet run -c Release tests/particles-smoke.cs
dotnet run -c Release tests/shadow-pool-smoke.cs
dotnet run -c Release tests/temporal-smoke.cs
dotnet run -c Release tests/fonts-smoke.cs
```

See [verification and limits](progress/2026-12-26-engine-systems.md) for browser export coverage and the full test run.
