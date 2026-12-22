**SHOW-01 · The Courtyard, a playable square with one recorded route**

[Issue #311](https://github.com/TorstenDittmann/mantis/issues/311). [The Courtyard](../../samples/Courtyard/README.md) is a small European square to walk and climb through. The recorded route takes a key from a terrace, opens a gate and a door and lights a lantern in the hall. The same input runs in daylight, at sunset and in rain, with the rain's light on dry stone as a reference. It joins climbing, camera rigs, room acoustics, weather, reflections, local lights and skeletal animation without engine changes of its own.

The traveller is a MakeHuman body with 53 bones, clothes and retargeted clips. Plants, furniture and surfaces are photogrammetry and photographs from Poly Haven. All imported assets are CC0, with sources and rebuild commands in [ASSETS.md](../../samples/Courtyard/ASSETS.md).

`dotnet run tests/courtyard-smoke.cs` passed on Linux x64 with Lavapipe and Chromium. All four conditions finish at tick 2731 with identical events, positions and hands. A hand rests on a batten in all 58 climbing ticks. Rain changes the open paving by 22/255 and the flagstones under the arch by 4/255. Desktop and browser differ by at most 1.62/255 on average. `mantis audit` reports no errors or warnings in 714,000 triangles.

Apple M3 Pro, Metal, 1920 × 1080, standard preset, 2,700 frames, mains power, commit 1c9b761:

| Condition | Median ms | p95 ms | p99 ms | GPU ms |
| --- | --- | --- | --- | --- |
| Daylight | 17.1 | 21.5 | 24.1 | 13.2 |
| Sunset | 23.1 | 29.5 | 31.5 | 18.1 |
| Rain | 26.5 | 33.4 | 38.6 | 21.5 |

The target is a p95 of 16.67 ms, so **all three miss it**. In rain the largest single savings were the lamps' shadows (median 6 ms), screen reflections, the haze and ambient occlusion. Later commits remove the lamps' shadows and the haze, shorten the reflection rays and reduce the props. They are not measured. Torsten Dittmann played commit 7e93ae1 on that Mac, accepted the frame rate and asked for no further measurement.

[docs/courtyard](../courtyard) holds 20 reference images and three motion clips, rendered with Lavapipe from commit fb2860e. A fresh seek to tick 2003 in rain reproduced its image exactly.

Torsten Dittmann approved the images and clips on 2026-12-22, which completes #311. Bounced light from `mantis bake` is a possible replacement for ambient occlusion.
