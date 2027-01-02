# Working with Mantis through MCP

Use a trusted checkout. The development client can build and run the desktop and browser projects. The game executables and exported site do not start the server.

## First session

Start with the [installed tool](install.md). New games contain a project-specific AGENTS.md. The MCP handshake returns the same exact package version as `mantis --version`, including prerelease labels. This version is independent of the negotiated protocol date.

On a project server call `doctor` with `{}` before building. Read `ready`, `engine`, `project`, `targets` and `issues` in the `mantis.doctor/1` report. A setup failure returns `isError: true` and the JSON report in text content. `targets` says what this computer can build, and `missing` what a phone build still needs. Follow the issue actions, then retry. Restart the server after changing its environment. No paths or environment values are returned. This preflight never builds the project. For a missing Game.csproj use `mantis doctor --project DIR --json` before server launch.

Allow time for the first `check`, `run` or `export_web` when setting your MCP client's tool timeout. With the `wasm-tools` workload installed, `export_web` compiles ahead of time, which adds a minute or two to the first export of a project. The server can stay silent while .NET restores dependencies and compiles. The [independent trial](progress/2026-12-17-beta-1-record.md#independent-first-session) needed just over two minutes for its first check on a busy CPU. If a client times out, cancel the outstanding request before retrying.

For agent-authored models you can export GLB from Sculta directly and put that file in Art. Use a GLB recipe for independent builds. Use the external Sculta adapter below only for automatic rebuilds from text.

## Look things up

The tool carries the guides and [examples](../examples) of its own version, so an agent does not need a checkout, a network or its memory. Call `docs` with `{"search":"climb a ledge"}` for the sections that fit a question, with `{"topic":"physics#joints"}` for one section and with `{"topic":"example-walk"}` for a whole small game. A long guide answers with its introduction and a list of sections unless `all` is true. Without arguments the tool lists everything. It needs no project and also answers while the game does not build.

The name of a class or one of its members works as a topic too: `{"topic":"CharacterCapsule"}` or `{"topic":"CameraDirector.Turn"}` gives the signatures with what their comments say, and the guides that use it. They are read from the engine source that the project builds with. When a search has a `note`, no guide fits the whole question. [Recipes](recipes.md) has short game code for what the engine leaves to a game.

The commands `mantis docs`, `mantis docs search climb a ledge` and `mantis docs physics#joints` do the same in a terminal, with `--json` for programs. For the way from an idea to a game that is worth playing, read [Make a good game](making-games.md).

## Start the server

A game made with `mantis new` is connected already. It has a `.mcp.json` for Claude Code and a `.codex/config.toml` for Codex, which start `mantis mcp --project .`. Open the agent in the game's folder and allow the server when it asks. Codex reads the file only in a project that you trust. `mantis` has to be on the `PATH` of the agent. For another client, or a game without these files, use the same command.

The rest of this part is for work on the engine itself.

Build from the repository root with `dotnet build src/Mantis.Cli -c Release`. Point a local MCP client at the resulting DLL. For Codex, a configuration entry looks like this. Replace the example directory with the absolute checkout path.

```toml
[mcp_servers.mantis]
command = "dotnet"
args = ["/path/to/mantis/src/Mantis.Cli/bin/Release/net11.0/mantis.dll", "mcp", "--project", "/path/to/mantis/samples/LockedGate"]
```

The transport is newline-delimited JSON-RPC over stdio. A client initializes the session and calls `tools/list` to obtain input schemas. The process listens on no network ports. Diagnostics go to stderr. The server serves one game. Without `--project` it takes the game in the folder where it starts, or says that there is none.

