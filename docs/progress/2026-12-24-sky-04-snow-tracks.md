**SKY-04, part two: Tracks in snow**

[Issue #545](https://github.com/TorstenDittmann/mantis/issues/545). Guide: [tracks in snow](../weather.md#tracks-in-snow). [Part one](2026-12-24-sky-04-storm-effects.md) has the bolts, splashes and drips.

- **Contacts.** A game records each step and each stretch of a wheel as a `SnowTrack`. `SnowTracks` keeps them in order, and `Rewind` forgets those after a tick.
- **Map.** Each point around the eye holds how much snow has to settle or melt until its track is gone. So a frame needs one number for the time, and only squares with new contacts are drawn again.
- **Drawing.** `lit.frag` reads the map from the texture with the light records, so it has no new binding. A track tilts the light on its walls, darkens its floor and shows the ground where it is deep.
- **Prepared surfaces.** `lit.frag` changed, so the samples and the engine's own programs are prepared again. A game's older surfaces show snow without tracks until the next `mantis prepare`.

[The check](../../tests/snow-tracks-smoke.cs) on the desktop (software Vulkan) and in Chromium (software WebGPU):

| Check | Desktop | Browser |
| --- | ---: | ---: |
| Pixels of wheel tracks and of footprints | 2,105 and 214 | 2,041 and 217 |
| Changed pixels anywhere else, also on the table above the prints | 0 | 0 |
| Strength of the tracks after half a cover of new snow | 37% | 37% |
| Changed pixels after a full cover of new snow | 0 | 0 |

At most 93 of 129,600 pixels per frame differ by more than 8 of 255 levels between the two. A seek repeats every pixel. No hardware GPU has timed or drawn this.

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/snow-tracks-smoke.cs
```
