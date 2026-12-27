# Pipeline cache

[Render profiling](render-profiling.md) · [Shader specialization](progress/2026-12-19-shader-specialization.md) · [Roadmap `SCALE-04`](high-end-3d.md#dense-worlds)

The renderer compiles a pipeline the first time it draws with one: a lit program with the features a pass leaves out, a surface shader, bloom, fog. The first frame of each new effect used to stall while the driver compiled. The pipeline cache records every pipeline a game compiles on a device. The next run on the same device compiles them all while the host opens, before the first frame, and hands them out when the renderer asks.

## Effects that come and go

During play the renderer first looks for an exact program match. If rain clears, the clouds go, the last lamp or the last water or glass leaves the view, or a player turns reflections or contact shadows off, a program that already supports those effects can use its existing uniform checks to skip them. This avoids compiling a new family of programs on a dry or unlit frame. The texture layout and all other feature choices must match. Turning an effect on for the first time still compiles its programs, unless the game [prepared](#prepare-what-a-game-will-need) them.

Reflections read the last frame, and a start or a camera cut has none. Those frames draw with the program of the frames that follow.

Run `dotnet run tests/lighting-transitions.cs` to compare both orders and check the number of compiled programs.

## Programs stay on the device

A lit program also depends on the format of the world's color target and on its sample count. A frame without lighting, such as a menu, draws in RGBA8, a lit frame with `HdrExposure` in RGBA16F. The renderer keeps the programs of both, so going to the menu and back compiles nothing. The same holds for sample counts and for surface shaders that leave the scene and return. The host holds up to 512 programs that no recent frame uses and then releases the ones unused for longest.

## Prepare what a game will need

`Prepare(scene)` finds every pipeline a scene needs and queues the missing ones, without showing anything. `BuildPrepared` builds them on other threads and returns how many are left, so a loading bar can follow it and keep moving:

```csharp
Scene[] looks = [Street(clear), Street(rain), Street(fog)];   // every look the game can change to
foreach (var look in looks) host.Renderer.Prepare(look);
int total = Math.Max(1, host.Renderer.PendingPipelines), left = total;
while (host.Running && left > 0)
{
    host.BeginFrame();
    host.Present(LoadingScreen(1 - left / (float)total));
    left = host.Renderer.BuildPrepared();   // returns at once
}
```

One pipeline can keep a driver busy for seconds, so no frame waits for one to finish: `BuildPrepared` only hands over what is new and takes what is ready. It uses half of the processor's threads, at most four, so that a game can play on. Behind a loading screen, set `PipelineThreads` to more, such as `Environment.ProcessorCount - 1`, and back to 0 before play. `mantis play` and exported desktop games do this behind their loading bar, and opening the cache does too. Pass `wait: true` to return when all are ready, for example before a capture. In a browser the page compiles in the background and cannot wait. Pipelines an earlier run recorded in the cache count as built.

If a scene draws with a pipeline that is still being built, that frame waits for it. Show the scene once the count is 0.

- Prepare a scene as the game would draw it: the same effects, materials, lights and quality. Batches behind the camera and lamps out of view count too, and so do moving shadow casters and camera cuts. A batch without instances and a material that is not in the scene do not.
- The order of the looks does not matter. A plain title before a game with reflections, lamps or rain adds no lit programs of its own, because the richer ones draw it too. This holds until the first `BuildPrepared`.
- If one look has rain and another has lamps, the same material can draw both and a rainy night with the lamps on. Before compilation the renderer combines features that already have runtime checks. It keeps the other choices separate, including sun texture dimensions, lightmaps, depth state, target formats and sample counts. A program already building or in use keeps its specialization.
- Water and glass that see through to the world behind them need a copy of the opaque scene. Prepare one look that holds them. The transparent programs can then also draw views without refraction. Opaque draws leave transmission out.
- With `CompactGeometry`, a terrain grid that moves between two levels has other pipelines than one that stands still. Preparing a `Terrain` in either state covers both.
- With `SunShadows.ReuseTiles`, every lit program exists twice: with and without a second layer of sun depth for what moves. `LayeredDepth = false` copies the static depth instead and needs only one.
- HDR and multisampling change the lit programs. If the game can turn `HdrExposure` or `Temporal` on and off, prepare a scene for each.
- `Prepare` uploads the scene's meshes and images. It restarts temporal histories, so call it behind a loading screen or at a cut.
- A driver can postpone part of its own work until a pipeline first draws. Lavapipe does. The frame then still costs more than a later one, although nothing compiles in the engine.

`BuiltPipelines` lists every pipeline built so far by name, with its time and whether it was prepared. Compare its length before and after a change to see what the change needed: `lit (rgba16f, Cascades + CloudShadows + Weather)` names the program, its target format and the features it keeps. The [frame trace](frame-traces.md) names the pipelines that slowed a frame down.

Two builds with the same name can bind different textures or vertex layouts. Compare `FragmentSignature` and `VertexSignature` to distinguish them. Each texture slot uses one bit in each of four 16-bit masks, from low to high for unfilterable, volume, multisampled and depth array textures. The vertex signature also includes the geometry layout. Read `Drawn` from the list after playing to find builds that no draw bound. A native cache hit has no new build record.

Run `dotnet run tests/shader-stalls.cs` to check that a loading screen draws on while pipelines build, and that a menu between lit frames, prepared weather, a turning camera and a change of antialiasing build nothing in play. [The web check](../tests/shader-stalls-web.cs) compares the exported game's prepared transitions with fresh native captures. [The route benchmark](progress/2026-12-27-scale-06-shaders.md) reports compile counts and frame times for Courtyard and Undercroft.

### Let the standard hosts do it

A project game overrides `Looks` and returns a scene for each new place, effect or character. `mantis play` and the web page prepare the opening picture and these scenes behind their loading bars. Every game gets the first part without `Looks`: one frame drawn at the start does not cover the frames after it, which have a history and moving shadows. With looks, the hosts then keep up to `KeptUploads`, by default 256 MiB, of uploads that no frame uses, so a mesh or image that leaves the view does not upload again when it returns. Captures, `mantis live` and headless tools skip it.

```csharp
public override IEnumerable<Scene> Looks(bool is3D, float aspect)
{
    foreach (int tick in new[] { 40, 280, 1960 }) yield return Preview(tick, aspect);
}
```

Showing every look at every start costs time that only the first start needs, because the next one finds the pipelines in the cache. Put the looks of the first minutes first and let `LooksEnough` become true after the last of them. `mantis play` and exported desktop games then stop there if an earlier start of the same build prepared all looks on this device and none so far needs a new pipeline. `KnowsLooks` and `RememberLooks` of the host keep that in the cache, for loading screens of your own. A new build, a new driver or a changed setting brings the full list back. `LooksDone` moves the loading bar meanwhile. The shaders of these looks go before the rest of the warm-up, and the game begins as soon as they are ready. The rest follows in the background while one plays. A plain look can ask for a program that a richer one of a later look also draws. The cache notes which programs the full list ended with, and the next start takes those, although it never shows the later look. Later starts of Night Parade show 28 of its 165 looks.

```csharp
public override bool LooksEnough => _look >= FirstHour;
public override float LooksDone => _look / (float)All;
```

To find the moments that need one, run `dotnet run tests/late-shaders.cs -c Release -- GAME`. It plays the recorded run of a sample and prints each tick that needs a new pipeline. [tests/spanbreaker-smoke.cs](../tests/spanbreaker-smoke.cs) does this for a whole race. If the looks need another state of the game, let a second instance that shares the drawing objects run ahead, as [The Crossing](../samples/Crossing/Game.cs) does. Watch for an effect that switches a feature of every lit program on and off. Spanbreaker's lightning did, and holding it at 0.00001 between flashes halved its shaders. A surface function that calls `sceneColor`, or a material with transmission, does the same: Oathbreaker keeps one mark in the scene that nobody sees, so its boot prints and mist need no second version of every shader.

### Look ahead during play

A game with chapters or levels does not know at its start all that comes hours later, and looking at everything there would take minutes. Override `Ahead`. The standard hosts call it after each picture of live play and prepare the look it sets. Do that while something else covers the picture, such as the page between two chapters, because preparing takes longer than a frame. After the last look the shaders of all of them build on other threads. `Building` says how many are left, so a game can stay `Waiting` until it is 0:

```csharp
public override bool Waiting => _page && (_looks != null || Building > 0);

public override bool Ahead(bool is3D, float aspect, out Scene? look)
{
    look = null;
    if (_looks == null) return false;
    if (_looks.MoveNext()) look = _looks.Current;   // null while a step only builds something
    else _looks = null;
    return _looks != null;
}
```

The hosts keep what the looks upload within `KeptUploads`, 256 MiB if you do not override it. A chapter whose looks need more loses the first ones before play begins, and its first picture sends them again: 360 MB in one picture of Madness, which keeps 1 GiB on a computer.

Leave the simulation alone there too, because captures, tests and replays never ask. [Madness](../samples/Madness/Game.cs) lets a second instance walk through the beats of the coming chapter while the player reads.

### Build the world in steps

A game that generates its meshes or reads many files in its first `Draw` freezes the page or the window until it is done. Override `Loading` and do that work there, a piece at a time. The standard hosts run it before the looks and keep the loading screen alive between the steps. Each yield says how much is done.

```csharp
public override IEnumerable<float> Loading()
{
    for (int i = 0; i < districts.Length; i++)
    {
        districts[i] ??= Build(i);
        yield return (i + 1f) / districts.Length;
    }
}
```

Aim for steps below 50 ms. Captures, headless tools and older hosts skip them, so `Draw` still has to build whatever is missing. Terrain and plants have their own steps: `TerrainGeometry.Get` prepares one tile, and `TerrainFoliage.Append` with a small number places a few tiles until `Waiting` is 0. [The Wilderness](../samples/Wilderness/View.cs) does both. `dotnet run tests/loading-steps.cs -c Release -- GAME` prints the longest steps and checks that the first picture stays the same.

The page hides its notice once the graphics card has finished the first frame. The uploads of a large scene would otherwise stall the first moment of play.

## Compiling in the browser

Chrome runs `createRenderPipeline` on the main thread of its GPU process. That thread also draws every other tab and the browser's own interface, so a scene that asked for dozens of programs on its first frame froze the whole browser, not only its own tab. The page now compiles with `createRenderPipelineAsync`, two to four pipelines at a time, and creates each shader module just before its pipeline.

A frame that needs a pipeline that is still compiling is held: its uploads reach the device, but the canvas keeps the previous picture. `GpuHost.HeldFrame` is true, and the page draws again once the pipelines are ready. While a scene loads, the notice counts the shaders. During play, films and games wait on their last picture when a new effect appears, and the premiere player keeps its clock and sound running. A held frame restarts the temporal, reflection and exposure histories, as a camera cut does.

`createRenderer` does this with `background: true`, which the page sets unless it captures. Its `settle(draw)` repeats a draw until a complete frame shows. Capturing pages and `createRenderer` without the option block as before, so every frame they read is complete. The desktop compiles where a pipeline is first used and stalls only its own window.

The page opens the device beside the download of the game, so the pipelines of an earlier visit compile while the runtime arrives and the game sets itself up. `openRenderer` in `webgpu.js` does this. A pipeline the game asks for joins the compile that already runs, or moves to the front of the queue. Recorded pipelines the game has not asked for stop at its first request and go on one at a time once the first complete picture is out, so they never hold it back. A browser without WebGPU says so before it downloads the game.

## What is cached

A pipeline is recorded as a recipe: the SHA-256 of its vertex and fragment WGSL and its fixed-function state, including the sample types of its bound textures. The recipe is the key. Specialized lit programs, project surface shaders and every engine pass are cached the same way, because each one is its own WGSL text.

| Host | Where | Default |
| --- | --- | --- |
| Desktop window | `~/.cache/Mantis/pipelines/<app>/<backend>-<vendor>-<device>/` on Linux, `~/Library/Caches/Mantis/...` on macOS, `%LOCALAPPDATA%\Mantis\...` on Windows. `index.json` holds the recipes, `shaders/` the WGSL by hash. | On |
| Offscreen desktop host: review captures, `profile`, tests | Same layout under `MANTIS_PIPELINE_CACHE` | Off |
| Browser page | IndexedDB database `mantis-pipelines`, per site origin: one record per game and adapter and one entry per WGSL text, so a new shader writes only itself | On for pages that present, off for capturing pages |

`<app>` is the entry assembly's name and a hash of the folder it runs from, so each game keeps its own cache. Every game's desktop host is called `Desktop`, so the folder tells them apart; a game moved to another folder starts cold. In the browser the folder of the page and the name in its `mantis-game` tag, which the export takes from the project's folder, tell games of one site apart. Records nobody opened for 90 days are dropped. Set `MANTIS_PIPELINE_CACHE` to a folder to cache in any desktop host, or to `0` to turn caching off. In the browser, pass `pipelineCache: false`, `{ keep: n }` or `{ defer: true }` to `createRenderer` in `webgpu.js`.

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
- `served` and `unused`: warmed pipelines a frame asked for at least once, and those it has not. Unused pipelines cost startup time for nothing so far.
- `prepared` and `preparedMs`: pipelines built by `BuildPrepared`, which `compiled` leaves out. A browser page counts them in both.
- `slowest`: the names and times of the eight slowest pipelines compiled at first use.
- `maxCompileMs` and `slowCompiles`: the longest single compile at first use, and how many took longer than a 60 Hz frame. The browser compiles asynchronously and reports neither.
- `deferred` and `pending`: whether the warm-up is deferred, and how many recorded pipelines it has yet to compile.

In the browser, `renderer.pipelines()` returns the page's counters and `renderer.flushPipelines()` waits until new recipes are stored. Recipes are written after a frame that created a pipeline, so a page that closes right after its first frames may lose them.

## Measure first use

[tests/pipeline-cache-smoke.cs](../tests/pipeline-cache-smoke.cs) draws a courtyard that adds one feature per step: lit materials, sun cascades, shadowed point and spot lights, ambient occlusion, screen reflections, temporal anti-aliasing, bloom, exposure and grading, depth of field, motion blur, fog with cloud shadows, rain and a project surface shader. The first frame of each step is the first use of that feature's pipelines. The test prints the time of each first frame with a cold and a warm cache on Lavapipe and on SwiftShader in Chromium. It also checks that a warm run compiles nothing and draws identical pixels, that an edited surface shader recompiles only its own pipelines, that the stale entries are pruned, that a changed driver stamp discards the cache, and that a run which prepares every step compiles nothing when it draws them.

Software rasterizers compile slowly, so they show the stall clearly, but they cannot qualify hardware. On a GPU, run the smoke test or compare `compiled` and `compileMs` in a profile of the first frames, cold and warm.

## Measure startup

`GpuHost.Startup`, the `startup` block of a frame profile and the receipts of `LoopHost` and `mantis play` split the time until the first usable frame:

- `processMs`: from process start to the host's constructor, which covers runtime start and game setup. Null in a browser.
- `deviceMs`, `pipelineCacheMs` and `hostMs`: from the constructor's start to the device, through opening the cache with its warm-up, and through the whole constructor.
- `firstDrawMs`, `firstDrawCompiled` and `firstDrawCompileMs`: the first submitted frame's `Draw` call, with its uploads and the pipelines it compiled at first use.
- `firstPresentMs` and `processToFirstPresentMs`: from the constructor, and from process start, to the first frame shown in the window. They include the game's work before its first draw, such as loading assets.

Set `MANTIS_STARTUP_FRAMES=N` to end `mantis play` after N frames reached the window. Its receipt then holds `measurements` for those frames: the median, p95, p99 and worst interval after the first one, and `stalls`, the frames longer than twice the median and a 60 Hz frame. Launch it three ways on the same machine: with a new cache folder in `MANTIS_PIPELINE_CACHE` (cold), again with the same folder (warm), and with `MANTIS_PIPELINE_CACHE=0` (no cache). In the browser, compare a fresh profile or `clearPipelineCache()` with a second load.

`MANTIS_PIPELINE_WARMUP=deferred` tries the alternative to the default eager warm-up on the desktop: the host opens without compiling, compiles a pipeline the first frames ask for where it is used, and compiles the rest of the recorded pipelines on other threads. A frame spends about 2 ms at most on handing them over and never waits for one it does not draw with. In the browser, pass `pipelineCache: { defer: true }` to `createRenderer` to start the page while the recorded pipelines compile in the background. Eager stays the default until hardware runs show that deferring improves readiness without moving stalls into play. `mantis play` and exported desktop games defer it too, because they have a loading bar: the window opens at once, the game loads while the recorded pipelines compile on other threads, and play begins when `PendingWarmup` is 0. With 260 pipelines on Lavapipe the first picture of the bar came after 3.7 seconds instead of 79. Set `GpuHost.DeferredPipelineWarmup` before the host opens to do the same behind a loading screen of your own.

Outpost at 960 by 540 with the standard preset, 20 frames, on Lavapipe under Xvfb:

| Run | Process to first frame | Host | Cache open | First draw | Compiled in first draw | Warmed / served / unused |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Cold | 3,955 ms | 122 ms | 13 ms | 3,401 ms | 10 | 0 / 0 / 0 |
| Warm | 2,979 ms | 1,036 ms | 953 ms | 1,496 ms | 0 | 11 / 11 / 0 |
| Deferred warm | 3,037 ms | 110 ms | 11 ms | 2,493 ms | 10 | 0 / 0 / 0 |
| No cache | 3,132 ms | 101 ms | 1 ms | 2,646 ms | 10 | 0 / 0 / 0 |

The cold run was 60 frames at the same settings. The table shows the second warm launch; the first took 3,427 ms to its first frame. Outpost's first frame asks for every recorded pipeline, so a deferred warm-up has nothing left to compile in the background and behaves like no cache. Software Vulkan compiles slowly and draws a frame in about 0.8 s here, so these runs check the counters, not hardware startup. The 1920 by 1080 hardware comparison asked for in [#132](https://github.com/TorstenDittmann/mantis/issues/132) still needs a GPU.

## Limits

- Warm-up moves the compilation to startup. It uses the same threads as `BuildPrepared`, but the host still opens only when all are ready. A game that has used many pipelines takes longer to open. On Lavapipe, 37 pipelines take about 3 seconds.
- wgpu-native does not expose the driver's own pipeline cache data, so the desktop cannot reuse compiled machine code across runs. Drivers that keep their own shader cache, such as Mesa and NVIDIA, add to the saving.
- The first run on a device, and the first visit to a site, are always cold. [Prepare](#prepare-what-a-game-will-need) moves their compilation to a loading screen.
- Two processes of the same game on the same device share a folder. The index is written atomically, and the last writer wins.
