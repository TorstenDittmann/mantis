# Windows Vulkan hardware record, 2026-12-18

First physical-GPU evidence for the 0.4.0-beta.5 candidate, collected on one Windows laptop. This record follows the [candidate record](../roadmap/06-release.md#candidate-record) fields. It ticks no roadmap checkbox and approves no budget. One machine cannot establish a minimum device specification.

## Revision

The first run of the [Outpost](../../samples/Outpost) benchmark on [a8d0044](https://github.com/TorstenDittmann/mantis/commit/a8d0044df54845103bd651930084b48e6ac66162), the main branch at the time, failed before rendering a frame:

```text
Installed Vulkan doesn't implement the VK_EXT_headless_surface extension
```

`NativeHost` forces SDL's `offscreen` video driver for captures, benchmarks and render fixtures. On Windows that driver requires `VK_EXT_headless_surface`, and neither the NVIDIA 610.91 nor the Intel 101.6874 Vulkan driver offers it. So on this machine an unmodified build cannot capture, benchmark or run a single render fixture on a physical GPU. Commit `fef9d35` on this branch skips the hint on Windows. An offscreen host never creates a window, so SDL's default Windows video driver works. **All GPU measurements below come from `fef9d35`**, which is a8d0044 plus that one-line change. The Release build and unit tests ran on a8d0044. The change affects no headless path.

## Machine

| Field | Value |
| --- | --- |
| Device | Acer Nitro ANV15-52 laptop, on AC power, Windows power plan "Full Power" |
| OS | Windows 11 Pro 26H2, 10.0.26300.10251, x64 |
| CPU | 13th Gen Intel Core i7-13620H, 10 cores / 16 threads |
| RAM | 15.7 GiB |
| Discrete GPU | NVIDIA GeForce RTX 5050 Laptop GPU, 8151 MiB, driver 610.91 (Windows 32.0.16.1091), Vulkan 1.4.341 |
| Integrated GPU | Intel UHD Graphics, driver 32.0.101.6874 (Vulkan 101.6874), Vulkan 1.4.312 |
| Display | 1920 × 1080 at 165 Hz, internal panel driven by the Intel adapter (Optimus) |
| Toolchain | .NET SDK 10.0.401 (runtime 10.0.12), SDL 3.4.20, Python 3.12.10, Pillow 13.0.0, NumPy 2.5.5 |
| Browser | Microsoft Edge 159.0.4402.55 through Playwright for Python in a local virtual environment |

SDL's Vulkan backend chose the discrete GPU without any configuration. Every SDL receipt reports `SDL 3.4.20 / vulkan / NVIDIA GeForce RTX 5050 Laptop GPU`. I compared that label with `vulkaninfo` and `nvidia-smi` before passing `--confirm-physical`.

## Build and unit tests

| Command | Result |
| --- | --- |
| `dotnet build -c Release` | Succeeded, 0 warnings, 23.4 s wall clock with warm NuGet cache |
| `dotnet test -c Release --no-build` | 764 passed, 2 failed, 1 skipped (767), 7.6 s |
| `mantis run --project samples/Outpost --verify --expect-complete` | Tick 270, `verified`, `completed` and `succeeded` true |

The two failures are `LoopingAudioTests.TheSameTicksSendTheSameCommandsAndASeekResumesFromState` and `LoopingAudioTests.BedsCrossFadeAndTheFanSagsWithoutRestarting`. The user's regional format uses a decimal comma, so the tests produced `1,000` where they expect `1.000`. With `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` all 12 `LoopingAudioTests` pass. The defect is in the locale-dependent formatting in the tests or the audio command log, not in the GPU path. The test log now formats with the invariant culture, so these tests no longer depend on the regional format.

## ART-08 / REL-06: Outpost desktop reference

The Outpost desktop export from `fef9d35` (`mantis export desktop`) was captured with [the reference tool](../hardware-references.md) at 1920 × 1080, 3D view, yaw 0, seed 0, tick 69, `--frames 30` and `--confirm-physical`:

```sh
python tools/hardware_reference.py capture <export>/Desktop.exe --revision fef9d35d8331e1419de80db0c83b50c67594eb8d \
  --os "Windows 11 Pro 26H2 10.0.26300.10251 x64" --driver-version "NVIDIA 610.91 (32.0.16.1091)" \
  --quality <preset> --width 1920 --height 1080 --view 3d --yaw 0 --seed 0 --tick 69 --frames 30 \
  --confirm-physical --out <new dir>
```

All three commands exited 0. The 30 measured frames cover ticks 40–69. Workload: the replay's door corridor, 59 draw calls, 508,540 triangles, stages `shadow`, `opaque`, `hud`, no HDR (`rgba8`), no local lights.

| Quality | Samples | Shadow | Median | p95 | p99 / worst | First frame | Peak working set | Render targets | Uploads (30 frames) | PNG SHA-256 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| review | 1 | 1024 | 7.60 ms | 8.46 ms | 9.85 ms | 433.8 ms | 727,166,976 B | 3, 20,783,104 B | 1,138,240 B | `219b1403…a9e78` |
| standard | 1 | 2048 | 7.83 ms | 8.25 ms | 12.37 ms | 426.4 ms | 727,179,264 B | 3, 33,366,016 B | 1,138,240 B | `219b1403…a9e78` |
| cinematic | 4 | 2048 | 8.31 ms | 9.09 ms | 10.17 ms | 432.0 ms | 727,007,232 B | 5, 99,721,216 B | 1,138,240 B | `2c76e331…c6b417` |

Each run keeps 2,814,456 B of geometry and 201,326,832 B of material textures. The last frame uploads 72,160 B. CPU means per frame for review, standard and cinematic: scene 3.57, 5.34 and 5.44 ms; submission 0.31, 0.29 and 0.38 ms; queue wait 2.07, 2.36 and 2.52 ms. `gpuStatus` is `unavailable` because SDL GPU has no portable timestamp queries. The queue wait is not GPU execution time. Review and standard produced identical pixels at this view, so the larger shadow map changes nothing visible here. The frames were inspected and show the expected door, HUD and cutter.

**Startup.** Six launches of `Desktop.exe capture --tick 0 --width 1920 --height 1080 --quality review` took 973–1002 ms, median 986 ms. The time runs from process start to a written PNG and receipt, after the OS file cache was warm. A windowed interactive launch was not timed.

**Download bytes.** The unarchived desktop export has 7 files and 281,419,487 bytes: `Desktop.exe` 278,590,010 B (SHA-256 `c740ed46…22de7`, self-contained .NET), `SDL3.dll` 2,747,392 B (`6003d4de…511ad2`) and notices. No archive or installer was produced, so no compressed download size exists. The web export size was not measured.

No reviewed reference exists yet. A person still has to inspect `frame.png` and run `hardware_reference.py review` with their own identity and tolerances. The records and frames stay on the test machine and are not committed.

## LIT-02: light route on hardware

```sh
dotnet run tests/light-route-smoke.cs -- --hardware --out <new dir>
```

Run with `CHROMIUM_PATH` pointing to Edge. The test passed twice. **Run A** used the unmodified command: SDL on the RTX 5050, but Edge picked the integrated GPU (`ANGLE (Intel, Intel(R) UHD Graphics … D3D11)`). **Run B** added `--force_high_performance_gpu` to the Chromium arguments through a local wrapper, which left the test file unchanged. In that run WebGL also used the RTX 5050 (`ANGLE (NVIDIA, NVIDIA GeForce RTX 5050 Laptop GPU … D3D11)`). The resolution is the test's fixed 320 × 180.

| Field | Run A (WebGL on Intel) | Run B (WebGL on NVIDIA) |
| --- | --- | --- |
| Result | Pass, GPU timings `ready` on all 10 frames | Pass, GPU timings `ready` on all 10 frames |
| Route frames / visible lamps | 9 frames, up to 854 of 888 visible, peak 114 per cluster | Same |
| Accuracy | 10,230 floor probes within 2/255 of the uncapped sum, SDL vs WebGL within 1/255 | Same |
| Shadow faces | 24 on every route frame | Same |
| Overflow on route | 0 | 0 |
| Deliberate overflow frame | 1,419,008 dropped pairs, detected (6/255 miss), 8,384,512 B light data | Same |
| Light data on route | 102,400–204,800 B | Same |
| WebGL GPU color pass, route median (max) | 1.519 ms (5.901 ms on the first frame) | 0.423 ms (165.5 ms on the first frame, which includes shader warmup) |
| WebGL GPU shadow pass, route median | 0.045 ms | 0.005 ms |
| WebGL GPU color pass, overflow frame | 45.8 ms | 6.64 ms |
| SDL cluster build, route median | 14.53 ms | 14.30 ms |
| SDL submission / queue wait, route median | 14.86 / 0.70 ms | 14.69 / 0.69 ms |
| WebAssembly cluster build / submission, route median | 10.1 / 10.6 ms | 9.8 / 10.1 ms |

The fixture reports no SDL GPU timings because SDL has no timestamp queries, and it reports no process memory. On this CPU, native SDL cluster construction (~14 ms) dominates the native frame.

## Rendering smoke tests

These ran with `python -B tests/<name>-smoke.py`. The fixtures use SDL's default Vulkan device, here the RTX 5050. The browser half always runs on SwiftShader WebGL (`SOFTWARE_WEBGL`). No test except `light-route` has a hardware switch for the browser.

| Test | Result | Time | Notes |
| --- | --- | ---: | --- |
| temporal | Pass | 18 s | SDL review and cinematic motion error 1.8e-05, trail 0/255 |
| glass | Pass | 13 s | 7 frames with 1 and 4 samples |
| bloom | Pass | 12 s | SDL and WebGL, review and cinematic, max error 1/255 |
| hdr | Pass | 15 s | SDL 1 and 4 HDR samples, WebGL fallback checked, max error 1/255 |
| local-lights | **Fail** | 10 s | SDL passes every analytic floor probe. The full-frame SDL/WebGL parity fails on frame 8 (`7,7,4`): blue channel 170 on SDL vs 118 on WebGL at two symmetric pixels, (86, 76) and (106, 76). WebGL on SwiftShader and WebGL on the RTX 5050 produce identical results, so the NVIDIA Vulkan frame is the outlier. Reproduced 3 times. |
| screen | Not run | 1 s | `mantis prepare` needs `glslangValidator` and `spirv-cross`, neither of which is installed |
| surface | Not run | 1 s | Same missing shader tools |
| framegraph | Not run | 2 s | The native probe is launched through `xvfb-run`, which exists only on Linux |

## DEV-09: edit-loop timings

```sh
python -B benchmarks/iteration.py --runner torsten-win11-i7-13620h --trials 10 --out <file>
```

Exit 0 after 143 s. Revision `fef9d35`, SDK 10.0.401, Release CLI, shared compilation off, 1 warmup trial discarded, no CPU affinity and no check that the machine was otherwise idle. This is a developer laptop, not a stable runner.

| Metric | Median | p95 | MAD |
| --- | ---: | ---: | ---: |
| create | 87.3 ms | 90.7 ms | 1.1 ms |
| coldBuild | 4986.2 ms | 5701.1 ms | 51.3 ms |
| noChange | 2620.5 ms | 2694.7 ms | 20.8 ms |
| edit (warm edit) | 3750.4 ms | 4118.5 ms | 30.7 ms |
| assetChange | 193.1 ms | 202.6 ms | 2.0 ms |
| assetCached | 142.1 ms | 150.5 ms | 1.5 ms |
| inspectLate (late seek, tick 215,999) | 114.8 ms | 122.9 ms | 1.1 ms |

Every MAD is below 2% of its median. No baseline comparison or budget was applied.

## Not measured

- GPU execution time on SDL Vulkan. SDL GPU has no timestamp queries, so only WebGL in LIT-02 reports GPU times.
- Physical GPU memory residency and device-wide memory pressure. Only process peak working set and engine-owned resource estimates are recorded.
- Desktop download size as an archive, web export size, and a windowed interactive startup or first-present time.
- Outpost in the browser on hardware, and any HDR, local-light, atmosphere or post-processing workload for the Outpost reference.
- Any frame from the integrated Intel GPU through SDL. SDL always chose the discrete GPU.
- A human review of the reference frames, and a second device for cross-device comparison.
- screen, surface and framegraph smoke tests, as listed above.
- The other quality preset `auto`, and resolutions other than 1920 × 1080 for Outpost and the 320 × 180 light route.

## Follow-ups

- Merge the Windows offscreen fix in `fef9d35` or an equivalent before any Windows hardware evidence can come from main.
- Investigate the two-pixel local-lights parity failure on NVIDIA Vulkan.
- Made the looping-audio test output culture-invariant (fixed in this pull request).
- Give `framegraph-smoke.cs` a non-Linux path that skips `xvfb-run`, and offer a hardware switch for the browser in the other smoke tests.
