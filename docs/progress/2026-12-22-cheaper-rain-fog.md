**Cheaper fog in rain, 2026-12-22**

Part of [#312](https://github.com/TorstenDittmann/mantis/issues/312).

- Rain and snow thicken the air outside shelters, so with any shelter in the scene every ray was marched and every lamp sample checked against the shelters. Now each ray first finds the part of its path that a shelter can cover. A ray that no shelter can cover needs no steps, and samples outside that part skip the check. Scenes with a rain map check the whole ray as before.
- At 960 x 540 in Mesa's software renderer the atmosphere pass takes 55 to 58 ms instead of 81 to 95 in rain (seed 1, tick 1000). In three rain frames the picture differs from before by at most 0.06 of 255 on average. In one of them 35 single pixels change by more than 2 of 255. The frame after the rain is identical.
- The weather, rain map, atmosphere, fog box and After the Rain smoke tests pass on the desktop and in Chromium.

**M3 Pro at 1920 x 1080 with the [cheaper lamp glow](2026-12-22-cheaper-lamp-fog.md), before this change** (1b0c2c6c, standard quality, mains power, times in milliseconds)

Offscreen, 600 frames from tick 1000:

| Condition | Median | p95 | GPU total | Opaque | Atmosphere | Occlusion |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| After the rain | 18.04 | 19.92 | 14.80 | 7.66 | 2.40 | 2.06 |
| Repeat | 18.72 | 20.64 | 15.13 | 7.88 | 2.45 | 2.13 |
| Rain | 20.88 | 22.56 | 18.05 | 7.84 | 5.54 | 2.07 |
| Dry | 14.77 | 16.13 | 11.27 | 4.33 | 2.39 | 2.07 |

In a window on the 120 Hz display, 2,400 frames:

| Condition | Vsync | Average | Median | p95 | p99 |
| --- | --- | ---: | ---: | ---: | ---: |
| After the rain | off | 16.61 | 16.65 | 25.13 | 25.41 |
| Rain | off | 18.93 | 16.65 | 25.13 | 33.31 |
| Dry | off | 13.76 | 13.12 | 16.83 | 17.77 |
| After the rain | on | 16.53 | 16.65 | 24.59 | 25.41 |

Frames land on steps of 8.33 ms, so a wet frame that just misses two steps takes three. Nearly all of the time is spent waiting for the GPU or the display.

Remaining: this change is not timed on the M3 Pro. Wet frames still miss a p95 of 16.67 ms there.

Next action: trace reflections at half resolution, since the wet opaque pass costs about 3.3 ms more than the dry one.
