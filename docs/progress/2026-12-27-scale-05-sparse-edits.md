**[SCALE-05](https://github.com/TorstenDittmann/mantis/issues/1645) · Sparse edits after the instance log wraps**

[DynamicInstances](../../src/Mantis.Rendering/DynamicInstances.cs) keeps the exact 512-edit ring and records the last change to each block of 64 instances. The extra storage for a 512 × 512 grid is 32 KiB, allocated on the first edit and shared by all readers. Pools below 256 slots keep their previous policy. [Bounds](../../src/Mantis.Rendering/InstanceBlocks.cs) use the ring for up to 128 changes and scan the stamps for longer gaps. Only dirty blocks need their transforms, winding and ancestors remeasured.

[Uploads](../../src/Mantis.Graphics/Uploads.cs) use exact runs while the ring covers the destination, then copy whole dirty blocks. When the next run would exceed the copy limit, the smallest gap is bridged. The existing half-buffer threshold includes those extra bytes. An unchanged draw stages nothing. Each [temporal buffer](../../src/Mantis.Graphics/TemporalPass.cs) still uses its own revision.

**Reproduce**

Use the [renderer benchmark](../../benchmarks/renderer-scaling.cs) and the same two diagnostic counters on [bf8023c7d](https://github.com/TorstenDittmann/mantis/commit/bf8023c7d6432281f3c922eb600319bc7d988abf) for the baseline. Use separate capture directories. The CPU trial adds 0.1 to X at indices i × stride every frame, times only `InstanceBlocks.Of` and separately selects up to 128 ranges from the preceding revision. The draw trial restarts from the original grid and looks at the edited corner with TAA.

```sh
export DOTNET_TieredCompilation=0
taskset -c 2 dotnet run -c Release benchmarks/renderer-scaling.cs -- --cpu
dotnet run -c Release benchmarks/renderer-scaling.cs -- --edits captures
```

Debian 13 x64, AMD EPYC 9V74 virtual CPU, .NET SDK 11.0.101 Release. Bounds use the median of three process medians, each with 20 warmups and 101 samples. Standard quality at 320 × 180, wgpu-native 29.0.1.1 over Vulkan on SwiftShader, 20 warmups and 61 synchronous draws per case. Frame times exclude editing the transforms. The nearest-rank p99 is the slowest draw. Software timings are for development only.

**Before → after**

| Edits × stride | Bounds µs | Blocks measured | Selected bytes | TAA copies | TAA staged bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| 128 × 254 | 59.5 → 61.4 | 128 → 128 | 10,240 → 10,240 | 128 → 128 | 10,240 → 10,240 |
| 129 × 254 | 1,726.6 → 63.0 | 4,096 → 129 | 20,971,520 → 30,560 | 1 → 128 | 20,971,520 → 30,560 |
| 512 × 1 | 3.9 → 4.8 | 8 → 8 | 40,960 → 40,960 | 1 → 1 | 20,971,520 → 40,960 |
| 513 × 1 | 1,737.5 → 5.2 | 4,096 → 9 | 20,971,520 → 46,080 | 1 → 1 | 20,971,520 → 46,080 |
| 262,144 × 1 | 1,849.3 → 1,971.0 | 4,096 → 4,096 | 20,971,520 → 20,971,520 | 1 → 1 | 20,971,520 → 20,971,520 |

The 512-edit control shows why selection and staging need separate measurements. The alternating destination missed 1,024 writes to the same eight blocks. Scanning the block revisions added 0.9 µs to that bounds trial. The dense control remained a full copy and its bounds median rose 6.6%.

| Edits × stride | CPU upload ms | Draw median ms | p95 ms | p99 ms |
| --- | ---: | ---: | ---: | ---: |
| 128 × 254 | 0.074 → 0.074 | 104.1 → 89.2 | 177.0 → 129.2 | 250.6 → 152.6 |
| 129 × 254 | 2.728 → 0.077 | 90.8 → 86.6 | 109.8 → 142.8 | 139.6 → 163.6 |
| 512 × 1 | 2.664 → 0.052 | 85.5 → 81.9 | 145.6 → 95.5 | 202.5 → 131.6 |
| 513 × 1 | 2.674 → 0.052 | 93.3 → 87.9 | 135.8 → 116.4 | 191.6 → 143.1 |
| 262,144 × 1 | 2.336 → 2.827 | 84.2 → 83.1 | 141.9 → 116.8 | 178.2 → 179.1 |

All five PNGs and all five motion-vector digests matched byte for byte across builds. In this pair, recording the uploads got cheaper at both boundaries, but the 129-edit draw regressed at p95 and p99. Even the unchanged 128-copy control varied by 15 ms at the median.

In separate 129 × 254 trials, changing only the large-buffer limit in `PatchInstances` gave 0.349 ms of median upload recording for one copy (2,601,040 bytes), 0.079 ms for 128 copies (30,560 bytes) and 0.080 ms for 129 copies (10,320 bytes). The last two are too close to call. Keeping the 128-copy limit bounds command count and bridges just one gap here.

**Verification**

The Release build had zero warnings. All 2,844 tests passed with `MANTIS_TEST_PILLOW=1` and `dotnet test -c Release --no-build`. The first run had 11 build-stamp failures because the sandbox puts an empty Git directory above temporary projects. Setting `TMPDIR` to a directory under the worktree fixed discovery. Outpost verified at tick 270 and `mantis compare` matched the baseline replay.

Run `dotnet run -c Release tests/geometry-smoke.cs` and `dotnet run -c Release tests/temporal-smoke.cs`. Desktop Vulkan and Chromium 156 WebGPU passed. Geometry checked 20 frames per platform and the browser also checked actual GPU transfers. In Review and Cinematic, both sparse sequences matched forced full refreshes for every pixel and all sampled motion vectors after buffer swaps. The pose, bloom, framegraph and exported low-poly smoke checks also passed. The windowed framegraph check used Xvfb and Mesa Lavapipe 25.0.7 because SwiftShader could not present to the X11 surface.

For hardware performance, repeat the paired runs on a physical GPU before drawing conclusions about frame latency.
