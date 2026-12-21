# Pipeline cache

[Render profiling](render-profiling.md) · [Shader specialization](progress/2026-12-19-shader-specialization.md) · [Roadmap `SCALE-04`](high-end-3d.md#dense-worlds)

The renderer compiles a pipeline the first time it draws with one: a lit program with the features a pass leaves out, a surface shader, bloom, fog. The first frame of each new effect used to stall while the driver compiled. The pipeline cache records every pipeline a game compiles on a device. The next run on the same device compiles them all while the host opens, before the first frame, and hands them out when the renderer asks.

## Weather and local lights

During play the renderer first looks for an exact program match. If rain clears or the last lamp leaves the view, a program that already supports those effects can use its existing uniform checks to skip them. This avoids compiling a new family of programs on a dry or unlit frame. The texture layout and all other feature choices must match. Turning an effect on for the first time may still require compilation.

Run `dotnet run tests/lighting-transitions.cs` to compare both orders and check the number of compiled programs.

## What is cached

A pipeline is recorded as a recipe: the SHA-256 of its vertex and fragment WGSL and its fixed-function state, including the sample types of its bound textures. The recipe is the key. Specialized lit programs, project surface shaders and every engine pass are cached the same way, because each one is its own WGSL text.

| Host | Where | Default |
| --- | --- | --- |
| Desktop window | `~/.cache/Mantis/pipelines/<app>/<backend>-<vendor>-<device>/` on Linux, `~/Library/Caches/Mantis/...` on macOS, `%LOCALAPPDATA%\Mantis\...` on Windows. `index.json` holds the recipes, `shaders/` the WGSL by hash. | On |
| Offscreen desktop host: review captures, `profile`, tests | Same layout under `MANTIS_PIPELINE_CACHE` | Off |
| Browser page | IndexedDB database `mantis-pipelines`, one record per adapter, per site origin | On for pages that present, off for capturing pages |

`<app>` is the entry assembly's name and a hash of the folder it runs from, so each game keeps its own cache. Every game's desktop host is called `Desktop`, so the folder tells them apart; a game moved to another folder starts cold. Set `MANTIS_PIPELINE_CACHE` to a folder to cache in any desktop host, or to `0` to turn caching off. In the browser, pass `pipelineCache: false` or `{ keep: n }` to `createRenderer` in `webgpu.js`.

## Invalidation

- **Shader change.** A changed shader has a different hash, so its recipe is a different key. A stale entry can never be served for the new text. Only the pipelines that use the changed shader compile again.
- **Unused entries.** Opening the cache ages every entry by one session; using an entry resets it. An entry unused for more than four sessions is dropped before warm-up, with any shader text no entry still uses. `MANTIS_PIPELINE_CACHE_KEEP` or the browser's `keep` changes the limit.
- **Driver change.** The desktop cache stores a driver stamp: backend, vendor and device IDs, adapter name, driver description and the wgpu-native release. The browser stamp is the adapter description and the user agent. A different stamp discards the whole cache, and `invalidated` reports `driver`. A different recipe format reports `format`, and a damaged index reports `unreadable`.

## Read the counters

`GpuHost.Pipelines` and the `pipelines` block of the [frame profile](render-profiling.md) report, since the host started:

- `warmed` and `warmMs`: pipelines compiled when the host opened, and the time taken.
- `hits`: pipelines served from the cache.
- `compiled` and `compileMs`: pipelines compiled when first drawn, and the time spent compiling them and their shader modules.
- `invalidated`: why the stored cache was discarded, or null.

In the browser, `renderer.pipelines()` returns the page's counters and `renderer.flushPipelines()` waits until new recipes are stored. Recipes are written after a frame that created a pipeline, so a page that closes right after its first frames may lose them.

## Measure first use

[tests/pipeline-cache-smoke.cs](../tests/pipeline-cache-smoke.cs) draws a courtyard that adds one feature per step: lit materials, sun cascades, shadowed point and spot lights, ambient occlusion, screen reflections, temporal anti-aliasing, bloom, exposure and grading, depth of field, motion blur, fog with cloud shadows, rain and a project surface shader. The first frame of each step is the first use of that feature's pipelines. The test prints the time of each first frame with a cold and a warm cache on Lavapipe and on SwiftShader in Chromium. It also checks that a warm run compiles nothing and draws identical pixels, that an edited surface shader recompiles only its own pipelines, that the stale entries are pruned, and that a changed driver stamp discards the cache.

Software rasterizers compile slowly, so they show the stall clearly, but they cannot qualify hardware. On a GPU, run the smoke test or compare `compiled` and `compileMs` in a profile of the first frames, cold and warm.

## Limits

- Warm-up moves the compilation to startup; it does not make it cheaper. A game that has used many pipelines takes longer to open. On Lavapipe, 37 pipelines take about 3 seconds.
- wgpu-native does not expose the driver's own pipeline cache data, so the desktop cannot reuse compiled machine code across runs. Drivers that keep their own shader cache, such as Mesa and NVIDIA, add to the saving.
- The first run on a device, and the first visit to a site, are always cold.
- Two processes of the same game on the same device share a folder. The index is written atomically, and the last writer wins.
