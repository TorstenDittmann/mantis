# Ray queries on Windows: timings and pictures

NVIDIA GeForce RTX 5050 Laptop GPU, driver 610.91, Vulkan, Windows 11, on mains power. Commit `cff418a`, 24 December
2026. See [the prototype](../ray-tracing.md) for what each word in `MANTIS_RAYS` does.

No run hung or failed, and Windows logged no display driver resets.

## Timings

`measure.cs` with its defaults: 1920x1080, `standard` quality, 240 frames, two rounds of which the second runs backwards.
Times are milliseconds from the last 220 frames of each run. "GPU wait" is the time that the CPU waits for the graphics
card, not a timestamp from the card itself.

| Scene | Variant | GPU wait median | p95 | worst | Submit median | p95 | Follow scene (CPU) median | worst | Live light scene worst | Objects | Triangles | Most triangles built in a frame |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Courtyard | today | 6.63 | 7.08 | 10.85 | 2.21 | 3.21 | 0.000 | 0.00 | 0.00 | 0 | 0 | 0 |
| Courtyard | shadows | 9.48 | 11.02 | 13.73 | 1.96 | 3.30 | 0.050 | 0.44 | 0.00 | 129 | 336071 | 0 |
| Courtyard | shadows,nomaps | 8.74 | 11.66 | 13.91 | 1.87 | 2.92 | 0.053 | 0.33 | 0.00 | 129 | 336071 | 0 |
| Courtyard | shadows,nomaps,raw | 6.88 | 9.61 | 12.08 | 2.04 | 2.97 | 0.058 | 0.20 | 0.00 | 129 | 336071 | 0 |
| Courtyard | shadows,nomaps,rebuild | 10.90 | 13.34 | 15.50 | 6.90 | 7.82 | 4.746 | 11.59 | 0.00 | 129 | 336071 | 336071 |
| Courtyard | shadows,nomaps,replace | 8.77 | 11.58 | 13.86 | 1.90 | 2.86 | 0.053 | 0.34 | 0.00 | 129 | 336071 | 0 |
| CourtyardRain | today | 6.64 | 9.03 | 11.57 | 2.09 | 3.13 | 0.000 | 0.00 | 0.00 | 0 | 0 | 0 |
| CourtyardRain | reflections | 7.70 | 8.14 | 12.53 | 1.95 | 3.18 | 0.045 | 0.24 | 0.00 | 129 | 336071 | 0 |
| CourtyardRain | shadows,reflections,nomaps | 9.87 | 12.70 | 14.84 | 1.75 | 3.04 | 0.039 | 0.34 | 0.00 | 129 | 336071 | 0 |
| Tumbledown | today | 7.14 | 8.34 | 11.67 | 0.95 | 1.62 | 0.000 | 0.00 | 0.00 | 0 | 0 | 0 |
| Tumbledown | shadows,nomaps | 9.07 | 11.54 | 13.87 | 2.04 | 2.97 | 0.305 | 20.26 | 0.00 | 1152 | 45780 | 0 |
| Tumbledown | shadows,nomaps,rebuild | 9.54 | 10.76 | 14.36 | 2.75 | 3.57 | 0.724 | 17.04 | 0.00 | 1152 | 45780 | 44932 |
| Tumbledown | shadows,nomaps,replace | 9.13 | 11.51 | 14.13 | 2.23 | 3.05 | 0.366 | 18.00 | 0.00 | 1152 | 45780 | 0 |
| Undercroft | today | 1.85 | 2.59 | 5.52 | 0.76 | 1.08 | 0.000 | 0.00 | 3.14 | 0 | 0 | 0 |
| Undercroft | bounce | 1.81 | 2.94 | 5.44 | 0.80 | 1.11 | 0.000 | 0.00 | 2.77 | 0 | 0 | 0 |
| Undercroft | shadows | 2.28 | 3.75 | 7.26 | 0.82 | 1.36 | 0.057 | 3.40 | 0.33 | 119 | 132 | 12 |
| Undercroft | bounce,shadows | 2.12 | 2.98 | 5.82 | 0.91 | 1.32 | 0.069 | 2.97 | 0.25 | 119 | 132 | 12 |

Wait and submission together, median of each run, averaged over the two rounds:

| Scene | Today | Traced |
|---|---|---|
| Courtyard | 8.3 | `shadows` 11.4, `shadows,nomaps` 10.6, `shadows,nomaps,raw` 8.7 |
| Courtyard in rain | 8.8 | `reflections` 9.7, `shadows,reflections,nomaps` 11.8 |
| Tumbledown | 8.2 | `shadows,nomaps` 11.3 |
| Undercroft | 2.7 | `bounce` 2.6, `shadows` 3.1, `bounce,shadows` 3.1 |

