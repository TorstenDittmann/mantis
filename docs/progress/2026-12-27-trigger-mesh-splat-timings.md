**Trigger events, solid meshes and captured scenes**

[2D-01](https://github.com/TorstenDittmann/mantis/issues/553) uses the order of IDs in the [trigger pass](../../src/Mantis.Core/Flat/World2D.Queries.cs). All parts of a body are adjacent. The first overlap suffices, and merging the two ordered lists gives the changes for the tick. Restore now rebuilds the trigger list, including a trigger removed after the save.

[GEO-01](https://github.com/TorstenDittmann/mantis/issues/547) reserves space for grids and strips, compacts only where necessary, and samples a curve once per cross section and slope location. The width callback still runs in vertex order. Flat shading finds or inserts each corner in one dictionary lookup.

[IMPORT-07](https://github.com/TorstenDittmann/mantis/issues/559) uses a single clip volume per cloud placement and counts fully enclosed groups during budget retries. The [radix sort](../../src/Mantis.Graphics/Shaders/splatsort.comp.wgsl) reads four keys per lane. Two 16-bit counters share each word. At most 1,024 keys enter one bin in a tile. The host pads to 256 entries, and inactive lanes participate in each barrier.

## Measurements

Five alternating pairs against [0775c0416](https://github.com/TorstenDittmann/mantis/commit/0775c04165643fdec683713fe209b5287b2ee1e4). Windows x64, Core i7-13620H, RTX 5050 Laptop GPU, wgpu-native Vulkan, .NET SDK 11.0.101, Release with tiering disabled. Medians of run medians. These are synthetic workloads. See the [candidate record](../releases.md#candidate-record) for hardware qualification.

| Operation | Original | Updated |
| --- | ---: | ---: |
| World2D.Step, 32 areas over 512 two-part bodies | 33.821 ms | 0.434 ms |
| World2D.Step, 16 areas missing all 512 bodies | 82.2 µs | 83.2 µs |
| Helical tube, mesh and tangents | 3.047 ms | 0.765 ms |
| 128-step plane, mesh and tangents | 3.134 ms | 1.227 ms |
| Select blocks, 1,048,576 splats with budget 262,144 | 206.8 µs | 58.4 µs |
| GPU splat stage, 1,048,576 splats, 1920 × 1080 | 4.743 ms | 4.345 ms |
| Same synchronous offscreen draw | 5.397 ms | 5.009 ms |

## Reproduce

Copy the three new benchmark sources into an unchanged checkout as well. Use separate capture directories. Keep tests and builds outside the timing intervals.

```powershell
dotnet build -c Release
$env:MANTIS_TEST_PILLOW = '1'
dotnet test -c Release --no-build
$env:DOTNET_TieredCompilation = '0'
dotnet run -c Release benchmarks/trigger-scaling.cs
dotnet run -c Release benchmarks/solid-scaling.cs
dotnet run -c Release benchmarks/splat-scaling.cs -- artifacts/splat-captures
```

All 2,854 tests passed. All five save digests, nine mesh digests and 18 PNGs matched across builds. Outpost, Emberdeep and MarbleRun matched through ticks 270, 3512 and 1913. The desktop and browser checks for splats, the boulder scan, low-poly scenes and Canvas2D passed. Solids, MarbleRun and the 2D replay passed in local copies of the smoke scripts with `--no-aot` added to web export. Browser results used software WebGPU.

The initial instrumented baseline exceeded the retry test's 60-second limit. The normal final suite passed. Next check ahead-of-time WebAssembly, a second GPU vendor and a real captured scene during play. The measurements give no estimate of general game FPS.
