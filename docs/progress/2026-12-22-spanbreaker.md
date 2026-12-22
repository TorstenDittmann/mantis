**Spanbreaker, a race across the bridge of the film, December 22, 2026.**

[Spanbreaker](../../samples/Spanbreaker/README.md) is a playable race on the set of [The Bridge Wakes](../../samples/BridgeWakes/README.md): three laps, five rivals, traffic, boost and a leap over the broken span. It has no roadmap item. Torsten asked for it directly.

The race turns the film's clock with the player's position, so the climb, the roar, the thrown wreckage and the collapse are the film's own choreography at the player's speed. The project compiles the film's source and embeds its assets instead of copying them. For that, the film's ride and camera moved from `Game.cs` to [Stunt.cs](../../samples/BridgeWakes/Stunt.cs) without a change, `Traffic` became partial, and `Stage` can take its assets from outside. An edit to the film can now break the race, so run both tests after one.

The simulation avoids functions that differ between runtimes. WebAssembly and the desktop agree on the state of the whole race.

```sh
dotnet run tests/spanbreaker-smoke.cs
dotnet run tests/bridge-wakes.cs
```

Both pass on Linux x64. The first drives the recorded race on the CPU and in Chromium, prepares about 1,100 frames without a GPU, and then crashes, scrapes, falls into the river on laps two and three, pauses and restarts. The Release suite passes.

Not tested: frame times on a real GPU, Windows and macOS, a physical gamepad, and how the mix sounds on speakers. Pictures came from Lavapipe and SwiftShader. The browser download is about 160 MB. The [film's website build](../../website/README.md#the-bridge-wakes) streams its textures and the race does not yet.

Next: play it on real hardware, measure the frame time on the first lap, where traffic, rivals and the machine are all in view, and split the download before hosting it.