- No traced variant is clearly faster than today's path.
- The noise filter is most of the extra cost of traced shadows: without it, Courtyard waits 6.88 ms instead of 8.74 ms.
- Leaving out the shadow maps saves about 0.7 ms of waiting in Courtyard.
- Traced reflections add about 1.1 ms of waiting.
- `bounce` is no faster than the tracer it replaces in this scene.

**Do the rounds agree?** The median wait agrees within 5 % for all 17 variants, 4.4 % at worst. The median submission time
differs by more than 5 % for seven of them. The largest gaps are Tumbledown today (0.81 and 1.24 ms), Undercroft `shadows`
(0.74 and 0.92 ms) and Tumbledown `shadows,nomaps` (1.92 and 2.31 ms).

### Building and following the scene

- **Walking man in Courtyard:** 65,728 triangles are refitted in every frame. `updateMs`, the CPU time to collect the scene
  and record that work, has a median of 0.05 ms and a worst of 0.44 ms.
- **Building every mesh in each frame** (`rebuild`, 336,071 triangles) takes a median of 4.7 ms on the CPU, 11.6 ms at worst.
- **Tumbledown:** no mesh was built within the 220 measured frames, so they say nothing about the cost of a build. The
  builds happened in the first two frames of each run (`shadows,nomaps`):

  | Frame | Triangles built | `updateMs`, two rounds | `waitMs`, two rounds |
  |---|---|---|---|
  | 1 | 38,393 | 416, 547 | 59.6, 18.2 |
  | 2 | 7,387 | 36.6, 49.2 | 22.2, 9.1 |
  | 3 | 0 | 1.3, 1.4 | 25.7, 9.0 |
  | 4 | 0 | 0.4, 0.5 | 22.7, 8.9 |

  The first frames also compile programs, so this is no clean measurement. Frame 2 still shows a stall of 37 to 49 ms when
  about 750 objects appear at once.
- **Unexplained:** in Tumbledown, single frames between 110 and 116 took 5 to 20 ms in `updateMs` without any build. They
  fall on different frames from run to run.
- **Vault breaking in Undercroft:** the worst `lightSceneMs` is 3.14 and 2.65 ms today, and 2.77 and 2.64 ms with `bounce`,
  always in frame 36. The two paths differ less than the two rounds do.

### Memory

Peak working set of the process in MB, both rounds:

| Scene | Today | Traced |
|---|---|---|
| Courtyard | 927, 927 | 1183 to 1200, `rebuild` up to 1229 |
| Courtyard in rain | 921, 912 | 1179 to 1198 |
| Tumbledown | 555, 505 | 762 to 765, one run 864 |
| Undercroft | 284, 284 | 427 to 447, one run 564 |

This counts the memory of the process, not that of the graphics card.

## Pictures

The last frame of short sequences at 1280x720. Differences are out of 255.

### Shadows: Courtyard, ticks 980 to 1000

![Today, traced, unfiltered and 64 rays for each pixel](windows-shadows.jpg)

![The walker's shadow from close by](windows-shadows-close.jpg)

| Against `shadows,raw,reference` | Mean difference | Pixels over 8 |
|---|---|---|
| `shadows,raw` | 0.087 | 0.38 % |
| `shadows` | 0.553 | 2.11 % |
| today | 2.629 | 10.25 % |

- Traced shadows are much closer to the reference than today's, which blur the walker's arm and the plant's shape.
- The filter moves the picture away from the reference here. It smooths the stepped outline of the unfiltered shadow, but
  it also closes small gaps in the plant's shadow and softens the roof tiles.
- Unfiltered shadows have stepped edges with some dots. No grain shows inside shadows or on lit walls.
- The filtered shadow keeps a clean outline over three neighbouring frames. No light leaks were seen.

### Reflections: Courtyard with seed 2, ticks 1830 to 1852

![Today, traced, and traced without the last frame](windows-reflections.jpg)

| Variant | Brightness of the lower third | Whole picture |
|---|---|---|
| today | 40.70 | 58.95 |
| `reflections` | 35.80 | 57.07 |
| `reflections,nohistory` | 30.83 | 55.38 |

- Traced reflections clearly mirror the wall lamps, the door and the walker. Today's show the door and the walker close to
  them, but only a faint glow of the lamps and a grey sheen on the near stones.
- The ground is 12 % darker than today, mostly where that grey sheen is gone.
- `nohistory` loses the lamps, as the limits of the prototype say, and is darker again.
- Small bright specks change around the mirrored lamps. Between neighbouring frames, 2.7 % of the pixels in the lower third
  change by more than 8, against 1.6 % today. That includes the rain and the walker.
- No clearly wrong mirror image was seen.
- `rain-reflections.jpg` in this folder is from a single `capture`, which has no last frame to look up. Do not judge the
  reflections by it.

### Live light: Undercroft at tick 480

`capture --pass probes` gives the same picture, pixel for pixel, with and without `bounce`.
