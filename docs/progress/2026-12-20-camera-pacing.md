**SCALE-03 · Camera cuts and GPU upload residency**

On a return trip the renderer can now [reuse immutable uploads](../visibility.md#loading-the-next-view). The application chose a 256 MiB inactive cache, reserved 144 MiB for compact shadow targets (previously 64 MiB) and requested upcoming batches at load time. It sampled 12 known camera positions and the moving path every 50 frames. These settings and the route belong to the application. The engine defaults to zero inactive upload bytes.

The comparison used the [same external district](2026-12-20-screen-error-lod.md) and `58d0674` as the reference. Both used a Release build on macOS Metal, Apple M3 Pro, standard quality, 1600 × 857 uncapped, temporal antialiasing, four 2048² cascades and the same four-pixel camera and four-texel shadow thresholds.

**Timing**

The repeated route held each camera for 50 frames. Over 580 frames including 11 cuts, throughput rose from 68.45 to 74.30 FPS. Uploads fell from 692.39 to 11.45 MB. Full static atlas refreshes fell from 22 to 11. Each cut still missed 16.67 ms.

The fully presented movement trial used an intermediate version with an additional CPU page rejection. That shortcut was removed to preserve Hi-Z history. Eight final movement runs with the window mostly covered rendered at 67.60–72.57 FPS. Frame 600 took 19.36–20.92 ms and uploaded 87,120 bytes on each run. These rates describe GPU throughput with incomplete presentation. They are excluded from the table. All repeated-cut numbers use the final code. The fully presented trial of the walk and rooftop flight covered 880 frames, at 70.85 → 73.02 FPS. The transition at frame 600 took 93.25 → 21.85 ms and uploaded 58.82 MB → 86.4 KB.

Each run warmed up for 20 frames. Throughput includes all frames between queue drains. Below are milliseconds between the last timed GPU passes of consecutive frames, including idle gaps. Two missing adjacent timestamp pairs per reference route are excluded from the distributions. These are single-run observations, before display scanout.

| Interval | Pairs | Median | P95 | P99 | Worst | Over 16.67 ms |
|---|---:|---:|---:|---:|---:|---:|
| Walk and flight | 878 | 12.91 → 13.10 | 17.84 → 17.84 | 22.54 → 21.96 | 93.25 → 43.65 | 75 → 69 |
| Repeated route | 578 | 12.65 → 12.69 | 17.40 → 16.33 | 81.25 → 26.70 | 215.29 → 43.89 | 35 → 27 |
| Cut frames | 11 | 81.25 → 19.88 | 215.29 → 38.81 | 215.29 → 38.81 | 215.29 → 38.81 | 11 → 11 |
| Cut and next nine frames | 110 | 13.72 → 12.78 | 81.25 → 19.88 | 161.38 → 27.36 | 215.29 → 38.81 | 33 → 15 |

**Costs and checks**

Preparing future views took about one second before rendering. Initial movement uploads grew from 525.90 to 657.35 MB. Across these runs the peak inactive charge was 246.24 MB and shadow scratch peaked at 129.8 MB. These figures exclude driver overhead and in-flight copies. Two of the covered runs stalled for 519 and 521 ms acquiring a drawable. Limiting outstanding macOS window submissions to three bounds queued work but cannot prevent a blocking acquire.

Nine of eleven 1600 × 900 temporal captures matched exactly, including the first three frames of the rooftop transition. Across all eleven, 172 pixels differed by at most 3/255 in any channel. The same unsupported image was absent on both sides.

Run `dotnet test -c Release` and `dotnet run tests/geometry-smoke.cs`, `dotnet run tests/mapped-smoke.cs` and `dotnet run tests/cascades-smoke.cs` for independent checks of reuse, eviction, index order, image updates and cut handling. The smoke scenes passed on native Metal and browser WebGPU. Cold first visits, asynchronous streaming, cancellation and CPU memory budgets remain open for the [candidate record](../roadmap/06-release.md#candidate-record).
