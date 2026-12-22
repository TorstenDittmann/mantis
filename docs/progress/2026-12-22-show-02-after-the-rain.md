**SHOW-02 · After the Rain, a wet street at night with one recorded walk**

[Issue #312](https://github.com/TorstenDittmann/mantis/issues/312). [After the Rain](../../samples/AfterTheRain/README.md) follows a traveller down a wet cobbled street, past eight lanterns and three that swing on ropes, to a clock tower. The rain has put one lantern out, and the walk lights it again. The same input runs after the rain, in steady rain, in mist and on dry stone. The engine change that came with it is in [its own note](2026-12-22-scale-change-flicker.md).

The scene joins screen reflections with four computed probes (GFX-07), eleven lanterns and a shop window that all cast shadows from one spot view each (LIT-02), and the weather timeline with its finer rain, separate ripples and fog (SKY-02). Per-light `Specular` keeps the fill lights from adding glitter to the wet setts, and `Scatter` keeps the baker's lamps out of the fog. The figure and the photographed surfaces are the CC0 files of The Courtyard.

`dotnet run tests/after-rain-smoke.cs` on Linux x64 with Lavapipe and SwiftShader in Chromium:

```text
Wet against dry stone: paving 13.9, walls 3.2 of 255. The darkest tenth is 13 in clear air and 33 in mist
The walk changes wet paving by 3.3 and dry paving by 1.0 of 255
Lanterns offscreen: the picture averages 55.6 33.6 17.9 with traced reflections and 56.9 34.9 19.0 without
Between two lanterns a tick changes the picture by 3.44 of 255, and at most by 4.32
Desktop and browser differ by 0.39 to 0.67 of 255 on average over four frames
```

`mantis audit` reports no errors or warnings in 490,000 triangles.

## Frame times

Offscreen benchmark at 1920 × 1080, standard quality, 2,900 frames per run, on an Apple M3 Pro (14-core GPU), macOS 27.2.1, mains power, Metal, with a browser and other apps open. Times are in milliseconds, and the target is a p95 of 16.67. Commit cfd2071 has the half resolution fog and twelve shadowed lights. Commit 496180d marched the fog 24 steps at every pixel and had four shadowed lights.

| Condition (seed) | Median | p95 | p99 | Worst | First frame | p95 at 496180d |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| After the rain (0) | 22.7 | 25.3 | 26.5 | 197.7 | 1403 | 45.5 |
| After the rain, repeat | 24.3 | 29.7 | 31.9 | 39.4 | 1971 | |
| Rain (1) | 25.3 | 31.1 | 33.6 | 91.4 | 1507 | 48.1 |
| Rain, repeat | 25.2 | 29.2 | 30.4 | 50.2 | 1177 | |
| Mist (2) | 21.5 | 25.7 | 27.3 | 37.9 | 1249 | 45.4 |
| Dry (3) | 22.9 | 30.6 | 37.2 | 162.0 | 3218 | 42.0 |
| Dry, repeat | 17.5 | 21.3 | 21.4 | 34.1 | 1262 | |

Average GPU time per pass, from the first run of each condition and the repeat of the dry one:

| Pass | After the rain | Rain | Mist | Dry |
| --- | ---: | ---: | ---: | ---: |
| Opaque, with traced reflections | 7.65 | 8.11 | 7.34 | 3.98 |
| Fog | 4.94 | 7.47 | 4.72 | 4.48 |
| Occlusion | 3.26 | 3.28 | 3.16 | 3.17 |
| Post-processing | 2.00 | 2.08 | 1.93 | 1.90 |
| Depth, shadow and motion | 1.02 | 1.07 | 1.06 | 1.03 |
| All, with transparent | 18.92 | 22.15 | 18.29 | 14.61 |

The fog took 22 to 24 ms at 496180d. Now the opaque pass costs the most, and 3.4 to 4.1 ms more on wet stone than on dry. Traced reflections are the likely reason, but nobody has timed them alone. The dot pattern in the halos of distant lanterns is gone.

## Still open

Before #312 can close: a p95 within the target, and Torsten Dittmann's approval of the look.
