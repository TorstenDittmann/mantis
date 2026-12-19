# Traversal and voxel edit budgets

[Floodwall](../benchmarks/Mantis.WorldBench/Floodwall.cs) exercises the real voxel stream, sparse edits, mesh cache, camera and shadow culling, and SDL GPU uploads. It uses a generated landscape and a software Vulkan device. The limits catch regressions in this workload. They do not qualify hardware frame rates, disk streaming or network latency.

## Reproduce

Run from the repository root on Linux with .NET 10, `libvulkan1` and `mesa-vulkan-drivers`. A display is unnecessary. Set `VK_DRIVER_FILES` to the Lavapipe manifest if Mesa is installed elsewhere.

```sh
export VK_DRIVER_FILES="$(find /usr/share/vulkan/icd.d -name 'lvp_icd*.json' -print -quit)"
export DOTNET_PROCESSOR_COUNT=2 LP_NUM_THREADS=2
dotnet build benchmarks/Mantis.WorldBench -c Release
bench=benchmarks/Mantis.WorldBench/bin/Release/net10.0/Mantis.WorldBench.dll
mkdir -p artifacts
dotnet "$bench" --smoke > artifacts/world-smoke.json
dotnet "$bench" --long --strict > artifacts/world-long.json
```

The default command runs the smoke route. Both routes enforce the resource limits and workload checks. Append `--strict` on an idle machine to enforce timing limits as well. A busy shared runner can report `timingPassed: false` while still passing the resource checks.

Each invocation writes one `mantis.world-budgets/1` JSON object to stdout. Exit code 0 means all enforced checks passed. Exit code 1 means an enforced limit was exceeded. Inspect `budgets` and `timingBudgets` for each measured `value`, inclusive `maximum` and `passed` flag. Exit code 2 indicates an invalid invocation, unsupported driver or failed fixture invariant. Keep the driver, runtime and worker settings with the result when comparing revisions.

## Workload

The camera travels from negative to positive X and back in eight-meter steps. Each step publishes a 5 × 5 window of 16³ chunks with half-meter cells. Up to four worker tasks regenerate missing chunks from pristine terraces and a floodwall. The owner thread waits for `VoxelStream.RequestAsync` and publishes with `TryApply`. The initial request reads 25 chunks, then each move replaces five. There is no prefetch.

At every stop the benchmark renders four frames.

1. **Stream** the new window and draw the wall.
2. **Open** a 4 × 4 passage across a chunk seam. On the outbound leg also paint one permanent inspection mark.
3. **Steady** draws the identical scene again to check reuse of GPU buffers.
4. **Repair** the 16 wall cells. Restoring source material must release those sparse edits.

A ray checks the passage each frame. On the return leg the fixture checks the marks as evicted chunks reenter the window. It verifies the exact read count and compares the serialized sparse edits at the turnaround and finish. The report includes the SHA-256 of those edits.

| Measured workload | Smoke | Long |
| --- | ---: | ---: |
| Distance | 256 m | 3,072 m |
| Stops / frames | 33 / 132 | 385 / 1,540 |
| Chunk reads | 185 | 1,945 |
| Cell writes | 1,073 | 12,513 |
| Permanent marks / checked after eviction | 17 / 14 | 193 / 190 |

## Limits and measurement

Both modes use the `review` preset at 480 × 270, a 1024² directional shadow map, a single color sample and no readback. A separate 20-frame warmup creates the pipelines. The report lists its first frame separately. The measured route starts with a fresh world, including the initial window load and first full geometry upload.

| Inclusive limit | Smoke | Long |
| --- | ---: | ---: |
| Process peak working set | 512 MiB | 512 MiB |
| Cached chunks / geometry buffers | 25 / 75 | 25 / 75 |
| Geometry / staging capacity | 1 MiB each | 1 MiB each |
| Cumulative uploads | 12 MiB | 128 MiB |
| Single frame / edit frame / steady frame upload | 1 MiB / 64 KiB / 0 B | 1 MiB / 64 KiB / 0 B |
| Window load p95 / worst | 10 / 100 ms | 10 / 100 ms |
| Frame p95 / worst | 100 / 500 ms | 100 / 500 ms |

- Process peak working set includes the runtime, warmup and software driver. Managed allocation counts are cumulative over the measured route and help diagnose memory churn.
- [Native counters](../src/Mantis.Graphics/Uploads.cs) sample the live vertex, index and instance buffers after each draw, reusable transfer capacity and submitted upload payloads. Camera uniforms are excluded. The fixed texture estimate covers RGBA8 color, D32 depth, D32 shadow and one white texel. Driver overhead and internal copies are unknown. Lavapipe uses host memory, so adding these counters to the process peak would double count some storage.
- Load time spans request through publication. Frame time spans the load or edit, ray check, meshing, culling and draw through the offscreen device idle wait. The worst frame records its zero-based index, signed station, phase, load, remaining preparation, command submission and wait. Wait time includes synchronization and scheduling. Percentiles use nearest rank over individual frames or load requests.

The [budget checks](../benchmarks/Mantis.WorldBench/Program.cs) give both modes the same residency and per-frame ceilings. Only the cumulative upload allowance grows with distance. Keep the machine idle for comparisons and investigate unexpected stalls before changing limits.

## Software results

The development SDK 0.4.0-dev.5 passed both strict routes on a shared Debian 13 worker after other builds finished. The runs used .NET 10.0.16, SDL 3.4.20 and Mesa software Vulkan with LLVM 19.1.7. The runtime saw two processors and llvmpipe used two threads. The largest edit upload was 17,008 bytes on both routes. No steady frame uploaded geometry.

| Metric | Smoke | Long |
| --- | ---: | ---: |
| Peak working set | 157,376,512 B | 259,416,064 B |
| Peak chunks / buffers | 23 / 69 | 23 / 69 |
| Peak geometry / staging | 290,632 / 282,860 B | 290,632 / 282,860 B |
| Cumulative uploads | 6,691,784 B | 76,967,880 B |
| Window load p95 / worst | 5.75 / 8.02 ms | 3.06 / 15.49 ms |
| Frame p95 / worst | 74.08 / 175.50 ms | 38.81 / 142.34 ms |

The longest frame of the long route opened a wall at station 47. Its 142.34 ms included 139.07 ms waiting for the offscreen queue. The final edit hash was `F6788792C2DBFB83EE80F7FA9B2C4743EBD1E8E8F7ECA9EF8B5DE8C8FF5827D2`. An earlier smoke run during concurrent builds failed the timing limits with a 490 ms p95 frame. That sensitivity is why shared CI enforces resource limits and records timings separately. These observations do not qualify any hardware tier.
