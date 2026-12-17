# Profile a project frame

Use the same game revision, seed, replay, view, resolution and quality when comparing two runs. Check the tick and game state before comparing timings. The [headless benchmark](iteration.md) remains available on a machine without graphics. Rendering requires SDL GPU or WebGL 2. Software rendering is useful for finding missing passes and stale frames. Hardware qualification needs device measurements.

## Choose quality

| Preset | Shadow map for lit scenes | Antialiasing |
| --- | --- | --- |
| `auto` | Host default | Host default |
| `review` | 1024 × 1024 | Off |
| `standard` | 2048 × 2048 | Off |
| `cinematic` | 2048 × 2048 | Request multiple samples |

These presets currently control shadows and multisampling. The [long-term rendering targets](roadmap.md#quality-tiers) include additional features. The native host tries 4 samples, then 2, then 1 for lit color passes. The browser chooses a sample count for the default framebuffer at context creation. Read `quality.samples` for the actual count. One sample means no multisampling. A frame without lighting reports `shadowSize: 0`. Browser render resolution can still adapt during playback. Use fixed tick links and record the canvas pixel dimensions for image comparisons.

Omitting the preset preserves the original defaults. Native auto uses a 2048 shadow map and considers the driver and `MANTIS_MSAA`. Browser auto uses a smaller map for low-power playback and requests antialiasing for films. Explicit presets override those choices. Game state, tick rate and recorded inputs are independent of quality.

## Native CLI or MCP

Build the CLI in Release. From the checkout, run the following with a Vulkan or Metal device, including an offscreen software Vulkan implementation on Linux.

```sh
cli=src/Mantis.Cli/bin/Release/net10.0/mantis.dll
dotnet "$cli" benchmark --project samples/Outpost --quality review --tick 66 --frames 3 --width 480 --height 270
dotnet "$cli" capture --project samples/Outpost --quality review --tick 69 --width 480 --height 270 --out artifacts/door.png
```

The example measures ticks 67–69. The door opens on the final tick. The PNG receipt includes the actual quality settings after the render. Project `play` and `sequence` accept the same option. In a [project MCP session](agents.md), use `profile` with the following arguments. Add a saved `runId` to use that recording instead of the default replay.

```json
{"tick":66,"frames":3,"width":480,"height":270,"quality":"review"}
```

The native benchmark reports the first frame separately, draws five more warmup frames, then advances one tick per measured frame. It seeks back to the starting tick after game completion or the end of an explicit recording. If a default replay runs out of inputs during an unfinished game, the game continues with neutral inputs. Use a long enough replay to avoid measuring rewinds. For sequences and benchmarks, `litFrames` counts the frames that used lighting and `quality` describes lit settings if any such frame was submitted. The first six draws are excluded from benchmark counts. `measurements` includes process peak working set, whole-frame median, p95, p99, worst time and the following arithmetic means in milliseconds.

| Field | What is timed |
| --- | --- |
| `simulationMs` | Replay advancement, including a rewind if needed |
| `sceneMs` | Game draw code constructing the scene on the CPU |
| `submissionMs` | CPU resource management, uploads, command recording and submission |
| `uploadMs` | CPU preparation and recording of uploads within submission |
| `passes.shadow`, `passes.color`, `passes.overlay` | `cpuMs` within submission averaged across the pass’s own `frames`. An absent pass is null. |
| `waitMs` | Time blocked waiting for the offscreen queue to become idle |

The total frame includes the wait. Do not add pass times or upload time to submission time. SDL GPU exposes no portable pass timestamp queries. Each `gpuMs` is null, with `gpuStatus` and `gpuReason` explaining why. Queue waits include synchronization and cannot establish GPU execution time.

## Browser

Serve the [exported project](projects.md) over HTTP and open `?tick=68&quality=review&profile=1`, or [load the published Outpost build](https://knowledgeable-tree-2897.yeet.page/?tick=68&quality=review&profile=1). Step once to tick 69. A browser agent can wait for and inspect that frame with Playwright.

```js
await page.waitForFunction(() =>
    window.mantisProfile?.tick === 69 && window.mantisProfile.gpuStatus !== 'pending');
const report = await page.evaluate(() => window.mantisProfile);
```

Each report represents one browser draw. `simulationMs` accumulates simulation and seek calls since the previous draw, including audio callbacks. A redraw can advance zero ticks or many. Initial configuration and trace verification are excluded. `sceneMs` ends at entry to the renderer. `submissionMs` covers buffer updates, shader setup and WebGL calls. Pass CPU times are nested inside submission. Browser clocks can round short durations to zero.

With `EXT_disjoint_timer_query_webgl2`, the renderer reads completed GPU queries asynchronously. `window.mantisProfile` always identifies the latest CPU frame. During playback, use `window.mantisGpuProfile` for the most recent completed GPU measurement, or null if none exists. Match by `frame` and `tick` together. A paused view continues polling. Only `ready` denotes valid GPU durations. `pending` means results have yet to arrive. Missing support, disjoint clocks, invalid queries, context loss, page unloads, excessive backlog or timeout leave GPU durations null. At most eight frames retain queries. Omit `profile=1` for regular play.

## Regressions

- [Native MCP](../tests/commands-smoke.py) checks the three presets, verifies the PNG receipt and compares a profiled run to a capture of the archived tick.
- [Browser commands](../tests/command-web-smoke.py) verifies actual samples, pass reports and the same snapshot at tick 69 on each preset.
- [Timer lifecycle](../tests/gpu-timer.mjs) exercises delayed GPU reports, invalidation and cleanup without requiring a GPU. Run `node tests/gpu-timer.mjs` on Node 22.7 or later.

See [testing](testing.md) for the host commands.
