**Faster visibility and rigid body queries**

[Instance blocks](../../src/Mantis.Rendering/InstanceBlocks.cs) and [static geometry](../../src/Mantis.Rendering/StaticGeometry.cs) group consecutive bounds in a [tree](../../src/Mantis.Rendering/BoundsGroup.cs). The CPU can now accept or reject a range of blocks without visiting each block. Static draws keep their order. A group stays in the search if the camera, a shadow or a live reflection needs it. Dynamic revisions refresh the bounds. The tree takes extra space and works best when nearby instances are stored together.

[Shape casts](../../src/Mantis.Core/RigidQueries.cs) test the width of the path as well as its outer box, also in [mesh space](../../src/Mantis.Core/MeshCollision.cs). Long diagonals no longer send everything in the enclosing rectangle to the contact solver. When only a few bodies move, their [query trees](../../src/Mantis.Core/BoxTree.cs) update from the affected leaves up to the first unchanged box. Many changes still use a single linear pass. A scrambled [collision sweep](../../src/Mantis.Core/RigidWorld.cs) switches from insertion sort to a general sort with the same tie breaker.

**CPU time per call**

The baseline was `40de48b81` with the [earlier terrain work](2026-12-26-terrain-queries.md). The same benchmark executable ran with each pair of `Mantis.Core` and `Mantis.Rendering` assemblies. These figures measure the named CPU operations after setup. They exclude GPU time, rasterization and building the scenes.

| Operation | Before (µs) | After (µs) | Speedup |
| --- | ---: | ---: | ---: |
| Single box | 0.017 | 0.017 | 1.00× |
| Moving view, 16,384 instances | 3.768 | 1.117 | 3.4× |
| All visible, 16,384 instances | 6.039 | 0.098 | 61.6× |
| Camera and sun, 1,024 clusters | 85.493 | 15.545 | 5.5× |
| Moving view, 1,048,576 instances | 217.709 | 1.855 | 117.4× |
| All visible, 1,048,576 instances | 382.067 | 0.108 | 3,537.7× |
| Camera and sun, 65,536 clusters | 5,334.139 | 15.891 | 335.7× |
| Move one and raycast, 256 bodies | 3.265 | 0.668 | 4.9× |
| Move all and raycast, 256 bodies | 17.763 | 19.268 | 0.92× |
| Move one and raycast, 16,384 bodies | 481.914 | 1.044 | 461.6× |
| Move all and raycast, 16,384 bodies | 1,491.019 | 1,499.181 | 0.99× |
| Sweep across 256 boxes | 148.385 | 11.663 | 12.7× |
| Sweep across 512 triangles | 152.198 | 8.730 | 17.4× |
| Sweep across 16,384 boxes | 10,246.000 | 67.108 | 152.7× |
| Sweep across 32,768 triangles | 11,469.333 | 25.114 | 456.7× |
| First step after restore | 272,025.400 | 14,601.600 | 18.6× |

A single box still takes 17 ns. The moving view at a million instances ranged from 93× to 120× across pairs. The all-visible case checks just the root of the tree and returns one draw range. The million instances still have to be drawn. Moving all 256 bodies took 1.5 µs longer. At 16,384 the bulk timings differed by less than 1%. All 16 results and the state after the step matched across all ten runs. Both builds reported zero allocated bytes per timed call to the nearest byte.

The [benchmark](../../benchmarks/visibility-physics.cs) uses 64 moving 24 × 24 orthographic views of an array in 8 × 8 patches. The sun moves independently. Each static cluster contains 16 instances. In the all-visible case the entire array forms one run. The physics cases move one kinematic body and return it after a ray, or move the entire field before the ray. A sphere crosses a field of boxes or a triangulated floor diagonally. The first step uses 32,768 randomly placed static bodies and one dynamic body, excluding time to restore.

Use the same benchmark file with each engine. On Linux, choose the same available logical CPU. These runs used Release on .NET 11.0.1, Debian 13 x64. Tiered compilation was off to keep the JIT settings fixed. Each value is the median of five runs on a shared machine, reversing order for the second and fourth pairs. Each process warmed up, then measured five batches of at least 100 ms and reported their median. The first step after restore uses five single steps.

```sh
dotnet build -c Release
export DOTNET_TieredCompilation=0
taskset -c 2 dotnet run -c Release benchmarks/visibility-physics.cs
```

**Complete scenes**

In three more pairs, the [12 rigid body scenes](../../tests/Support/RigidStress.cs) took a median of **5.394 s before and 4.694 s after** for 13,020 steps, a 13% saving. The traps scene fell from 2.104 s to 1.373 s. The timer includes each stress scenario's step and excludes recording the digest. Every digest and query answer matched.

[Rookery](../../samples/Rookery/View.cs) spent 6.266 s before and 5.823 s after selecting draws over 1,500 frames. The ranges overlap (5.74–7.14 s and 5.38–5.87 s), so a speedup here is uncertain. The town uses just 48 static ground clusters and 64 glass clusters. This test also includes level of detail, occlusion, local lights and four sun cascades. Draw counts, pass order, instance counts and the first instance's X coordinate in each batch matched throughout the route.

Run the [scene benchmark](../../benchmarks/scene-costs.cs) with the same CPU and JIT settings as above in both builds. Give the other build a different recording name and compare the two files with `cmp`.

```sh
taskset -c 2 dotnet run -c Release benchmarks/scene-costs.cs -- --record before.bin
```

**Verification**

The tests compare [visible ranges](../../tests/Mantis.Tests/InstanceBlocksTests.cs) with individual block tests and [draws](../../tests/Mantis.Tests/StaticGeometryTests.cs) with independent submissions. Physics checks cover [sparse and bulk movement, compound shapes and restore](../../tests/Mantis.Tests/RigidSearchTests.cs), [grazing contacts and a rotated triangle mesh](../../tests/Mantis.Tests/RigidQueryTests.cs). A separate comparison against the baseline produced byte-identical results for 500 views across five layouts, 3,000 shape casts, 3,000 rays and 250 simulation steps. It compared submitted draws, instance ranges, hits, state digests and pair counts.

[Gauntlet](../../tests/gauntlet-smoke.cs) matched the baseline trace and Chromium through tick 1,313. [FastContacts, RooftopLinks and AnyGeometry](../../tests/physics-web-smoke.cs) matched every tick in Chromium. The [rigid stress replay](../../tests/rigid-stress-web-smoke.cs) matched 13,021 states including tick zero, the query answers and all 12 saves. Its first browser load timed out while CPU jobs overlapped. It passed with separate cores.

[Geometry](../../tests/geometry-smoke.cs) and [baked lighting](../../tests/baked-light-smoke.cs) passed 11 frames each on desktop and in Chromium. The first native lighting run timed out under load and passed on retry. The desktop used Mesa Lavapipe on Linux. Chromium used SwiftShader and the .NET interpreter on WebAssembly. Hardware GPU performance, ahead-of-time WebAssembly, macOS and Windows remain untested.

The Release build had no warnings. All **2,718 tests passed** together with `MANTIS_TEST_PILLOW=1 dotnet test -c Release --no-build`, a temporary directory under the checkout and no other jobs running. Earlier runs alongside the browser checks reported a slow sound call in `PlaytestTests.AHealthyGameHasNoFaults` and timeouts in `WebRoomTests.AnOnlineGameEndsOnTheStateOfTheAuthorityAndFreesItsSlot` and `WebRoomTests.ATimeoutDuringASendIsCountedAsOne`. The tests and their timeouts are unchanged.
