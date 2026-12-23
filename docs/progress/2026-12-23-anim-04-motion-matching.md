**ANIM-04 · [Motion matching against authored transitions](https://github.com/TorstenDittmann/mantis/issues/295)**

[`MotionDatabase`](../../src/Mantis.Rendering/MotionDatabase.cs), [`MotionMatcher`](../../src/Mantis.Rendering/MotionMatcher.cs) and [`MotionSteering`](../../src/Mantis.Rendering/MotionSteering.cs) add motion matching for clips with extracted root motion. Changes of clip fade by inertialization, bounds over 16 and 64 frames prune the search, and `Capture` and `Restore` resume inside a fade. See [the guide](../motion-matching.md).

[Drillyard](../../samples/Drillyard) now ends with a 25-second trial from tick 1381. A blend space, a state machine with 30 trimmed clips and motion matching over 303 seconds of takes follow the same 17 orders. Trimmed clips and takes come from one generator in code.

`dotnet run tests/drillyard-smoke.cs` on a Linux cloud container:

| | Blend space | Trimmed clips | Motion matching |
| --- | ---: | ---: | ---: |
| Planted-foot drift | 7.50 m | 6.16 m | 2.97 m |
| Fastest drift | 6.5 m/s | 3.8 m/s | 1.3 m/s |
| Largest change of a joint's speed per tick | 6.9° | 8.9° | 13.6° |
| Furthest from the steering | 0 m | 1.44 m | 0.26 m |

A search compared 3.7% of 9,142 frames. An update with a search took 63 µs at the median and 196 µs at the 95th percentile. The features take 1.3 MiB and the takes' keys 6.6 MiB, against 1.1 MiB for the trimmed clips.

- The trimmed clips wait for a foot to lift. Starting them at once kept them within 0.83 m of the steering and slid 5.85 m in all, but one foot reached 12.7 m/s.
- The largest joint change of motion matching, 13.6°, comes when a turn back at a run interrupts a start.
- Eight seeded runs of one minute with random orders guided the default weights. Varying each weight from about half to two and a half times changed the drift by less than 20%.
- `MotionMatchingTests`: 7 passed. The browser export with AOT was ready after 2.6 s in headless Chromium, and its matched runner equalled the native trace at tick 2275.

Not tested: recorded motion capture, a licensed humanoid rig, and hardware other than the container. The Expedition can use motion matching for its walk on level ground, with [foot placement](../animation.md#foot-placement) on slopes.