The [packaged CLI](projects.md#install-a-packaged-build) can run project tools without an engine checkout. Set the MCP command to `mantis` and set its arguments to `["mcp", "--project", "/absolute/path/to/game"]`.

To install an optional project-local tool, run these commands once. This development package is built locally and the manifest is ignored by Git. Use the DLL while changing source frequently to avoid running a cached package.

```sh
dotnet pack src/Mantis.Cli -c Release -o artifacts/packages
dotnet tool install --local --source artifacts/packages Mantis.Cli.Local --prerelease
dotnet tool run mantis run --project samples/LockedGate --until 165 --json
```

## Connect your own project

Launch `mantis mcp --project /absolute/path/to/game`. The server is bound to this one trusted directory. Only the launch command chooses a project. Tool arguments cannot switch it. The server will build and execute code in that checkout, including any changes a coding agent makes. Use the following configuration for a working example.

```toml
[mcp_servers.breakwater]
command = "dotnet"
args = ["/path/to/mantis/src/Mantis.Cli/bin/Release/net11.0/mantis.dll", "mcp", "--project", "/path/to/mantis/samples/Breakwater"]
cwd = "/path/to/mantis"
```

1. Call `check` with `{}` to validate embedded assets and draw both views on the CPU. Read the returned object IDs. Inspect `renderGraph["3d"]` and `renderGraph["2d"]` for the [stage order and dependencies](render-graph.md) at tick zero. For lit scenes, `pbr["3d"]` lists the first 64 distinct [material factors and map regions](materials.md) and the full count. Use `mappedMaterials["3d"]` for [independent images, UV selection, alpha modes and sampler settings](surface-maps.md). `shaderMaterials["3d"]` lists [surface shader instances](surface-shaders.md) with their parameter values. Check `truncated` before assuming a material is missing. For [glTF scenes](gltf.md#inspect-a-scene-on-a-cpu), inspect `assets[].Diagnostics` for optional extensions and `assets[].Primitives` for draw count. `hdrExposure["3d"]` gives the requested [exposure in stops](hdr.md). Zero enables HDR and null disables it. `bloom["3d"]` repeats the [bloom settings](hdr.md#bloom) or null. `temporal["3d"]` gives the [temporal anti-aliasing](temporal-antialiasing.md) feedback and camera shot, or null. `reflections["3d"]` gives the [ambient occlusion, screen reflection and probe settings](reflections.md), or null. `postEffects["3d"]` repeats the [automatic exposure, grading, depth of field and motion blur](post-effects.md) settings, each null when off. A profile's `measurements.lastFrame.effects` lists the effects that ran. `liveLight["3d"]` counts the probes, objects and triangles of [live indirect light](live-light.md), or is null. Read `localLights["3d"]` for the [local sources](local-lights.md) at tick zero. Use `measurements.lastFrame.localShadowFaces` to count their active shadow projections. For a [lighting panorama](environment-lighting.md), check `environment["3d"]` for size and intensity and `measurements.lastFrame.textures.environmentBytes` for actual texture storage. Check `measurements.lastFrame.hdrStatus` in a profile to see whether the device honored the request.
2. Call `run` with `{"verify":true,"expectComplete":true,"expect":"mission.extracted=true","seed":0}`. Each run builds the headless host, so a change to Game.cs takes effect without restarting MCP. After a successful build, `"noBuild":true` reuses the last compiled version. `run` and `play` build the headless host, `capture`, `sequence` and `playtest` the desktop one, so an edit has to be built for each. `diagnostics` says when a host is older than the source.
3. Use the resulting ID as A. Call `inspect` with `{"runId":"A","objectId":"player","tick":102}` and `step` with `{"runId":"A","tick":102,"by":19}`. This reads the recorded interval from just after tick 102 through tick 121. The barricade changes from solid to breached.
4. Call `capture` with `{"runId":"A","tick":178,"view":"3d"}` and `export_web` before editing if the report should include the old visuals. Record their capture and export IDs. A capture includes a PNG with `"includeImage":true`.
5. Change the pulse radius in Game.cs. Run again, capture the same tick and export the new revision. Use `compare` on both run IDs and provide `beforeCaptureId`, `afterCaptureId`, `beforeWebId` and `webId` to `review` to pin the corresponding evidence. The web build verifies the supplied trace before playing it.
6. To inspect motion, call `sequence` with `{"runId":"A","tick":168,"until":188,"stride":5,"width":640,"height":360}`. The project host verifies the trace, then writes five numbered PNGs and a JSON receipt under `artifacts/agent/sequences/`. The result includes the directory, tick range and stride. Add `"audio":true` to also mix the range's sound into `audio.wav` beside the frames, at 800 frames of 48 kHz stereo per tick. Add `"pass":"shadows"` or another [debug channel](render-debug.md) except motion to draw that channel on every frame. Choose the interval and dimensions with care on a CPU renderer.
7. Use `benchmark` with `{}` to measure the selected project's headless reference replay. This includes 51 measured trials after warmup. Trace serialization and host compilation are excluded from the timings.
8. For [render timings](render-profiling.md), call `profile` with `{"runId":"A","tick":168,"quality":"review","width":640,"height":360,"frames":12}`. Omit `runId` to follow the default replay. This requires the native WebGPU host with a Vulkan, Metal or Direct3D 12 device. Software Vulkan works for inspection. To inspect tick 69, send `{"tick":68,"frames":1,"quality":"review"}`. Read `measurements.lastFrame` for the actual tick, camera matrix, per-pass counts, uploads and texture sizes. Check `gpuStatus` before using any GPU durations. `capture` and `sequence` accept the same quality names.

To try something as a player would, call `play` with `{"steps":[{"walkTo":"door"},{"press":["interact"]}]}`. It returns how each step ended, the state, the events and a picture. Give its `runId` to go on from there, and `"saveAs":"Assets/replay.json"` to make the way the replay of the game. See [play the game as an agent](agent-play.md).

To [find faults in the whole game](playtest.md), call `playtest` with `{}`, or with `{"web":true}` to load the exported page as well. It returns `faults`, each with a tick, evidence and a way to fix it, and one sheet of pictures over time as an image. Read `skipped` to see which parts did not run.

To [check a score as a server would](high-scores.md), call `score` with `{}` for the game's own replay, or with `{"run":"run.json"}`. Read `accepted` and `problem`.

To [pick an object](picking.md), call `pick` with `{"runId":"A","tick":0,"width":640,"height":360,"x":319,"y":226}`. Read `hit.objectId`, `hit.source.file`, `hit.material` and `hit.decision`, then `layers` for the surfaces behind it. Save a camera with `bookmark` and `{"name":"entrance","tick":0,"width":640,"height":360}`, then pass `"bookmark":"entrance"` to `pick` or `audit`. For a material comparison, call `pick` with `"map":true` on each build and give the returned `pickId` values to `review` as `beforePickId` and `afterPickId`.

For a [debug capture](render-debug.md), call `capture` with `"pass"` set to `albedo`, `normals`, `roughness`, `depth`, `ids`, `direct`, `indirect`, `reflections`, `shadows`, `motion`, `overdraw` or `probes`. Add `"x"` and `"y"` to read `debug.pixel.hit`, the draw and source file the renderer drew at that pixel. An `ids` capture lists every draw's color in `debug.draws`.

To see what the game computes, call `capture` or `sequence` with `"draw":"all"`, or a list such as `"colliders,routes,sight"`. [Debug drawing](debug-drawing.md) puts the colliders, contacts, joints, navigation meshes, routes, sight checks, sounds and lights over the frame, and `draw.found` in the receipt counts them. In Game.cs, `DebugDraw?.Line(from, to)` adds your own shapes.

For [CPU geometry inspection](geometry-audit.md), call `audit` with `{"runId":"A","tick":69,"view":"3d","width":640,"height":360}`. Check `audit.errors` and `audit.incomplete` before reading `audit.candidates`. `audit.overlaps` names [objects whose faces lie in one plane](geometry-audit.md#overlapping-faces) and flicker, with the place and the distance to move one. These rows point to the original scene batch by index. Run again after changing a mesh and compare the same frame on each renderer.

If the project uses [asset preparation](preparation.md), call `prepare` with `{"check":true}` to check for stale outputs without writing. Call `prepare` with `{}` to pack the universal settings from `Art/prepare.json`. For a [web variant](preparation.md#select-assets-for-an-export), pass `{"target":"web","check":true}` first, inspect `changed` and `outputs`, then send `{"target":"web"}` to apply it. Keep the target consistent through export. If preparation was interrupted, follow the [recovery procedure](preparation.md#recover-an-interrupted-publication). After a merge of two branches that both prepared assets, resolve `Art/` and [call `prepare`](preparation.md#merge-branches-that-both-prepared-assets) with `{}`. Follow with `check` to rebuild and verify the embedded files. For [environment maps](preparation.md#bake-a-lighting-panorama), inspect `environmentsBaked` for work performed and the `environment` asset entries in `check` for the embedded dimensions. Omit preparation for hand-written manifests.

For [agent-authored Sculta models](sculta.md), set `MANTIS_SCULTA` on the project server before launch. Edit a self-contained `.sculta` file in `Art/`, call `prepare` and read `scultaCompiled`. Rebuild with `check` and use `NodeNames` and `MaterialNames` on the scene entry to bind game logic. Inspect the same tick after each edit. The [integration regression](../tests/sculta-smoke.cs) exercises both interfaces without a display.

For [surface shaders](surface-shaders.md), the project server needs glslang and SPIRV-Cross on `PATH`, or `MANTIS_GLSLANG` and `MANTIS_SPIRV_CROSS` set before launch. Edit the `.glsl` file in `Art/`, call `prepare` and read `surfacesCompiled`. A compile error names `Art/file.glsl:LINE` and keeps the last good assets. Then call `check` and read `shaderMaterials["3d"]` before comparing the same tick with `run`. An unchanged recipe needs neither compiler.

To let a person follow your work in a browser, call `live` with `{"note":"What changed"}` after each change. It writes a watch-only page to `artifacts/agent/live` and names the files to upload. Add `"update":true` when the host has a store, and a code edit becomes one small document that the open page swaps in. See [watch a game while agents change it](live.md).

MCP does not watch files. When a person is playing with `mantis play --watch`, an agent can edit `Art/` instead of calling `prepare`. Read the [hot reload](hot-reload.md) JSON lines for `reloaded` or `rejected` and the error line. Add `--reload-captures DIR` to see the first frame after each outcome without the window.

For [dialogue and translations](dialogue.md), read `texts` in the result of `check` or `prepare`. `missing` counts the texts each language lacks and `problems` names the first 200 things a translator should look at. A dialogue that uses an unknown text, node or variable fails with the place of the step.

For [baked indirect light](baked-light.md), call `bake` with `{"check":true}` to see whether the stored light is `current`, `stale` or `missing`, and with `{}` to trace what changed. Compare `blocksTraced` with `blocks`, and check that few `invalidProbes` sit where characters walk. Bake again after moving static geometry or the sun. `check` reports the same states under `bakedLight`. The same command draws a game's [impostors](impostors.md#bake-ahead-of-time) and lists them under `impostors`.

For [prepared static meshes](mesh-details.md), read `meshesBaked` to see which IDs triggered conversion. In the next `check`, compare each mesh's `Levels` and `CollisionTriangles` with the expected budgets. Protected edges can limit reductions. Use `audit` at the same tick and camera to confirm the actual camera triangle count. Verify a gameplay ray on either side of each detail switch.

For a failed project build, read the compiler code, file and position from `content[0].text` on the error result. Use the last successful run ID with `inspect` while repairing the source. Call `run` again without `noBuild` and use `compare` to locate the first changed tick. See the [edit and retry test](../tests/agent-iteration-smoke.cs) for a complete stdio exchange.

### Cancel a project build

While a project `tools/call` request is pending, send the following notification over the same connection. Replace `42` with its JSON-RPC ID and keep the same type. The string `"42"` and the number `42` are different IDs.

```json
{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":42,"reason":"Source changed"}}
```

A project server reads cancellation notifications while it runs tools in order. It queues up to 64 messages behind the active operation. Use unique request IDs. A duplicate pending tool ID or a full queue produces an error. There is no acknowledgement for a cancellation notification. Stop waiting for the cancelled response. A subsequent `ping` on that connection will run after earlier work is processed.

A cancelled build, publish or headless run stops its child process tree. Unpublished run files are discarded. Operations that have already committed may still leave a complete result. In-process preparation and native hosts that have already started may finish. Cancellation does not roll back writes or edit the game source.

Two CLI or MCP processes targeting the same project serialize their builds and host runs. A waiter can cancel or time out after 180 seconds. The file `obj/mantis/project.lock` remains after the operating system releases the lock. Leave it in place. Use the previous run ID to inspect published evidence without rebuilding. The [Linux regression](../tests/agent-cancel-smoke.cs) shows a complete exchange.

### Project exports and runs

The `export_desktop` tool publishes the project for the local desktop platform. Pass `target` (`all` or comma-separated runtimes such as `win-x64,osx`) to export other platforms from the same machine, `archive` for one archive per target, and `assets` to choose embedded assets or [asset packs](assets.md#ship-assets-in-packs). Keep each returned directory together with the included wgpu-native library and licenses. See [shipping](shipping.md) for signing and for the `xbox-pc` target.

The `export_phone` tool builds an [Android or iOS app](phones.md). Pass `platform` (`android` or `ios`) and optionally `target`, such as `android-x64` for an emulator. The result names the installable file as `entry` and says under `signed` whether a release key signed it. Signing keys come from the environment of the server.

A run supports named stop events and input arrays. It accepts a signed 32-bit `seed` and an optional `expect` string in the form `object.field=JSON`. A failed expectation returns an error containing the run ID, build, seed, tick, actual state and diagnostics. A failed field assertion also reports the expected value and whether the field was absent. Use `inspect`, `step`, `compare` and `review` to read the saved evidence without rerunning the source. `completed` marks a terminal state, while `succeeded` distinguishes success from defeat.

## Example investigation

Give the agent this task.

> Record the replay of samples/LockedGate, then change `OpeningTicks` from 15 to 30 and record it again. Identify when the behavior first changes. Explain why the player is blocked on tick 165. Make a comparison at that tick and attach native captures and a playable build where available.

1. Call `run` with `{"verify":true,"expectComplete":true}`. Set `OpeningTicks` in `Game.cs` to 30, then call it again with `{"verify":true}`. Save each returned `runId` as A and B.
2. Call `compare` with `{"before":"A","after":"B"}`. The schedule changes at tick 150. Call `inspect` with `{"runId":"B","tick":165,"objectId":"gate"}` to see the rejection and opening tick.
3. Call `review` with `{"before":"A","after":"B","tick":165}`. This already produces a review on a CPU-only machine with no graphics libraries.
4. For native evidence, call `capture` for each ID with `{"runId":"A","tick":165,"view":"3d","includeImage":true}`. A capture draws the game as it is now, so take the one for A before the edit. Each result includes a `captureId`. Inline PNGs are optional.
5. Call `export_web` with `{}`. Add `webId`, `beforeCaptureId` and `afterCaptureId` to the previous `review` arguments. The review returns the directory, stable relative URL and pinned relative URL. Serve only that review directory over HTTP for interactive playback.

Substitute the actual IDs for A and B. The server stores traces, image receipts, standalone builds and review pages under `artifacts/agent/`. Run and capture identifiers are random. Review file names use hashes of their contents. Inputs may come from a workspace-relative JSON file. Path traversal and symlinked MCP paths are rejected.

## Continuous movement and long runs

The [command guide](commands.md) defines replay JSON for simultaneous actions, and [split screen](split-screen.md#record-and-replay) that of several players. Start MCP with `--project samples/Outpost` from the engine root. Call `check` to see `format` and `replayTicks`. Use `run` with `{"segmented":true,"verify":true,"expectComplete":true}`. For the resulting run ID, `step` from tick 188 by 37. The case pickup and jump appear in order. The destination input reports jump and sprint together.

The server writes archives to `artifacts/agent/runs/<runId>.segments/`. They support `inspect`, `step`, `compare`, `capture` and `sequence` to tick 216,000. For a standalone browser review use an ordinary run up to tick 36,000. Input files for projects may contain up to 64 MiB.

## Replay rules

Each input has a positive integer tick and exactly one action. Use `north`, `east`, `south`, `west`, `use` or `none`. Entries must be strictly increasing. Missing ticks simulate idle time. Here is a minimal success case for the Locked Gate with its 15-tick delay.

```json
[
  {"tick":1,"input":"south"},
  {"tick":2,"input":"north"},
  {"tick":3,"input":"use"},
  {"tick":18,"input":"east"},
  {"tick":19,"input":"east"},
  {"tick":20,"input":"east"}
]
```

- `--replay FILE` selects an input array. `--until N` stops at that tick or completion. It defaults to the last input. The CLI limits recordings to 36,000 ticks.
- `--stop gate-opened` stops after processing all events on the matching tick. A missing event fails the expectation. Use `--verify` to compare two executions, and `--expect-complete` to require reaching the exit.
- `--json` emits a summary including up to 16 recent events. `--trace` includes every tick from zero. `--save PATH` writes a complete trace to a new file, independently of terminal output.
- `inspect TRACE OBJECT --tick N` accepts any object of the state, for the Locked Gate `player`, `gate`, `key` or `exit`. `compare A B` locates the first different input, state field, ordered event or trace length. Build and run IDs do not affect comparison.
- CLI exit codes are 0 for success, 1 for a difference or failed expectation and 2 for invalid input or a host error. The MCP comparison returns differences as ordinary results.

Keep the PNG and its `.png.json` receipt together. The reviewer checks tick, camera, state, build and run identity before including the capture. A different tick shows only the state. Never treat a missing capture as evidence that the renderer passed.
