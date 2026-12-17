# What remains before a village port

Mantis can run and inspect a deterministic C# game without a graphics device. The project hosts play the same game on SDL and WebGL. [The Crossing](../samples/Crossing) exercises continuous motion, a wall breach, animated meshes and a moving camera. Its street is built once and its route is scripted. A playable raid needs more.

## 1. Replay real player commands

The first milestone is a **headless movement comparison**. [Simulation](../src/Mantis.Core/Simulation.cs) accepts generic inputs. The [project API](../src/Mantis.Game/Game.cs), both input hosts and the recorded trace currently represent only one of six actions per tick. A player needs to move, aim, lean, crouch and interact simultaneously.

- Add a versioned per-tick command with held buttons, pressed edges, analog movement and look deltas. Round-trip it through headless runs, MCP, desktop, the browser and trace takeover. Keep existing simple projects and traces working.
- In a separate game-side adapter, load a real `.nmvw` map and drive the [existing C# simulation](https://github.com/TorstenDittmann/no-mans-village/blob/main/godot/sim/Session.cs) with its own movement, collision and prediction rules.
- Run the [movement fixture](https://github.com/TorstenDittmann/no-mans-village/blob/main/godot/tests/MovementTests.cs) through both paths. Compare every sampled position against the fixture tolerance. On failure, return the first divergent tick, command and state fields.
- Add checkpoints and streamed trace segments. [Project traces](../src/Mantis.Game/TraceData.cs) currently stop at 36,000 ticks, or ten minutes. [Seeking](../src/Mantis.Game/GameSession.cs) currently starts over from tick zero.

Keep the game-specific reader, rules and source assets in their own repository. Use a small public fixture to exercise the engine contract in CI.

## 2. Load a block of Saint-Roch

Use the same cameras as the [Godot benchmark](https://github.com/TorstenDittmann/no-mans-village/blob/main/godot/README.md). Compare a street, a doorway, a distant view and a wall opening. Check both collision and line of sight before and after the change.

| Available now | What a full map needs |
| --- | --- |
| Static spatial batches, instancing and separate light and camera culling | Streaming regions, bounded GPU residency, distance-based detail and visibility through buildings |
| A [chunk edit experiment](../samples/Mantis.Breach) and a scripted destructible wall | An editable world API that updates affected geometry, collision and queries together |
| Swept boxes against static scenery, sliding, impulses and sleeping debris | Indexed spatial queries, ray casts, richer character contacts and moving-body interactions where games need them |
| Static GLB, OBJ and single-model VOX, one prepared texture atlas | Repeatable material and texture preparation, streamed assets, skeletons, skinning, imported clips and animation blending |
| Shared lighting shaders, shadows and native captures | Quality settings, profiling of expensive passes and tested frame budgets on real hardware |

Measure simulation time separately from CPU submission, GPU work and download time. Compare Saint-Roch and the Dam on the same hardware, at the same view and quality. Record median, p95, worst breach frame, peak memory, uploaded bytes and loading time. Software rasterizers are useful for visual tests. They cannot establish hardware performance.

## 3. Complete one offline raid

Wire up mouse look, pointer capture, simultaneous movement, rebinding, gamepad input, first-person camera, HUD, text, menu navigation and spatial sound. Add versioned saves and test restarting with a persisted profile. Prove one complete raid from loading through extraction and reloading. Exercise an interrupted run, a failed raid and an agent-driven replay.

The game owns AI, inventory, weapons and extraction rules. The engine owns input, timing, presentation, storage hooks and inspection. Let other games use these capabilities independently.

## 4. Validate networking and releases

Run a new desktop client against the existing local Godot server first. Check commands, snapshots, reconciliation, loss, squad play and rejoining. Browser multiplayer would require a browser-compatible transport or a gateway to the current ENet server. Web review can stay local and offline throughout the port.

Before a stable release, test native hardware on Linux, Windows and macOS, including Metal. Establish package versions, asset and trace compatibility, cold and warm build times, and benchmark budgets. Keep the agent workflow fast with cached builds, incremental asset preparation and quick replay seeks.
