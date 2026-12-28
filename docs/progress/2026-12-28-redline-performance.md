**Redline Rally performance, driving and rendering**

This [standalone sample](../../samples/Redline/README.md) has no assigned roadmap issue. Compare [the original](https://github.com/TorstenDittmann/mantis/commit/1c31d69d98e8f146dfab427d0d0fa9a207456823) with [the measured player](https://github.com/TorstenDittmann/mantis/commit/eb656041f84ccd91de86907bca00a34148f981e6). These are local diagnostics. The [release candidate record](../releases.md#candidate-record) still needs separate qualification.

## What changed

Keeping the same scene across draws lets Mantis reuse fitted cascade tiles. The sample prepares seeded 100 m road sections on approach, keeps them for the stage, culls fixed scenery and varies vegetation detail by distance. High uses three 1024 shadow cascades, half-resolution ambient occlusion and fog, and one live probe at a time. Low, Medium and Ultra change shadow, foliage and screen effect budgets. Skid marks use an existing mapped transparent pipeline. The original drive had a 991 ms outlier near tick 425 when a new pipeline appeared. Cache state and background work vary, so compare percentiles as well.

Both Sculta bodies have new pressed surfaces, lamp assemblies and trim. Grouping by finish, instancing the wheels and preparing the deformation layout reduce repeated work. The cockpit adds shaped glove grips, instruments, wiper linkages and driver motion. The left mirror crops the rear feed. Exterior mirror glass uses material reflections. The [asset notes](../../samples/Redline/ASSETS.md) cover the retained masters, BC7 and BC5 mip chains and split web previews. A plain file name for an MTEX embeds the full payload. Keep the content hashes. Native captures wait for high-detail maps.

## Local measurements

Windows, .NET 11.0.101 Release, RTX 5050 Laptop GPU, Vulkan, wgpu-native 29.0.1.1. The fixed 1920 × 1080 standard CLI benchmark uses the original settings and the updated High default. It waits for the GPU offscreen. The trace includes warmup frames. CPU work and GPU time overlap.

| Timber Pass, ticks 311–910 | Original | Updated |
| --- | ---: | ---: |
| Median / p95 / p99 frame, ms | 22.81 / 27.59 / 28.97 | 12.06 / 15.16 / 16.74 |
| Mean GPU trace, ms | 18.35 | 9.70 |
| Mean shadow / opaque GPU, ms | 2.68 / 8.67 | 0.16 / 4.82 |
| Mean scene / submission CPU, ms | 0.274 / 4.944 | 0.169 / 1.448 |
| Peak process working set, decimal MB | 1,646 | 1,031 |
| Material / target memory at tick 910, MB | 642 / 316 | 278 / 201 |
| All-pass draws / triangles at tick 910 | 1,666 / 5,403,767 | 422 / 2,205,028 |

The second window, ticks 3481–3720, went from 22.82 / 26.04 to 12.18 / 14.69 ms median / p95. The opening CPU audit fell from 332 batches and 970,040 triangles to 199 and 840,521. Review the same 1080p captures at selection, chase 385, rain 297, demo 3550 and rollover 456. Use the same input files and stage lighting. The new impact response changes the rollover pose.

Two runs per build on headless Edge 159, Intel Gen-12LP hardware, loopback HTTP, 1080p canvas with automatic resolution. The complete no-AOT export fell from 74,308,682 to 50,982,577 bytes. First navigation to `mantis-ready` took 55.5–60.8 s before and 31.2–34.0 s after. Reload took 46.9–64.1 s and 27.3–30.0 s. Holding W through a rail impact yielded 40–46 then 214–219 observed renderer changes in a requested 12 s window. Animation callback sampling can miss frames, and stalls change how far the car travels.

A separate virtual controller drove the unpacked player through 1,800 m of Timber Pass with no impacts or recoveries. Across 112.54 wall seconds from first motion to finish, 2,721 observations gave 24.2 changes/s, 40.9 ms median and 49.2 ms p95. The longest gap was 2.51 s early in the run. The driver sampled state each frame. Stable 60 FPS remains unproven. Investigate this gap around 67 m, first-stage loading and browser resolution on discrete hardware next. Check foliage shimmer and paint reflections in motion.

## Verification

```sh
dotnet build -c Release
dotnet test -c Release --no-build
dotnet run tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release tools/redline-textures.cs -- --check
dotnet run tools/sample_models.cs -- --check
export DOTNET_TieredCompilation=0
dotnet run -c Release benchmarks/redline-physics.cs
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
dotnet "$cli" benchmark --project samples/Redline --tick 310 --frames 600 --width 1920 --height 1080 --quality standard --trace timber.json
dotnet "$cli" benchmark --project samples/Redline --tick 3480 --frames 240 --width 1920 --height 1080 --quality standard
unset DOTNET_TieredCompilation
dotnet "$cli" export web --project samples/Redline --player --no-aot --out artifacts/redline-player
dotnet run benchmarks/redline-web.cs -- artifacts/redline-player
```

Use fresh output paths. The browser benchmark uses installed Edge or `CHROMIUM_PATH` and reports the adapter. Its verification run recorded 215 observations. The Release suite passed 2,839 tests. The command integration smoke passed on software WebGPU, excluded from timings. The Redline smoke, five texture checks and 120 model checks passed. The [geometry test](../../tests/redline-rendering.cs) covered 42 High views, both mirror panes, all four presets and 360 identical simulation states with graphics changes.

The [physics benchmark](../../benchmarks/redline-physics.cs) excludes replay generation and rendering. Across three alternating pairs, nine timed drives per process, the median of process medians fell from 11.898 to 2.525 µs/tick on Timber Pass and 45.339 to 23.414 µs/tick during rollover. Managed allocations per drive fell from 17,952 to zero and from 17,952 to 13,576 bytes respectively.

Both cars finished all three automated routes without collisions or recovery. The Timber Pass smoke test held 25% throttle through a steering input and compared 30% and 100% service braking with a handbrake slide. It verified rear lock with rolling front wheels, impacts on both guardrails, roof contact and persistent wheel misalignment after recovery. In Edge a virtual standard gamepad delivered simultaneous 25% steering, 40% throttle and 20% brake, then switched to cockpit and disconnected cleanly. The desktop and browser command hosts preserve analog travel on directional trigger bindings and retain the 50% threshold for button bindings. Physical controller feel, sustained powerslides, Scandinavian flicks and jump landings remain unverified. Wheel rotation approximates longitudinal slip, axle splits are fixed and parts cannot detach.
