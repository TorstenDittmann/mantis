# Redline Rally through the Mount Hood forests

[Play the browser build](https://brilliant-sun-c9fc.yeet.page/) · [Driving and build guide](../../samples/Redline/README.md) · [Previous six-stage results](2026-12-29-redline-cascades.md)

Choose **Mount Hood**, then **West Ascent**. From the opening menu tap A, release it and hold W. This is the 13,635 m stage used for the full run. The player still opens in Casual with cockpit view. Its adaptive scaling remains separate from the fixed-resolution benchmark.

## What changed

- The earlier distant forest was separate from trees lining the road. [PineLod.cs](../../samples/Redline/PineLod.cs) now places each roadside fir once per cell, also when the detailed road has yet to be built. The tree follows the same placement, colour and scale at each distance. The far version is a masked silhouette fitted to the scan. Nearby variants use the existing species meshes. Distances vary with placement and graphics preset. High keeps a 745 m distant horizon and 266 m detailed road. There is no extra transparent pass for a transition.
- A stable hash of station, side and layer removes roughly one in seven plants from the Mount Hood background, ferns and grasses. The random placement stream is unchanged. The collision trees and timing routes keep their locations. Extra distant crowns fill previously bare gaps, so the density change applies to the extended forest. Some views in the older build had fewer trees visible.
- [Timberline.cs](../../samples/Redline/Timberline.cs) retains the opening cells for all six stages. The approach to a new cell prepares its trees and then its terrain in different frames. Sparse ground strips use the detailed mesh's actual boundary samples, texture coordinates and normals. The bank width checks are shared by a whole row. Both detailed banks share one indexed mesh. Small roadside objects advance in five-metre strips. A lower-detail fern keeps connected fronds.
- The browser WebGPU bindings reuse a typed word view for dynamic offsets until the WebAssembly heap changes. Static bind groups use the overload without an offsets array.
- Texture workers can start low-priority downloads as soon as the asset index arrives. Dedicated large-texture workers prioritise the 4096-pixel surfaces. The [prewarm tool](../../tools/redline-prewarm.cs) keeps just the two atmosphere programs after testing a ten-program bundle. Packaged recipes describe pipelines and shaders. They contain no device-specific binaries or browser history.
- Redline refills its audio queue before encoding a frame. A new key or pointer press requests 168 ms of reserve for 50 ms. The impact reserve still lasts 850 ms. The usual lead rises from 108 to 128 ms, a 20 ms latency tradeoff. After an underrun, the queue gradually gives up extra lead every five stable seconds. The short worklet fallback remains a last resort.

## A complete West Ascent run

Edge 159.0.4402.78 on NVIDIA Blackwell with hardware WebGPU at fixed 1920 × 1080 High. The local run used a virtual gamepad, Casual handling, Lynx RS, cockpit and audio. The car finished 13,635 m in 403.63 s of measured driving, with 0 hits and 0 recoveries. Frame rates count renderer frame changes observed by browser callbacks. They include browser scheduling and do not measure GPU execution time or monitor presentation.

| West Ascent | Local ready (s) | Observed FPS | p95 gap (ms) | Worst gap (ms) | Textures at GO |
| --- | ---: | ---: | ---: | ---: | ---: |
| Earlier short test | 31.66 | 46.85 | 30.6 | 110.2 | 46/46 |
| New opening window | 31.57 | 48.99 | 30.9 | 102.9 | 46/46 |
| New full stage | same run | 49.90 | 29 | 142.5 | 46/46 |

Only the first two rows cover the same window, 22 s including countdown with timing from the first driving tick. The previous report measured that run before moving the route map into startup. These are single trials. There is no earlier full West Ascent result on the previous release.

The browser recorded 20,142 observations and 49.9 renderer submissions per second. The median gap was 19.2 ms and p99 was 34.2 ms. 18.9% of gaps met the 16.67 ms budget. 262 exceeded 33.33 ms, including 3 over 100 ms. **Stable 60 FPS remains unmet.** The worst gap ended around 2210 m. There were gaps over 50 ms in 12 of 137 sections. The browser reported 0 intervals with a held draw. WebAssembly heap capacity at checkpoints was 343.5 MiB. GPU allocations, browser process memory and the live managed heap are separate.

| End distance (m) | FPS since last checkpoint | Additional underruns | Textures applied |
| ---: | ---: | ---: | ---: |
| 1,000 | 49.73 | 0 | 46 |
| 2,000 | 51.39 | 0 | 46 |
| 3,000 | 51.52 | 1 | 46 |
| 4,000 | 49.22 | 0 | 46 |
| 5,001 | 47.84 | 0 | 46 |
| 6,000 | 50.07 | 0 | 46 |
| 7,000 | 51.62 | 0 | 46 |
| 8,000 | 50.68 | 0 | 46 |
| 9,000 | 49.32 | 0 | 46 |
| 10,001 | 49.11 | 0 | 46 |
| 11,000 | 49.95 | 0 | 46 |
| 12,001 | 49.70 | 0 | 46 |
| 13,000 | 49.38 | 0 | 46 |
| 13,635 | 48.71 | 0 | 46 |

An earlier instrumented opening with denser vegetation spent 15.73 ms on average in browser CPU submission across 90 samples. Profiling adds overhead. The next investigation should separate WebAssembly scenery work, command submission and GPU passes at the slow sections above. The benchmark now logs a maximum per 100 m and optionally streams kilometre checkpoints to standard error.

## Switching and sound

The test injects main-thread draw timers into a separate local copy in memory. These are worst **draw times**, a different metric from stage frame gaps. All 45 changes recorded zero held draws and zero audio underruns. The previous sequence reported one underrun with 192 missing frames on first selection of Mount Hood.

| Action | Count | Previous worst (ms) | New worst (ms) |
| --- | ---: | ---: | ---: |
| Camera | 31 | 59.0 | 51.9 |
| Car | 5 | 25.7 | 22.9 |
| Stage | 9 | 97.0 | 82.2 |
| Separate guardrail tests | 3 | 30.6 | 32.0 |

The three guardrail tests used the Lynx RS on Timber Pass in cockpit and chase. All three recorded zero held draws and zero audio underruns. The lead rose to 168 ms at contact and returned to 128 ms afterwards.

In the long West Ascent drive, the mixer reported one shortage at the 2,223 m sample. The same one-second sampling window contained the 142.5 ms gap at 2,210 m. The fallback covered all 1,152 frames (24 ms at 48 kHz) and the lead returned to its normal value. This uses sound from the recent past. Even with complete coverage, a repetition or change of tone can be audible. There were no shortages in the opening window. The previous short run needed 64 fallback frames.

## Startup and published checks

Local West Ascent menu readiness moved from 31.66 to 31.57 s. In the separate switch harness it went from 30.73 to 32.32 s, including 3.52 s setup, 16.86 s scene preparation and 11.63 s waiting for pipelines. The controls still have a long wait. These results do not establish a consistent startup gain. In two cold local trials the same thinner forest with ten prewarmed programs took 36.90 s with limited concurrency and 39.50 s when deferring the extra work until the assets arrived. We kept the two-program version.

The adaptive build on yeet.page reached the menu in 37.48 s in one fresh Edge desktop session on this connection, compared with 39.53 s previously. It had 39/46 full-size textures applied on entry (previously 7/46) and 46/46 with zero misses by the end. The tour visited the map, selected the Strada 400, started each Mount Hood route, paused, resumed and changed cameras. It recorded zero page errors. The first reported audio shortage was between the map and South Traverse cockpit checks. The worklet covered all 3,456 frames (72 ms). The previous tour had two shortages totalling 1,152 frames. The new one was longer despite the lower event count. No further shortages were reported through East Divide and West Ascent. The audio probe checked that the browser received nonzero, bounded samples. It cannot confirm the sound at the speakers.

The hosted 844 × 390 landscape touch emulation passed route selection, camera, pause and resume. This checks input and layout only. A phone GPU was not tested.

## Geometry comparison

Matched 1440 × 810 native High frames, same Lynx replay, blur disabled. The middle column of triangle counts includes all new distant tree positions, before reducing density. The new coverage can cost more triangles than the old forest even with fewer batches. The replay counts include other geometry in the same scene.

| Location | Earlier calls | Final calls | Earlier triangles | Before thinning | Final triangles |
| --- | ---: | ---: | ---: | ---: | ---: |
| West 57.69 m | 451 | 449 | 2,534,266 | 2,659,619 | 2,536,894 |
| West 553.68 m | 367 | 358 | 2,668,523 | 2,707,439 | 2,557,786 |
| West 7,501.78 m | 376 | 366 | 2,749,777 | 2,813,635 | 2,716,315 |
| South 18.46 m | 529 | 514 | 3,223,250 | 3,273,854 | 3,194,032 |

Matching roots addresses disappearing trees and changes of position when detail streams in. Branch shapes, shadows and roadside detail can still change in steps. A still comparison cannot establish how noticeable those changes are in motion.

## Regression checks

- Full Release build completed with zero warnings and errors. 2,838 tests passed. The optional Pillow conversion test skipped by default also passed when enabled separately. The Sculta check rebuilt 120 models across 39 samples with no differences.
- The rendering audit exercised 210 car, stage and camera combinations, 30 mirrored cockpit views and unchanged driving states as settings changed. The Mount Hood check matched 41, 39 and 41 roadside tree roots on South, East and West across viewing distances.
- Redline smoke, audio and physics checks passed, including all 30 car and stage combinations. The packaged worklet passed simulated render stalls of 124 ms on the road, 156 ms during selection and 145 ms on impact at 44.1, 48 and 96 kHz. Synthetic checks exercise the queue under controlled delays. Live device scheduling varies.

## Reproduction

Use .NET 11 and a fresh export directory. Follow the [sample build steps](../../samples/Redline/README.md#build) for the CLI and use hardware WebGPU in Edge.

```sh
dotnet build -c Release
dotnet test -c Release --no-build
dotnet run tools/sample_models.cs -- --check
dotnet run -c Release tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release tests/redline-audio.cs
dotnet run -c Release benchmarks/redline-physics.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Redline --player --no-aot --out artifacts/redline-west
dotnet run -c Release tools/redline-prewarm.cs -- artifacts/redline-west
dotnet run -c Release tests/redline-worklet.cs -- artifacts/redline-west
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-west --fixed --discrete --audio --west --progress
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-west --fixed --discrete --garage --impacts
```

The complete player contains 188 files occupying 44,896,443 bytes. The 38,014,965-byte ZIP was extracted and checked against every file in the export before testing and deployment. Serve the extracted root over HTTPS or localhost. SHA-256 `F14EF208BEBB1B7B4EE0097E1BB22AC32BECA69F70C009A100AFDD9ABC792C0B`.
