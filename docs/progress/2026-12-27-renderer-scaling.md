**Sparse instance edits, exposure metering and foliage budgets**

Follow-up to [instance visibility](2026-12-26-visibility-physics.md) and [sparse uploads](2026-12-26-engine-systems.md). Local measurements on Windows 11 with an RTX 5050 Laptop GPU, driver 610.91, WebGPU via wgpu-native 29.0.1.1 and Vulkan. These are development measurements outside the [candidate record](../releases.md#candidate-record).

**Changes**

* [InstanceBlocks](../../src/Mantis.Rendering/InstanceBlocks.cs) remeasures dirty blocks of 64 transforms, including their winding, and refits affected visibility groups. Parents use exact bounds so the clip margin is added only once. A changed mesh, skin or sway still requires a full refresh.
* [Motion vectors](../../src/Mantis.Graphics/TemporalPass.cs) keep the revision of each physical buffer. The next upload replays the changes missed by the destination, even when panes share it. New buffers, more than 512 missed edits, more than 128 disjoint ranges and dense changes still take the full upload.
* [Exposure](../post-effects.md#automatic-exposure) counts the same pixels. Above 256 blocks, [16 workgroups](../../src/Mantis.Graphics/Shaders/meter.comp.wgsl) reduce the block means and their coverage in parallel. The 1 × 1 draw reads 16 weighted means. Storage adds 512 bytes. Reordering float additions can change rounding.
* [TerrainFoliage](../../src/Mantis.Rendering/TerrainFoliage.cs) charges each placed tile and reserves known costs for missing tiles. It sorts the combined eviction list only when over budget. It retains distance ordering, hysteresis and nearest-first loading.

**Three paired runs against 94d17b6f6**

Each entry is the median of three process medians. The [renderer benchmark](../../benchmarks/renderer-scaling.cs) uses standard quality, 20 warmup frames and 61 measured synchronous offscreen draws. The camera moves over a grid at 1920 × 1080. Each frame edits one of two alternating sets of 16 instances with temporal anti-aliasing enabled. Bounds were timed separately. CPU upload time is already inside the draw.

| Operation | Main | Change | Speedup |
| --- | ---: | ---: | ---: |
| CPU bounds, 262,144 instances | 3,323 µs | 10.4 µs | 320× |
| CPU upload recording, same scene | 3.764 ms | 0.0286 ms | 132× |
| Entire draw, same scene | 11.004 ms | 3.046 ms | 3.61× |
| Entire draw, 16,384 instances | 2.549 ms | 2.210 ms | 1.15× |
| GPU post-processing with auto-exposure, 1080p | 0.742 ms | 0.248 ms | 2.99× |
| GPU post-processing with auto-exposure, 4K | 2.913 ms | 1.164 ms | 2.50× |
| GPU post-processing with auto-exposure, 5K | 4.977 ms | 1.797 ms | 2.77× |
| First foliage append, 1,024 tiles × 4 layers, 32 MiB | 2,384 ms | 42.1 ms | 56.7× |

The large sparse draw copied 2,560 bytes instead of 20 MiB and submitted the same 559,107 triangles across passes. In separate diagnostic runs, the interval between the end of the block meter and the end of adaptation, including the copy and barriers, fell from 500 to 18 µs at 1080p, 1,957 to 24.8 µs at 4K and 3,489 to 26.6 µs at 5120 × 2880. It excludes initial per-pixel luminance and the final grade. The table uses normal stage timestamps.

The 1,024-edit case exceeded history. Its 61-frame median rose from 10.99 to 16.40 ms, then fell from 12.24 to 9.81 ms in isolated 181-frame runs. Fixed-exposure 4K draws also varied, with GPU post time near 0.30 ms in both builds. There is no reliable dense-case win. [Foliage](../../benchmarks/foliage-budget.cs) measured CPU preparation on preloaded ground. At 256 tiles × 8 layers the 32 MiB first append fell from 706 to 31 ms. The unlimited control rose from 24.6 to 27.6 ms and steady calls under a tight 1 MiB budget rose from 492 to 599 µs. The ranges overlap. All five foliage draw digests matched.

[The Courtyard](../../samples/Courtyard/README.md) in rain at 1080p standard, seed 2 from tick 71, showed no consistent change. Across three pairs, 120-frame medians went from 9.54 to 10.00 ms. Three more pairs over 240 frames went from 9.07 to 8.81 ms. The rain updates remained dense and the scene did not use auto-exposure. Both builds uploaded 252,256 bytes per frame and reached the same state at each endpoint.

**Reproduce**

Copy the two benchmark files into both trees. Use the same SDK, JIT settings and machine. Separate capture folders allow a comparison of each moving frame and its motion-vector digest.

```powershell
$env:DOTNET_TieredCompilation = '0'
dotnet run -c Release benchmarks/renderer-scaling.cs -- captures
dotnet run -c Release benchmarks/foliage-budget.cs
```

The Release build was clean and all 2,804 tests passed with `MANTIS_TEST_PILLOW=1`. Outpost verified at tick 270. The benchmarks matched 16 PNGs byte for byte and all six motion-vector digests. The split-screen test hit an existing half-byte rounding difference on both versions. Its uncovered background now uses explicit 8-bit levels and the pixel comparison stays exact.

Geometry, temporal, foliage, panes and effects smoke tests passed on desktop and web. The bright-edge exposure case had zero pixel error on both. The panes checks matched 40 views in each desktop preset and eight on the web. The browser used software rendering for correctness only.
