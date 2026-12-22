**Cheaper lamp glow in fog, 2026-12-22**

Part of [#312](https://github.com/TorstenDittmann/mantis/issues/312).

- The glow of lamps in fog was about nine tenths of the fog's cost in After the Rain. Most of that was looking every lamp up again in the list of each distance slice along the ray. Scenes with 64 lamps or fewer now test each lamp once per pixel. Scenes with more use the lists as before.
- The five samples per lamp need three tangents instead of five, and reuse one density for the fog at a point and the fog in front of it.

After the Rain at 960 x 540, tick 1000, standard quality, 12 frames in Mesa's software renderer. Time of the atmosphere pass in milliseconds.

| Run | Before | Lists, new sums | After |
| --- | ---: | ---: | ---: |
| Seed 0 | 161 | 133 | 47 to 50 |
| Seed 1 | 193 | 191 | 93 to 97 |

Both ways of finding the lamps draw the same picture as before, with no channel off by more than 1 of 255. The atmosphere, fog box, weather and After the Rain smoke tests pass on the desktop and in Chromium.

Remaining: software rendering says little about how much a real GPU gains. The Apple M3 Pro has not timed this change.

Next action: time it on the M3 Pro in a window, then trace reflections at half resolution if a wet frame still misses 16.67 ms.
