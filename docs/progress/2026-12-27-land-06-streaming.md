**[LAND-06](https://github.com/TorstenDittmann/mantis/issues/1647) · Live terrain and foliage preparation**

[Live draws](../terrain.md#streaming-weight-maps) budget weight rows, mip filtering, scatter, transforms and page uploads. On native, an opt-in worker builds one weight map from copied heights when masks are thread-safe. Browser work resumes on the drawing thread. An edit retains the previous complete map or placement until replacement. Eviction cancels preparation. A seek finishes all required detail synchronously.

Profiling the first implementation found 20 cold maps at the ferns, repeated distance sorting during a stationary recovery and large tree pages repacked for small changes. Wilderness now predicts the nearest bookmark and uses 1,024-tree pages. The engine shares tile distances across layers, consumes the sorted queue while stationary and reuses unchanged edge selections. Moving the camera no longer restarts a valid partial placement every frame.

**Wilderness before → after**

Compare with `72af54757` on Linux, .NET 11 Release and Chromium WebAssembly without AOT. Time `View.Draw` on [the recorded route](https://github.com/TorstenDittmann/mantis/issues/313) with seed 0 and 1920 × 1080 LOD. Warm at 1760, walk 1761–1960, hold bookmarks 0, 2, 1, 3, 0, 2, 1, 0 for ten calls each, then stream heights around (-47, -267) outside the timer and hold bookmark 4 until in-range work drains. Allow 3 ms between native calls for workers.

Nearest-rank scene times in ms exclude simulation, presentation and GPU execution. Pool three desktop runs per build with default tiering. Web uses one run per build. Live includes the entire recovery, so sample lengths differ. Worst cut is the slowest first call at a repeated bookmark.

| Live | Median | p95 | p99 | Worst cut | First jump | Calls to settle jump |
| --- | --- | --- | --- | --- | --- | --- |
| Desktop | 1.27 → 0.86 | 5.29 → 3.32 | 19.10 → 13.45 | 46.82 → 20.35 | 31.40–43.17 → 14.19–16.02 | 355 → 356 |
| Chromium | 7.0 → 6.4 | 28.6 → 15.8 | 45.4 → 28.8 | 45.4 → 42.4 | 963.3 → 60.8 | 711 → 520 |

After the ferns cut at 1937, both builds of the patched sample drained in one additional call. The baseline took 11 more calls on desktop and was still pending after 23 in Chromium. The old counter covered placements only. The new one includes pending maps and pages. Desktop cut medians were 11.79 → 11.78 ms, with one 32.89 ms patched sample including a 13.04 ms GC pause. On web the cut took 26.3 → 28.8 ms. Jump recovery averaged 609 → 370 ms of scene work on desktop and 7,508 → 3,044 ms in Chromium. Both finished with 5,571 shadow instances. The ridge showed 43,312–43,544 plants including speculative tiles. With `DOTNET_TieredCompilation=0`, worst repeated desktop cuts were 38.73 → 7.45 ms and live p99 was 8.76 → 8.63 ms.

| Peak live call | Ground including maps and meshes, ms | Placement, ms | Packing and shadows, ms | GC pause, ms | Estimated changed maps and instances, MB |
| --- | --- | --- | --- | --- | --- |
| Desktop | 41.03 → 11.69 | 21.17 → 33.93 | 47.56 → 32.01 | 45.91 → 30.25 | 4.11 → 2.10 |
| Chromium | 936.0 → 44.0 | 54.2 → 20.3 | 32.6 → 19.6 | unavailable | 4.05 → 2.06 |

On a warmed tile (0, −3), the drawing thread built the 65 × 65 map across five calls instead of one. Over 100 regenerations, median peak time fell from 1.07 to 0.25 ms. Worker placement times can overlap. The estimate counts changed weight chains and unique instance arrays between scenes. The 320 × 180 review host reported 1.20 → 1.32 MB at 1936, 2.91 → 2.57 MB at 1937 and 4.28 → 4.03 MB after 160 held calls without intermediate submissions. These include mesh changes and cache misses outside the per-set budget.

**Complete detail** at tick 1937 after drawing from 1920 took 23.34–26.65 → 22.93–42.14 ms on desktop and 587.7 → 361.0 ms in Chromium. Every run produced 53,051 plants with zero pending. This change targets live stalls. Synchronous desktop seek times still vary.

**Verification**

- `dotnet test -c Release --no-build` passed all 2,866 tests. The 192 focused cases include cancellation, callback safety, budget changes, edits, eviction, a moving camera during partial placement and exact weight mips.
- `dotnet run tests/wilderness-smoke.cs -- --headless` passed 20,075 ticks, 394 loads and 394 evictions. CLI replay comparison matched the original LAND-06 baseline. The optimized shade function matched 1,436,025 half-meter samples bit for bit.
- At 1937 complete and settled live hashes matched their respective baselines for every weight chain, in-reach instance transform and color, and shadow caster. The settled live scene held 14 fewer color instances beyond their draw distance. No in-range detail was lost.
- `dotnet run tests/terrain-smoke.cs` passed the seven frames including the deliberate crack. Repeat with `ground-smoke.cs`, `foliage-smoke.cs` and `resident-smoke.cs`. Ground differed by at most 1/255. Tuned, direct and background foliage matched at 107,566 shadow triangles. Ordinary, resident CPU and resident GPU draws matched across all nine frames on both backends.
- SwiftShader review captures at tick 1937 matched pixel for pixel in Chromium (320 × 230). Native mean absolute channel differences at 320 × 180 were 0.34/255 for complete detail and 0.37/255 for settled live play. A repeated desktop capture of the earlier implementation also varied by 0.34/255.

Check hardware present intervals and browser AOT separately. The software tests do not qualify GPU performance.
