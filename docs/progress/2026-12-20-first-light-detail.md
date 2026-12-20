**First Light conifer detail and shadow indices**

[#118](https://github.com/TorstenDittmann/mantis/issues/118) covers part of SCALE-02, LAND-02 and SHOW-03. [First Light](../../samples/FirstLight/README.md#how-it-is-drawn) now switches distant firs from 832 to 462 triangles and fronds from 80 to 52. All passes use the same level. The shadow index buffer also joins vertices split for shading while preserving every triangle position. Set `film.FullDetail = true` for the reference.

Run `dotnet run --project samples/FirstLight/Checks -c Release -- detail` to check closed meshes, shadow positions, selection at 1080p and 2160p and camera return trips. The local check passed with 1,216 full and 5,414 reduced batch observations.

## Timings

Local M3 Pro measurements outside the [candidate record](../roadmap/06-release.md#candidate-record). Two independent offscreen Metal hosts, 1920 × 1080 Standard, scale 1, AO and three 2048² cascades. Seek each to tick 1500 with seed and yaw zero, warm six draws each, then time step through draw at ticks 1501–1740. Alternate which host draws first each tick and reverse the starting order for run 2. The paired runs control for drift but differ from single-host playback. Nearest-rank times in ms.

| Run | Full p95 | Reduced p95 | Full p99 | Reduced p99 | Full CPU submission p95 | Reduced CPU submission p95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 87.11 | 82.89 | 103.04 | 95.72 | 4.34 | 4.65 |
| 2 | 90.25 | 83.17 | 104.33 | 103.14 | 3.68 | 4.87 |

An earlier paired test of mesh reduction alone had mixed p95 results (91.09 to 92.26 and 64.85 to 62.56). The combined change improved both paired runs, though CPU submission p95 increased. GPU timestamps were unavailable. The combined p95 still exceeded the 60 Hz budget by 66.22–66.50 ms and the 120 Hz budget by 74.56–74.84 ms.

| Pass | Mean draws in both | Full triangles | Reduced triangles |
| --- | ---: | ---: | ---: |
| Near shadow | 80.4 | 2,108,264 | 2,057,868 |
| Middle shadow | 187.3 | 4,057,410 | 3,776,905 |
| Far shadow | 412.2 | 8,616,841 | 7,939,523 |
| Camera depth | 258.4 | 5,954,443 | 5,154,350 |
| Opaque color | 258.4 | 5,954,443 | 5,154,350 |
| All passes | 1,216.3 | 27,267,435 | 24,659,029 |

Both paths reported 458,076,848 logical upload bytes over 240 frames. Culling and submission mode stayed fixed. GPU-driven submission remains separate work.

## Image checks

Compare full and reduced object IDs, shadow visibility and final RGB at 1080p. Desktop Metal and Chrome WebGPU on Apple Metal covered ticks 1501, 1560, 1619, 1620 and 1740, including turns of +0.75 and −1 radians, zoom and return at 1740. Desktop also covered 900 and 1980. Chrome reported no validation errors.

Across those captures at most 6,254 of 2,073,600 pixels differed in the ID pass and 5,611 in the shadow pass. At most 13,134 final pixels (0.64%) differed by more than 8/255 in any RGB channel. These are full-frame comparisons. Individual silhouettes changed. Check continuous motion through the switch for popping and light leaks before closing #118, then repeat the timings on other hardware.
