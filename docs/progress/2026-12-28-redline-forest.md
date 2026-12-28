**Redline Rally — rain visibility, steering and browser performance**

A user-directed continuation of the [switching and audio work](2026-12-28-redline-switching.md) on `codex/redline-performance-realism`, with no associated roadmap issue. [Play this revision](https://brilliant-rain-ed99.yeet.page/) or see the [controls](../../samples/Redline/README.md).

## Changes

- [Trail braking](https://github.com/TorstenDittmann/mantis/commit/8d0df47) uses front tyre loading to tighten a steered corner. It has no effect at walking speed or with the handbrake engaged. Before the speed revision, at 25 m/s the same turn with 40% left trigger changed travel direction by 13.36° instead of 11.06° in the Lynx and 12.66° instead of 10.71° in the Kestrel. The final regression checks confirm that braking still tightens keyboard turns by over 12% and adds no turn with the steering centred. Simulation keeps its old timing.
- [Stage and cockpit](https://github.com/TorstenDittmann/mantis/commit/24880ea) group strips with matching meshes, layers, passes and cascade masks. Arrays change only as strips enter or leave. A 5,941-frame CPU replay averaged 108.5 submitted batches, previously 150.4. Larger groups made culling coarser, with about 5% more triangles after main-view culling and about 4 KB of extra managed allocations per frame in the replay. The colour changes follow individual trees and patches of canopy. The new wet glass uses the same number of masks and instances. Illuminated graduations and the redline sectors share the lettering batch, removing 70 transforms and 564 triangles from the cockpit.
- [Depth rendering](https://github.com/TorstenDittmann/mantis/commit/2c56330) reuses projection uniforms for adjacent plain PBR depth draws. Cutouts, vertex functions, foliage without a PBR material and impostors keep their own data.
- [Startup](https://github.com/TorstenDittmann/mantis/commit/0e5d196) uses an optional 49,941-byte gzip file with the two atmosphere pipelines. A fresh browser records source and descriptors from the local player. No user profile, compiled binary or adapter information travels with it. A browser without a populated cache can compile these alongside the runtime. The existing source and layout checks decide whether an entry is usable. Ordinary exports remain playable without this step.
- The audio worklet still keeps a 44 ms stereo history and normally queues 80 ms. On a loaded initial live test the player ran out of sound for 280 ms during a change to rain. Across the entire test 10,112 frames were uncovered after the old fade, about 211 ms. The revised fallback now fades to silence by 340 ms. It can sound repetitive or quieter while covering a long stall. It cannot recover missing events. Underruns and fallback frames are still reported.

## Faster Casual cars and rain visibility

The [handling and weather revision](https://github.com/TorstenDittmann/mantis/commit/d3560ff) keeps launches familiar. Extra power and lower drag build between 24 and 34 m/s. The cornering limit increases above 30 m/s. At 34 m/s, tapping a steering key for four ticks turned the car 0.26° instead of 0.44°. Eight ticks gave 1.68° instead of 2.11°. Holding for twelve gave 6.52° instead of 5.72°. The measurement ends at tick 26 in every case. Reversing the input crossed centre within seven ticks. Full stick deflection shares the key ramp. Partial commands and slide catches keep their earlier response.

These are peak speeds in km/h from the scripted keyboard driver. Each Casual run finished twice with matching state and no hits.

| Stage | Lynx RS | Kestrel GT |
| --- | ---: | ---: |
| Timber Pass before | 128.1 | 132.3 |
| Timber Pass now | 143.5 | 152.0 |
| Frost Lake now | 143.1 | 152.7 |
| Copper Ridge now | 140.4 | 147.7 |

Timber Pass took 3,338 and 3,216 ticks from GO, down from 3,722 and 3,631. Simulation kept all six finish ticks. Run `dotnet run -c Release benchmarks/redline-physics.cs` to repeat the steering, speed, braking, slide, impact and recovery checks.

On Copper Ridge a thinner water film leaves the warm forest colours visible between puddles. Less low fog, broken cloud and a separate wet grade improve sight lines. Rainfall, the running droplets, wipers and puddle coverage stay in place. The cockpit at tick 297 still drew 122 batches and 699,795 triangles. In the same patch of windscreen the mean per-pixel RGB range increased from 7.2 to 18.9 on a 0–255 scale compared with the build just before this weather change. This samples every third pixel across and down from (680, 170) to (1240, 495) exclusive in the 1920 × 1080 capture. Other stages retain their previous lighting.

| Replay at 1080p | Tick | Batches at 7c997c4 | Batches now |
| --- | ---: | ---: | ---: |
| Wet cockpit | 297 | 171 | 122 |
| Chase | 385 | 150 | 117 |
| Timber bend | 3550 | 140 | 96 |
| Stage selection | 0 | 154 | 103 |
| Rollover | 456 | 171 | 127 |

These are scene submissions before per-pass culling. All five views used matching vehicle states. When recording again, build both hosts. The CLI `run` command builds the headless host and `capture` uses the desktop host. Use the first capture without `--no-build` after changing game code.

## Reproduce

Run in a Release checkout, using a new output directory. The optional opening recorder needs the Playwright browser used by the benchmark. The default on Windows is Edge. Each of the last three commands opens a fresh browser context.

```sh
dotnet build -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Redline --player --no-aot --out artifacts/redline-web
dotnet run -c Release tools/redline-prewarm.cs -- artifacts/redline-web
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete --impacts
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
```

The verified export of `d3560ff` contains 180 files totalling 42,454,841 bytes. The 35,674,100-byte ZIP has SHA-256 `914BDF2E8BC6F8BB69890807DA0B8DCCCC105DB11A73436C8403FFB5E3A7D759`. Each extracted file matched the original. The benchmark uses the extracted copy, also used for publication.

## Results

Local observations for the [candidate record](../releases.md#candidate-record). Headless Edge 159 on Windows, NVIDIA RTX 5050 Laptop GPU, High at fixed 1920 × 1080. The published player uses adaptive resolution. The driver samples renderer frame counter changes in animation callbacks. It can miss renders and cannot measure actual display presentation. Startup is navigation to the ready mark. System load varied considerably, including concurrent compilation and tests. Do not treat the rate differences as isolated gains from rendering changes.

A cold trace of the earlier ZIP took 31.4 s, including 9.9 s to prepare the two looks and 19.8 s waiting for pipelines. Seeding all 35 shaders delayed loading the runtime. The smaller trial with the two atmosphere pipelines reached readiness in 28.1 s. The first switch test sometimes missed a tap of the stage-selection axis. It now holds each key through the first matching draw and reports a timed-out selection after ten seconds.

### Timber Pass at full resolution

| Build | Ready s | Updates/s | Median ms | p95 ms | Max ms | Underruns | Missing frames | Uncovered |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 7c997c4 | 30.86 | 40.88 | 23.5 | 33.1 | 96.5 | 1 | 1024 | 0 |
| First candidate | 30.85 | 36.62 | 26.2 | 37.1 | 118.5 | 1 | 2432 | 0 |
| 7c997c4 under load | 37.38 | 19.35 | 44.7 | 104.5 | 349.2 | 3 | 6272 | 0 |
| First candidate under load | 70.52 | 23.68 | 34.1 | 93.4 | 361.3 | 3 | 9728 | 0 |
| Longer audio fade | 36.91 | 34.04 | 28.2 | 40.8 | 117.9 | 1 | 384 | 0 |
| Published | 33.99 | 46.79 | 20.2 | 30.9 | 87.9 | 1 | 512 | 0 |

The published ZIP finished 1800 m with 0 hits. Of 3 gaps above 50 ms, 0 reported a held frame. The [earlier pipeline issue](2026-12-28-redline-rain.md) produced multi-second stalls. That duration did not recur here. A consistent 16.67 ms per frame remains out of reach on this test. System load changed substantially across these drives. The timing alone does not establish an overall startup improvement.

### Isolating early shader compilation

Four fresh Edge processes loaded the same extracted build over localhost. A temporary copy of the switching benchmark stopped at ready and changed only the name of the `mantis-pipelines` meta tag in memory for the disabled trials. In order, the runs took 30.04 s off, 28.52 s on, 28.29 s on and 31.75 s off. Pipeline hits were 0, 2, 2 and 0. Starting those two shaders early cut mean time to ready from 30.89 to 28.41 s. The mean remaining pipeline wait fell from 18.94 to 16.78 s. This estimates the effect of that option in two runs per setting. Remote download and machine load can outweigh the saving.

### Camera, stage and vehicle changes

The new switching run reached ready in 32.92 s. It used 2 seeded pipelines and waited 18.01 s for outstanding pipelines. The first cockpit draw took 79.9 ms. The test watches each switch until 600 ms after acknowledgement. These are main-thread draws, separate from the frame gaps in the drive above.

| Window | Worst draw ms | Holds | Underruns | Missing frames | Covered frames |
| --- | ---: | ---: | ---: | ---: | ---: |
| 21 selections | 99.9 | 0 | 1 | 896 | 896 |
| Three rail impacts | 84 | 0 | 0 | 0 | 0 |

The audio counters use 48 kHz sample frames. They include frames covered by replaying and fading recent sound. Even with full coverage a hitch can change pitch or volume. These checks cannot rule out audible glitches.

### Validation

- The hosted player reached ready in 33.43 s with 2 early pipeline hits. Edge exercised a virtual gamepad and keyboard, both cars, all three stages, mode selection, brake and throttle together, controller disconnect, handbrake, impact, wet cockpit and recovery. There were 0 page errors. 1278 of 1278 submitted blocks had signal above 0.002. A 5.78 m drift registered. The worklet reported zero underruns. This run includes screenshot capture overhead.
- Release build and suite passed during renderer development with 2,839 passes and no skips. The final rain and speed revision passed Redline smoke, the twelve car, stage and handling combinations, 42 High camera audits and 360 matching driving states. The mixer and Outpost replay also passed during this pass. The exact browser processor passed 60 and 290 ms gaps, decay, recovery and flush at 44.1, 48 and 96 kHz.
- Next, time the main scene and shadow passes separately from CPU submission. Compare strip sizes with per-pass triangle counts and draw time at a fixed route speed. Compare cold loading in alternating runs under the same load before seeding more shaders. Keep the controls, wet cockpit and impact checks in the loop.
