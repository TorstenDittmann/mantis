**Fewer, varied reflection steps in After the Rain, 2026-12-22**

Part of [#312](https://github.com/TorstenDittmann/mantis/issues/312).

- `ScreenReflections.VarySteps` shifts the steps of each ray by pixel and frame, so temporal anti-aliasing averages them. It is off by default, because reflections of thin objects speckle while the view moves fast: the pan in `tests/reflections-smoke.cs` showed holes in the reflected post.
- After the Rain uses it with 12 steps instead of 22.
- Compared with 64 fixed steps at 960 x 540, over six frames after 16 frames of warm-up:

| Steps | Mean error, tick 1000 | Pixels off by more than 8 of 255 | Mean error, tick 1940 | Pixels off by more than 8 of 255 |
| --- | ---: | ---: | ---: | ---: |
| 22 fixed | 0.116 | 0.18% | 0.297 | 1.21% |
| 12 varied | 0.201 | 0.46% | 0.368 | 1.43% |
| 12 fixed | 0.245 | 0.72% | | |

- The prepared samples and the built-in particle and water programs are regenerated, because they embed the shader.

Remaining: not timed on the M3 Pro. Going from 32 to 22 steps saved about 0.6 to 1 ms there. Torsten has not judged the look.

Next action: time it on the M3 Pro together with the cheaper rain fog.
