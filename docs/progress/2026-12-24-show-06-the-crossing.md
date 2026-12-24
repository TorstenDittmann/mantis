**SHOW-06, The Storm is now a crossing in first person, December 24, 2026.**

[The Storm](../../samples/Storm/README.md) for [SHOW-06](https://github.com/TorstenDittmann/mantis/issues/316) is made anew after a review by a person: bigger, in first person, on a rough ocean and with something to do. It replaces the fishing boat and the pier of [December 23](2026-12-23-show-06-the-storm.md). The captain of a container ship of 208 m brings 376 containers to an island through a hurricane, in about seven minutes.

- The simulation holds the long waves, two walls of water, the ship, its lashings, loose and floating containers, the captain on deck, waterspouts and the harbour. The picture draws the same waves.
- It is night. Lightning, a searchlight and a burning tanker light the sea. About 160 strokes fall on the way, and each thunder arrives late.
- Lamps, a handset, flasks and the captain follow the roll of the ship.
- Stages start where the ship is on the map, and each one is a checkpoint. Seven mistakes end the crossing.
- A pilot uses the keys of a player. It sails the bundled replay, and a player can hand over with X at any time.
- Own surfaces draw the sea, the clouds, wet windows with wipers, the radar, waterspouts, spray and the rain in the searchlight. No engine file changed.
- After a second review, all sounds are new. 84 sounds and an orchestra score are mixed from 215 CC0 recordings, with one set for the bridge and one for the open deck. A whole crossing averages -16 LUFS with peaks below -0.6 dB. Sound waits for its distance at 343 m/s.
- The water that hits the ship is new as well. The bow throws sheets that drift with the wind and hit the windows, the wipers clear them, and waves stand over the rail, break onto the deck and drain.
- Scripts build all models from CC0 scans and all sounds from CC0 recordings. [ASSETS.md](../../samples/Storm/ASSETS.md) lists them.

- [Web/release.cs](../../samples/Storm/Web/release.cs) builds a page for players, with a start screen and without the replay and debug controls. It is [live](https://insightful-wave-f9f9.yeet.page).

```sh
dotnet run -c Release tests/storm-smoke.cs
```

It passes on Linux x64 with software Vulkan and in Chromium. The pilot is home at tick 24,156 with 327 containers and reaches the same state in every run. The browser reaches the same state as the desktop at 1,282 moments of the crossing. Four pictures from both renderers differ by about 1 of 255 on average. The test also sails to the harbour with a player's keys, hits the tanker, sails side on to the waves, lets go of the rail, and comes back at the last checkpoint.

The simulation takes 0.12 ms per tick on a cloud machine and 2.1 ms in the interpreter of WebAssembly.

Frame times on a graphics card are open. As a first estimate, both versions ran on software Vulkan at 1280 × 720. A frame takes 930 to 1,060 ms, and 1,280 ms for the second in which a wave breaks onto the deck. Before the new water it was 840 to 920 ms, and one of the fishing boat's took 860 to 1,220 ms. On an M3 Pro the fishing boat averaged 12.2 ms. Containers cast the shadow of a plain box, and far rocks of the breakwaters have 56 triangles, which halved the cost of shadows.

Not tested: controllers and a visible window on Windows. The issue stays open for a review by a person.
