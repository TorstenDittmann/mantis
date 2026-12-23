**The Metropolis, 2026-12-23**

Second half of [SHOW-07](https://github.com/TorstenDittmann/mantis/issues/317), on top of the [street traffic](2026-12-23-show-07-street-traffic.md).

[The Metropolis](../../samples/Metropolis/README.md) is an evening trip from a shopping street over a scramble crossing and through the traffic to a view of the skyline. It plays as a film of 7,612 ticks or by hand. The seed or R sets the density: 150, 1,000 or 3,000 people and 26, 140 or 254 vehicles.

- Clips are sampled once into a texture of joint matrices, and a vertex function skins the crowd. Ten bodies with three levels of detail are at most 40 draws, shadows included.
- `SkinPart.Influences` is new. It gives a vertex function the joints and weights. The [animation guide](../animation.md#skin-a-crowd-in-one-draw) has the steps.
- `NavCrowd` finds neighbors in a grid. It sorted everyone by X before, which is slow when a crowd fills one street. Every position stays the same, bit for bit.
- The first browser check failed: one of 1,000 people waited at a different time after 450 ticks. `float.Lerp` rounds once where the processor has fused multiply-add and twice in WebAssembly. The sample now writes `a + (b - a) * t`, and the [project guide](../projects.md) warns about it.
- No lit shader, renderer or host template changed.

**Verification**

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/metropolis-smoke.cs
dotnet run tests/crosstown-smoke.cs
dotnet run tools/route_check.cs -- record tools/routes/metropolis.json --cli "$cli" --out artifacts/routes/metropolis
dotnet run tools/roadmap.cs -- --check
```

The smoke test finishes the film in all three densities and the trip by hand, and compares states with Chromium WebAssembly up to tick 900. With fused multiply-add turned off (`DOTNET_EnableFMA=0 DOTNET_EnableAVX2=0`), all three films still have the same state on every tick. The readme has the [comparison of densities](../../samples/Metropolis/README.md#density).

**Remaining.** Nothing was timed on real hardware. In software, shadows take 1.3 of 2.9 seconds per frame in rush hour. A browser needs an ahead-of-time compiled export for the busy town: 11 ms per tick on a shared 4-core machine.
