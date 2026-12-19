**Pipelines compile before the first frame on devices that ran the game before (`SCALE-04`)**

Each new effect used to stall its first frame while the driver compiled its pipelines, and the specialized lit programs from [shader specialization](2026-12-19-shader-specialization.md) added more of them: one per set of features a pass leaves out. The [pipeline cache](../pipeline-cache.md) records every pipeline a game compiles on a device and compiles them all while the next run opens its host.

- [Api.PipelineCache.cs](../../src/Mantis.Gpu/Api.PipelineCache.cs) records each render pipeline as a recipe: the SHA-256 of its two WGSL modules and its fixed-function state, written field by field. The recipe plus the bound sample types is the key. `OpenGPUPipelineCache` ages and prunes entries, compiles the rest and hands them out from `Build`; identical WGSL shares one module. `Build` was split into `Layouts`, `Compile` and `Obtain`. Counters exist with the cache off too.
- The desktop folder is per application and adapter (`<backend>-<vendor>-<device>`). Its `driver` stamp holds the adapter name, driver description and wgpu-native release, and a mismatch discards everything. Windowed hosts cache by default; offscreen hosts only with `MANTIS_PIPELINE_CACHE`. See [PipelineCache.cs](../../src/Mantis.Graphics/PipelineCache.cs).
- [gpu.js](../../src/Mantis.Gpu/Browser/gpu.js) keeps the browser half in IndexedDB, with the user agent in the driver stamp. `install` compiles the recorded pipelines with `createRenderPipelineAsync` before .NET starts. `createRenderer` turns it on for pages that present; capturing pages opt in.
- `GpuHost.Pipelines` and the profile's `pipelines` block report warmed, served and compiled pipelines and their times on both hosts.
- Fixed on the way: turning HDR on after temporal frames kept the RGBA8 TAA resolve pipeline, and wgpu-native aborted on the next frame. The resolve is now rebuilt when the world format changes ([TemporalPass.cs](../../src/Mantis.Graphics/TemporalPass.cs)).

`dotnet run tests/pipeline-cache-smoke.cs` passes on Linux with Lavapipe and SwiftShader WebGPU in headless Chromium. First frame of each step, in ms, at 360×240, with pipelines compiled at use in parentheses:

| Feature | Desktop cold | Desktop warm | Browser cold | Browser warm | Browser, its own cache only |
| --- | ---: | ---: | ---: | ---: | ---: |
| lit | 585 (4) | 86 (0) | 1571 (5) | 369 (0) | 1684 (5) |
| cascades | 396 (3) | 21 | 1091 (3) | 469 | 1272 (3) |
| localLights | 238 (2) | 17 | 1415 (2) | 619 | 1257 (2) |
| occlusion | 278 (4) | 34 | 1513 (4) | 695 | 1354 (4) |
| reflections | 30 (1) | 21 | 165 (1) | 165 | 138 (1) |
| temporal | 78 (3) | 30 | 350 (3) | 213 | 224 (3) |
| bloom | 856 (6) | 47 | 1965 (6) | 803 | 1903 (6) |
| grading | 93 (1) | 42 | 308 (1) | 323 | 290 (1) |
| depthOfField | 97 (1) | 53 | 374 (1) | 394 | 346 (1) |
| motionBlur | 51 (0) | 58 | 231 (0) | 258 | 236 (0) |
| atmosphere | 416 (4) | 87 | 2669 (4) | 1333 | 2538 (4) |
| weather | 410 (2) | 92 | 2389 (2) | 1070 | 2358 (2) |
| surface | 556 (3) | 106 | 2235 (3) | 1032 | 2246 (3) |
| **total** | **4082** | **694** | **16275** | **7742** | **15846** |

Opening the host took 132 ms cold and 2,929 ms warm on the desktop, 2,852 ms of it compiling 37 pipelines; 592 ms and 6,348 ms in the browser. A warm run compiled nothing and matched the cold frames exactly on the desktop and within 1/255 in the browser. An edited Verdigris surface recompiled only its 3 pipelines and changed 3,042 pixels; its stale entries and shader text were pruned one session later with a keep of 1. A changed driver stamp reported `invalidated: driver` and recompiled all 39. SwiftShader still spends much of a warm first frame on its own draw-time code generation, which Chromium's cache does not keep either (last column).

The smoke test takes about 3 minutes; a second run gave the same results with totals of 3,754 and 892 ms on the desktop. The Release suite passed 844 tests. `temporal-smoke`, `effects-smoke`, `hdr-smoke` and `framegraph-smoke` pass. Not run: `surface-smoke` and `vertex-smoke`, which need naga; hardware GPUs, macOS, Windows and hardware browsers, whose compile times and driver caches will differ. Next: measure on a physical GPU, and consider warming in the background behind a loading screen for games with many pipelines.
