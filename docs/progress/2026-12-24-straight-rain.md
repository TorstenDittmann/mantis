# Straight rain in strong wind, and three small traps

Two agents each built a lighthouse game in a storm with the packed tool, one before and one after the [guides and examples](2026-12-24-guides-and-examples.md). Both games came out about equally good. These are the engine faults that they met.

- **Rain bent into arcs.** The sheets of streaks leaned around the height zero, so the wind twisted them more with every unit that the camera was above it. At 25 units, a wind of 9 units per second drew circles. They now lean around the eye, and the same goes for snow. `dotnet run tests/weather-smoke.cs` compares the lean near the ground and 40 units up.
- **A game type called `Task` broke the web export** and could break the desktop host. The hosts now import only `ProjectGame`.
- **`capture` refused a new path without saying why** when the receipt of a deleted picture was still there. It names the file now.
- The instructions of new projects say how to picture a run that differs from the built-in replay.

A sound that is out of range is only found when the game plays it, not by `run --verify`. The [playtest](../playtest.md) finds it.
