# Preparing several terrain tiles on one frame

The [previous Wilderness measurements](2026-12-27-wilderness-streaming.md) left a 67.44 ms frame on a short seek to the ferns. Follow the same reproduction steps and compare the trace at tick 1937. These are Windows Release runs on an RTX 5050 Laptop GPU, Vulkan driver 610.91, seed 0 and Standard quality. Use 1920 × 1080 for complete-detail runs. Use a 1920 × 1055 client area, vsync at 165 Hz and default tiering for foreground replays.

## What changed

- `TerrainGeometry.AppendVisible` finds uncached material maps for the camera, reflections and shadows. Joined jobs borrow tile samples while the owner waits. They finish before publication in draw order. Use [ParallelMasks](../terrain.md) only with thread-safe, deterministic masks. The default for custom callbacks is serial. Wilderness, Overland and Expedition opt in. Browser builds stay serial.
- `TerrainNoise` scales the interpolated gradient once with a power of two. Hashes matched on 786,432 grid, jittered and scattered samples. `TerrainFoliage` rents temporary scatter storage and distributes individual missing tiles for a synchronous batch, retaining the configured worker count and ordered publication.
- Resident pages with matching instance arrays, reaches and detail boxes share lazy block measurements. Bounds and visibility rules remain per page. An experimental sorted array for page membership was discarded because removing 4,096 single-instance cells in insertion order regressed from 0.62 to 1.73 ms.

## Measurements

| Time at tick 1937, ms | Previous | Updated |
| --- | ---: | ---: |
| From 1920, traced frame | 67.70 | 50.04 |
| Scene construction | 43.40 | 25.51 |
| Terrain plus extra tile | 22.54 | 6.35 |
| Foliage including shadow selection and packing | 20.32 | 18.88 |
| GC pause | 2.58 | 5.92 |
| GPU timestamps | 11.28 | 11.28 |
| From 1650, traced frame | 42.96 | 34.90 |

The short seek used five fresh processes per build. Each drew 53,051 plants, left zero waiting and uploaded 6,761,064 bytes. A separate check with scene probes removed gave 65.29 and 51.67 ms. The longer approach used one pair. CPU phases overlap with GC and the host waits for the GPU. The 50 ms frame still exceeds the budget at 60 Hz.

In a separate short-seek pair, 21 missing maps took 20.69 then 3.93 ms. Of the 92 missing layer and tile combinations, four accounted for 12,118 of 14,544 plants. Preparing all placements with two workers took 14.36 then 7.40 ms including the join. Shadow selection and packing took 6.17 then 10.40 ms including interruptions. The cost of collections during packing needs further isolation.

## Real-time checks

Five fresh Wilderness walks per build from tick 0 to 2020 took 14.97 then 12.26 ms at the cut. The median maximum interval from 1927 through 1957 fell from 14.97 to 12.77 ms. Median time spent in GC across that window rose from 1.68 to 2.54 ms, with the pause moving to ticks 1938–1945. Whole-run p99 stayed at 14.465 ms. Diagnostic walks had the same plant counts through the cut and both queues drained at 1944.

Overland's median stayed at 6.08 ms and p99 rose from 10.23 to 10.45 ms in one pair. Expedition's median rose from 9.48 to 9.69 ms and p99 from 11.65 to 12.03 ms across three pairs. The latter's first terrain preparation fell from about 101 to 52–53 ms in two cold offscreen pairs. The gain is concentrated in building missing maps. Across the three games all 18 foreground replays finished with zero dropped ticks and matching state within each game. All 61 pairs of complete-detail PNGs matched byte for byte. Three Wilderness ticks overlap between sequences.

## Checks

Release built with zero warnings. All 139 focused tests and all 2,816 suite tests passed. Outpost verified at 270. Wilderness, foliage, terrain, resident and detail streaming passed on desktop and web. Overland matched all 2,311 ticks at four display rates. Its default web export failed with SDK error MSB4022 (no workloads installed). The same check with `--no-aot` matched the full route in Chromium. Expedition passed its headless route and takeover checks in addition to the native GPU comparisons. Its browser route and other operating systems were not tested.
