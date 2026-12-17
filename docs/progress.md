# Progress and handoff

[Roadmap and checklists](roadmap.md) · [Contributor instructions](../AGENTS.md) · [Test selection](maintainers.md#select-tests-by-change)

The checklists track current status. This log preserves what was verified at each milestone. Add new entries at the top and keep earlier results tied to the revision or fixture tested.

## Current handoff

**Next suggested task — ART-07.** Record render quality settings, CPU submission time and available GPU timings on the same scene in SDL and WebGL. Keep unavailable metrics explicit. See the [graphics checklist](roadmap/04-assets.md). Independent work can continue on [indoor visibility](roadmap/03-worlds.md) and [transport security](roadmap/05-networking.md).

**Release status.** Development builds only. Hardware qualification, compatibility and candidate release evidence remain open. Keep all validation in Mantis. No external game migration is in progress.

## High-end 3D roadmap

The [high-end 3D plan](roadmap.md#high-end-3d) adds 75 open checks across five tracks. Release criteria remain in checklists 01–06. Start the graphics work with the [courtyard doorway](roadmap/11-showcases.md#the-courtyard) and capture one material under two sun directions for `GFX-02`. All quality targets await hardware measurements. The roadmap totals and local links passed `python3 tools/roadmap.py --check`.

## Development SDK 0.4.0-dev.4

The local Release build and all 286 tests passed. The new controller regressions used virtual devices. Qualification on physical hardware remains open.

- **DEV-09 and DEV-10.** [Historical fixtures](compatibility.md) cover the original gate, both project input formats, segment archives, MCP negotiation and unsupported-version diagnostics. `python3 tests/compatibility-smoke.py` rebuilt old game sources unchanged. The [edit-loop benchmark](iteration.md) validates each timed result. A dedicated repeatable performance baseline remains open.
- **PLAY-07 and PLAY-09.** [Remapping](bindings.md) covers conflicting assignments, persistent changes and resets. Native and browser command tests replayed the same original trace. `python3 tests/game-loop-smoke.py` verified Starfall victory at 1290, defeat at 1834 and resumed victory at 1350, plus a cold profile upgrade without modifying live saves.
- **WORLD-06 and WORLD-07.** The [district traversal](../tests/Mantis.Tests/VoxelEditTests.cs) restored boundary edits and reproduced the same hash with reversed load order. [Contact tests](physics.md#verify-a-change) cover stairs, moving boxes, elevator reversals, ramp boundaries and headroom. The Chromium export matched the CPU recording on all 61 snapshots.
- **NET-05.** `python3 tests/relay-smoke.py` restarted one client, rejected an old command and matched the final hash in both clients, the authority, a C# replay and an independent Python implementation. [Relay](../samples/Relay) remains local to the machine.
- **NET-07.** The [50-minute stress test](../tests/Mantis.Tests/NetworkSoakTests.cs) survived 17 rejoins and over a million rejected commands. Both queues drained and replay matched the authority. `python3 tests/project-web-smoke.py` loaded the static export, switched Chromium offline and finished a recorded rescue under live control without a multiplayer server.
- **REL-05.** `python3 tests/sdk-upgrade.py artifacts/packages` upgraded a Linux game from 0.4.0-dev.1. A forced first-build interruption preserved the prior SDK hint. The next run refused a stale host, repaired a damaged generated file, and matched all 211 frames. The [upgrade guide](upgrades.md) covers replay comparison and recovery.

## Project coordination in 0.4.0-dev.3

[e12aeb1](https://github.com/TorstenDittmann/mantis/commit/e12aeb163ca4106daeab462c42e41e2e1a4af220) · [Headless and packaging](https://github.com/TorstenDittmann/mantis/actions/runs/50098871294) · [Rendering](https://github.com/TorstenDittmann/mantis/actions/runs/50098871210) · All five jobs passed.

**DEV-08.** Project MCP sessions accept [cancellation notifications](agents.md#cancel-a-project-build). Builds for the same game now share a lock. Each run has its own staging directory. On Linux, `python3 tests/agent-cancel-smoke.py` cancelled a real compile, checked the process group for surviving workers and verified that the previous recording stayed intact. Two agents then completed 211-frame traces for seeds 31 and 47 with no mixed frames or partial files. All 254 Release tests passed locally. The child-process probe uses Linux `/proc`. Native hosts already running may finish after cancellation.

## Development SDK 0.4.0-dev.2

[009e4e5](https://github.com/TorstenDittmann/mantis/commit/009e4e5cd0f665e0b524b2f996c7d1eee1647916) · [Headless and packaging](https://github.com/TorstenDittmann/mantis/actions/runs/50097398861) · [Rendering](https://github.com/TorstenDittmann/mantis/actions/runs/50097398765) · All five jobs passed.

- **DEV-07.** `python3 tests/agent-iteration-smoke.py` kept a single MCP connection open. A deliberately missing symbol reported CS0103 with the correct file, line and column. Inspection still returned the previous result while the game was broken. After repair the first change was a rescue at tick 15. The original trace stayed byte-identical.
- **ART-06.** The [Pelagic film](https://quick-cat-48e8.yeet.page/) ([source](../samples/Pelagic)) completed a 1,440-tick loop with six wingbeats. `python3 tests/pelagic-smoke.py` compared the same three poses under Mesa Lavapipe and Chromium SwiftShader. The maximum per-channel RMS differences after 4×4 tile averaging were 2.41, 2.38 and 2.15 out of 255 at ticks 0, 60 and 120. Rewind and a fresh native capture passed. These measurements describe image agreement on software renderers.
- **ART-02 through ART-05.** [Asset preparation](preparation.md) validates and packs source files. [Skinning](animation.md) adds clips, blending, rig-space bounds and reusable vertex buffers. The imported manta has 7,978 vertices, 12,878 triangles and two four-second clips. Body motion and camera poses use the same simulation clock.
- **NET-01 through NET-04.** [Network tests](../tests/Mantis.Tests/NetworkSessionTests.cs) cover a simulated two-player session with packet loss and reconnect plus an actual loopback exchange. A full deployed transport and separate-process recovery remain open.
- **Verification.** All 250 tests passed with `dotnet test -c Release --no-build` after a [Release build](testing.md#correctness). Use `python3 tests/geometry-smoke.py` for real buffer lifecycle and `python3 tests/pelagic-smoke.py` for cross-host pose checks. See the [graphics prerequisites](../tests/native-ci.md).

## Standalone development package

[dc6743c](https://github.com/TorstenDittmann/mantis/commit/dc6743cb51a855c8c7fc37b94e253d6f18d100b2) · REL-01 through REL-04

The development tool bundled the SDK, host templates and required runtime sources. A clean installation created and edited a new project, rebuilt its generated SDK and exported desktop and browser builds. All 218 tests and five CI jobs passed at this revision. [Headless results](https://github.com/TorstenDittmann/mantis/actions/runs/50092144027) · [Rendering results](https://github.com/TorstenDittmann/mantis/actions/runs/50092143909)

## Continuous input, streamed geometry and Outpost

[8596202](https://github.com/TorstenDittmann/mantis/commit/859620213398be63891d42d9552bb26033e3a5a0) · DEV-03 through DEV-06, PLAY-02 through PLAY-06, WORLD-02 through WORLD-05

[Outpost](../samples/Outpost) exercises movement, interaction, editable ice, a jump and extraction. A CPU-only recording verified an hour of commands, including a quiet object's last change at tick 240 when inspected at tick 215,999. The first graphics CI run failed to build a temporary probe. The following revision pinned SDK selection and reran both backends successfully.

## Handoff format

Use a short entry containing the affected checklist IDs, the change and why it matters, a reproducible verification command and its result, any remaining failures and the next action. Link a commit or CI run when available. For hardware claims, link the [candidate record](roadmap/06-release.md#candidate-record). Never mark a missing external result as passed.
