**The Metropolis: a new look, 2026-12-24**

More of [SHOW-07](https://github.com/TorstenDittmann/mantis/issues/317), after the [first version](2026-12-23-show-07-the-metropolis.md). Torsten asked for far better pictures and for the faults in the first film to go.

- The sample builds its houses, shops, signs, bridge and ramp itself, from scanned walls. The finished house models are gone. Shops and flats have panoramas of real rooms behind the glass, and `tools/metropolis-pictures.cs` draws the signs.
- Roads, pavements, water, far shore, skin and clothes have new surfaces.
- The scramble has railings, signal posts and longer green for people, so cars no longer stand in the crowd at red.
- `StreetCrowd` keeps people off a crossing when they are pushed while walking past its end. Before, only people who wanted to cross were held. Where two crossings meet, the closer one counts. This changes the steps in every game that uses it, so old recordings of Crosstown differ.
- An opaque surface with an alpha below 1 lets the sky shine through. That caused white windows, wheels and hair. Vertex colors here always have an alpha of 1, and other data goes into other channels.

**Verification**

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/metropolis-smoke.cs
dotnet run tests/crosstown-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

RESULTS

**Remaining.** Nothing was timed on real hardware. In rush hour a car can still stand for a long time at a full crossing. The shared lists (workflows, the main readme and the maintainer guide) get their lines just before the merge.
