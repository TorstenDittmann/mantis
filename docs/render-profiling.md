# Profile a project frame

Use the same game revision, seed, replay, view, resolution and quality when comparing two runs. Check the tick and game state before comparing timings. On a machine without graphics use the [headless benchmark](iteration.md) for build and replay timings or the [geometry audit](geometry-audit.md) for per-draw triangle counts and static mesh diagnostics. Rendering requires Vulkan, Metal or Direct3D 12 on the desktop, or a browser with WebGPU. Software rendering is useful for finding missing passes and stale frames. Hardware qualification needs device measurements.

## Choose quality

| Preset | Shadow map for lit scenes | Antialiasing |
| --- | --- | --- |
| `auto` | Host default | Host default |
| `review` | 1024 × 1024 | Off |
| `standard` | 2048 × 2048 | Off |
| `cinematic` | 2048 × 2048 | Request multiple samples |

These presets currently control shadows and multisampling. The [long-term rendering targets](high-end-3d.md#quality-tiers) include additional features. The native host tries 4 samples, then 2, then 1 for lit color passes. The browser chooses a sample count for the default framebuffer at context creation. With [post-processing](render-graph.md) enabled, it requests a compatible sample count for both color and depth, falling back to one sample if needed. Read `quality.samples` for the actual count. One sample means no multisampling. A frame without lighting reports `shadowSize: 0`. Browser render resolution can still adapt during playback: the canvas keeps its size and the world's scale follows the frame budget. Use fixed tick links, or `?budget=off`, and record the canvas pixel dimensions and `quality.renderScale` for image comparisons.

Omitting the preset preserves the original defaults. Native auto uses a 2048 shadow map and considers the driver and `MANTIS_MSAA`. It does not multisample a scene with [temporal anti-aliasing](temporal-antialiasing.md), which smooths the same edges. A game can decide for itself with `LoopOptions.AntialiasLitScenes` or `GpuHost.AntialiasLitScenes`, which then holds for every lit scene and turns the adaptation below off for `LoopHost`. On a software renderer, `MANTIS_MSAA=auto` makes the choice hardware gets, for tests. In a window, auto also watches the presented frames. [Dynamic resolution](dynamic-resolution.md) lowers the world's render scale first, down to half of each axis by default, and raises it again when the view gets cheaper. If the scale is at its minimum and the median of 90 frames still misses the frame budget by 5 % (about 17.5 ms at the default 60 fps budget), it drops multisampling to the next supported count and says so on standard error. WebGPU offers 4× or none, so this turns multisampling off. Captures, sequences, benchmarks and explicit presets never adapt. A set `MANTIS_MSAA` keeps the sample count fixed, and `MANTIS_FRAME_BUDGET=off` keeps the scale at full. Browser auto uses a smaller map for low-power playback and requests antialiasing for films. Explicit presets override those choices. Game state, tick rate and recorded inputs are independent of quality.

## Native CLI or MCP

Build the CLI in Release. From the checkout, run the following with a Vulkan or Metal device, including an offscreen software Vulkan implementation on Linux.

```sh
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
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
| `passes.*` | `cpuMs` within submission averaged across the pass’s own `frames`. An absent pass is null. This includes depth, camera views, motion, occlusion, splats, accumulation, resolve and atmosphere when active. Accumulation includes resolve. |
| `waitMs` | Time blocked waiting for the offscreen queue to become idle |
| `worstTick` | Simulation tick of the first occurrence of the longest measured frame |
| `gpuStageSamples` | Distinct measured source frames per stage. Repeated polls and warmup draws are excluded. A short run can end before the last results arrive. |
| `totalLocalLightBytes` | Logical bytes of light records and cluster lists. Separate from the existing geometry counter `totalUploadBytes`. Neither measures physical queue traffic. |
| `gpuStages` | GPU milliseconds of each stage's render passes, averaged over the frames that reported them. `compute` covers work outside render passes such as culling, the depth pyramid and skinning. A pass counts only its time after the previous pass ended, so the stages and `gpuBetweenMs` add up to the frame's GPU span |
| `gpuBetweenMs` | GPU milliseconds between the first and the last timed pass in which none ran: copies outside passes, barriers and waits. Null until a frame had every timestamp |
| `gpuOverlaps` | GPU milliseconds of each stage's passes that ran before the previous pass ended. `gpuStages` leaves them out. If a stage grows after an earlier one got cheaper and its overlap shrinks by as much, its own work did not change. A stage of many small passes adds the wait of each, so its overlap can exceed the frame |
| `gpuLoss` | Share of the timed frames, from 0 to 1, in which a pass of the stage lacked a GPU timestamp. The stage's time comes from the other frames, and is null when there were none. Do not add up `gpuStages` when a stage is null |
| `passes.*.gpuMs` | The same GPU time for that pass. The accumulation entry adds the resolve. |
| `gpuStatus`, `gpuReason`, `gpuTickNs` | How GPU times were measured, why they are missing, and the length of one timestamp tick |

The total frame includes the wait. Do not add pass times or upload time to submission time. Queue waits include synchronization and cannot establish GPU execution time.

On a device with WebGPU timestamp queries, the desktop host times every pass while it profiles: each pass writes a timestamp at its start and end, attributed to its frame stage. Once the GPU has finished the frame, a second small command buffer copies them into a mapped buffer. Metal can return an old or empty end for the last pass when [the frame's own command buffer reads them](https://github.com/gfx-rs/wgpu/issues/11237). The results arrive a few frames later, so measuring never waits for the GPU, and each frame reports times from a recent earlier frame. Compute passes are timed the same way and count as `compute`. Copies outside passes are not timed on their own. `gpuBetweenMs` holds them, with every other pause between passes. Metal sometimes leaves a timestamp out. That stage then reports null. Other complete stages of the same frame still count. `gpuLoss` is the share of frames in which that happened. Tile-based GPUs such as Apple's begin a pass while earlier passes still shade, so each pass counts only the time after the previous pass ended. Otherwise a chain of post-processing passes would count the same wait once per pass. wgpu-native does not say how long a tick is, so the host calibrates it: over at least half a second of frames, the GPU ticks between the first passes of two frames are compared with the CPU time between their submissions. `gpuTickNs` is the result, 1 where the backend counts nanoseconds. `gpuStatus` is `timestamps` once times arrive, `calibrating` while a profile is too short to fix the tick, and `unsupported` when the device has no timestamp queries. Then `gpuMs` is null and `gpuReason` says why. Benchmark at least 60 frames for GPU times.

For a macOS window, the native renderer allows three outstanding frame submissions. It waits for
the oldest before recording a fourth, even when the window is covered and Metal offers no drawable.
This time is part of `submissionMs`. To measure throughput, drain queued work at the boundaries of
a complete route and check that the window stayed visible. An individual submit time cannot tell
you when the display showed that frame.

On Windows and Linux, `MANTIS_SUBMIT_THREAD=1` finishes, submits and presents window frames on a thread of its own, so the game can record the next frame meanwhile. It is off by default. It holds one frame at a time, and an error in a frame is reported with the next one. `submissionMs` then leaves that work out.

The offscreen benchmark cannot show stutter. To find out why a window or a page missed a frame, record a [frame trace](frame-traces.md).

## Measure while somebody plays

Start a window with `MANTIS_GPU_TIMES=1`, also an exported game. When it closes, its receipt holds `gpuStages`, the average milliseconds that each stage cost the graphics card.

## Inspect one frame

For a frame at tick N greater than zero, start at N − 1 and request one measured frame. Use the actual returned tick if the game ended or the replay wrapped. A single measurement is useful for diagnosis. Use a longer run for percentiles.

```sh
dotnet "$cli" benchmark --project samples/Glasshouse --quality review --tick 479 --frames 1 --width 640 --height 360
```

In an MCP project session call `profile` with `{"tick":479,"frames":1,"width":640,"height":360,"quality":"review"}`. Inspect `measurements.lastFrame`. Longer runs keep the final frame and report averages separately. Serialization happens after timing stops. The native capture, sequence and benchmark receipts report the final draw’s `stages`, live `targetCount` and cumulative `targetReleases`.

Compare the following fields in the native last frame and the browser’s `window.mantisProfile`.

| Field | Meaning |
| --- | --- |
| `tick`, `width`, `height`, `viewProjection` | Replay position, actual pixel dimensions and 16 world-camera floats in System.Numerics order from M11 through M44. HUD draws use identity. |
| `stages` and `passes` | The ordered [render plan](render-graph.md) and submitted work. `opaque` uses the existing `color` key, and `hud` uses `overlay`. |
| `drawCalls`, `triangles` | Indexed triangle triples multiplied by instance count per submission, including repeated shadow draws. A full-screen post triangle adds one of each. Clears, resolves and blits do not count. These totals include geometry that fails depth tests. |
| `culledInstances` | Instances that [block culling](visibility.md#instance-blocks-per-pass) left out, summed over every pass and cascade. Zero with `MANTIS_CULL_INSTANCES=0`. |
| `uploadedBytes`, `geometryBytes` | Upload payload and active geometry buffer bytes, including explicit preload requests for this draw. Excludes uniforms and internal driver copies. |
| `sharedBuffers`, `sharedChunks`, `sharedChunkBytes` | Geometry buffers that are parts of larger GPU buffers, how many larger ones hold them, and the bytes of those with their free room. Draws with buffers in the same larger one keep it bound. |
| `uploadCacheBytes`, `uploadCacheHits` | Extra bytes charged to the [inactive upload cache](visibility.md#loading-the-next-view) and resources it restored without a transfer this frame. |
| `depthIndexBytes` | Extra index buffers included in `geometryBytes` when `GpuHost.ReuseDepthVertices` is enabled. Depth, motion and shadow draws can reuse identical positions across seams in static meshes. |
| `pinnedBytes`, `streamedBytes` | Buffers of meshes out of the scene that [gave up their CPU copy](mesh-memory.md#drop-the-cpu-copy) without a reload function, not part of `geometryBytes`. Bytes that [streamed areas](mesh-memory.md#stream-an-area) uploaded with this frame, part of `uploadedBytes`. |
| `hdrOutput`, `hdrOutputReason`, `hdrHeadroom` | Whether the frame went to an [HDR screen](hdr.md#show-highlights-on-an-hdr-screen), why not, and how many times brighter than white it could get. |
| `motionInDepthPass` | True when the [camera depth pass](temporal-antialiasing.md#share-camera-depth) also writes motion. Count the work under depth. The logical motion stage then submits zero draws. |
| `separateMotion` | Why the camera depth pass could not write motion although the game asked for it, with the batch to blame. Absent when it could. |
| `skinnedParts`, `skinnedVertices`, `skinsCulled`, `skinBytes` | [GPU skins](animation.md#skin-on-the-gpu) deformed this frame and their vertices, new or changed skins that no pass could see, whose palettes were not uploaded either, and the resident deformed vertex buffers, including the previous frame's copy for motion vectors. Bind vertices and weights count in `geometryBytes`. |
| `liveLight` | Probes of [live indirect light](live-light.md#what-it-costs), updated ones and their rays this frame, probes that still improve, traced objects and triangles, and buffer bytes. Absent without live light. |
| `textures.environmentBytes` | The live [environment atlas](environment-lighting.md) in RGBA16F bytes. Zero when no map is bound. |
| `textures.atlasBytes` | The live RGBA8 scene atlas. |
| `textures.materialBytes` | [Independent material textures](surface-maps.md), including resident mip levels. Color and data bindings use separate storage. |
| `textures.targetCount`, `textures.targetBytes` | Host-owned render attachments and estimated storage using eight bytes per sample for RGBA16F and four for RGBA8 and depth, including multisample storage. Excludes the window swapchain or canvas texture, driver padding and pending releases. |

Read `localShadowFaces` for the additional [point and spot light projections](local-lights.md#budget-shadows) `localShadowRedraws` for the ones drawn this frame, and `localShadowsDropped` for lights in view that asked for a shadow and exceeded `Scene.LocalShadowBudget`. Shadow pass timings and draws include the redrawn local faces. With [cascaded sun shadows](sun-shadows.md), `shadowCascades` is the active count and `passes.shadow.cascades` lists `drawCalls` and `triangles` for each cascade in atlas order, with `redrawn` and `cachedTriangles` for [cached static casters](sun-shadows.md#cache-static-casters). `passes.depth` reports the camera depth prepass for contact shadows, occlusion or reflections, and its stage name is `depth`. Fog, depth of field and soft edges alone read the opaque pass's depth, so their frames have no `depth` pass. `passes.atmosphere` reports the [fog march](atmosphere.md), and `atmosphereSteps` its samples per pixel. The browser adds these keys only when the stage runs. The local depth atlas contributes to target memory only while at least one such face is active.

`localLights` reports the [light clusters](local-lights.md#light-many-lamps) of the frame: `count`, `visible`, `assignments`, `peakPerCluster`, `overflow`, uploaded `bytes` and the CPU `buildMs`, which submission time includes. It is null in the browser before the first lit frame. The native benchmark also summarizes the measured frames in `measurements.localLights` with the mean `buildMs`, the largest `visible`, `assignments` and `peakPerCluster`, and `overflowFrames`.

`pipelines` counts pipeline creation since the host started: `warmed` and `warmMs` for pipelines the [pipeline cache](pipeline-cache.md) compiled while the host opened, `hits` for pipelines it served, `compiled` and `compileMs` for pipelines compiled when first drawn, `prepared` and `preparedMs` for those built [ahead of time](pipeline-cache.md#prepare-what-a-game-will-need), and `slowest` for the names of the slowest first uses. A frame that is slow only the first time an effect appears usually shows a rise in `compiled`. `cache` is false when caching is off, and `invalidated` says why a stored cache was discarded.

Read `worldFormat`, `hdrStatus` and `hdrReason` on the last frame for the actual [HDR path](hdr.md). A fallback frame uses RGBA8 and ignores the exposure request.

These sizes describe engine-owned resources. Physical residency and device-wide memory pressure require vendor tools. To inspect the initial plan without a graphics device, run `mantis check --project samples/Glasshouse` or call MCP `check` and read `renderGraph`.

### Follow an upload

Read `measurements.lastFrame.transfers` in CLI and MCP reports or `window.mantisProfile.transfers` in the browser. The native benchmark adds the same counters across measured frames in `measurements.totalTransfers`. These counters describe different steps for the same data. Adding the rows would count some bytes several times.

| Counter | What it measures |
| --- | --- |
| `bufferBytes`, `textureBytes` | CPU payloads before padding. Texture sizes count texels or compressed blocks. Uniforms have their own counter. |
| `stagingBytes`, `stagingChunks` | Used portions of staging buffers, including alignment gaps, padded rows and readback markers. |
| `uniformBytes`, `uniformWrites` | Bytes and calls for uniform buffers, including alignment and zero-filled slots. |
| `queueWriteBytes`, `queueWrites` | WebGPU `writeBuffer` bytes and calls. Native staging uses mapped memory, so only uniforms count here. The browser also writes staging chunks through the queue. |
| `uploadCopyBytes`, `uploadCopies` | Copies from staging to device resources. Buffer copies round up to whole words. Texture copies exclude row padding. A readback completion marker adds four bytes. |
| `deviceCopyBytes`, `readbackBytes` | Separate counts for copies between GPU resources and payloads read back to the CPU. Timing queries use private buffers outside these counts. |

To find the source of a change, check `instanceUploadBytes` and `paletteUploadBytes` within the logical upload total. Light data is separate. `localLights.mainBytes` covers the main camera, `viewBytes` follows scene camera order and `reflectionBytes` follows updated reflection faces. Each entry in `paneBytes` includes all cameras in that pane. Even a frame with unchanged geometry can write uniforms or update light clusters.

## Resident draws

[Resident scenes](visibility.md#resident-scenes) expose the following fields when the GPU path is active. `drawCalls` includes every indirect command, even one with zero survivors. A camera page can issue a command for each of depth, colour and motion. `residentCandidates` counts source instances once per page, including mutually exclusive detail levels.

| Field | Meaning |
| --- | --- |
| `indirectDrawCalls` | Number of indexed indirect commands across the frame. |
| `residentScratchBytes` | Extra storage for compacted instances, attributes, visibility masks, draw arguments and hierarchical depth, plus the copies of instances and block records that all pages of a list share. The shared buffers keep room for as many pages as were ever loaded together, which is not included. Source buffers, block records, ancestor ranges and camera data are in `geometryBytes`. |
| `hierarchicalDepthBytes` | Portion of resident scratch used for the [depth pyramid](visibility.md#hierarchical-depth). Zero when inactive. Eight rounded-up levels plus a 72-byte header use 1,921,100 bytes at 1600 × 900. |
| `residentVisible` | Number of surviving main-camera instances, or null without readback. |
| `viewScratchBytes` | Live compact outputs for [secondary cameras](visibility.md#secondary-cameras), included in `residentScratchBytes`. |
| `viewIndirectDrawCalls` | Indirect commands in the views pass, including empty commands. |
| `viewVisible` | Instances in secondary indirect draws, counted separately for each camera. Null without native count capture. |
| `viewCullingMs` | With frame profiling, CPU time selecting secondary resident pages for compaction and finding direct runs. Included in submission time. Shared compute recording is part of upload time. |
| `shadowScratchBytes` | Portion of resident scratch used for [light lists](visibility.md#resident-shadow-casters). Lists can stay allocated on a cache hit. |
| `shadowIndirectDrawCalls` | Subset of indirect commands issued to sun and local maps. |
| `shadowCandidates`, `shadowVisible` | Source and surviving instances for issued indirect shadow draws, counted per light view. The survivor count requires native readback. |
| `trianglesIncludeIndirect` | When false, frame and pass triangle totals and the culled instance counter cover direct work only. |

Compare `GpuHost.GpuDriven = false` with the default on the same placements. For native workload counts only, set `GpuHost.CaptureResidentCounts = true`. It copies the counts into one transfer buffer and waits for them. Leave it off when timing frames. Browsers never block for this readback. GPU render-stage timestamps exclude the compute passes, so compare end-to-end frame times too.

For [cached sun shadows](sun-shadows.md#reuse-unchanged-tiles), `layeredSunDepth` means the sun atlas has two layers. `movingSunDepth` means lighting samples both this frame. `reusedSunDepth` means the sun needed neither a copy nor a draw. Local lights can still contribute draws. `staticCascadeCopyBytes` measures requested copies and `staticCascadeBypassed` indicates a full redraw after repeated invalidation. Enable native count capture before warming the cache to include indirect triangles in `cachedTriangles`. Enabling it later forces a refill.

## Browser

Serve the [exported project](projects.md) over HTTP and open `?tick=68&quality=review&profile=1`, or [load the published Outpost build](https://brilliant-wind-f8de.yeet.page/outpost-973caa09d85c/index.html?tick=68&quality=review&profile=1). Step once to tick 69. A browser agent can wait for and inspect that frame with Playwright.

```js
await page.waitForFunction(() => window.mantisProfile?.tick === 69);
const report = await page.evaluate(() => window.mantisProfile);
```

Each report represents one browser draw. `simulationMs` accumulates simulation and seek calls since the previous draw, including audio callbacks. A redraw can advance zero ticks or many. Initial configuration and trace verification are excluded. `submissionMs` covers buffer updates, pipeline setup and WebGPU calls. Pass CPU times are nested inside submission. `recordAllocatedBytes` counts allocations on the managed thread during `GpuHost.Draw`, excluding the game’s scene construction, profile serialization and JavaScript heap. Browser clocks can round short durations to zero.

The browser runs the desktop's C# renderer, so a report has the same fields as the native `lastFrame`, without `sceneMs`. Omit `profile=1` for regular play.

With `profile=1` the browser times render and compute passes too, if it and the adapter offer `timestamp-query`. Each report carries the newest times that have arrived, usually those of the draw before or a few draws earlier. `gpuSourceFrame` and `gpuSourceTick` name that draw.

| Field | Meaning in the browser |
| --- | --- |
| `gpuStatus` | `timestamps` once times arrive, `pending` before that, `unsupported` without timestamp queries |
| `gpuReason` | Why there are no times, or null |
| `gpuTimedFrames` | Draws whose timestamps have arrived since the page opened. Up to eight can wait for the GPU, and draws beyond that are not measured |
| `gpuTickNs` | Always 1, because WebGPU defines timestamps in nanoseconds. Nothing is calibrated |
| `gpuStages` | Milliseconds per stage, with `compute` for passes outside the plan. Null means not measured. Zero is a measurement |
| `gpuUnmeasured` | What no timestamp covers: copies. They are part of `gpuBetweenMs`, like other pauses between passes |

Browsers may round timestamps. Chrome rounds them to about 0.1 ms, so a short pass often reports 0. Average many draws, or turn on `chrome://flags/#enable-webgpu-developer-features` while testing for [finer times](https://developer.chrome.com/docs/web-platform/webgpu/developer-features). The page never waits for the times: it draws on and reads them once the GPU has finished. Compare `submissionMs` with and without them in `dotnet run tests/gpu-timing-smoke.cs`, which also checks that every result belongs to the draw it names.

## Windows on a sleeping display

Without display sync, a window whose screen is in standby can wait 475 to 870 ms for its next image, as measured on Windows with an RTX 5050 laptop. The [frame trace](frame-traces.md) counts that as `acquire`. Nothing is wrong with the game, but the averages of the run are useless. Keep the screen awake while you measure, or measure offscreen with `mantis benchmark`.

## Vertex reuse

The GPU keeps the results of recently shaded vertices and reuses them when the next triangle shares a vertex. Meshes from exporters and generators often list triangles in an order that defeats this, so the same vertex is shaded two or three times. The desktop and browser hosts therefore upload the index buffer of each lit 3D mesh with at least 64 triangles in vertex cache order. They use Tom Forsyth's linear-speed algorithm. Every triangle keeps its corners and winding, and the mesh's own `Indices` array does not change.

Order still decides which of two coplanar triangles of one mesh wins a pixel. So meshes drawn in the overlay, transparent or accumulation passes, and every mesh in an unlit scene such as a 2D game, keep the game's order. Ordering costs about 0.3 ms per thousand triangles on the CPU, once for each index array. The ordered copy stays cached while the array lives.

In a window, a frame orders at most 16,384 new triangles before it draws, or 1,536 in a browser. Larger meshes are drawn in the game's order first. A worker orders them, or in a browser every frame orders for 2 ms, and then the host uploads their index buffer a second time. A game that builds meshes on its own workers can call `Mesh.Prepare` there, and the first upload is already in order. A host without a window, such as the one behind `mantis capture`, orders everything before it draws, because a saved picture must not depend on how fast the computer is. `GpuHost.OrdersLater` changes that.

A mesh that called `MarkVerticesChanged` keeps the game's order, because it often comes with a new index array as well and would pay that cost each time. Cloth, soft bodies and posed meshes hold one index array for good, so the renderer still orders theirs once.

On First Light's gorge shot (RTX 5050 Laptop, 1280x720, 4x MSAA, 600 frames from tick 1500), ordering saved about 0.72 ms of GPU time per frame: 0.31 ms in the opaque pass, 0.31 ms in shadows and 0.11 ms in the depth prepass. The first frame took about 0.6 s longer. A capture of tick 1500 changed 182 of 921,600 pixels, by at most 20 of 255.

## Regressions

- [Five-stage fixture](../tests/framegraph-smoke.cs) checks submitted work and attachment sizes on both backends, including instanced draws, a post triangle and pass removal.
- [Native MCP](../tests/commands-smoke.cs) checks the three presets, verifies the PNG receipt and compares a profiled run to a capture of the archived tick.
- [Browser commands](../tests/command-web-smoke.cs) verifies actual samples, pass reports and the same snapshot at tick 69 on each preset.
- [Route checks](route-checks.md) benchmark every segment of a showcase route at two revisions and name the first stage that grew.

See [testing](testing.md) for the host commands.

### Matching a GPU sample to a draw

In a desktop benchmark, read `lastFrame.gpuSourceFrame` and `gpuSourceTick`, or the same fields of the browser's `mantisProfile`, before comparing GPU stages with CPU work. The source frame uses the zero-based trace index. A host that never calls `Trace.Stepped` leaves its tick at zero. Both identifiers are null before calibration. Bit `1 << (int)stage` in `gpuPlanMask` identifies a planned stage on that draw. The same bit in `gpuStageMask` identifies a submitted timestamp query, even if a timestamp was missing. Compute can run outside the plan.

On the Gaslight route, the check saves what each host measured of the same tick under `desktopGpu` and `browserGpu`: status, stages, tick length and the frame on which the result was read. The report counts frames with usable samples independently for each host. Pending and uncalibrated frames have no measured time.

A desktop receipt keeps the native assembly ID in `rendererBuild`. Compare `rendererModules` for individual Native, Graphics and Gpu module IDs, including rebuilds at the same commit. `sourceRevision` identifies the engine commit when known, including the revision supplied by a packaged SDK. Otherwise it is null. The [hardware reference tool](hardware-references.md) accepts matching legacy records and rejects mixed formats.

`peakWorkingSetBytes` measures peak resident process memory. On macOS a missing .NET measurement falls back to the operating system's `getrusage`. If neither sampler returns a positive value, the report gives null and an explanation in `peakWorkingSetReason`. Keep this metric separate from resource sizes and GPU residency.

### Comparing browser queue limits

On an ordinary exported game or film, compare `?queue-limit=1` with `?queue-limit=2` at the same resolution, quality and replay. Two is the default. The embedded premiere uses its own scheduling. Read `window.mantisRenderer.queueLimit`, `inFlight` and `window.mantisFrameTrace()` during playback. Record skipped draws, input latency, memory and frame intervals separately. A draw delayed by the queue must leave simulation progress unchanged.
