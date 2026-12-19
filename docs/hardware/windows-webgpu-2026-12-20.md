# Windows WebGPU hardware record, 2026-12-20

Physical-GPU evidence for the next release candidate on the WebGPU desktop host, from the same Windows laptop as the [SDL GPU record](windows-vulkan-2026-12-18.md). That earlier record describes the SDL renderer that main has since replaced. This record follows the [candidate record](../roadmap/06-release.md#candidate-record) fields. It ticks no roadmap checkbox and approves no budget. One machine does not establish a minimum device specification.

## Revision and fix

All results come from `fe2dc7f`: main at [8041939](https://github.com/TorstenDittmann/mantis/commit/8041939) plus one packaging fix.

On 8041939, `mantis export desktop` on Windows produced a `Desktop.exe` without `wgpu_native.dll`. The player stopped before the first frame:

```text
Mantis native host: WebGPU CreateGPUDevice failed: wgpu-native is missing or incompatible: Dll was not found.
```

The single-file publish left the library out. `fe2dc7f` marks it `ExcludeFromSingleFile` in [Mantis.Gpu.targets](../../src/Mantis.Gpu/Mantis.Gpu.targets), so the export keeps `runtimes/win-x64/native/wgpu_native.dll` next to the executable, where the resolver in `Wgpu.cs` looks. The SDK smoke test and the Windows and macOS desktop CI jobs now check that the library is present. Linux CI already captured frames from an export and did not catch the bug.

## Machine

| Field | Value |
| --- | --- |
| Device | Acer Nitro ANV15-52 laptop, on AC power, Windows power plan "Full Power" |
| OS | Windows 11 Pro 26H2, 10.0.26300.10251, x64 |
| CPU | 13th Gen Intel Core i7-13620H, 10 cores / 16 threads |
| RAM | 15.7 GiB |
| Discrete GPU | NVIDIA GeForce RTX 5050 Laptop GPU, 8151 MiB, driver 610.91 (Windows 32.0.16.1091), Vulkan 1.4.341 |
| Integrated GPU | Intel UHD Graphics, driver 32.0.101.6874 |
| Display | 1920 × 1080 at 165 Hz, internal panel driven by the Intel adapter (Optimus) |
| Renderer | WebGPU, wgpu-native 29.0.1.1, Vulkan backend |
| Toolchain | .NET SDK 11.0.101 from mise, Python 3.12.10 |
| Browser | Microsoft Edge 159.0.4402.55 through Playwright (`CHROMIUM_PATH`) |

The desktop host chose the discrete GPU with no configuration. Every receipt reports `WebGPU wgpu-native 29.0.1.1 / vulkan / NVIDIA GeForce RTX 5050 Laptop GPU`. I compared that label with `vulkaninfo` and `nvidia-smi` before passing `--confirm-physical`.

## Build and unit tests

| Command | Result |
| --- | --- |
| `dotnet build -c Release` | Succeeded, 65 s including the first restore of the .NET 11 packages |
| `dotnet test -c Release --no-build` | 844 passed, 1 skipped (845), 27.6 s |

## ART-08 / REL-06: Outpost desktop reference

```sh
python tools/hardware_reference.py capture <export>/Desktop.exe --revision fe2dc7fa5665aa1a0259ba2467e03af272131b71 \
  --os "Windows 11 Pro 26H2 10.0.26300.10251 x64" --driver-version "NVIDIA 610.91 (32.0.16.1091)" \
  --quality <preset> --width 1920 --height 1080 --view 3d --yaw 0 --seed 0 --tick 69 --frames 30 \
  --confirm-physical --out <new dir>
```

All three runs exited 0. They measured 30 frames over ticks 40–69. Workload: the replay's door corridor, 58 draw calls, 507,356 triangles, 65 culled instances, stages `shadow`, `opaque`, `hud`, `rgba8` without HDR, no local lights.

| Quality | Samples | Shadow | Median | p95 | p99 / worst | First frame | Peak working set | Render targets | Uploads (30 frames) | PNG SHA-256 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| review | 1 | 1024 | 7.92 ms | 17.24 ms | 18.05 ms | 957.6 ms | 896,143,360 B | 3, 20,783,104 B | 1,138,240 B | `db302c80…6317af` |
| standard | 1 | 2048 | 7.02 ms | 18.77 ms | 20.04 ms | 910.2 ms | 895,709,184 B | 3, 33,366,016 B | 1,138,240 B | `db302c80…6317af` |
| cinematic | 4 | 2048 | 9.67 ms | 18.23 ms | 19.86 ms | 938.1 ms | 895,807,488 B | 5, 99,721,216 B | 1,138,240 B | `92d0025a…d140cb` |

Each run holds 2,814,456 B of geometry and 201,326,832 B of material textures. The last frame uploads 72,160 B. CPU means per frame for review, standard and cinematic:

- Scene: 0.38, 0.49 and 0.34 ms.
- Submission: 1.61, 1.49 and 1.67 ms, of which upload is about 0.87 ms.
- Queue wait: 7.08, 7.70 and 8.62 ms.

`gpuStatus` is `unavailable`: the desktop host does not read GPU pass timestamps yet. The frames show the expected door, HUD and cutter. Review and standard again match pixel for pixel at this view.

**The frame-time tail.** I ran five more direct benchmarks (`Desktop.exe benchmark --tick 39 --frames 30`, same settings):

| Run | Median | p95 | Worst | Mean wait |
| --- | ---: | ---: | ---: | ---: |
| review 1 | 6.31 ms | 18.41 ms | 19.01 ms | 5.64 ms |
| review 2 | 7.16 ms | 14.00 ms | 15.27 ms | 5.83 ms |
| review 3 | 7.49 ms | 17.75 ms | 18.71 ms | 6.17 ms |
| cinematic 1 | 10.24 ms | 19.38 ms | 20.05 ms | 10.46 ms |
| cinematic 2 | 9.70 ms | 17.46 ms | 17.81 ms | 7.90 ms |

The median stays similar to the SDL GPU host on December 18 (review 7.60 ms, cinematic 8.31 ms). The p95 roughly doubled, from 8–9 ms to 14–19 ms, and the queue wait grew from about 2 ms to 6–10 ms. Scene construction dropped from 3.6–5.4 ms to under 0.5 ms. The tail sits in the queue wait, but without GPU timestamps this run cannot tell whether GPU work, synchronization in wgpu or the Optimus copy causes it.

**Startup.** Six launches of `Desktop.exe capture --tick 0 --width 1920 --height 1080 --quality review` took 2176–3064 ms, median 2642 ms. The time runs from process start to a written PNG and receipt. It is about 2.7 times the 986 ms of the SDL host. The first-frame field (910–958 ms against 426–434 ms) shows part of the increase. A windowed launch was not timed.

**Download bytes.** The unarchived export has 6 files and 228,147,752 bytes:

- `Desktop.exe`: 218,927,750 B, SHA-256 `22e7d12a…511b80`, self-contained and trimmed.
- `runtimes/win-x64/native/wgpu_native.dll`: 9,117,696 B, SHA-256 `5e26249c…c198e7`.
- License notices.

The SDL export was 281,419,487 B. No archive or installer was built, and the web export size was not measured.

No human-reviewed reference exists. The records and frames stay on the test machine.

## LIT-02: light route on hardware

```sh
dotnet run tests/light-route-smoke.cs -- --hardware --out <new dir>
```

The test passed in 102 s. The desktop ran on the RTX 5050. Edge exposed the integrated GPU's WebGPU adapter (`intel gen-12lp`) to the browser half. The test passes no flag that requests the high-performance adapter. Resolution: 320 × 180.

| Field | Result |
| --- | --- |
| Route | 9 frames, up to 854 of 888 lamps visible, peak 114 per cluster |
| Accuracy | 10,230 floor probes within 2/255 of the uncapped sum, desktop vs browser within 1/255 |
| Shadow faces | 24 on every route frame |
| Overflow on the route | 0 |
| Deliberate overflow frame | 1,419,008 dropped pairs, detected (6/255 miss), 8,384,512 B light data |
| Light data on the route | 102,400–204,800 B |
| Desktop cluster build | median 1.11 ms (first frame 25.1 ms), down from ~14 ms on the SDL host |
| Desktop submission / queue wait | median 3.11 / 2.36 ms. The first frame takes 1543 ms, mostly pipeline creation. |
| Browser cluster build / submission | median 16.1 / 19.0 ms |
| GPU timings | `unavailable` on both hosts |

LIT-02 still lacks its required GPU time. The SDL-era browser path reported WebGL timer queries. The WebGPU hosts report none. A branch named `claude/gpu-pass-timings` that adds timestamp queries was in progress on this machine during the run and is not included here.

## Rendering smoke tests

These ran with `dotnet run tests/<name>-smoke.cs` from `fe2dc7f`. The desktop half uses the default Vulkan adapter, here the RTX 5050. The browser half uses SwiftShader WebGPU (`RenderProbe.SoftwareWebGpu`). Only `light-route` has a hardware switch.

| Test | Result | Time | Notes |
| --- | --- | ---: | --- |
| temporal | Pass | 36 s | Desktop motion error 1.8e-05, trail 0/255, review and cinematic |
| glass | Pass | 32 s | 7 frames with 1 and 4 samples |
| bloom | Pass | 24 s | Desktop and browser, review and cinematic, max error 1/255 |
| hdr | Pass | 34 s | 1 and 4 HDR samples, max error 1/255 |
| local-lights | Pass | 19 s | Desktop and browser 0/255 on all probes, at most 2 pixels over 2/255 full-frame. The SDL-era NVIDIA mismatch is gone. |
| screen | Not run | 3 s | `mantis prepare` needs `glslangValidator` and `naga`. `mise install` could not build `naga-cli` because the MSVC linker (Visual Studio Build Tools) is missing. |
| surface | Not run | 3 s | Same missing tools |
| framegraph | Not run | 7 s | The native probe starts `xvfb-run`, which exists only on Linux |

## DEV-09: edit-loop timings

```sh
python -B benchmarks/iteration.py --runner torsten-win11-i7-13620h --trials 10 --out <file>
```

Exit 0 after 138 s. Revision `fe2dc7f`, SDK 11.0.101, 1 discarded warmup, no CPU affinity, no check that the machine was otherwise idle. This is a developer laptop, not a stable runner.

| Metric | Median | p95 | MAD | Dec 18 median (.NET 10) |
| --- | ---: | ---: | ---: | ---: |
| create | 82.7 ms | 86.0 ms | 0.8 ms | 87.3 ms |
| coldBuild | 4859.2 ms | 6188.3 ms | 46.0 ms | 4986.2 ms |
| noChange | 2554.2 ms | 2688.7 ms | 38.1 ms | 2620.5 ms |
| edit | 3474.1 ms | 5110.5 ms | 46.5 ms | 3750.4 ms |
| assetChange | 173.4 ms | 176.4 ms | 1.3 ms | 193.1 ms |
| assetCached | 127.2 ms | 128.3 ms | 0.9 ms | 142.1 ms |
| inspectLate | 100.4 ms | 101.7 ms | 0.7 ms | 114.8 ms |

Every MAD is below 2% of its median. No baseline comparison or budget was applied.

## Not measured

- GPU execution time on either host, so LIT-02 still lacks its GPU-time report.
- Physical GPU memory residency and device-wide memory pressure.
- Archived download size, web export size, and windowed startup or first present.
- Outpost in the browser on hardware, and the light route in the browser on the discrete GPU.
- Frames from the integrated GPU through the desktop host.
- A human review of the reference frames, and a second device for cross-device comparison.
- The screen, surface and framegraph smoke tests.
- The `auto` preset, and other resolutions.

## Follow-ups

- Look into the doubled p95 and queue wait on the WebGPU desktop host once GPU timestamps exist.
- Look into the startup and first-frame time, which is about 2.7 times that of the SDL host.
- Give the light-route browser half a way to request the high-performance adapter on dual-GPU machines.
- Give `framegraph-smoke.cs` a non-Linux path.
