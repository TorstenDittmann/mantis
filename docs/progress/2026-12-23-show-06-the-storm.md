**SHOW-06, The Storm is playable, December 23, 2026.**

[The Storm](../../samples/Storm/README.md) joins ENV-03, SKY-02, PHYS-03 and VFX-03 in one scene for [SHOW-06](https://github.com/TorstenDittmann/mantis/issues/316). A fishing boat passes a pier in heavy swell. Lightning hits the crane, three stores blow up, and the pier falls into the channel. F opens a panel that shows how the boat floats. R repeats the strike.

- The boat, 195 pieces of the pier, 12 drums and 7 buoys float on the waves in the picture.
- A strike starts from a saved boat and sea and a new physics world. The first strike goes the same way, so all repeats agree in every bit.
- Thunder, blasts and cracking timber wait for their distance at 343 m/s. Light, spray and debris follow the same tick clock.
- The sample draws its own bolts, because the engine has none.
- The boat is a 14 m trawler. Added resistance to heave, roll and pitch keeps it calm in swell of 3 m. It heels at most 4 degrees and pitches 8 on the recorded trip.
- Scripts build the boat, the pier and the shore from CC0 scans. [ASSETS.md](../../samples/Storm/ASSETS.md) lists them.
- The bolt, the blast and the fires are prepared behind the loading bar.
- The scene uses no cloud layer. Fog on the sky covered the fireball, so the fog ends at 110 m.
- Empty places in a sea tile's buffer had a size of zero, which `mantis audit` reports as an error. They now have a tiny size.

```sh
dotnet run -c Release tests/storm-smoke.cs
```

It passes on Linux x64 with software Vulkan and in Chromium. Six repeats match the first strike tick for tick, up to 1,509 ticks after the bolt. The browser reaches the same state as the desktop at 226 moments of the trip. Two pictures from both renderers differ by less than 3 of 255 on average.

On an M3 Pro, 41 seconds of play in a 1280 × 720 window averaged 12.2 ms per frame, and 95% of the frames took less than 24.6 ms. Automatic quality moved the resolution between half and full size.

Not tested: sound by ear and a visible window on Windows. The issue stays open for a review by a person.

Next: review the game, and find what makes the slowest frames on the Mac.
