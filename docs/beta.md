# Mantis developer beta

[Roadmap](https://github.com/users/TorstenDittmann/projects/2) · [Handoff](progress.md) · [Project guide](projects.md) · [MCP guide](agents.md)

**0.4.0-beta.14 developer kit.** Build a C# game outside the engine checkout, debug it on a CPU and export a playable browser review. Start with the [kit guide](beta-start.md) or [build the kit](maintainers.md#developer-beta). Linux x64 with .NET 11 is the primary target. Read the [platform limits](beta-compatibility.md) before testing other systems.

## Upgrading from beta.13

Rebuild the game and run `mantis prepare` again for projects with `Art/prepare.json`. See the [upgrade notes](beta-compatibility.md#from-beta13) for streamed terrain and loading on the desktop.

## Upgrading from beta.12

Rebuild the game and run `mantis prepare` again for projects with `Art/prepare.json`. The renderer rejects surface and resolve shaders prepared with beta.12. See the [upgrade notes](beta-compatibility.md#from-beta12) for web exports and multiplayer recordings.

## Upgrading from beta.7

Add the fourth parameter `float blend` to `Game.Draw` overrides and remove any `Interpolates` override. See the [migration steps](beta-compatibility.md#from-beta7).

## Acceptance checklist

The results below are for the [beta.1 trial](beta-record.md). See the [beta.2 release record](beta-2-record.md) for the first complete publication cycle. Check the matching release for the beta.14 download and SHA-256.

- [x] **BETA-01 · Install and identify the SDK.** The [kit builder](../tools/beta_kit.cs) bundles the tool, checksum inventory, MIT license, notices and MCP setup. The [installation regression](../tests/sdk-smoke.cs) uses an empty tool cache. The CLI and MCP handshake both returned 0.4.0-beta.1. Two clean builds differed only in ZIP dates and matched after normalization.
- [x] **BETA-02 · Diagnose setup without running game code.** [Doctor](projects.md#check-setup) inspects host files, .NET selection and project presence. [Tests](../tests/sdk-smoke.cs) cover a healthy CPU-only machine, a missing SDK on PATH, an absent project and a stale MANTIS_ROOT through CLI and MCP. Reports omit paths.
- [x] **BETA-03 · Automated first session.** The [installed MCP exercise](../tests/agent-iteration-smoke.cs) verifies both runs and the compiler failure below, loads tick 15 in Chromium and switches to live play offline. It saves session.json, tick-15.png and a playable review under the chosen output directory. Timings on shared machines are informational. See the [iteration benchmark](iteration.md).
- [x] **BETA-03 · Independent trial.** A fresh coding agent followed only the kit and its generated game instructions. It verified both runs, explained the changed rescue and finished the browser game after taking control. The [test record](beta-record.md) identifies the exact ZIP, timings, platform and limitations. Repeat this trial for a new kit.
- [x] **BETA-04 · Upgrade and recover.** The [upgrade regression](../tests/sdk-upgrade.cs) recovered an interrupted dev.20 upgrade, repaired damaged generated files, then restored the game from backup with the prior tool. All 211 states matched on each comparison. The [compatibility guide](beta-compatibility.md) covers project files, MCP, assets, recordings, saves and rollback.
- [x] **BETA-05 · Make feedback reproducible.** Use the [worked example](beta-feedback.md) and [issue form](../.github/ISSUE_TEMPLATE/beta-bug.yml). Review diagnostics and any attachments before sharing. Traces may contain game and player data.

Use the [release rehearsal](releases.md#rehearse-without-publishing) for testing. Push a matching tag only when publication is approved. Hold distribution for any unresolved data loss, broken installation, replay corruption or blocker on the advertised path. Preserve the source revision and checksum with each report.

## First session

1. From outside the engine repo, [install the package](beta-start.md) and create Tidepool. Start `mantis mcp --project /absolute/path/to/Tidepool` once. Edit source with the agent's workspace tools. MCP handles builds and game inspection.
2. Call `doctor` and `check`, then `run` with `{"seed":17,"verify":true,"expectComplete":true}`. Save the run ID. The game finishes at tick 210. Inspect `duck-1` at tick 15 and confirm `rescued` is false.
3. In the disposable game, temporarily replace `RescueRange = 1` with `RescueRange = MissingRescueRange`. Run again. Expect CS0103 with a file and line, and verify the original inspection still works.
4. Set `RescueRange = 2`. Repeat the run with the same seed. Compare both IDs. The first difference should be `goal.rescued` changing from 0 to 1 at tick 15. Inspect `duck-1` again.
5. Call `export_web`, then `review` with both run IDs, the exported webId, tick 15 and view 2d. Serve the review directory over HTTP. Open the pinned link, play the updated build and check that the player matches the trace before taking control. On the CPU-only machine the exercise ends at export. Review the site on a separate device if needed.

## After the beta

Track physical GPU references, controller and audio qualification, stable-runner budgets and the tagged candidate audit under [stable release qualification](releases.md#release-criteria). Keep advanced rendering work on the [3D roadmap](high-end-3d.md#high-end-3d-rendering). No Man’s Village migration waits for production readiness.
