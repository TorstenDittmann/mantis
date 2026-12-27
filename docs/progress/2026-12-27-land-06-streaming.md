**[LAND-06](https://github.com/TorstenDittmann/mantis/issues/1647) · Live terrain and foliage preparation**

[Terrain streaming](../terrain.md#streaming-weight-maps) now builds one weight map incrementally, including seam matching and mip filtering. Current views and shadows take priority over prefetch. Browser scatter, bucket counting and transforms resume in order. Live calls default to 2,048 sample units and 2 MiB of new maps or repacked pages per set. A row or one oversized upload can finish. An edit keeps the previous complete map or placement while work resumes. Eviction cancels work. A seek finishes the required detail synchronously.

**Wilderness measurements**

Compared with `bf8023c7d` on Linux, .NET 11 Release and Chromium WebAssembly without AOT. Time `View.Draw` on the [recorded route](https://github.com/TorstenDittmann/mantis/issues/313) with seed 0 and 1920 × 1080 LOD. Warm at 1760, walk 1761–1960, hold bookmarks 0, 2, 1, 3, 0, 2, 1, 0 for ten calls each, then stream heights around (-47, -267) outside the timer and hold bookmark 4 until in-range work drains. Allow 3 ms between native calls for workers. These are scene construction times, excluding presentation and GPU execution.

Nearest-rank ms before → after. Pool two runs per desktop build with default tiering. Web uses one run per build. Live combines walk, cuts and the entire jump recovery, so the sample lengths vary. Worst cut is the slowest first call at a bookmark.

| Live | Median | p95 | p99 | Worst cut | Tick 1937 | First jump | Calls to settle jump |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Desktop | 1.47 → 2.03 | 5.94 → 6.95 | 39.40 → 28.45 | 33.78 → 59.70 | 11.77–29.45 → 10.61–11.62 | 37.40–45.18 → 27.26–31.57 | 354–355 → 357–359 |
| Web | 6.8 → 10.7 | 28.5 → 21.8 | 46.3 → 36.8 | 52.9 → 52.0 | 28.3 → 41.5 | 890 → 78.6 | 711 → 520 |

The jump consumed 723 → 1,045 ms of scene time on average on desktop and 7,198 → 5,822 ms on web. Both drained to zero with 5,571 shadow instances. Desktop ended at 43,312–43,544 plants on both builds. Web ended at 43,312 → 43,544 including prefetch. In a separate native walk with tiering off, the cut at 1937 drained at 1948 → 2018. The old counter excludes maps and pages. With `DOTNET_TieredCompilation=0` the worst desktop bookmark changed from 28.90 to 6.92 ms but live p99 was 12.57 → 12.84 ms. One patched walk had a 95 ms GC pause.

| Peak across live calls | Ground including weights and meshes, ms | Placement, ms | Packing and shadow selection, ms | GC pause, ms | Estimated changed maps and instances, MB |
| --- | --- | --- | --- | --- | --- |
| Desktop | 42.88 → 37.84 | 13.56 → 15.45 | 48.37 → 50.49 | 47.36 → 45.07 | 4.11 → 2.05 |
| Web | 870.5 → 59.1 | 39.4 → 11.9 | 16.6 → 23.4 | unavailable | 4.05 → 2.04 |

On a warmed mesh for tile (0, −3), regenerating a 65 × 65 weight chain took one → five calls. Over 100 maps the median slowest call fell from 1.20 to 0.59 ms and median total time rose from 1.20 to 1.28 ms. Worker times can overlap. The estimate counts changed weight chains and unique instance arrays between scenes. Separately, the native host submitted 1.20 → 1.20 MB at 1936, 2.90 → 2.44 MB at 1937 and 4.28 → 5.89 MB after 160 held calls without intermediate submissions. These totals include meshes and cache misses outside the per-set limits.

**Complete detail** at tick 1937 after drawing from 1920 took 25.42–64.74 → 24.71–34.07 ms on desktop and 579.6 → 705 ms on web. Every run produced 53,051 plants with zero pending.

**Verification**

- `dotnet test -c Release --no-build` passed all 2,842 tests, including the new interrupted placement, page budget, edit, eviction, prefetch and mip checks. Use a temporary directory inside ignored artifacts if the system temporary directory is itself a Git root.
- `dotnet run tests/terrain-smoke.cs` passed seven frames on both backends including the deliberate crack. Repeat with `ground-smoke.cs`, `foliage-smoke.cs` and `resident-smoke.cs`. Ground differed by at most 1/255, tuned, direct and background foliage matched at 107,566 shadow triangles, and all nine resident frames matched.
- Run `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Wilderness --verify --expect-complete --save route.json` on each revision. Replay comparison was equal through tick 20,075. `dotnet run tests/wilderness-smoke.cs -- --headless` passed with 394 loads and 394 evictions. At 1937 hashes of weight chains and sorted instance transforms and colors matched within both complete and settled live modes, including shadow instances.
- SwiftShader review captures at 1937 matched exactly in Chromium (320 × 230). Desktop mean absolute channel differences at 320 × 180 were 0.31/255 complete and 0.41/255 settled live. Repeating the same patched desktop capture differed by 0.34/255. Native pixels were not bit-exact.

Cold jumps and default-tier live p99 improved. Median costs rose, and the worst desktop cut varied across runs. Keep LAND-06 open for profiling the remaining page and GC spikes, improving the time to full detail after the ferns cut, and checking present intervals on hardware and browser AOT.
