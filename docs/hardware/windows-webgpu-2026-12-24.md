# Windows WebGPU hardware record, 2026-12-24

What live bounce light, detail streaming and eight sample games cost on an RTX 5050 laptop, and whether their pictures repeat. It follows the [candidate record](../releases.md#candidate-record) fields. No budget has been agreed, so it approves none. The pictures are reviewed references for this machine.

## Machine

| Field | Value |
| --- | --- |
| Device | Acer Nitro ANV15-52 laptop, on AC power, Windows power plan "Full Power", nobody using it |
| OS | Windows 11 Pro 26H2, 10.0.26300.10251, x64 |
| CPU, RAM | Intel Core i7-13620H, 15.7 GiB |
| GPU | NVIDIA GeForce RTX 5050 Laptop GPU, 8 GB, driver 610.91 |
| Display | 1920 × 1080 at 165 Hz |
| Renderer | `WebGPU wgpu-native 29.0.1.1 / vulkan / NVIDIA GeForce RTX 5050 Laptop GPU` |
| Browser | Microsoft Edge 159.0.4402.78 |

Games were built from [4caa4b9](https://github.com/TorstenDittmann/mantis/commit/4caa4b9), and the light and streaming measurements from [ad3f340](https://github.com/TorstenDittmann/mantis/commit/ad3f340). The two differ in tests and docs only. The Release build had no warnings. 1,850 tests passed and one was skipped. Everything below ran twice. `a / b` are the two runs, and a single number is from the first.

## Live bounce light

`dotnet run tests/live-light-smoke.cs -- --measure`, 1920 × 1080, 300 frames each. Median GPU time per frame, with the 95th percentile in brackets, in milliseconds:

| Hall | Without | Live, at rest | Live, a lamp keeps switching | Baked, same probes |
| --- | ---: | ---: | ---: | ---: |
| Small, 405 probes, 36 triangles | 1.01 (1.03) / 1.02 (1.12) | 3.53 (4.12) / 3.35 (3.80) | 3.73 (3.86) / 3.53 (3.70) | 3.53 (3.57) / 3.35 (3.43) |
| Small, 2,006 objects, 243,236 triangles | 4.09 (4.75) / 4.17 (4.78) | 15.82 (16.34) / 16.08 (16.59) | 16.38 (16.70) / 16.56 (16.76) | 15.91 (16.24) / 16.08 (16.22) |
| Medium, 1,445 probes | 0.86 / 0.85 | 2.80 (3.00) / 2.84 (2.91) | 2.96 (3.07) / 3.02 (3.08) | 2.80 (2.87) / 2.85 (2.90) |
| Medium, dense | 2.84 (3.01) / 2.84 (3.13) | 10.71 (11.16) / 10.88 (11.07) | 11.10 (11.43) / 11.28 (11.94) | 10.94 (11.42) / 10.88 (11.13) |
| Large, about 15,125 probes, dense | 1.60 (1.79) / 1.61 (1.85) | 6.21 (6.36) / 5.95 (6.06) | 6.24 (6.36) / 6.26 (6.32) | 5.92 (6.15) / 5.95 (6.03) |

- Tracing 506 to 512 probes in a frame took 0.20 to 0.55 ms. At rest it took nothing.
- Most of the cost is surfaces reading the probes: 2 to 12 ms in these halls. A bake costs the same to read, within 0.3 ms.
- The first frame, which settles the whole box, took 62 to 66 ms in the plain halls and 172 to 205 ms in the dense ones. With a bake it took 4 to 17 ms.
- The light held 0.7 to 40.2 MB of graphics memory.
- The large hall kept updating for about half a minute after a change.

## Detail streaming

The [lane of 60 boulders](../detail-streaming.md#measurements) and the [boulder scan](../scans.md#measurements), each with room for everything and with a tight budget:

| | Lane | Lane, 14 MiB | Boulder | Boulder, 12 MiB |
| --- | ---: | ---: | ---: | ---: |
| Size | 1920 × 1080 | 1920 × 1080 | 1620 × 1080 | 1620 × 1080 |
| Longest time with a standby | 227 / 233 ms | 472 / 472 ms | 121 / 121 ms | 1,148 / 1,142 ms |
| Most graphics memory for detail | 50.8 MB | 14.7 MB | 19.6 MB | 12.6 MB |
| Worst frame, cold start | 37.2 / 38.6 ms | 38.5 / 36.1 ms | 35.7 / 35.8 ms | 37.7 / 35.3 ms |
| Worst frame, going in | 5.1 / 5.5 ms | 5.3 / 5.1 ms | 6.1 / 3.9 ms | 5.0 / 4.3 ms |
| Worst frame, going back | 11.2 / 12.0 ms | 10.5 / 4.9 ms | 13.2 / 5.2 ms | 3.8 / 8.1 ms |
| Worst frame, in again | | | 2.3 / 4.0 ms | 4.1 / 2.9 ms |

With everything uploaded before the first frame, the lane's worst frames were 26.5 / 27.4 ms at the start, 10.7 / 11.3 ms out and 4.1 / 4.1 ms back. The cliff scan was not measured: its download failed three times, the last time after ten minutes.

## Games

Standard quality at 1920 × 1080 unless noted. Milliseconds per frame:

| Game and place | Median | p95 | Worst | GPU passes |
| --- | ---: | ---: | ---: | ---: |
| Courtyard: climb | 8.2 | 9.5 | 10.2 | 5.1 |
| square | 12.0 | 13.2 | 14.6 | 8.5 |
| arch | 9.6 | 11.4 | 12.8 | 6.1 |
| door | 8.4 | 9.1 | 10.5 | 5.3 |
| hall | 9.7 | 11.3 | 11.7 | 6.2 |
| First Light: forest | 16.7 | 21.9 | 38.3 | 9.0 |
| knight | 15.5 | 24.9 | 39.0 | 6.5 |
| falls | 22.1 | 28.8 | 62.8 | 13.2 |
| sunrise | 19.6 | 28.5 | 39.8 | 10.0 |
| After the Rain: start | 11.3 | 11.9 | 13.2 | 8.8 |
| shop | 11.3 | 12.5 | 14.3 | 8.8 |
| paving | 10.6 | 11.2 | 11.7 | 8.0 |
| lantern | 11.4 | 12.0 | 14.2 | 8.6 |
| bend | 12.7 | 14.6 | 15.1 | 10.1 |
| tower | 8.3 | 9.1 | 9.3 | 6.1 |
| Wilderness: trailhead | 26.5 | 31.0 | 48.2 | 14.7 |
| forest | 22.8 | 34.0 | 41.6 | 12.4 |
| ferns | 22.2 | 29.4 | 44.4 | 15.1 |
| clearing | 21.7 | 26.1 | 42.9 | 13.2 |
| climb | 19.7 | 28.8 | 39.6 | 9.0 |
| ridge | 15.2 | 27.1 | 37.0 | 6.4 |
| Glasshouse, review at 720p: entrance | 1.9 | 2.2 | 4.9 | not reported |
| approach | 2.1 | 2.4 | 9.5 | not reported |
| armillary | 2.1 | 2.5 | 4.9 | not reported |

`tools/route_check.cs` recorded each route twice, and every picture was identical.

**Ridgeway through a year**, 240 frames each, run a / b:

| | Median | p95 | Worst | GPU passes |
| --- | ---: | ---: | ---: | ---: |
| Summer, tick 560 | 17.9 / 18.4 | 28.1 / 39.8 | 58 / 68 | 10.3 / 10.3 |
| Autumn, tick 1140 | 20.0 / 20.0 | 52.5 / 50.3 | 1,465 / 107 | 12.0 / 12.0 |
| Winter, tick 1750 | 17.3 / 17.7 | 34.1 / 37.5 | 117 / 152 | 8.6 / 8.6 |
| End of winter, tick 2200 | 15.6 / 16.0 | 27.7 / 31.5 | 48 / 55 | 9.1 / 9.1 |

**Undercroft with live light**, 60 frames each, run a / b:

| | Median | p95 | Worst |
| --- | ---: | ---: | ---: |
| Before the breach, tick 340 | 2.52 / 2.39 | 3.29 / 3.27 | 5.80 / 5.17 |
| The wall breaks, tick 415 | 3.25 / 3.05 | 4.99 / 3.89 | 511 / 111 |
| After the repair, tick 535 | 2.23 / 2.19 | 2.70 / 2.58 | 4.17 / 4.02 |

The worst frames of 1,465, 511 and 111 ms were not looked into.

**Outpost** ended at tick 69:

| Quality | Median | p95 | Worst |
| --- | ---: | ---: | ---: |
| review | 2.46 / 2.48 | 2.64 / 2.71 | 2.88 / 5.37 |
| standard | 2.62 / 2.65 | 2.90 / 3.95 | 2.95 / 4.21 |
| cinematic | 2.94 / 2.93 | 3.33 / 3.20 | 3.42 / 4.14 |

- From start to a written picture it took 1.44 to 1.47 s with an empty pipeline cache and 1.38 to 1.43 s with a kept one. The driver's own cache was probably warm both times.
- The desktop export is 246,445,435 bytes. The web exports are 34,046,282 bytes for Outpost, 21,212,715 for Undercroft and 60,787,985 for Courtyard, uncompressed.

**Most process memory**, not graphics memory, run a / b in MiB: Courtyard 873 / 873, First Light 1,647 / 1,634, After the Rain 728 / 729, Wilderness 716 / 715, Outpost at standard 721 / 721, Ridgeway in autumn 1,060 / 972.

## Fixed views

22 views from eight games were drawn twice each, and all 22 were identical to the last pixel. The [sheet](windows-rtx-5050-2026-12-24.jpg) shows them reduced, and the [list](windows-rtx-5050-2026-12-24.sha256) holds the SHA-256 of each full picture. The names end in the seed, for the Courtyard, and the tick. **Reviewed references.** Torsten Dittmann approved all 22 on 2026-12-24 from the reduced sheet, with a tolerance of 2 of 255 in red, green and blue. Alpha must match exactly. The approval holds for this GPU with driver 610.91. The second run is the first comparison against them, and it passed with no difference. For later comparisons use `--tolerance 2 2 2 0`, as [described here](../hardware-references.md). The full pictures stay on the test machine, so a comparison elsewhere has to draw them again at 4caa4b9 and check them against the list.

## Rendering tests

| Test | Result |
| --- | --- |
| `live-light`, `live-light-change`, `undercroft-light` | Pass, desktop and Edge |
| `detail-streaming` | Failed at 4caa4b9, because the test walked on before its details had loaded. Passes at ad3f340. |
| `scan`, `ridgeway` | Failed in a checkout with converted line endings, pass without. Ridgeway's desktop and browser pictures differ by 1.60 to 2.20 of 255 on average. |
| `season`, `wind` | Not run, naga is not installed there |

Git for Windows converted the line endings of files under `samples/*/Art`, which made prepared assets count as stale. `.gitattributes` now prevents that.

## MacBook, pictures only

A MacBook Pro (Mac15,6, M3 Pro with 14 GPU cores, 18 GB, macOS 27.3.1, Metal, Chrome 159.0.8154.113) ran the tests while it was in use for other work. **No speed was measured on it.**

- 1,850 tests passed and one was skipped.
- `live-light`, `live-light-change`, `undercroft-light`, `season` and `ridgeway` pass on the desktop and in Chrome.
- `detail-streaming` and `scan` failed for the loading reason above. They were not run again after the fix.
- `wind` failed on a package cache that several builds wrote at once. It was not run again.
- 21 of 22 views could be compared between two runs. Nine were identical. In eleven, at most 1,688 pixels differed. In Wilderness at tick 1500 it was 10,653 pixels, 108 of them by more than 8 of 255. The cause is unknown.

## Not measured

- Any speed on the Mac, and anything on AMD graphics or Linux with a graphics card.
- Safari, Firefox and phones.
- A physical controller.
- Frame times in a browser on hardware.
- The cliff scan, and wind on hardware.
- Graphics memory of whole games.
