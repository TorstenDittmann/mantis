**Ridgeway through all four seasons, 2026-12-23**

Part of [LAND-03](https://github.com/TorstenDittmann/mantis/issues/283).

[Ridgeway](../../samples/Ridgeway/README.md) is the first sample to use [seasons](../seasons.md). The courier's errand now takes a year of 2,400 ticks: blossom and an April shower, a full green summer, leaves that turn and blow away, snow, and a thaw. The engine is unchanged.

- [Almanac.cs](../../samples/Ridgeway/Almanac.cs) derives the season, the day for the sun and the weather from the tick. Leaves, flakes and drops in the air are functions of the tick too, so a seek repeats a picture exactly.
- The groves hold maples, birches and cherries beside the pines, on the same places as before. The courier takes every step at the same tick as before, and the cut keeps its digest. The replay is longer because it ends in the next spring: 2,568 ticks instead of 2,153.
- Everything near the camera uses CC0 scans: ground, cliff, bark, single leaves arranged into sprays, plaster, tiles, brick and stones. [ASSETS.md](../../samples/Ridgeway/ASSETS.md) names them, and one script rebuilds them. The courier is the figure of the Courtyard. The files take 25 MB with the baked trees.
- The ground that is drawn has ledges on the flanks of the ridge, where nobody walks. The simulation keeps the old heights.
- Trees near the line of sight open their crowns, so the courier stays visible.
- [tests/ridgeway-smoke.cs](../../tests/ridgeway-smoke.cs) checks the calendar headless and compares one picture of each season on the desktop and in the browser.

**Findings**

- The engine's own rain and snow streaks are made for a camera near the ground. From above they look like scratches, so the sample draws its own.
- `mantis audit` counts every plant at full detail, about 9.9 million triangles, and stops at its work limit with exit code 1. The example check accepts only that one issue, as the Wilderness does. A frame draws about 1.3 million triangles at 960 × 540.

**Verification**

```sh
dotnet run tests/ridgeway-smoke.cs
dotnet run tests/examples-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

All pass on Linux with Lavapipe and headless Chromium.

**Remaining.** A run on the Mac or on Windows, which closes LAND-03. Nothing was timed on real hardware.
