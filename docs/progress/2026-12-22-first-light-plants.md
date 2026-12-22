**First Light picks the detail of each plant on the GPU**

Taken out again after [timing it on an M3 Pro](2026-12-22-first-light-plants-timing.md).

Advances [#118](https://github.com/TorstenDittmann/mantis/issues/118) and follows [the detail levels](2026-12-22-first-light-levels.md).

The slowest shots are the opening, the walk through the forest and the final hold. They submit up to 6.5 million camera triangles, most of them in grass, leaves, bark and conifers. The film chose one level for each ground cell, from the nearest edge of the cell and its largest plant, so most plants in a cell had more detail than they needed.

**What changed**

- Repeated plants and stones are in a `ResidentScene`. The GPU tests each one against the view and picks its level with the same limit as before, three quarters of a pixel. Each mesh and level is one indirect draw instead of one for each cell.
- Meshes with more than 2,000 instances keep only the levels that halve the triangles, since every level holds a copy of the instances. With all levels the copies were 1.45 million instances, now 0.92 million.
- The shadow casters are the same as before.
- `tally` and `budget` repeat the GPU's choice on the CPU, and `tally` takes two ticks to measure another part of the film. `detail` also compares the plants' levels.

**Results**

Triangles at 1920 x 1080 from `tally`, before (ce215e07) and after. All passes are the three cascades, depth and color:

| Shot | Camera before | Camera after | All passes before | All passes after |
| --- | --- | --- | --- | --- |
| Opening, tick 0 | 6.53M | 3.28M | 19.6M | 13.1M |
| Tick 1500 | 2.6M | 1.80M | 10.3M | 8.6M |
| Final hold, tick 2100 | 3.96M | 2.18M | 14.1M | 10.6M |

`mantis benchmark` on lavapipe:

| | Before | After |
| --- | --- | --- |
| Draw calls, tick 240, standard | 1,842 | 834 |
| Draw calls, tick 2100, standard | 1,369 | 805 |
| Geometry on the GPU, tick 240 | 195 MB | 237 MB |
| Scene on the CPU, 60 frames from tick 240 | 2.75 ms | 2.36 ms |
| Submission on the CPU, 60 frames from tick 240 | 15.8 ms | 15.8 ms |

The compute pass also needs 73 MB of scratch buffers for the instances it keeps.

Captures at 1920 x 1080, standard quality, against main:

| Tick | Mean difference of 255 | Pixels that differ by more than 8 |
| --- | --- | --- |
| 60 | 1.250 | 4.30% |
| 300 | 0.753 | 2.63% |
| 1300 | 0.171 | 0.50% |
| 1740 | 0.450 | 1.21% |
| 2100 | 0.688 | 1.90% |

The differences are in grass, leaves and distant conifers. From tick 300 to 301, 35.6% of the pixels change by more than 8, against 35.5% before, so plants that switch levels add little motion.

**Verification**

```sh
dotnet run -c Release --project samples/FirstLight/Checks -- detail
dotnet run -c Release --project samples/FirstLight/Checks -- verify
dotnet run -c Release --project samples/FirstLight/Checks -- tally 0 24
mantis export web --project samples/FirstLight --out /tmp/first-light
dotnet run tests/first-light-smoke.cs -- /tmp/first-light
```

All pass, the last one in Chromium on lavapipe with 14 surface functions.

**Remaining**

Nothing here is timed on hardware. The compute pass has a cost that lavapipe does not show. #118 stays open for the p95 gap to 16.67 and 8.33 ms and for browser timings.

**Next action**

Compare the opening, the final hold and the whole film on the M3 Pro with `mantis benchmark`, offscreen and with `--windowed`, against main.
