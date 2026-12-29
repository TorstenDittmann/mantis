# Redline Rally · Cockpit, braking and browser CPU time

29 December 2026 · [Play the exported build](https://wise-storm-cf18.yeet.page/) · [Controls and reproduction](../../samples/Redline/README.md)

## How it plays

The menu still shows the selected car from outside. Start Stage and W now launch in the cockpit on both handling modes. Click or tap the stage keys or the setup rows in a browser. R at selection chooses chase, F previews other views and C switches between cockpit and chase. A preview keeps the menu visible. X restores the default camera for a new run. R during a run still means recovery. The browser converts a hit on the HUD into a regular input command, so replays need no new input format. The demo, chase and rollover tapes now request the exterior camera explicitly.

S is the service brake. Space is the rear handbrake. Casual ramps pressure up over ten ticks and releases it over about seven. The rear tyres lose cornering grip as the wheels slow. Simulation physics, top speed and steering are unchanged.

Peak sideslip at 23 m/s, coasting into full steering in the physics benchmark

| Space held | Previous Lynx | Lynx RS | Kestrel GT |
| --- | ---: | ---: | ---: |
| 100 ms | 12.90° | 4.31° | 4.30° |
| 217 ms | 22.52° | 7.36° | 8.02° |
| 400 ms | 33.53° | 14.87° | 14.94° |

The Lynx left the long pull at 17.47 m/s. A 400 ms pull at 34 m/s reached 13.16°. Both cars still slide on a deliberate pull and straighten after release. Across the six Casual keyboard routes, holding W caused 8–25 impacts per stage. The controller that braked into bends finished all six without contact. The input tests measure the game model only.

## What changed in rendering

- The mapped and plain lighting shaders already test the ambient occlusion flag. Prepared views can now share a shader that includes that test. The same binding layouts, history checks and occlusion settings apply. Two fog recipes still come from `opening.bin`. No cockpit work moved into the first turn.
- The GPU host resolves views and samplers in the same loop as layout selection. Shadow draws bind only the base colour. A single uniform block can reuse its previous bind group when buffer, layout and size agree. Encoder recycling clears the reference. Group keys hash the handle span together.
- The sample keeps one text layout per HUD label slot, reuses road draw data and shares 19 immutable roadside meshes between stage starts. The latter saved 3,418,944 bytes of allocations preparing the two other stages. In a separate 2,400-tick native microbenchmark the median game step plus scene construction went from 67.1 to 49.8 µs, excluding the graphics host.
- The gradual High shadow fade from about 84 to 116 m and the impact audio queue remain in place. Matched native PNGs at 1920 × 1080 were byte-identical for chase 385, wet cockpit 297, bend 3530/3550/3580 and rollover 456. The seventh pair shows the new selection screen.

## Browser measurements

Windows, headless Edge 159, RTX 5050 Laptop GPU, High, fixed 1920 × 1080, sound enabled. Each full run drove Timber Pass with the same virtual controller in Casual. The previous chase row uses the isolated result from [the previous release](2026-12-29-redline-impact.md). The previous cockpit run selects C before driving. The new chase run selects R. Each row is a single run. Browser callbacks observe new renderer frames. Submissions count actual renderer counter changes. Neither measures display presentation.

| Build / camera | Ready | Observed/s | Submitted/s | Median | p95 | Longest | Audio underruns |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Previous cockpit | 27.90 s | 46.07 | 46.07 | 20.9 ms | 31.4 ms | 97.8 ms | 0 |
| Current cockpit | 23.85 s | 48.49 | 48.49 | 19.7 ms | 30.9 ms | 110.7 ms | 0 |
| Previous chase | 30.74 s | 44.63 | 44.63 | 21.7 ms | 32.5 ms | 86.2 ms | 0 |
| Current chase | 24.01 s | 46.22 | 46.22 | 20.6 ms | 32.7 ms | 90.8 ms | 0 |

The switch test reached ready in 23.32 s versus 29.37 s. Its pipeline wait fell from 14.79 to 10.65 s. Compiled pipeline count fell from 33 to 29, with both fog recipes used. The hosted player reached ready in 30.52 s on this connection with 25 of 46 streamed textures applied. All 46 arrived without errors. The published player retains adaptive resolution.

In separate 22 s profiled chase drives, CPU submission averaged 18.54 → 13.45 ms, with medians of 17.8 → 14.3 ms. Mean depth time moved from 2.93 to 2.09 ms, colour from 4.13 to 3.06 ms and reflection views from 2.53 to 1.81 ms. These samples include countdown and vary with cache refreshes and scheduling. Sampling every tenth draw yielded 83 and 95 samples with about 341 and 316 draws per sampled frame. These figures include differences in draw mix. For future measurements, `benchmarks/redline-stage.cs --fixed --profile` samples the engine profiler every tenth driving observation after the countdown.

## Checks and limits

- 21 menu changes, including 17 camera changes, had no held draws or audio underruns. The slowest camera draw was 53.9 ms. The slowest stage change took 60.0 ms. Three barrier trials in cockpit, chase and cockpit peaked at 23.6, 35.6 and 22.5 ms respectively. All reached a 168 ms audio lead and returned to 108 ms without missing frames.
- The hosted browser check clicked through the menu, started in cockpit, caught a 4.72 m slide, checked keyboard and gamepad input, switched views, hit a barrier, drove in rain and snow, braked and recovered. Zero page errors and zero audio underruns. Both new full runs also recorded zero underruns. In the separate instrumented chase run, the worklet supplied 576 fallback frames during one 12 ms underrun. Queue counters cannot certify uninterrupted sound on every device.
- Release built without warnings. 2,838 engine tests passed together. The remaining asset preparation test passed in isolation after a Windows directory rename error. Redline smoke, Outpost completion, audio, steering, physics, lighting transitions, all 42 High views, 360 simulation comparisons and five geometry audits passed. Shadow counters agreed for all 131 native and browser probe frames. Cached shadows matched uncached output on each backend.
- Stable 60 FPS still needs shorter frames. The cockpit run had one 110.7 ms gap at 32 m and several 50–68 ms gaps around 1,440–1,460 m. The benchmark did not mark those as held for compilation. Next, separate pass encoding and buffer updates at those stations from browser scheduling. Avoid trading away mirror visibility or shortening the shadow fade.

## Reproduce

Use a fresh export and run tests serially. From the repository root after building Release, use the following commands.

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Redline --player --no-aot --out artifacts/pace
dotnet run -c Release tools/redline-prewarm.cs -- artifacts/pace
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/pace --fixed --discrete --impacts
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/pace --fixed --discrete --audio
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/pace --fixed --discrete --audio --chase
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/pace --fixed --discrete --audio --short --profile
```
