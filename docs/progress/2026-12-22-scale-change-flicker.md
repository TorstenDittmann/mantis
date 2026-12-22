# Scale changes without a flash

Dynamic resolution dropped the history of temporal anti-aliasing and screen-space reflections at every scale change. For one frame a wet street showed probe reflections only, unfiltered sparkles and rain at full brightness. On an M3 Pro, a window running [After the Rain](../../samples/AfterTheRain) changed the scale 35 times in 1,740 frames, so the street flickered about once a second.

## What changed

- `TemporalPass.cs` stretches the last history and motion vectors to the new render size before the frame's first stage.
- `ReflectionPass.cs` reads the last world and camera depth at their old size for one frame, then replaces them.
- `EffectsPass.cs` keeps the adapted exposure, which is one pixel at any size.
- Only the controller's own changes keep the history. New `Resolution` settings, a new output size and camera cuts still reset it.

## Checked

Mean change between frames in After the Rain (rain, tick 1000, 640 × 360, Lavapipe), with the controller fed fixed frame times. Neighboring frames differ by about 3.5/255 because the camera walks.

| Frame | Before | After |
| --- | ---: | ---: |
| Scale 1 to 0.7 | 7.48 | 3.71 |
| Scale 0.7 to 1 | 7.89 | 2.81 |

`tests/resolution-smoke.cs` repeats this over a reflective floor with automatic exposure, and checks that a settings change and a resize still reset.

## Still open

The controller changes the scale often when a view costs more than its budget: 11 of the 19 raises in that window were reversed. Each change now only alters sharpness.
