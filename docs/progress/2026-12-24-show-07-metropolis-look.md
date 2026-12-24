**The Metropolis: a new look, 2026-12-24**

More of [SHOW-07](https://github.com/TorstenDittmann/mantis/issues/317), after the [first version](2026-12-23-show-07-the-metropolis.md). Torsten asked for far better pictures and for the faults in the first film to go.

- The sample builds its houses, shops, signs, bridge and ramp itself, from scanned walls. The finished house models are gone. Shops and flats have panoramas of real rooms behind the glass, and `tools/metropolis-pictures.cs` draws the signs.
- Roads, pavements, water, far shore, skin and clothes have new surfaces.
- The scramble has railings, signal posts and longer green for people, so cars no longer stand in the crowd at red.
- Nobody is sent onto the road behind the shopping street any more, and the diagonal crossings are narrower where people wait. Both had stopped cars for minutes. No car now stands longer than two minutes in any density, and the smoke test checks it.
- `StreetCrowd` keeps people off a crossing when they are pushed while walking past its end. Before, only people who wanted to cross were held. Where two crossings meet, the closer one counts. This changes the steps in every game that uses it, so old recordings of Crosstown differ.
- An opaque surface with an alpha below 1 lets the sky shine through. That caused white windows, wheels and hair. Vertex colors here always have an alpha of 1, and other data goes into other channels.
- Every sound is a CC0 recording now. Before, the sample made them from noise and tones. `tools/metropolis-sounds.cs` cuts them and closes the loops. Two loops of voices and two of traffic differ in length, so together they repeat late.

**Verification**

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/metropolis-smoke.cs
dotnet run tests/crosstown-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

All 2,235 unit tests pass and 1 is skipped. The film finishes in all three densities (8,217, 8,085 and 8,117 ticks) and by hand. Chromium WebAssembly has the same states up to tick 900 at 12.9 ms per tick, and Crosstown matches on all of its 2,311 ticks. Without fused multiply-add, the busy film has the same state on every tick. The new test `NobodyIsPushedOntoACrossingWhileWalkingPastIt` fails without the change to `StreetCrowd`.

The new town needs about 4,500 draws per frame instead of 980, because its houses have many materials. The [readme](../../samples/Metropolis/README.md#density) has the measurements.

**Remaining.** Nothing was timed on real hardware. In rush hour a car can miss a green light or two at the scramble. The mix was measured (-19.7 LUFS over the trip, peak -4.5 dBFS), but nobody has listened to it yet.
