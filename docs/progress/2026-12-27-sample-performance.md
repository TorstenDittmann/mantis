# GPU and crowd time across sample games

This follows the [Courtyard profile](2026-12-27-courtyard-gpu.md). It targets fog, crowd simulation and pipeline setup in the shared engine. No sample game code changed.

## Why it helps

- A Metropolis rush-hour view had 72 lamps and 37,966 light assignments across 144 screen tiles. The same lamp could be looked up in many distance slices before contributing once. When a complete grid has more assignments per tile than total lights, test each light once against the ray. Retain clustered traversal for sparse large lists and when the grid discarded entries. The existing small-list path stays direct.
- Expose the 16 constant sample locations in the wide fog resolve. Keep both row-major passes, their depth rejection and their fallback. Use symmetry for the five lamp integration weights. The generated WGSL comes from the shared GLSL source.
- Keep neighbor positions in cell order. Visit contiguous rows of the search ring, tightening the squared-distance limit only when the nearest ten are known. Keep ties by agent id. Stop a floor search at exact height and return the first cell immediately when it contains the slide target.
- Use the existing block bounds union for shadow and probe queries. Build lighting and occlusion pipelines with the actual texture layouts. Defer general fragment modules that specialized draws never use. Preserve the eager multisample probe.
- The compute meter and depth of field share an unfilterable auxiliary binding. The cache regression now checks the two effects layouts across the grading and focus steps, confirms depth of field was active, and retains the zero warm-compilation checks.

## Evidence

Windows, RTX 5050 Laptop GPU, Vulkan, Release, Standard. The original engine is `94d17b6f6`. The fixed workloads include all three rounds of renderer changes. Offscreen measurements use one simulation tick per frame and wait for the GPU. They exclude first draw and warmup. The initial timed builds preceded the final deferral of unused shader modules.

| Sample | Seed | Start tick | Frames | Original median ms | Updated median ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Metropolis | 2 | 3060 | 240 | 37.85 | 30.30 |
| AfterTheRain | 1 | 1820 | 360 | 17.92 | 16.36 |
| Wilderness | 0 | 1920 | 240 | 14.78 | 13.21 |
| Holdfast | 0 | 550 | 360 | 7.47 | 6.14 |
| Crosstown | 0 | 230 | 360 | 3.23 | 3.00 |
| Drillyard | 0 | 1420 | 1200 | 0.50 | 0.49 |
| Outpost | 0 | 0 | 270 | 2.07 | 2.11 |

For reproduction run the generated Release desktop host with `benchmark --seed 2 --tick 3060 --frames 240 --width 1920 --height 1080 --quality standard` and `DOTNET_TieredCompilation=0`. Adjust the seed, tick and count per row. Use a long enough windowed trace to get past loading. The windowed frame budget includes progress-bar draws. Compare the same simulation ticks, since different speeds present different numbers of frames. Across ticks 3161–3411 the real-time Metropolis median interval between present returns fell from 24.26 to 18.54 ms at 1920 × 1055. GPU timestamps attribute most of this to fog.

Thirty of 35 paired 1080p frames were byte-identical. Across five more frames of Metropolis, 12 pixels changed by one 8-bit step as lamp sums changed order. The final serialized crowd at tick 3160 matched, as did the six earlier checkpoints. The stock and updated Vulkan outputs matched across all 40 atmosphere fixture cases. Both engines exceed the existing 48-step reference bound on this GPU by 0.0524. Independent Edge WebGPU comparisons passed the fixture's cross-backend tolerance.

## Follow-up

Watch first use of new shaders. Two fog pipelines took about five seconds combined in early runs, then about 35 ms combined on repeat launches. On Wilderness tick 1937 the camera cuts to the ferns. A short lead-in cost 64 ms in scene building alone. A longer lead-in still left 35 ms of scene work. Measure terrain material maps and synchronous foliage separately before changing loading or residency. Keep complete geometry on seeks and deterministic captures.
