**Terrain queries, streaming and roads**

[Terrain rays](../../src/Mantis.Core/TerrainQueries.cs) share the resident bounds. The first ray after a change measures them again. [Streaming](../../src/Mantis.Core/Terrain.cs) compares the ends of each row of tiles and sorts only missing tiles. After manual changes or a partial load it checks the actual residents. Evictions still run in Z, X order and loads in distance, Z, X order.

[Paths](../../src/Mantis.Core/TerrainPath.cs) and [grading](../../src/Mantis.Core/TerrainEdits.cs) visit the strip near each segment. A long diagonal used to fill its whole bounding rectangle. Paths and rivers also use the same [hash for pairs](../../src/Mantis.Core/PairHash.cs) as physics so nearby coordinates spread across the table.

**CPU cost per call**

Release builds on a shared Linux x64 machine with .NET 11.0.1, pinned to the same logical CPU. After the other tests finished, the same benchmark executable ran three times per engine, reversing the order for the second pair. Each entry is the median of the three runs. Each run warmed up, then took the median of five batches lasting at least 100 ms each. All result columns matched.

| Operation | Before (µs) | After (µs) | Speedup |
| --- | ---: | ---: | ---: |
| Raycast, 16 tiles | 0.316 | 0.206 | 1.5× |
| Raycast, 208 tiles | 2.058 | 0.197 | 10.4× |
| Raycast, 3,852 tiles | 44.502 | 0.201 | 221.4× |
| Stream, radius 48 | 1.907 | 0.360 | 5.3× |
| Stream, radius 240 | 30.434 | 1.089 | 27.9× |
| Stream, radius 1,100 | 979.229 | 5.222 | 187.5× |
| Build path, 128 × 96 | 44.874 | 7.469 | 6.0× |
| Build path, 1,024 × 768 | 7,466.036 | 46.370 | 161.0× |
| Carve, 128 × 96 | 1,863.635 | 339.253 | 5.5× |
| Carve, 1,024 × 768 | 287,735.300 | 2,862.517 | 100.5× |
| Grade, 128 × 96 | 143.688 | 85.875 | 1.7× |
| Grade, 1,024 × 768 | 5,181.095 | 823.251 | 6.3× |

Large-road carving ranged from 98× to 109× across pairs. Building that path allocated 78,656 bytes, down from 3,209,312. Each new terrain takes 272 extra bytes for the streaming state. At radius 1,100 the moving window allocated 620 bytes per call including new tiles, down from 271,312. Rays allocated nothing in either build.

**Wilderness**

With no other checks running, the 20,075-tick walk took **3.412 s before and 2.446 s after** in game logic, a 28% reduction. Allocations fell from 16,110 to 327 bytes per tick, saving 302 MiB per walk. These measurements exclude rendering and asset preparation.

Three pairs of runs used the same game and host with only `Mantis.Core.dll` changed. After one full warmup per process, each timed the [replay loop](../../src/Mantis.Headless/ReplayBenchmark.cs) from the first step through the last, then checked the final state. The original took 3.36–3.56 s and the revised engine took 2.37–2.48 s. Median process CPU time fell from 3.389 s to 2.369 s.

The standard headless benchmark also verified all 51 trials per build. Its medians of 15.77 s and 6.64 s were measured while other checks ran. Use the isolated pairs above to estimate the speedup. Both comparisons gave the same allocation savings.

**Reproduce the measurements**

Copy the [benchmark](../../benchmarks/terrain.cs) into a checkout of `40de48b81` and run the same commands in both trees. On Linux choose the same available CPU for both builds. Disabling tiered compilation keeps the JIT settings fixed during each measurement.

```sh
dotnet build -c Release
export DOTNET_TieredCompilation=0
taskset -c 2 dotnet run -c Release benchmarks/terrain.cs
taskset -c 2 dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll benchmark --project samples/Wilderness --headless
```

The ray test sends 512 short rays at different places on a loaded slope. Streaming moves 1/16 unit per tick for 256 ticks out and back, including tile generation. The benchmark allows up to 4,096 resident tiles. The engine default is 256. Each road is a single diagonal with a two-unit bed and one-unit shoulders. Building includes one lookup. Carving uses the built path on fresh ground. Grading makes the strip directly.

**Correctness**

The full traces for Wilderness (20,075 ticks), Ridgeway (2,568) and Outpost (270) matched the original build with `mantis compare`. The [Wilderness walk](../../tests/wilderness-smoke.cs) loaded 394 tiles and evicted 394 over the round trip, with at most 186 resident. A separate randomized comparison of 2,000 streaming calls, 40,000 rays and 220 paths produced identical bytes for events, tile order, hits, path queries and saved edits.

The regression tests check [streaming against a full scan and rays after edits](../../tests/Mantis.Tests/TerrainTests.cs), [diagonal roads against every sample in the rectangle](../../tests/Mantis.Tests/TerrainMaterialTests.cs) and [hash distribution for neighboring coordinates](../../tests/Mantis.Tests/RigidSearchTests.cs).

The Release build had no warnings. All 2,713 tests passed with `MANTIS_TEST_PILLOW=1` and a temporary directory under the checkout. The first run had 11 build-stamp failures with the sandbox's default temporary directory and one network timing failure during concurrent work. Ridgeway and headless Wilderness passed their integration checks.

[Terrain](../../tests/terrain-smoke.cs), [ground materials](../../tests/ground-smoke.cs) and [foliage](../../tests/foliage-smoke.cs) passed on desktop and in Chromium with software rendering. The native foliage test timed out with SwiftShader and passed with Mesa Lavapipe. Chromium used SwiftShader. Hardware GPU performance was untested.
