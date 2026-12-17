# Engine roadmap

Mantis is in development. **A production-ready engine comes before any No Man’s Village migration.** Use original Mantis games, generated data and redistributable fixtures for all of the work below. Keep migration adapters, game-specific file formats, maps and server integration out of the readiness checks.

Mantis should let a developer or coding agent author a C# game, run and debug it on a CPU, and share a playable build without installing an editor. A release needs evidence across all six areas. Passing a demo or a single CI job covers only the cases that it exercises.

## 1. Build and debug without a display

**Working today.** The [project workflow](projects.md) creates independent games. [CLI and MCP](agents.md) clients can rebuild, check assets, compare traces, inspect fields, take over a replay and capture frames. [Player commands](commands.md) record simultaneous axes and button edges. Segmented recordings cover an hour at 60 Hz. Games can opt into [checkpoints](checkpoints.md).

**Release checks still needed**

- Test a long editing session with build failures, cancelled work, stale assets and concurrent agent requests. Errors should identify the affected file or tick and leave the last good artifacts available.
- Measure cold and warm build, asset preparation and seek times on representative games. Track changes in CI. Give agents a fast way to re-run only the affected checks after edits.
- Keep old input and trace fixtures. Test version upgrades and document compatibility for project files, CLI, MCP, saves and exported review links.

## 2. Complete playable 2D and 3D games

**Working today.** [Starfall](../samples/Starfall) exercises 2D play and alternate cameras. [Outpost](../samples/Outpost) exercises continuous first-person movement, simultaneous input, collision, editable terrain, pickups, a jump and extraction. SDL and WebGL share game code, [audio](audio.md) and [profile storage](saves.md) contracts.

**Release checks still needed**

- Test changing control bindings, input device loss, pause, resizing, display scale, menus, text entry and restart across all hosts. Include keyboard-only and controller-only navigation.
- Prove a complete game loop including win, defeat, interruption, resume and a profile upgrade in a shipped example. Verify that replay and capture never change a real profile.
- Test physical controllers, sound devices, supported resolutions and browser input restrictions.

## 3. Scale evolving worlds and physics

**Working today.** The engine has swept box movement, sliding, sleeping debris, indexed [voxel queries and chunk streaming](voxels.md), local mesh updates, instancing and separate shadow and camera culling.

**Release checks still needed**

- Drive a generated district through a long traversal with dense indoor and distant views. Revisit edited chunks after eviction. Check visibility, collision, persistence and memory limits through repeated edits, cancellation and loading failures.
- Exercise moving platforms, slopes, steps, dynamic contacts and high-speed impacts in focused fixtures. Specify collision tolerances and verify repeat runs on each supported runtime.
- Provide distance-based detail and visibility management. Measure peak CPU and GPU residency, uploads and frame stalls when moving between regions.

## 4. Prepare and animate assets

**Working today.** The [asset loader](assets.md) imports static GLB, OBJ, VOX and PNG. [The Crossing](../samples/Crossing) demonstrates lighting, shadows, a moving camera, original animation and licensed third-party scenery.

**Release checks still needed**

- Add repeatable texture and material preparation with caching, source diagnostics and dependency tracking. Test malformed files, explicit size limits, license metadata and missing dependencies.
- Support skinned models, skeletons, animation clips and blending. Check known poses and bounds on the CPU and compare native and browser images.
- Expose graphics quality settings and timings by pass. Capture fixed scenes on real devices and compare them with reviewed reference images.

## 5. Verify multiplayer independently

Start with a small Mantis-only simulation and a standalone headless authority. Exercise two clients, command ordering, prediction, reconciliation, loss, latency, disconnect and rejoin. Check that replayed inputs converge to the authoritative state. Bound queues and validate data from peers. Document transport, authentication and protocol version requirements before exposing any service. Keep local play and static browser review independent of a server.

## 6. Qualify a release

**Working today.** The [development package](projects.md#install-a-packaged-build) bundles the project SDK. The installation test creates and edits a game outside the source checkout. Linux also tests both export targets from the installed tool.

**Release checks still needed**

- Run the [test matrix](testing.md) from clean checkouts. Build and package on Linux, Windows and macOS. Check browser exports under a subpath. Repeat package installation and upgrade tests on supported hardware without the engine repository.
- Publish minimum hardware and supported browser versions. Run native Vulkan and Metal on physical hardware. Record frame time median, p95 and worst frame, peak memory, uploaded bytes, startup and download size at fixed quality. Set and enforce budgets against measured baselines. Software rendering checks correctness only.
- Version packages, record third-party licenses and checksums, test installation and upgrades, and publish a release candidate with known limitations. Reproduce it from a tag. Resolve release-blocking failures before declaring a stable version.

## After readiness

Evaluate migration as a separate project once the release checks pass. No external game is required to build, test or release Mantis.
