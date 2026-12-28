**Redline Rally — Casual handling and responsive audio**

User-directed follow-up to the [rain pass](2026-12-28-redline-rain.md) on `codex/redline-performance-realism`, no roadmap issue. [Review the player](https://clean-fire-8b6e.yeet.page/) or [build and drive it locally](../../samples/Redline/README.md). These measurements are local observations for the [candidate record](../releases.md#candidate-record).

## Driving

[Casual and sound changes](https://github.com/TorstenDittmann/mantis/commit/f9b2814bda62faf37a96d9891843addd0c879d30). Casual is the new default. Steering sets the turn rate, and handbraking lets the body rotate farther than the direction of travel. Grip returns progressively on release. The controller has no route lookup to steer around the next bend. The browser batches exterior dent updates after a collision. Wheel contact, springs, surface grip, damage and the cage still run in the simulation. The chase camera leads the turn. Straighten up after a clean slide of at least three metres to bank it. A tap of R costs one second and keeps some momentum.

Press Shift, click the left stick or tap MODE at selection for Simulation. Existing records stay in that mode. The three reference tapes now press Sprint on tick one. Older user tapes need the same input. The unmodified reference steering sequences still finish at ticks 6322/6357, 7222/7246 and 8188/8217 for Lynx/Kestrel on Timber, Frost and Copper. The Casual test holds the throttle and chooses digital steering every nine ticks. The same six combinations finished without impact or recovery in 3723/3615, 3737/3635 and 4005/3916 ticks from GO. The drivers and countdowns differ. These are regression checks, not times to compare across modes.

## Audio

Nine new locally bundled [sound effects](../../samples/Redline/ASSETS.md#driving-sounds) supply idle, exhaust, intake, rolling, sliding, weather and events. RPM and load control the engine crossfades. The Kestrel runs lower in pitch. Cockpit filtering, ground contact, shift cuts and lift-off change the mix. The nine-second stereo check had idle RMS 0.0296, driving RMS 0.1427 and peak 0.8913. The offline capture excludes browser stalls.

In the first published test 583 of 583 sampled worklet messages carried signal. The mixer ran dry 13 times while changing cameras and stages, colliding and taking screenshots. A separate uninterrupted drive had seven additional underruns between the countdown and finish. The old counter reported the first missing quantum of a gap and could omit its remaining frames.

[Browser change](https://github.com/TorstenDittmann/mantis/commit/d79f1e8b9ca3c4867d148bd3fc84dfae024dd730). Only a game canvas with `data-audio-tail` opts in. The audio thread keeps 44 ms of stereo samples, smooths the join over 3 ms and fades out by 180 ms if the queue stays empty. Flush discards the history. The normal mix-ahead is unchanged. `mantisAudio()` counts all missing frames and reports how many used the fallback. The replacement sound can repeat part of a transient. It cannot restore missing engine or impact events during a long stall.

## Local browser measurements

Headless Edge 159 on Windows, High, WebGPU. A virtual gamepad steered the Lynx along Timber Pass. The benchmark observes a changed renderer frame on an animation callback, so counts can miss renders and do not measure display presentation. The fixed-scale test overrides the requested internal resolution in memory. The normal player uses adaptive resolution. Load and memory pressure varied considerably across these runs.

| RTX 5050 Laptop GPU, fixed 1920 × 1080 | Ready, s | Observed updates/s | Median gap, ms | P95, ms | Worst, ms |
|---|---:|---:|---:|---:|---:|
| Casual, audio inactive | 42.1 | 14.47 | 67.4 | 100.8 | 279.0 |
| Casual, audio enabled before fallback | 45.0 | 19.61 | 47.7 | 86.2 | 839.8 |
| Final player, audio enabled | 28.0 | 32.47 | 30.0 | 40.1 | 101.8 |

All three drives reached 1,800 m without impact. The last completed in 69.54 s of measured wall time. One underrun lost 896 frames at 48 kHz, all 18.7 ms covered by the fallback. None of the slow observations showed a renderer hold. The previous rain build had reached 31.33–34.44 observations/s. This result is in that range. It does not establish a speedup from audio changes or stable 60 FPS.

The final hosted keyboard and virtual controller check recorded a clean 5.39 m drift, both modes, independent pedals, disconnect, both cars, all three stages, recovery and no page errors. With a deliberate stall, camera switches and screenshots there were seven underruns. The worklet covered 48,064 of 145,921 missing frames. The largest increase was about 1.76 s of missing samples around first entering cockpit view. Profile first cabin construction and camera switching separately from the moving chase view. Keep this scenario in the next comparison.

On Intel Gen-12LP the earlier rain build took 28.6 s to start and 24.1 s to reload. The initial Casual build took 27.8 s and 23.3 s. Over 12 seconds the adaptive collision check went from 122 to 205 observations, with P95 gaps of 341.4 and 204.4 ms respectively. Different handling changes the impact path. These figures do not isolate the performance effect of a single change.

## Reproduction

Run from the checkout root after building Release and exporting a fresh player to `artifacts/redline-web`.

```sh
dotnet run tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release tests/redline-audio.cs
dotnet run -c Release tests/redline-worklet.cs -- artifacts/redline-web
dotnet run -c Release benchmarks/redline-physics.cs
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
dotnet run benchmarks/redline-web.cs -- artifacts/redline-web
```

The smoke, slide catch, guardrail escape, recovery, 42 camera combinations and mixer checks passed. The exported worklet passed a synthetic 60 ms gap, stereo and peak checks, recovery, long-gap fade, flush and resume at 44.1, 48 and 96 kHz. Outpost verified at tick 270. Release built with zero warnings. An initial suite run exceeded the allocation limit in `VertexCacheOrderTests.APieceOfALargeMeshIsOrderedLikeASmallOne`. All nine tests in that class passed in isolation. With `DOTNET_PROCESSOR_COUNT=4` the full rerun passed 2,838 with zero failures. The optional image conversion check passed separately with `MANTIS_TEST_PILLOW=1`. No test thresholds were changed.

The 179 player files total 42,415,846 bytes. No phones, physical gamepads, other browsers or other operating systems were tested in this pass. The controls still need feedback from real drivers.
