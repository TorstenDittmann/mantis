# Wilderness streaming at the ferns

The cut at tick 1937 in [the sample profile](2026-12-27-sample-performance.md) exercises different code during play and during a seek. All comparisons use Windows, RTX 5050 Laptop GPU 610.91, Vulkan, Release, seed 0 and Standard quality. The baseline includes the previous renderer and crowd work. The sample, quality settings, streaming budgets and shader sources are unchanged in this round.

## Reproduce

Generate the desktop host for samples/Wilderness. Run its benchmark at 1920 × 1080 with `--seed 0 --tick 1920 --frames 90 --quality standard --trace seek.json` and `DOTNET_TieredCompilation=0`. Compare the traced frame at 1937, including host work. Repeat from 1650 for 370 frames to isolate the benefit of preparing the terrain in advance. The host waits for complete detail and the GPU on each offscreen frame. Time TerrainGeometry.AppendVisible, the sample's extra Prepare call and TerrainFoliage.Append separately.

For gameplay, restore default tiering and add `--windowed`, starting at tick 0. Use the recorded route, keep loading enabled, and save the last 256 frame records with FrameTrace.WriteRecent when the replay reaches 2020. Measure the first frame reaching tick 1937. The window had a 1920 × 1055 client area, render scale 1 and 165 Hz vsync. Present intervals measure time between present returns. GPU timestamps overlap the CPU.

## Results

| Tick 1937 | Before ms | After ms |
| --- | ---: | ---: |
| Seek from 1920, full frame | 91.47 | 67.44 |
| Terrain visibility, material maps and one extra tile | 31.18 | 21.64 |
| Foliage including packing | 33.21 | 19.84 |
| Seek from 1650, full frame | 60.73 | 42.18 |
| Real-time walk from 0, interval at cut | 23.76 | 13.91 |
| Real-time walk, GPU at cut | 9.84 | 9.65 |

The short seek uses three runs per build. The long lead-in is a single pair with under 1.3 ms of terrain work in both runs. A separate probe of the short seek measured placement itself at 26.27 then 13.15 ms and shadow selection plus packing at 7.23 then 5.37 ms. The two-worker path measures elapsed time, including the join.

The live comparison uses five walks per build with identical game and desktop host assemblies. The cut ranged from 15.438–24.409 ms before and 13.245–15.504 ms after. All ten walks had the same state at 2020 and zero dropped simulation ticks. The live cut did no synchronous placement. It shed old tiles and rebuilt resident pages while new plants streamed in. Median upload fell from 9.35 to 6.24 MB at the cut and from 25.02 to 14.32 MB over ticks 1937–1957. GC pauses varied and contributed to the spread. The median pause on this frame went from 5.65 ms to zero. Whole-run median intervals moved only from 10.34 to 10.23 ms. Both complete-detail seeks still exceed a 60 Hz frame budget.

## Engine changes

- Compute terrain octave constants once. Reuse lattice gradient hashes only on full key and coordinate matches in a bounded per-thread table. Reuse scratch space across weight-map edges and mip levels without changing filtering.
- Size foliage buckets before filling them in scatter order. For a native waiting frame with background work enabled, no existing jobs and unlimited instance memory, use up to the configured worker count. Commit the results and surface failures in distance order. Jobs outliving the frame still copy their samples.
- Share immutable packed transforms and reach distances across color levels only when all source arrays match in order. Keep independent culling data and per-level budget charges. Skipping shadow-only tile weight maps was rejected because terrain work rose to 52.52 ms at the cut.

Both builds showed 53,051 plants and zero missing tiles on the short seek. Two deterministic 1080p sequences, ticks 1920–1944 at stride 1 and 1840–2010 at stride 10, gave 43 identical PNG pairs. A separate pair of live probes showed the same 53,872 plants at the cut and the same 21 pending tiles draining in 11 more frames, at ticks 1943 and 1944 respectively. An earlier gradient vector cache slowed random terrain queries, so the final cache stores the four integer hashes. A 262,144 point test preserved every height and took 22.84 ms on a grid and 45.71 ms with random access, down from 49.61 ms and 49.45 ms.

## Checks

The 20,075-tick headless route, Wilderness bookmarks, foliage, terrain and resident comparisons passed on Windows with desktop Vulkan and exported Edge WebGPU. Outpost verified at tick 270. The standalone Release suite passed all 2,812 tests. Two earlier runs overlapping the integration builds saw WebRoom timeouts and vertex cache performance failures. Test limits were unchanged. Other operating systems and mobile hardware were not tested.
