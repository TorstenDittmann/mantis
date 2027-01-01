**[2D-01](https://github.com/TorstenDittmann/mantis/issues/553) · 2D queries, physics ticks and tile construction**

[Queries](../../src/Mantis.Core/Flat/World2D.Queries.cs) read ordinary parts in place. A body's parts stay together in insertion order, including after removal and restore. Only a confirmed overlap can skip later parts. Tile hits still come first for casts, and overlap results with tile hits are sorted. A shape cast shares stack storage across candidates. The limit is eight vertices per convex shape.

[World2D](../../src/Mantis.Core/Flat/World2D.cs) reuses sleep arrays and skips contact work when no enabled body is dynamic. Kinematics still move and report crossings. Worlds with no contacts have independent sleep timers. Gravity and damping factors are constant within the tick.

[AutoTile](../../src/Mantis.Core/Flat/AutoTile.cs) shares choices for matching visible sides and sums their weights once in rule order. [TileCollider](../../src/Mantis.Core/Flat/TileCollider.cs) checks solid neighbors directly and links edges by index in the original tie order.

Medians of five alternating process pairs on an i7-13620H with .NET 11 Release and `DOTNET_TieredCompilation=0`. Both builds already include the trigger ordering change.

| CPU operation | Before | After |
| --- | ---: | ---: |
| List 2,048 overlapping two-part bodies | 320.85 µs | 43.15 µs |
| Miss all 2,048 bodies | 2.90 µs | 2.05 µs |
| Sweep a circle through their bounds | 129.73 µs | 68.40 µs |
| Step 2,048 stationary kinematic bodies | 51.88 µs | 7.93 µs |
| Step 2,048 awake, separated circles | 127.48 µs | 124.88 µs |
| Make a solid 128 × 128 collider | 1.886 ms | 0.469 ms |
| Make a mixed 128 × 128 collider | 5.950 ms | 4.438 ms |

The sweep dropped from 131,216 allocated bytes to zero after warm-up. The two steps dropped from 10,288 bytes each to zero. The awake timings overlap. Mixed 32 × 32 construction improved at the median while its median process p95 rose from 537 to 615 µs.

```sh
dotnet run -c Release benchmarks/query-scaling.cs
dotnet run -c Release benchmarks/tile-scaling.cs
dotnet run -c Release benchmarks/trigger-scaling.cs
dotnet run -c Release benchmarks/flat-digests.cs
```

The [digest comparison](../../benchmarks/flat-digests.cs) matched on 524,288 tile choices, 128 outlines, 12,000 query groups and 1,200 simulation ticks. [Regression tests](../../tests/Mantis.Tests/FlatQueryTests.cs) exercise filter and tie order, maximum query size, restore after growth, fast kinematics and zero-weight choices.
