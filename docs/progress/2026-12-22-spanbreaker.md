**Spanbreaker, a race across the bridge of the film, December 22, 2026.**

[Spanbreaker](../../samples/Spanbreaker/README.md) is a playable race on the set of [The Bridge Wakes](../../samples/BridgeWakes/README.md): three laps, five rivals, traffic, boost and a leap over the broken span. It has no roadmap item. Torsten asked for it directly.

The race turns the film's clock with the player's position, so the climb, the roar, the thrown wreckage and the collapse are the film's own choreography at the player's speed. The project compiles the film's source and embeds its assets instead of copying them. For that, the film's ride and camera moved from `Game.cs` to [Stunt.cs](../../samples/BridgeWakes/Stunt.cs) without a change, `Traffic` became partial, and `Stage` can take its assets from outside. An edit to the film can now break the race, so run both tests after one.

The simulation avoids functions that differ between runtimes. WebAssembly and the desktop agree on the state of the whole race.

```sh
dotnet run tests/spanbreaker-smoke.cs
dotnet run tests/bridge-wakes.cs
```

Both pass on Linux x64. The first drives the recorded race on the CPU and in Chromium, prepares about 1,100 frames without a GPU, and then crashes, scrapes, falls into the river on laps two and three, pauses and restarts. The Release suite passes.

On an M3 Pro, the first run stalled for up to 7.3 seconds when something new appeared, because its shaders were built at that moment. `Game.Looks` now names those moments, and the desktop and web hosts [prepare them while loading](../pipeline-cache.md#let-the-standard-hosts-do-it). Holding the lightning just above zero keeps one version of each lit shader instead of two. The race needs 65 shaders instead of about 120.

[The release page](../../samples/Spanbreaker/Web/release.cs) is about 75 MB and has no engine controls. Before the change, the web build averaged 43 frames per second over the recorded race in Chrome on the M3 Pro at 1920 by 905, with dynamic resolution down to half. After it, 102 seconds of play on the same machine built no shader, held no frame and had one frame over 60 ms, a 148 ms one at the first key press. The average stays near 44 frames per second. A first visit loads for 35 seconds, nearly all of it the download.

Not tested: Windows, a physical gamepad, phones, and how the mix sounds on speakers.

Next: find what costs the most from lap two on, where the resolution drops, and stream the textures like the [film's website build](../../website/README.md#the-bridge-wakes).
