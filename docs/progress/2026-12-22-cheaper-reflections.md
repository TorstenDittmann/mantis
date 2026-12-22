**Cheaper reflections in After the Rain, 2026-12-22**

Part of [#312](https://github.com/TorstenDittmann/mantis/issues/312).

- The reflection march steps along the ray in clip space, which replaces a matrix per step with a multiply and add. Rays that would fade to nothing, because the surface is rough or the ray points at the eye, are not marched. At 640 x 360 the picture differs from before by at most 0.004 of 255 on average.
- After the Rain takes 22 steps per ray instead of 32. At 1280 x 720, 0.8% of pixels in the low camera view and 0.1% in the view down at the paving change by more than 8 of 255.
- The prepared samples with surface functions are regenerated, because they embed the shader.

Offscreen benchmark at 1920 x 1080, standard quality, 600 frames from tick 1000, on an Apple M3 Pro on mains power. Times in milliseconds. "Before" is cc5bc9bd, which has the half resolution contact shading and its cheaper blur. "Shader" is 5a532747 with 32 steps, "After" the same with 22.

| Run | Median | p95 | GPU total | Opaque | Atmosphere | Occlusion |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| After the rain, before | 21.57 | 24.43 | 18.66 | 8.62 | 5.34 | 2.20 |
| Repeat | 21.62 | 24.20 | 18.40 | 8.47 | 5.26 | 2.14 |
| Shader | 21.17 | 22.59 | 17.73 | 8.10 | 4.94 | 2.04 |
| Repeat | 21.16 | 22.58 | 17.64 | 8.06 | 4.99 | 2.07 |
| After | 20.14 | 22.46 | 17.09 | 7.55 | 5.04 | 2.09 |
| Reflections off, before | 17.60 | 20.38 | 14.72 | 4.68 | 5.23 | 2.12 |
| Contact shading at full resolution, before | 21.88 | 24.36 | 19.33 | 8.43 | 5.15 | 3.16 |
| Contact shading off, before | 20.08 | 21.61 | 17.20 | 8.92 | 4.76 | |
| Rain, before | 24.14 | 27.71 | 21.90 | 8.85 | 8.34 | 2.17 |
| Rain, shader | 23.94 | 26.40 | 20.89 | 8.42 | 7.87 | 2.09 |
| Rain, reflections off, before | 20.10 | 22.29 | 17.21 | 4.55 | 7.99 | 2.10 |
| Dry, before | 17.54 | 18.94 | 13.91 | 4.38 | 5.00 | 2.07 |

Rain with 22 steps was not timed.

Remaining: no wet condition meets a p95 of 16.67 ms at native 1080p, and turning reflections off would not be enough. Frames take about 3 ms longer than their GPU passes. Reflections still cost about 3 ms and fog 5, or 8 in rain.

Next action: trace reflections at half resolution in a pass of their own, then find why rain adds 3 ms to the fog.
