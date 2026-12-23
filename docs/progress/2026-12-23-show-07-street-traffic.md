**Street traffic and walking crowds, 2026-12-23**

First half of [SHOW-07](https://github.com/TorstenDittmann/mantis/issues/317). The Metropolis itself is still to build.

`RoadMap`, `Traffic` and `StreetCrowd` in Mantis.Core fill streets with cars and people. The [traffic guide](../traffic.md) shows how to use them, and [Crosstown](../../samples/Crosstown/README.md) is a small playable town with 84 cars and 190 people.

- Vehicles follow lanes, keep their distance, obey signals and priorities, and enter a junction only when there is room behind it. They brake for people anywhere on the road, with at most 8 units/s².
- People wait at the kerb and start only when they can finish in time and every vehicle can still stop.
- `NavCrowd` gained fences, `Wanted` and `LookInterval`. Agents without a fence walk as before.
- No shader, renderer or host template changed.

**Verification**

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/crosstown-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

The unit suite passes, with one optional Pillow test skipped. Crosstown delivers its parcel at tick 2311, and headless Chromium has the same state at every tick. Pictures were checked on Lavapipe and in Chromium.

**Cost.** One step with 1,000 people and 40 cars takes 1.6 ms on average on a shared 4-core cloud machine, and 3,000 people take 5.2 ms. The [guide](../traffic.md#cost) has the table.

**Remaining.** Nothing was timed on real hardware, and drawing a crowd of thousands is not part of this work. Vehicles do not change lanes. When all lanes are full and every vehicle has a destination, a ring of them can wait forever.

**Next.** Build The Metropolis on top: districts, crowd drawing with detail levels and the route check.
