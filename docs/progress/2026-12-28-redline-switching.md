**Redline Rally — camera switching, browser audio and controllable slides**

User-directed continuation of [the Casual pass](2026-12-28-redline-casual.md) on `codex/redline-performance-realism`, no roadmap issue. [Play the reviewed version](https://stupid-star-f0b3.yeet.page/) or [build it locally](../../samples/Redline/README.md). These figures are local measurements for the [candidate record](../releases.md#candidate-record).

## What changed

- [Driving](https://github.com/TorstenDittmann/mantis/commit/4513c39) keeps the Simulation routes unchanged. A short tap at speed produces a smaller correction. A deliberate hold still turns in. Lift to help the rear settle. The GT carries a longer powered slide. At 23 m/s with the same partial steering and handbrake test the Lynx reached 14.59° of slip and the GT 16.40°. A light brake application holds a stop. More than half brake for 13 ticks engages reverse. Releasing it slows the car.
- [Loading and rendering](https://github.com/TorstenDittmann/mantis/commit/c07dbef) prepare both bodies, the actual instrument panel, mirror and rain materials before play. A trace showed a 1,899 ms cockpit draw with no pipeline compilation. The old signed-distance glove mesh was built at first use. The new stitched grips use 4,360 triangles across both hands, down from 22,680. Each stage keeps its own solved sky and its opening sectors. Later sectors are released on a stage change. Caching the road alone still left a 661 ms first wet-stage draw in an intermediate build.
- The browser now tops up an aging audio queue after advancing the game and before drawing. Only players opting into the existing audio tail use this path. The normal lead stays at 80 ms. A covered frame uses a short stretch of prior audio. A long stall can still cause a gap.
- Dust follows the wheels. Transparent spray uses 16-sided outlines and skips invisible particles. The High shadow split covers the car in the closest tile for normal driving. Distant trees use fewer batches. The tick 385 chase audit went from 171 to 150 batches and 710,491 to 714,965 triangles. The wet cockpit went from 191 to 171 and 645,467 to 700,359. Grouping draws keeps more trees in some frusta. The comparisons use the previous wet-glass captures with identical camera, tick and quality.

## Reproduce

Build Release from the repository root and use a new output directory. The [switch benchmark](https://github.com/TorstenDittmann/mantis/commit/d75406b) uses real key events and records draws in the served script. It covers 21 transitions across all views, cars and stages without screenshots in the timed windows.

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Redline --player --no-aot --out artifacts/redline-web
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
```

The tested player has 179 files totalling 42,396,977 bytes. Its ZIP is 35,620,263 bytes. All extracted files matched the export. SHA-256 `CA180E1052203BEF11F5EAA8C0046760B69588093280E859039DD25A42E7D570`. An experimental .NET 11 AOT export built successfully at 60,444,299 bytes but repeatedly hung before readiness in Edge. It was excluded from release and performance results. Investigate that startup separately with runtime instrumentation before using AOT.

## Results

Headless Edge 159, Windows, RTX 5050 Laptop GPU, default High, fixed 1920 × 1080. Fixed mode overrides only resolution in memory. Normal play remains adaptive. The switch metric is the slowest main-thread draw in the window including 600 ms after the requested selection appeared. It excludes GPU completion. The drive metric samples changes to the renderer frame count from animation callbacks. It can miss renders and does not measure presentation.

| Slowest draw, ms | Previous | Updated | Repeat |
|---|---:|---:|---:|
| First cockpit switch | 1,994.8 | 52.6 | 50.6 |
| Copper Ridge | 747.2 | 59.7 | 58.9 |
| Kestrel GT | 150.4 | 28.9 | 22.9 |
| Frost Lake | 480.8 | 48.8 | 54.8 |
| Audio underruns over all 21 changes | 4 | 0 | 0 |

Both updated switch runs had zero held draws. The previous run lacked 139,264 audio frames and covered 29,760. At 48 kHz the uncovered total was 2.28 s. Switch-run readiness went from 28.2 s to 35.8 s and 31.1 s. The new preparation costs time at startup.

| Full Timber Pass, audio on | Ready, s | Observed updates/s | Median gap, ms | P95, ms | Longest, ms |
|---|---:|---:|---:|---:|---:|
| Previous release | 28.0 | 32.47 | 30.0 | 40.1 | 101.8 |
| Current, competing CPU load | 44.5 | 37.97 | 25.3 | 34.4 | 194.0 |
| Current, repeat after stopping hung AOT tests | 30.8 | 39.66 | 24.3 | 33.5 | 98.6 |

Both updated drives finished the 1,800 m stage without impacts. On the repeat the audio queue ran dry once, and the tail covered all 896 frames (18.7 ms). The earlier run covered both gaps in full. System load varied across measurements, and steering changes can affect the trajectory. Neither run establishes steady 60 Hz. Profile submission costs next. The earlier frame sample spent 4.7 ms in depth and 6.9 ms in the color pass on the CPU alone. The GPU timer was unavailable.

## Verification

The Release build was clean. The focused Redline smoke, physics, all 42 camera combinations, 360 matched driving states across settings, mixer and audio worklet tests passed. Outpost verified at tick 270. The Casual benchmark finished the six car-stage combinations with no impacts or recoveries. The Simulation reference timings and rollover were preserved. The native opening, chase, bend, rain and rollover audits all reported zero errors or warnings.

The Release suite passed 2,838 of 2,839 tests with the optional Pillow check enabled. During concurrent compilation and capture, the multiplayer timing check `WebRoomPaceTests.CommandsSettleAFewTicksAheadOfTheirDeadline` observed 13 ticks against a maximum of ten. All four tests in the group passed on an isolated rerun. No thresholds were changed. No other operating system, physical controller, phone or non-Edge browser was tested in this pass.
