**SHOW-02 · After the Rain, a wet street at night with one recorded walk**

[Issue #312](https://github.com/TorstenDittmann/mantis/issues/312). [After the Rain](../../samples/AfterTheRain/README.md) follows a traveller down a wet cobbled street, past eight lanterns and three that swing on ropes, to a clock tower. The rain has put one lantern out, and the walk lights it again. The same input runs after the rain, in steady rain, in mist and on dry stone. The engine change that came with it is in [its own note](2026-12-22-scale-change-flicker.md).

The scene joins screen reflections with four computed probes (GFX-07), eleven lanterns and a shop window that all cast shadows from one spot view each (LIT-02), and the weather timeline with its finer rain, separate ripples and fog (SKY-02). Per-light `Specular` keeps the fill lights from adding glitter to the wet setts, and `Scatter` keeps the baker's lamps out of the fog. The figure and the photographed surfaces are the CC0 files of The Courtyard.

`dotnet run tests/after-rain-smoke.cs` on Linux x64 with Lavapipe and SwiftShader in Chromium:

```text
Wet against dry stone: paving 13.9, walls 3.2 of 255. The darkest tenth is 13 in clear air and 33 in mist
The walk changes wet paving by 3.3 and dry paving by 1.0 of 255
Lanterns offscreen: the picture averages 55.6 33.6 17.9 with traced reflections and 56.9 34.9 19.0 without
The shadow handover changes the picture by 3.45, the ticks around it by up to 4.31 of 255
Desktop and browser differ by 0.39 to 0.67 of 255 on average over four frames
```

`mantis audit` reports no errors or warnings in 490,000 triangles.

## Frame times

These were taken when four posts at a time cast shadows. Twelve lights cast them now.

Commit 496180d on an Apple M3 Pro (14-core GPU), macOS 27.2.1, mains power, wgpu-native 29.0.1.1 on Metal. Offscreen benchmark at 1920 × 1080, standard quality, 2,900 frames per run, with a browser and other apps open. Times are in milliseconds, and the target is a p95 of 16.67.

| Condition (seed) | Median | p95 | p99 | Worst | First frame | Fog, average |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| After the rain (0) | 40.2 | 45.5 | 46.9 | 59.8 | 4130 | 22.5 |
| Rain (1) | 42.1 | 48.1 | 49.5 | 56.9 | 1182 | 24.3 |
| Mist (2) | 39.2 | 45.4 | 45.7 | 50.3 | 1271 | 22.1 |
| Dry (3) | 36.0 | 42.0 | 43.2 | 48.5 | 2438 | 22.1 |

The rain row is a repeat. Its first run had a p95 of 67.3 and a worst frame of 148.3, and the cause was not found. The other conditions ran once.

In the wet scenes the opaque pass averages 7 to 7.5, occlusion 3.2 and post-processing 2. The fog marches 24 steps at full resolution, so a cheaper march is the first thing to try. The halos of distant lanterns also show a fine dot pattern when enlarged.

## Still open

Before #312 can close: a p95 within the target, and Torsten Dittmann's approval of the look.
