# Maintainer guide

Use this guide when changing the engine. For game authors, start with [projects](projects.md). For MCP client setup, use [agents](agents.md). For the current plan, read the [roadmap](https://github.com/users/TorstenDittmann/projects/2) and [handoff](progress.md).

## Find the owning code

Each area of the engine has a short file in [areas/](areas). It names the code to read first and the checks to run after a change. List them with `ls docs/areas`, or find the area of a source file or test by its name:

```sh
grep -rl NavMesh docs/areas
```

A new feature adds a file there, and a changed one edits its own. Start with a `# Title` line, then the lines **Covers**, **Read first** and **Checks** as far as they apply. Do not collect areas in a list here, because parallel branches conflict in it.

## Reproduce a tick before editing

From the root in a POSIX shell with .NET 11, run this after the [initial build](../AGENTS.md#first-run). All commands in this walkthrough are CPU-only. For PowerShell, set `$cli = "src/Mantis.Cli/bin/Release/net11.0/mantis.dll"` and `$work = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()))).FullName`.

```sh
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
work=$(mktemp -d)
dotnet "$cli" run --project samples/Outpost --verify --expect-complete --save "$work/before.json"
dotnet "$cli" inspect "$work/before.json" door --tick 69
dotnet "$cli" step --from "$work/before.json" --tick 188 --by 37
```

Expect `fields.open=true` and `input.pressed=["interact"]` at tick 69. The step returns `collected` at 189 and `jumped` at 225 with `state.player.grounded=false`. Keep the same project, seed, inputs and tick range after your edit. Rebuild the CLI when changing engine code. If editing the default replay itself, supply the same standalone input array via `--replay FILE` to both runs. The output of `--save` is a full trace.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet "$cli" run --project samples/Outpost --verify --expect-complete --save "$work/after.json"
dotnet "$cli" compare "$work/before.json" "$work/after.json"
```

Compare exits 0 for matching behavior, 1 for a difference, 2 for an invalid invocation or unreadable input. A difference is actionable evidence. Inspect the first changed input, state field or event and write a regression for the intended result. A verified run checks repeatability within one build. A comparison checks behavior across builds. Neither detects a value omitted from `State`.

## SDK releases

Use the [release guide](releases.md) to validate version tags, rehearse the build or publish a GitHub Release. For workflow changes run `dotnet run tests/release.cs` on Linux with Bash. A new matching version tag can publish the SDK automatically.

## Build the kit

[Packaged first session](install.md) · [Changes](changes.md) · [Upgrades](upgrades.md)

Use .NET 11 and the [visual test dependencies](testing.md) for the complete trial. Run from the root on Linux with a fresh destination. The rebuild reads committed files from the named revision. Make changes before producing the candidate.

```sh
dotnet run tools/reproduce_sdk.cs -- HEAD artifacts/rebuild --emit-release
dotnet run tools/kit.cs -- artifacts/rebuild artifacts/kits
(cd artifacts/kits && sha256sum -c *.zip.sha256 && unzip -q *.zip)
(cd artifacts/kits/Mantis-*/ && sha256sum -c SHA256SUMS)
dotnet run tests/sdk-smoke.cs -- artifacts/rebuild/release --web --desktop
dotnet run tests/agent-iteration-smoke.cs -- --package artifacts/kits/Mantis-*/packages/*.nupkg --out artifacts/session
```

Set CHROMIUM_PATH if Playwright does not manage the browser. Keep the session report, review and independent tester feedback with the candidate record. The agent trial measures setup from the first doctor call through check and the first verified run. Its warm edit measurement covers the repaired run request. Use the separate [iteration benchmark](iteration.md) for comparable timings. Keep publishing and version tags separate from verification.

## Select tests by change

Use the smallest relevant C# test while iterating, for example `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~AssetRigTests`. Then use the Release solution commands in [AGENTS.md](../AGENTS.md). Test scripts use the built Release CLI. Run them from the root as in CI.

The file of an [area](areas) lists the checks for a change in it.

CI finds its checks by itself. A line at the top of a test script names the job that runs it, with the arguments after `--`:

```csharp
// CI motion: Cross Gauntlet's lasers and blades and match every tick in WebAssembly
// CI headless -- --headless: Walk the Wilderness' route to the ridge and back headless
```

The job is `headless`, `showcases` or a shard of the [visual workflow](../.github/workflows/visuals.yml), where a comment says what each shard is for. `dotnet run tests/ci.cs -- --list` prints every check with its job, then the smoke tests without such a line. `dotnet run tests/ci.cs -- motion` runs one job. A misspelled line fails the run. Only a check that needs an environment or several commands of its own is a step in a workflow.

### What a pull request runs

The two CPU suites run in parallel. Use `dotnet run tests/ci.cs -- headless` for the general checks and `dotnet run tests/ci.cs -- showcases` for the replay and motion sweeps, example games and Kerfuffle. Both suites run in full whenever the Linux build runs.

A pull request runs only what its files can affect. Main and releases run everything. Main runs one commit at a time: a run that has started always finishes, and only the newest merge waits behind it. Merging a pull request cancels the runs that it still has.

| Changed files | What runs |
| --- | --- |
| `docs/`, `website/`, Markdown in samples | The roadmap and link check |
| A sample | The Linux build with unit tests and every headless check, plus the checks and jobs that name the sample |
| A test or tool | The same, plus the checks and jobs that use the file. Unit tests also run on Windows and macOS. |
| `src/`, `templates/`, `benchmarks/` | Everything except the slow checks of samples that did not change |
| Workflows, `tests/ci.cs`, `tests/Support`, pinned tools and files of a new kind | Everything |

Name a sample in brackets when a check is slow and only shows that this sample still works. A change to the engine alone then skips it until main:

```csharp
// CI motion (Gauntlet): Cross Gauntlet's lasers and blades and match every tick in WebAssembly
```

Leave the brackets out when the check is the only one for an engine feature, even if it plays a sample. After a change to the engine that such samples depend on, run their checks yourself or start both workflows by hand for the branch, which runs everything. `dotnet run tests/ci.cs -- --plan --since origin/main` prints what a pull request with your commits runs, and `dotnet run tests/ci.cs -- motion --since origin/main` runs its part of one shard. Watch main after merging, because a fault in how one sample looks can show up only there.

## Add a sample

A sample touches no list that other branches edit too.

1. Its README links the guides that it is the reference for in the line below the title. A showcase also names its roadmap item. The guides link back to it.
2. A class in its own file in [tests/Examples](../tests/Examples), named after the sample's folder, replays it and checks what happens. `dotnet run tests/examples-smoke.cs -- Gauntlet` runs one of them. The geometry audit runs by itself.
3. A test with a `// CI` line covers what needs a browser, a window or more than one run. Put the sample's name [in brackets](#what-a-pull-request-runs) if it is slow.
4. The smooth motion check finds every sample with a `Game.csproj`. It skips one whose `.gitignore` keeps its prepared assets out of Git.

The [headless workflow](../.github/workflows/headless.yml) and [visual workflow](../.github/workflows/visuals.yml) contain the platform matrix, dependencies and command order. Native captures on Linux use Vulkan. A CPU-only renderer needs [Mesa Lavapipe](../tests/native-ci.md). Interactive desktop tests use a virtual X display. Browser tests use Playwright with Chromium and software WebGPU through SwiftShader. The [test support library](../tests/Support) holds the Chromium flags. Pass `capture=1` to an exported page to keep frames readable through `window.mantisRenderer.png()`. Use a dedicated build directory for each export. A static web export needs HTTP with the correct WebAssembly MIME type.

## Preserve the contracts

- Keep gameplay in the fixed tick. The session sets the seed before reset. Tick 0 is initial state. Apply a press edge once even when a host catches up multiple ticks. Read [command semantics](commands.md) before editing either adapter.
- Keep state and event ordering explicit. A profile may affect standalone live play. A trace, pinned link, capture or headless check must stay isolated from local saves. A [checkpoint](checkpoints.md) also needs private state that is absent from debug JSON.
- Keep project code out of the MCP process. The launcher chooses a trusted game directory. The CLI creates an isolated host under its `obj/mantis` directory and runs a child process. Rebuild after changes. A long-running server needs restarting after its own code changes. Never parse human logging as protocol output.
- `Game.csproj` embeds every file under `Assets/`. Put private or intermediate inputs elsewhere. Reuse unmodified arrays between frames. Mark updated vertex data once before submission. Poses must own distinct mutable vertex data.
- Keep compile-time dependencies one-way. Core does not know about hosts. The rendering library describes scenes. Game can reference Core and Rendering. The CLI, which also ships as a tool, must still build without a graphics device.

## Diagnose common failures

| Symptom | Check |
| --- | --- |
| An edit appears ignored | Omit `--no-build` and check `MANTIS_ROOT`, the local props file and which CLI binary is on PATH. The build ID covers Core, Game and the project assembly. CLI and renderer edits can leave it unchanged. |
| A web-only compile or trim failure | Build the actual game with `export web`. The web adapter is outside the solution. Use APIs compatible with trimming. |
| A capture fails on a headless worker | First run the same game with `--verify`. Check the Vulkan manifest and driver separately. The CPU-only run can still validate logic. |
| A replay disagrees at one tick | Inspect that tick and the previous one. Check seed, event order, edge consumption, floating-point input and any state changed during draw. |
| A review URL loads a stale runtime | Check file hashes, MIME types and relative paths. Use [versioned asset staging](projects.md#publish-through-a-shared-cache) on shared caches. |
| A stale generated SDK persists | Run the installed-package smoke test in a clean temporary project. Compare the packaged source paths against [the pack list](../src/Mantis.Cli/Mantis.Cli.csproj). |

## Hand off

Record what changed, the command and result, any unresolved failures, and the next smallest verifiable step. Cite roadmap IDs and their issues and permanent source paths. Keep temporary output and machine-specific directories out of the handoff. A later agent should be able to reproduce the behavior from a clean checkout.

## Track roadmap work

Roadmap items are GitHub issues labelled [`roadmap`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3Aroadmap) and collected in the [Mantis roadmap project](https://github.com/users/TorstenDittmann/projects/2), which shows them by status (todo, in progress, done) and area. Each issue title starts with the item's stable ID, such as `DEV-09` or `LIT-03`, so search by ID. Read the [latest handoffs](progress/README.md), pick an open issue and follow the [maintainer guide](maintainers.md). Parallel work is possible across areas. Issue counts describe checks of different sizes, so they cannot estimate release dates or percent readiness.

Areas 01–06 (`track: release`) define the [release criteria](releases.md#release-criteria). Areas 07–11 (`track: high-end 3d`) follow the [high-end 3D plan](high-end-3d.md).

| Area | Label |
| --- | --- |
| [Agent workflow and replay](#agent-workflow-and-replay) | [`area: agent workflow`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20agent%20workflow%22) |
| [Playable games and input](#playable-games-and-input) | [`area: gameplay`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20gameplay%22) |
| [Worlds and physics](#worlds-and-physics) | [`area: worlds`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20worlds%22) |
| [Assets, animation and rendering](#assets-animation-and-rendering) | [`area: assets`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20assets%22) |
| [Multiplayer](#multiplayer) | [`area: networking`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20networking%22) |
| [Release qualification](releases.md#release-criteria) | [`area: release`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20release%22) |
| [High-end 3D rendering](high-end-3d.md#high-end-3d-rendering) | [`area: rendering`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20rendering%22) |
| [3D asset production and agent tools](high-end-3d.md#3d-asset-production-and-agent-tools) | [`area: production`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20production%22) |
| [Environments and visual effects](high-end-3d.md#environments-and-visual-effects) | [`area: environments`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20environments%22) |
| [Characters, physics and gameplay systems](high-end-3d.md#characters-physics-and-gameplay-systems) | [`area: characters`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20characters%22) |
| [Playable 3D showcases](high-end-3d.md#playable-3d-showcases) | [`area: showcases`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20showcases%22) |

GitHub is the source of truth for status, so parallel branches never edit the same checklist lines. The goal and guidance pages change only when an area's plan changes.

1. **Start.** Add the `in progress` label to the issue, or link a pull request to it. Mention the ID in the branch, commits and handoff.
2. **Partial progress.** Comment on the issue with what was demonstrated, the evidence links and what remains open. Keep the issue open.
3. **Done.** Close the issue only after its stated behavior passes, with a comment linking the regression test, reproducible benchmark or reviewable result. A pull request that fully satisfies it can say `Closes #N`. When work covers only part of an item, keep it open.
4. **New work.** Open an issue with the next free ID for the area in the title (`ID · Summary`), and the `roadmap`, area and track labels. Keep existing IDs stable so old handoffs remain useful.
5. **Regression.** Reopen the issue, note the failing command and keep the earlier evidence in the thread. A green build alone cannot qualify untested devices.

Record significant work as a new handoff file in [progress/](progress/README.md). `dotnet run tools/roadmap.cs -- --check` validates links and handoff names and rejects checkboxes in the guides.

## Area guidance

Goals and guidance for the release areas. The [release qualification](releases.md#release-criteria) and [high-end 3D](high-end-3d.md) areas have their own pages.

### Agent workflow and replay

**Goal.** A coding agent can change a game, reproduce a bad tick and produce evidence without a display or editor.

#### Next experiment

[The workflow benchmark](iteration.md) measures first builds and warm edits in Duck Patrol, compares changed and cached asset preparation and inspects a quiet object at tick 215,999. The [budget tests](../tests/iteration-budget.cs) reject mismatched baselines and excessive noise. CI [enforces the budgets](iteration.md#in-ci) on every pull request by measuring the base and candidate CLIs together on one runner and by checking agreed [ceilings](../benchmarks/iteration-budgets.json). Next, record a baseline on dedicated hardware for release records.

### Playable games and input

**Goal.** The same game supports a complete session through native and browser hosts, with accessible controls and recoverable local progress.

#### What to preserve in playable games

Map devices to logical commands at the host boundary. The simulation consumes recorded commands. Keep edge events single-use across catch-up ticks. Use [the desktop input adapter](../src/Mantis.Native/Inputs.cs) and [browser input adapter](../src/Mantis.Web/wwwroot/commands.js) to reproduce a binding conflict.

### Worlds and physics

**Goal.** A game can traverse, change and revisit a large world within known resource limits, with repeatable collision and visibility results.

#### Keep coverage current

Use the [traversal benchmark](world-budgets.md) to compare geometry and staging limits as walls change. Verify uploads return to zero on a steady frame. Keep editable geometry separate from any coarse representation. The loader treats missing chunks as air and retains edits only when [sparse persistence](voxels.md#keep-edits-across-eviction) is enabled.

### Assets, animation and rendering

**Goal.** Prepare the same game content reproducibly, inspect it without a GPU and render it consistently on both hosts.

#### Compare a capture

Collect [desktop reference bundles](hardware-references.md) with a device record, tolerance and review hash. Use [render profiles](render-profiling.md) to pin the preset and report actual samples and shadow resolution. Keep software verification separate from reviewed hardware captures. For ART-08, record adapter, OS, driver, output size, tick, gameplay state, exposure and an explicit tolerance alongside each reference.

#### What to preserve in assets

Keep the prepared format explicit. The runtime currently accepts four influences per vertex and one texture atlas, plus the textures of scenes and rigs. Preserve static imports while extending the format. Use [Pelagic](../samples/Pelagic) to detect stale deformation and [The Crossing](../samples/Crossing) for lit geometry, shadows and static GLB regression coverage.

### Multiplayer

**Goal.** Two clients converge on a headless authority through lag, packet loss and rejoining. Keep single-player projects and browser reviews independent of a running server.

#### Limits and next experiment

[Relay](../samples/Relay) uses a private test protocol on loopback. The test assigns endpoints locally. Its connection IDs distinguish sessions and carry no proof of identity. Keep it on loopback. The optional [mutual TLS transport](transport.md) uses independent short-lived identities and a versioned handshake. [SecureRelay](../tests/secure-relay-smoke.cs) exercises it on loopback. The [private bridge deployment](../samples/PrivateRelay) qualifies known, managed clients on a single Docker host. It verifies rejection, recovery and certificate replacement between separate network namespaces. Internet service, distributed hosts and performance across a WAN remain unqualified. [Online play](online.md) runs browser pages and a desktop player in one session over TLS on one machine.
