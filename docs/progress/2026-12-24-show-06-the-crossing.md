**SHOW-06, The Storm is now a crossing in first person, December 24, 2026.**

[The Storm](../../samples/Storm/README.md) for [SHOW-06](https://github.com/TorstenDittmann/mantis/issues/316) is made anew after reviews by a person: bigger, in first person, on a rough ocean and with something to do. It replaces the fishing boat and the pier of [December 23](2026-12-23-show-06-the-storm.md). A container ship of 208 m sails through a hurricane, and her captain keeps 376 containers on board, in about six minutes.

- The simulation holds the long waves, two walls of water, the ship, its lashings, loose and floating containers, fires, the captain, waterspouts and the harbour. The picture draws the same waves.
- After a third review nobody steers. An autopilot sails, the player walks after five seconds, and the work is on deck: tighten lashings, put out fires, close the breaker, hold the rail. The first job is done eleven seconds in.
- A plan of the stacks shows which lashings give way, and a marker leads to the most urgent job. Both use the list that the demo works through.
- Water that hits the ship is computed. [splash.cpp](../../samples/Storm/Art/splash.cpp) is a FLIP solver with up to four million particles for two impacts, a wave at the side and a bow that falls into a crest. The game plays back 24,576 pieces of each one, lit by the ship's lamps, lightning and the sky. A wave that stands over the rail pours over it, and a crest buries the bow.
- It is night. Lightning, a searchlight and a burning tanker light the sea. About 160 strokes fall on the way, and each thunder arrives late.
- Stages start where the ship is on the map, and each one is a checkpoint.
- 92 sounds and an orchestra score are mixed from 219 CC0 recordings, with one set for the bridge and one for the open deck. Sound waits for its distance at 343 m/s.
- Scripts build all models from CC0 scans, the water from a simulation and all sounds from CC0 recordings. [ASSETS.md](../../samples/Storm/ASSETS.md) lists them.
- `mantis export web --player` builds the page for players, with the start screen in [Web/](../../samples/Storm/Web). It is [live](https://warm-tree-6ac2.yeet.page).

No engine file changed.

```sh
dotnet run -c Release tests/storm-smoke.cs
```

It passes on Linux x64 with software Vulkan and in Chromium. The demo is home at tick 22,114 with 362 containers and reaches the same state in every run. The browser reaches the same state as the desktop at 1,180 moments of the crossing. Four pictures from both renderers differ by about 0.6 of 255 on average. The test also walks after five seconds, reaches the harbour with a player's keys, stays inside until the ship is lost, lets go of the rail, and comes back at the last checkpoint.

A player who dawdles, seldom runs and misses a fifth of the waves brings 313 containers. Without anybody on deck 318 are left at the lightning, and she sinks after it.

Frame times on a graphics card are open. The water in the air is the heaviest part: up to six impacts at the side and two at the bow, with a third of the pieces beyond 120 m.

Not tested: controllers and a visible window on Windows. The issue stays open for a review by a person.
