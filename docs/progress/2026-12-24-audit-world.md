**Engine audit, crowds, impacts and water, December 24, 2026.**

The part of the engine audit about crowds, traffic, impact effects and waterfalls.

- An agent of `NavCrowd` plans again only when a change of the mesh can block or shorten its path. With 600 agents and a far door that moves every second, 40 seconds took 42 plans instead of 19,192. The time per tick stayed about the same, but an agent with a new goal no longer waits behind hundreds of others.
- A link that was added by hand and is longer than the mesh looks for links by itself stayed open after its far end broke. It now closes.
- `NavCrowd`, `Traffic` and `StreetCrowd` have `Save` and `Restore`, which continue bit for bit.
- `ImpactEffects` looks only at events near the current time. With 20,000 recorded events whose decals wait for a surface that never draws, a frame took 0.8 ms instead of 57 ms.
- A step back to before the end of a decal brings the decal back. It stayed away unless the step also passed an event.
- A waterfall computes the water at its lip once per frame instead of 56 times and uploads its foam only when the fall changes. `WaterGeometry` lets go of hulls that the game dropped.

The numbers come from a shared Linux x64 machine with 4 cores.

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/crosstown-smoke.cs
dotnet run tests/impacts-smoke.cs
dotnet run tests/water-smoke.cs
dotnet run tests/examples-smoke.cs
```

All pass on Linux with Mesa Lavapipe and Chromium: 2,242 tests with one skipped, and the sample games that use crowds end their replays at the same ticks as before.

Next: the sheet of a waterfall still goes to the graphics card every frame, because its texture coordinates hold the time. Moving the time into `veil.glsl` waits for the shader changes of the cloud and split screen work.
