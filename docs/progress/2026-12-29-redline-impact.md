**Redline Rally — shadow work and impact audio**

Player-directed continuation of the [braking and distance pass](2026-12-28-redline-braking.md), no associated roadmap issue. [Play the verified export](https://intelligent-wave-04b0.yeet.page/) or read the [controls and build instructions](../../samples/Redline/README.md).

## Shadow and camera work

The High preset stays at three 1024-pixel tiles, full shade to 84.4 m and a fade to 116 m. A diagnostic drive on the previous player timed a median 20.3 ms inside the main-thread Draw call. WebGPU timestamps on 144 sampled 3072 × 1024 depth passes gave a median 0.13 ms each. Those passes exclude copies and sampling the maps during lighting. The profile adds instrumentation and is excluded from the drive comparison.

[ba9abab](https://github.com/TorstenDittmann/mantis/commit/ba9abab) shares the six clipping planes within each pass and reuses empty or single visible instance ranges between the main camera's depth, motion and colour passes. The renderer clears those ranges for each new picture. Other cameras, shadow tiles and multi-range draws retain their own culling. Shadow overlays skip tiles outside the combined reach of moving casters. Static casters can be rejected earlier in the overlay pass. Cones and reflective bands use immutable transforms until a cone moves at their gate.

Seven native 1920 × 1080 captures matched the previous PNG hashes and vehicle states exactly. These were the demo at 0, 3530, 3550 and 3580, chase at 385, rain at 297 and rollover at 456. The five standard audits had unchanged triangle and batch counts, no warnings and no errors. Cached and uncached images matched exactly on each backend in the cascade fixture. Native and browser counters agreed on all 131 frames.

## Impact handling

[aca370c](https://github.com/TorstenDittmann/mantis/commit/aca370c) copies just the cage offsets for Casual web deformation. Scratch vertices grow in reusable blocks of 1024 vertices. Deformation checks a 4 ms budget every 128 vertices and publishes all panels on a later draw. A separate CPU check on the two car bodies found that initial scratch construction fell from 4.2 and 3.8 MB to under 3 KB. Total scratch can still grow to about 4 MB and visible dents can take longer to finish. The live solver is unchanged.

[bfe0716](https://github.com/TorstenDittmann/mantis/commit/bfe0716) opts Redline into a 108 ms audio queue, up from 80 ms. After the game sends an impact to the mixer, the rumble callback requests 168 ms for 850 ms, even without a controller. The host fills the queue after stepping and before drawing, including frames skipped for GPU backpressure. The extra lead drains naturally. This trades some input-to-sound latency for resilience. Other players retain their previous targets.

The fixed-scale switch test recorded zero held draws or missing audio samples across 21 changes and three barrier trials. First cockpit took 48.7 ms. Worst change took 54.8 ms, previously 61.5 ms. The three impact windows peaked at 52.9, 26.4 and 48.5 ms, previously 78.8, 40.5 and 33.0 ms. Each trial reached the raised target and returned to 108 ms. These are main-thread draw times. The worklet check also simulates a 145 ms stall after contact at 44.1, 48 and 96 kHz.

## Fixed 1080p browser

Local [candidate record](../releases.md#candidate-record) observations on Windows with headless Edge 159 and the RTX 5050 Laptop GPU. High, fixed 1920 × 1080, sound on. The public player adapts its internal scale. The virtual controller drove Timber Pass with the same steering and braking program. The columns show callbacks observing a new renderer frame and, where available, the direct change in the submission counter. Neither measures presentation. Gaps are in milliseconds.

| Run | Ready (s) | Updates/s | Submissions/s | Median / p95 / max | Gaps over 33.3 ms | Underruns |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Previous release, prior session | 25.85 | 45.38 | — | 21.4 / 31.3 / 89.5 | 105 | 1 |
| New build, first run | 32.24 | 42.95 | — | 22.8 / 31.2 / 95.7 | 88 | 0 |
| Previous ZIP, CPU tests running | 27.99 | 40.24 | 40.24 | 24.3 / 34 / 102.3 | 161 | 1 |
| New ZIP, isolated | 30.73 | 44.63 | 44.63 | 21.7 / 32.5 / 86.2 | 129 | 0 |
| Previous ZIP, isolated | 29.29 | 42.84 | 42.84 | 22.5 / 34.4 / 103.6 | 181 | 1 |

The isolated runs used the same harness after the regression jobs finished. A hosted check ran between them. Both builds completed the 1800 m stage with zero collisions. Load and stage positions at each draw vary. Stable 60 FPS remains unproven. Further profiling should separate the CPU time spent submitting materials from visibility and motion vector work.

## Hosted checks

The isolated hosted player reached ready in 32.57 s. It exercised both cars, three stages, keyboard and gamepad input, a clean drift, a collision, cockpit, rain, braking and recovery. It logged 0 page errors and 0 audio underruns overall. The interval from the slide through the impact had 0 new underruns. It applied 46/46 sharp textures by the end.

A separate hosted run overlapped the GPU-intensive shadow suite. It logged 32 underruns, including two at the stage selector. The count was 21 both before and after the barrier hit. The fallback covered 289,987 of 292,483 missing sample frames, leaving 52 ms uncovered in total. A busy machine can still cause audible gaps. The counters do not establish perceived continuity.

## Checks

The full Release suite passed 2837 tests on the first run. Windows denied a temporary Git checkout for a merge test. That test, its second variant and the optional image conversion test passed on retry with a project-local temporary directory and Pillow enabled, covering all 2839 tests. Redline smoke, 42 views, 360 matched driving states, both cars on all three stages, staged damage, audio, wheel and Outpost verification passed.

After export and pipeline preparation, run from the repository root.

```sh
dotnet run -c Release tests/cascades-smoke.cs
dotnet run -c Release tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release tests/redline-audio.cs
dotnet run -c Release tests/redline-worklet.cs -- artifacts/redline-web
dotnet run -c Release benchmarks/redline-physics.cs
dotnet run -c Release benchmarks/redline-wheel.cs
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete --impacts
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
```

All 180 files matched after ZIP extraction. The archive contains 35,676,464 bytes, SHA-256 `729D74A4DC168485853CE428502E280D66660AC46E1D943E87BC1F29133DD8CE`.
