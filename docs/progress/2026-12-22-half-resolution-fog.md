**Cheaper fog, 2026-12-22**

Part of [#118](https://github.com/TorstenDittmann/mantis/issues/118) and [#115](https://github.com/TorstenDittmann/mantis/issues/115).

The atmosphere was the largest GPU stage of First Light on an M3 Pro, about 8.4 ms of a 1080p frame, because every pixel marched 24 steps. A night street with lamps took 22 to 24 ms ([PR 390](https://github.com/TorstenDittmann/mantis/pull/390)). Four changes:

- `Atmosphere.HalfResolution` marches one ray for each 2 x 2 pixels and blends the four rays around a pixel. A ray counts when little fog lies between its end and the pixel's surface. A pixel without such a ray is marched on its own. It is off by default. First Light turns it on.
- The march skips the sun's shadow map and the cloud shadow when no sunlight reaches the fog. This changes no pixel.
- In the fog, each lamp's glow is summed on its own with five samples over the angle at which it sees the ray, instead of at every step. That removes the grid of dots round lamps. Lamps light the volumes at every step as before. Without sunlight, volumes and shelters the march is skipped.
- With temporal anti-aliasing the noise that offsets the steps moves from frame to frame, so the grain that remains averages away.

Verification:

- `dotnet run tests/atmosphere-smoke.cs` on llvmpipe and in Chromium. Half resolution stays within the reference tolerance at 48, 24 and 12 steps plus one level. At most 3 of 38,400 pixels differ from full resolution by more than 8 of 255. The 23 frames that existed before are identical to those of main on the desktop, including the sunless ones.
- A lamp and a spotlight in height fog differ from a 3,000 step CPU reference by more than 4 of 255 in at most 1 pixel, and 14 at half resolution.
- The error in the core of a stepped lamp against 256 steps fell from 8.5 to 4.4 levels with moving noise. With still noise temporal anti-aliasing only reached 6.9.
- `dotnet run tests/fog-box-smoke.cs` repeats every view of the dusty room at half resolution. No pixel beside the door changes there either.
- First Light at 1920 x 1080, ticks 1300 and 1740: 0.6% and 2.3% of pixels differ from main by more than 8 of 255, mean 1.5 and 1.1. Most of that is the old dither pattern, which is now finer.

- After the Rain (PR 390) at 960 x 540, tick 1952, against 256 steps: pixels off by more than 8 of 255 fall from 0.3% to under 0.001%. On llvmpipe the atmosphere takes 502 instead of 575 ms in rain and 359 instead of 482 ms in mist. Half resolution brings it to about 124 and 104 ms (measured with three samples per lamp, five cost about the same).

Remaining: no GPU times on the M3 Pro yet for this change. Lamps inside a volume are still stepped.

Next action: time First Light on the M3 Pro against main when the machine is free, and turn half resolution on in After the Rain.
