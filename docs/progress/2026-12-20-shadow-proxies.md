**SCALE-02 / #118 · Far-cascade shadow proxies.** [#118](https://github.com/TorstenDittmann/mantis/issues/118) asked for distance-based detail in First Light's shadows. The far sun cascade drew the same meshes as the near ones and carried most of the shadow triangles.

- `Batch.ShadowCascades` limits a batch to some sun cascades (bit i for cascade i, all by default). The static cascade cache keys casters by their mask too.
- `MeshReducer` moved from the CLI to `Mantis.Rendering`, so games can reduce meshes at load time. `MeshReducer.ShadowProxy(mesh, share, maxDeviation)` joins vertices at the same position, drops material, maps and shading, lets creases move, and stops a collapse once its vertex moves farther than `maxDeviation` from the original planes on average. `mantis prepare` keeps the strict settings.
- [First Light](../../samples/FirstLight/Casters.cs) builds proxies for bark, stones, cliffs and conifers within 5 cm at the largest placed scale. The two near cascades draw the meshes the camera sees and the far cascade draws the proxies. `FIRST_LIGHT_FULL_DETAIL=1` restores the originals for reference captures and benchmarks. The `tally` check prints the per-mesh triangles on the benchmark route.

Proxy sizes: cedar 22,172 → 5,870 triangles, crag 1,212 → 304, cliff pieces 105,560 → 53,566 and 24,168 → 6,042, distant fir 462 → 370, frond 52 → 14. Thin twigs and small open meshes barely reduce, since their boundaries stay fixed.

## Counts

`MANTIS_RENDER_SCALE=1 mantis benchmark --project samples/FirstLight --quality standard --width 1920 --height 1080 --tick 1500 --frames 12` on Lavapipe (llvmpipe), last frame at tick 1512:

| | Near | Middle | Far | All shadows | Shadow draws |
| --- | ---: | ---: | ---: | ---: | ---: |
| Before | 1,840,234 | 4,071,246 | 8,001,562 | 13,913,042 | 671 |
| After | 1,840,234 | 4,071,246 | 4,844,298 | 10,755,778 | 671 |

Camera depth and color were unchanged at 3,916,124 triangles each. The software GPU's shadow stage took 28 % less time (11.8 s to 8.6 s a frame) and mean CPU submission rose from 8.3 to 10.1 ms. Lavapipe timings say nothing about hardware frame times. The M3 Pro numbers in the issue still need repeating.

## Image checks

Captures at 1920 × 1080 Standard on Lavapipe against main at ticks 900, 1501, 1620, 1740 and 1980. At most 730 of 2,073,600 pixels (0.035 %) differed by more than 8/255, at tick 1740, along the cliff edge where the middle and far cascades blend. The mean difference stayed under 0.033/255. `dotnet run tests/cascades-smoke.cs` adds a yard whose casters are split between the near cascade and the rest. It matches one unmasked batch pixel for pixel and count for count on Vulkan and in Chrome WebGPU (SwiftShader). Kept to the near cascade, the other cascades draw nothing.

Untested: hardware timings, popping in motion (proxies don't switch with distance, only by cascade) and other routes. Next: repeat the issue's paired M3 Pro runs with `FIRST_LIGHT_FULL_DETAIL=1` as the reference, then try a 2 cm proxy for the middle cascade, which now carries the most triangles after the far one.
