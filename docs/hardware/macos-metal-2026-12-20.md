# macOS Metal hardware record, 2026-12-20

Physical-GPU evidence for the WebGPU desktop host on Apple silicon through wgpu-native's Metal backend. It is the first run of the Metal shader path on Apple hardware. This record follows the [candidate record](../roadmap/06-release.md#candidate-record) fields and the layout of the [Windows WebGPU record](windows-webgpu-2026-12-20.md). It ticks no roadmap checkbox and approves no budget. One machine does not establish a minimum device specification.

## Revision and fixes

Results come from `6f85f20`: main at [5fbfc75](https://github.com/TorstenDittmann/mantis/commit/5fbfc75) plus two fixes. Neither touches rendering. I found no Metal rendering bug.

- `51d823a` lets the rendering smoke tests run on macOS. On 5fbfc75 every fixture build failed with `MSB3202: The project file "../../../../../../../Users/…/Mantis.Gpu.csproj" was not found`. macOS keeps temporary folders under `/var`, a link to `/private/var`, and MSBuild's relative project references climbed out of `/private`. [RenderProbe.Scratch](../../tests/Support/RenderProbe.cs) now uses the resolved path. `Browser.Launch` passes the Vulkan and ANGLE switches only on Linux, because Chrome on macOS reports `WebGPU is unavailable` with them. The resolution test parses its scales with the invariant culture: on this machine's comma-decimal locale (`en_GE`) `double.Parse("0.5")` threw.
- `6f85f20` reports peak memory on macOS. .NET returns 0 for `Process.PeakWorkingSet64` there, so every desktop benchmark and profile reported `peakWorkingSetBytes: 0`, which the command smoke test and the hardware reference tool reject. The [desktop host template](../../templates/hosts/desktop/Program.cs) and `Mantis.Desktop` now fall back to `getrusage`'s `ru_maxrss`, which macOS gives in bytes. Linux and Windows keep the .NET value.

## Machine

| Field | Value |
| --- | --- |
| Device | MacBook Pro (Mac15,6), on AC power |
| OS | macOS 27.2.1 (26B131), arm64 |
| CPU | Apple M3 Pro, 11 cores (5 performance, 6 efficiency) |
| RAM | 18 GiB unified memory |
| GPU | Apple M3 Pro, 14 cores, Metal 4 |
| Display | Built-in Liquid Retina XDR, 3024 × 1964 |
| Renderer | WebGPU, wgpu-native 29.0.1.1, Metal backend |
| Toolchain | .NET SDK 11.0.101 (runtime 11.0.1), naga-cli 31.0.1 from mise, glslangValidator from Homebrew |
| Browser | Google Chrome 159.0.8154.112 through Playwright (`CHROMIUM_PATH`) |
| Locale | `en_GE` (comma decimal separator) |

The desktop host chose the Metal backend with no configuration. Every receipt reports `WebGPU wgpu-native 29.0.1.1 / metal / Apple M3 Pro`, which matches `system_profiler SPDisplaysDataType`. Another agent session ran .NET builds and tests on this machine during the whole run (load average 5 to 11), so the timings below are upper bounds.

## Build and unit tests

| Command | Result |
| --- | --- |
| `dotnet build -c Release` | Succeeded, 17 s with warm package caches |
| `dotnet test -c Release --no-build` | 873 passed, 1 skipped (874), 5 s |

## ART-08 / REL-06: Outpost desktop reference

```sh
dotnet run tools/hardware_reference.cs -- capture <export>/Desktop --revision 6f85f20… \
  --os "macOS 27.2.1 (26B131) arm64" --driver-version "Apple M3 Pro, Metal 4, macOS 26B131" \
  --quality <preset> --width 1920 --height 1080 --view 3d --yaw 0 --seed 0 --tick 69 --frames 30 \
  --confirm-physical --out <new dir>
```

All three runs exited 0 and measured 30 frames over ticks 40–69. The workload matches Windows: 58 draw calls, 507,356 triangles, stages `shadow`, `opaque`, `hud`, `rgba8` without HDR.

| Quality | Samples | Shadow | Median | p95 | p99 / worst | First frame | Peak resident | Render targets | Uploads (30 frames) | PNG SHA-256 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| review | 1 | 1024 | 5.90 ms | 6.22 ms | 7.89 ms | 358.5 ms | 928,186,368 B | 3, 20,783,104 B | 1,138,240 B | `9e86d3ac…e0d6ab` |
| standard | 1 | 2048 | 6.07 ms | 7.74 ms | 8.88 ms | 343.9 ms | 928,464,896 B | 3, 33,366,016 B | 1,138,240 B | `9e86d3ac…e0d6ab` |
| cinematic | 4 | 2048 | 7.56 ms | 9.25 ms | 9.79 ms | 324.9 ms | 928,989,184 B | 5, 99,721,216 B | 1,138,240 B | `48bcffc2…13f3` |

Geometry (2,814,456 B), material textures (201,326,832 B) and the last frame's upload (72,160 B) match the Windows record exactly. CPU means per frame for review, standard and cinematic:

- Scene: 0.24, 0.25 and 0.27 ms.
- Submission: 0.74, 0.87 and 0.95 ms, of which upload is 0.37–0.46 ms.
- Queue wait: 5.02, 5.11 and 6.55 ms.

`gpuStatus` is `unavailable`, as on Windows. Review and standard match pixel for pixel. The frames show the door, HUD and cutter with correct orientation and colour.

Against the RTX 5050 laptop, the medians are lower (5.9 against 7.9 ms for review) and the tail is far tighter: p95 is 6–9 ms here against 17–19 ms there. That points the Windows tail at the Optimus copy or the NVIDIA driver rather than at the renderer.

**Startup.** Five launches of `Desktop capture --tick 0 --width 1920 --height 1080 --quality review` took 498–539 ms, median 511 ms, process start to a written PNG and receipt. Windows took 2,642 ms.

**Download bytes.** The export has 6 files and 226,180,937 bytes: `Desktop` (219,147,080 B, self-contained and trimmed), `runtimes/osx-arm64/native/libwgpu_native.dylib` and license notices.

## LIT-02: light route on hardware

`dotnet run tests/light-route-smoke.cs -- --hardware` passed in 12 s. Chrome exposed the same GPU to the browser half as `apple metal-3`, so both halves ran on Metal.

| Field | Result |
| --- | --- |
| Route | 9 frames, up to 854 visible lamps, peak 100 per cluster |
| Accuracy | 10,230 floor probes within 2/255 of the uncapped sum, desktop vs browser 0/255 |
| Shadow faces | 24 on every route frame |
| Deliberate overflow frame | 1,419,008 dropped pairs, detected (6/255 miss) |
| Desktop cluster build, first frame | 9.1 ms (Windows: 25.1 ms) |
| GPU timings | `unavailable` on both hosts |

## Rendering smoke tests

These are the steps of the `software-rendering` job in [visuals.yml](../../.github/workflows/visuals.yml), run with `dotnet run` from `6f85f20`. The desktop half renders on Metal on the M3 Pro, which is the point of this record: each test compares Metal frames with a CPU or analytic reference, and most also with the same scene in Chrome's SwiftShader WebGPU. Only `light-route` has a hardware switch for its browser half.

| Test | Result | Notes |
| --- | --- | --- |
| sequence | Pass | |
| commands `--visual` | Pass | Fails when `samples/Outpost/Assets/Finishes` exists from an earlier capture, see follow-ups |
| geometry | Pass | 7 frames checked by pixel, desktop and browser |
| pbr | Pass | Max channel error 1/255 |
| surface | Pass | Max channel error 1/255 on Metal and in the browser |
| vertex | Pass | Desktop matches the CPU bend, max 4/255 on 0.00% of pixels |
| screen | Pass | 5 frames match on both |
| accumulation | Pass | Worst error 1 on both |
| particle shaders, particles | Pass | 0.00% of pixels off the CPU positions |
| hdr | Pass | 1 and 4 HDR samples, max error 1/255 |
| bloom | Pass | Max error 1/255 |
| temporal | Pass | Desktop motion error 1.8e-05, trail 1/255 |
| reflections | Pass | Desktop and browser worst 99th percentile 5/255 |
| effects `--timings` | Pass | Max error 0 per shot. Desktop base 2.11 ms, all effects +9.91 ms at 640 × 360 |
| local-lights | Pass | 0/255 on all probes, at most 2 pixels over 2/255 full-frame |
| many-lights | Pass | 117 lamps, probe error 0/255, desktop vs browser 1/255 |
| light-route `--hardware` | Pass | See LIT-02 |
| cascades | Pass | At most 45 pixels over 5/255 |
| atmosphere `--repeats 3` | Pass | At most 63 pixels per frame over 6/255 |
| weather | Pass | At most 105 pixels per frame over 6/255 |
| environment | Pass | At most 9 pixels over 3/255 |
| mapped | Pass | Max RGB difference 1/255 |
| glass, decals, soft | Pass | 1 and 4 samples |
| debug | Pass | 13 debug captures matched |
| pose, skinning, pelagic | Pass | GPU skinning 0.00% off the CPU; Pelagic native/web RMS 1.11/255 |
| physics-web, web project export, loops, asset targets | Pass | |
| audit `--native --web`, mesh-details `--native --web` | Pass | |
| pipeline-cache | Fail (browser) | The desktop half passed on Metal, including driver-stamp invalidation. In Chrome 159 the browser half loaded 37 pipelines after the test changed the stored driver stamp. Not a Metal problem |
| resolution | Fail (precondition) | Fixed scales pass on both. The test needs its expensive view to cost 2.5 × the cheap one; on the M3 Pro it was 3.2 against 2.0 ms |
| web | Refused | Asserts an `llvmpipe` driver |
| WorldBench `--smoke` | Refused | `Select Mesa Lavapipe with VK_DRIVER_FILES` |
| native, command-native, playability, profile, hot-reload, framegraph | Not run | Need `xvfb-run` or `xdotool` |

## Sample frames

I captured every 3D sample at 640 × 360 on Metal (`mantis capture --tick <n> --quality review|cinematic`) and the same tick from its web export in Chrome with SwiftShader WebGPU (`?quality=review&capture=1&tick=<n>`). There are no checked-in Lavapipe reference images for the samples, so SwiftShader is the software reference here. The table compares the review frames. "Cinematic" is the mean difference between Metal cinematic (4× MSAA) and Metal review.

| Sample | Tick | Mean error | Pixels > 8/255 | Pixels > 32/255 | Cinematic vs review |
| --- | ---: | ---: | ---: | ---: | ---: |
| Clerestory | 120 | 0.75 | 2,486 | 1,511 | 6.32 |
| Crossing | 120 | 0.41 | 3,213 | 637 | 3.35 |
| FirstLight | 120 | 0.63 | 2,614 | 709 | 4.17 |
| Foundry | 120 | 0.49 | 2,964 | 1,084 | 4.02 |
| Gaslight | 120 | 0.22 | 783 | 275 | 1.73 |
| Glasshouse | 120 | 0.57 | 3,940 | 1,233 | 5.83 |
| Lamplighter | 120 | 1.35 | 9,093 | 2,228 | 4.86 |
| Meridian | 120 | 0.09 | 717 | 81 | 0.77 |
| Ornithopter | 120 | 0.83 | 6,623 | 1,510 | 5.32 |
| Pelagic | 120 | 0.28 | 1,786 | 514 | 0.00 |
| Threshold | 120 | 0.78 | 5,850 | 962 | 6.41 |
| Undercroft | 120 | 0.04 | 195 | 36 | 0.33 |
| Verdigris | 120 | 0.05 | 66 | 42 | 0.41 |

Each frame has 230,400 pixels. The differences sit on silhouettes and foliage edges, where two rasterizers round coverage differently. I reviewed every frame side by side: no missing passes, black or NaN pixels, flipped images or colour-space shifts. Meridian's 222 pure-black pixels are its poles and wire, black on both. Pelagic's review and cinematic frames are identical.

Outpost, Breakwater and Starfall are interactive pages whose browser frame excludes the page chrome (640 × 263), so I only compared them by eye; Starfall's browser frame shows a different moment from the native one. Astrolabe was not captured: it needs `mantis prepare` with the Sculta-Pipe modeler first.

## Interactive desktop host

`Desktop play` from the Outpost export opened its window and ran the simulation live until stopped: the exit receipt shows tick 993 after about 17 s, `followingReplay: false`, on Metal at 1280 × 720 with 4 samples, CoreAudio with 2 loops started. Keyboard, mouse and resize were **not** checked: the screen-control tools on this machine need the macOS Screen Recording permission for the Claude app, which was not granted during the run.

## Steam overlay

Not run. Steam is installed and has a remembered account, but it was not running, and adding the build as a non-Steam game and checking the overlay needs the same Screen Recording permission.

## Not measured

- Keyboard and mouse input, resizing and the Steam overlay.
- GPU execution time, and physical GPU memory residency.
- The xvfb and xdotool tests, WorldBench budgets and the `web` smoke test, which need Linux or Lavapipe.
- Astrolabe, and a pixel comparison of the three interactive samples.
- A human review of the reference frames, and a second Apple device.
- The `auto` preset, other resolutions, and a quiet machine.

## Follow-ups

- Give `commands-smoke.cs` an Outpost without generated finishes, or accept them: a `capture`, `play` or `sequence` in the same checkout writes `Assets/Finishes`, and the test then sees PBR materials and fails.
- Look into the browser pipeline-cache invalidation in desktop Chrome 159.
- Scale the resolution test's expensive view to the adapter, or skip the ratio check on hardware.
- Give `framegraph-smoke.cs` a non-Linux path, as the Windows record also asks.
