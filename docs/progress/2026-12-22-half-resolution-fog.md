**Cheaper fog, 2026-12-22**

Part of [#118](https://github.com/TorstenDittmann/mantis/issues/118) and [#115](https://github.com/TorstenDittmann/mantis/issues/115).

The atmosphere was the largest GPU stage of First Light on an M3 Pro, about 8.4 ms of a 1080p frame, because every pixel marched 24 steps. Three changes:

- `Atmosphere.HalfResolution` marches one ray for each 2 x 2 pixels and blends the four rays around a pixel. A ray counts when little fog lies between its end and the pixel's surface. A pixel without such a ray is marched on its own. It is off by default. First Light turns it on.
- The march skips the sun's shadow map and the cloud shadow when no sunlight reaches the fog. This changes no pixel.
- With temporal anti-aliasing the noise that offsets the steps moves from frame to frame, so the grid of dots round lamps averages away.

Verification:

- `dotnet run tests/atmosphere-smoke.cs` on llvmpipe and in Chromium. Half resolution stays within the reference tolerance at 48, 24 and 12 steps plus one level. At most 3 of 38,400 pixels differ from full resolution by more than 8 of 255. The 23 frames that existed before are identical to those of main on the desktop, including the sunless ones.
- The error in a lamp's core against 256 steps falls from 8.5 to 4.4 levels with moving noise. With still noise temporal anti-aliasing only reached 6.9.
- First Light at 1920 x 1080, ticks 1300 and 1740: 0.6% and 2.3% of pixels differ from main by more than 8 of 255, mean 1.5 and 1.1. Most of that is the old dither pattern, which is now finer.

Remaining: no GPU times on the M3 Pro yet for this change. For fog without volumes the glow of a lamp could be integrated per lamp instead of per step, which would remove the pattern without temporal anti-aliasing.

Next action: time First Light on the M3 Pro against main when the machine is free, then integrate lamps directly.
