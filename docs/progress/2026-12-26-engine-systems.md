**Nineteen additions from the engine systems review**

The [implementation guide and benchmarks](../engine-systems.md) cover all 19 [proposals](../unreal-engine-review.md). Related work includes [AI-03](https://github.com/TorstenDittmann/mantis/issues/539), [PLAY-12](https://github.com/TorstenDittmann/mantis/issues/133), [GEO-01](https://github.com/TorstenDittmann/mantis/issues/547), [PHYS-07](https://github.com/TorstenDittmann/mantis/issues/549) and [ANIM-01](https://github.com/TorstenDittmann/mantis/issues/292).

* Keep interaction claims, grants and scheduled stimuli deterministic. A game chooses the sight budget, changed facts, input consumption, deferred mutations and voice policy. Checks include two lifetime generations, overlapping effects, remapped input, two ricochets and walking both turns of a spiral staircase.
* Keep distant navigation edits separate. On two groups of crates around 20 stationary agents, fresh path costs matched and replans fell from 800 to zero. Curved stairs, contact steering and staggered visual poses leave physics and gameplay at the simulation rate.
* Share chunk reads and group ownership. Update sparse transforms on the shared renderer and reuse UI measurements on opted-in screens. One hundred changes in a 10,000-instance draw copied 8,000 bytes instead of 800,000. The next camera copied none.
* Support game-owned live rewind deltas and a fixed-size block codec. Skipping unchanged spans removed a forward-tick penalty in the first prototype. The 16 KiB sparse fixture kept 1,261,088 bytes instead of 9,849,188 across 600 ticks.

```sh
dotnet build -c Release
MANTIS_TEST_PILLOW=1 dotnet test -c Release --no-build
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/engine-systems.cs
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/navigation-edits.cs
dotnet run -c Release tests/emitter-cap-smoke.cs
dotnet run -c Release tests/geometry-smoke.cs
dotnet run -c Release tests/shadow-pool-smoke.cs
dotnet run -c Release tests/temporal-smoke.cs
dotnet run -c Release tests/fonts-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

The Release build had zero warnings. All 273 focused tests and all 2,759 Release tests passed with no skips. On the first suite run the network pacing test saw 41 pending commands against a 5–25 range. All four pacing cases passed in isolation and the full rerun passed with the original thresholds.

On software Vulkan and Chromium WebGPU the geometry test passed 15 colored frames, the shadow comparison passed 18 scenes, both temporal quality modes passed, and cached and uncached widget pixels matched. The headless and native dummy audio traces agreed on three starts and 98 rejected impacts.

Temporary copies of [solids](../../tests/solids-smoke.cs), the [RooftopLinks chase](../../tests/physics-web-smoke.cs) and [rewind](../../tests/rewind-web-smoke.cs) exported WebAssembly with `--no-aot`. Chromium matched all 23 shape digests and ball ticks, the 1,500-tick chase and five rewind rounds. The navigation run selected only the chase in the physics script. Hardware GPU timing, a physical sound device, other operating systems and ahead-of-time WebAssembly remain untested. Next, measure a representative game on hardware before choosing its visual update interval and sight budget.
