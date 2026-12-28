**Redline Rally — braking in Casual and distant shadows**

Continuation of the [keyboard and scenery work](2026-12-28-redline-steering.md) following player feedback. No associated roadmap issue. [Play the browser build](https://intelligent-storm-2372.yeet.page/) or see the [controls and export instructions](../../samples/Redline/README.md).

## Braking before a bend

The previous keyboard test required a clean finish while holding W throughout. [7bf3b48](https://github.com/TorstenDittmann/mantis/commit/7bf3b48) keeps the steering response and engine power. Steering now sheds less speed, tyre grip limits cornering at high speed and the front runs wider under power. Sliding against a rail loses speed in proportion to the normal impulse. Simulation is unchanged. There is no automatic braking or corner speed cap.

The [physics test](../../benchmarks/redline-physics.cs) steers from the current car state every 150 ms. Its three drivers share the same steering rule. One holds W, one can coast, and one can also use S. Only the test driver looks ahead to select an entry speed. Time gained compares braking to holding W, measured from GO at 60 ticks per second.

| Stage | Car | Crashes with W / lift / brake | Seconds on S | Seconds gained |
| --- | --- | ---: | ---: | ---: |
| Timber Pass | Lynx RS | 14 / 2 / 0 | 6.60 | 4.30 |
| Timber Pass | Kestrel GT | 18 / 1 / 0 | 6.90 | 11.43 |
| Frost Lake | Lynx RS | 8 / 1 / 0 | 3.60 | 6.32 |
| Frost Lake | Kestrel GT | 10 / 2 / 0 | 4.35 | 5.43 |
| Copper Ridge | Lynx RS | 22 / 4 / 0 | 8.55 | 7.38 |
| Copper Ridge | Kestrel GT | 25 / 4 / 0 | 10.05 | 17.85 |

The braking runs stayed within 2.22 m of the centre and reproduced exactly. The lift-only driver hit the barriers on every route, though it beat the clean driver by up to 0.97 s on gravel and snow. These runs test one driving strategy. A human can choose a different line.

## Distant shadows

[bff5955](https://github.com/TorstenDittmann/mantis/commit/bff5955) changes the sun shadow distance and blend in all four presets. On High the last direct shadow fade moves from 70.5–78 m to 84.4–116 m. At tick 3550 on Timber Pass this keeps the trees and far guardrail behind the chevrons shaded. Matching native frames at 315, 3530, 3550 and 3580 plus the four other standard comparisons had identical vehicle states. The five audited frames had identical submitted batch and triangle counts and zero geometry errors or warnings. Timber at tick 3550 still submits 97 batches and 737,767 triangles.

High retains three 1024-pixel tiles. The [rendering test](../../tests/redline-rendering.cs) fits the actual cameras, checks the fade length and ensures the first High transition starts beyond the close car. A larger range spreads each tile over more ground. Fine shadows can look softer and more pixels sample two tiles. The volumetric fog shader still stops sampling at the far split. Check long straights and low cockpit angles if a separate boundary is visible.

## Hardware runs

Local [candidate record](../releases.md#candidate-record) observations with headless Edge 159 on Windows, RTX 5050 Laptop GPU. Fixed 1920 × 1080 High with sound. Same virtual controller program on the 1800 m Timber Pass stage. The published build uses adaptive resolution. Gaps are in milliseconds. Audio counts are 48 kHz sample frames.

| Build | Ready (s) | Updates/s | Median / p95 / max gap | Impacts | Underruns | Covered / missing |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Previous | 25.84 | 45.57 | 21 / 31.3 / 87.1 | 0 | 1 | 384 / 384 |
| New | 25.28 | 43.34 | 22.4 / 32.1 / 91.4 | 0 | 1 | 512 / 512 |
| Repeat | 25.85 | 45.38 | 21.4 / 31.3 / 89.5 | 0 | 1 | 512 / 512 |

The browser harness observes frame counter changes on animation callbacks. It can miss frames and does not measure display presentation. The second drive ran after the other game checks finished. Stage speeds and system load vary. Stable 60 FPS remains unproven.

The separate switch test recorded no held draws or audio underruns in 21 changes and three barrier trials. The first cockpit draw took 49.3 ms and the slowest change took 61.5 ms. The worst barrier draw took 78.8 ms. These main-thread windows overlapped some capture and CPU work.

The live build reached ready in 31.61 s with 23 of 46 sharp textures applied, reaching all 46 by the end. The hosted test exercised both cars, all stages, keyboard reversals in Simulation, a clean 6.06 m Casual drift, an impact, the rain cockpit, independent pedals, controller disconnect, braking and recovery. On snow the Kestrel slowed from 16.33 to 9.91 m/s across 25 ticks on switching from W to S. There were no page errors. One underrun appeared between the slide and impact reports. The fading audio tail supplied all 2944 missing sample frames. That does not establish perceptual continuity.

## Reproduce

Run from the checkout root after exporting and prewarming the player.

```sh
dotnet run -c Release tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release tests/redline-audio.cs
dotnet run -c Release benchmarks/redline-wheel.cs
dotnet run -c Release benchmarks/redline-physics.cs
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete --impacts
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
```

Smoke, audio, steering wheel, recovery, slide, rollover, both vehicles on all three stages, 42 High camera views and 360 matched driving states passed. All 180 files matched after ZIP extraction. The ZIP is 35,675,505 bytes, SHA-256 `051DBCB185EDA06B153531D165D244643A4B32660DB94BD640E9C73C829B830B`.

Next, isolate the cost of extra shadow blending with a fixed replay and profile host audio scheduling at the first barrier contact.
