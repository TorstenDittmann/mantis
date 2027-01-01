**[Frame pacing traces](https://github.com/TorstenDittmann/mantis/issues/127) and [SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Measuring frames and planning material draws**

[Timestamp collection](../../src/Mantis.Gpu/Api.Timing.cs) orders the ready subset of eight buffers in stack storage. Equal submit times retain buffer order. Calibration compares against the last GPU clock reading directly. A host that takes multiple numbered frames can reuse all their tick arrays.

[Profile writers](../../src/Mantis.Graphics/Profile.cs) reuse a bounded JSON buffer and refresh the slowest pipeline list after another build. Trace and profile writers share the stage names. The [render graph](../../src/Mantis.Rendering/RenderGraph.cs) reuses successful checks of immutable material factors. A packed region is checked again if either atlas dimension changes. The dimensions travel together in one atomic value. Batch and scene rules still run on every call.

Medians of five alternating process pairs on Windows x64, i7-13620H, .NET 11 Release with tiered compilation disabled. Both versions have the earlier 2D, buffer, geometry and splat changes.

| CPU operation | Before | After |
| --- | ---: | ---: |
| Calibrate at 240 samples per second | 3.755 µs | 0.009 µs |
| Poll when no timestamps are ready | 0.134 µs | 0.016 µs |
| Plan 2,048 batches sharing a PBR mesh | 51.50 µs | 21.90 µs |
| Plan 2,048 batches sharing a packed atlas | 82.48 µs | 22.90 µs |
| Plan 2,048 plain batches | 17.98 µs | 18.18 µs |
| Write one profile | 8.32 µs | 8.63 µs |

Writing a profile dropped from about 13.6 to 5.3 KB of managed allocation. With default compilation the median profile took 11.25 µs before and 10.32 µs after, while plain batches took 59.15 µs before and 63.08 µs after. Timings of small batches are sensitive to JIT compilation.

```sh
dotnet run -c Release benchmarks/timing-scaling.cs
dotnet run -c Release benchmarks/timing-scaling.cs -- gpu
dotnet run -c Release tests/pipeline-cache-smoke.cs
dotnet run -c Release tests/hierarchy-smoke.cs
```

The first benchmark uses synthetic clock readings and empty or failed callbacks. The second uses a real device and checks delayed results, JSON and changed pipeline rankings. Regression tests compare all 256 ready masks with stable sorting, follow clock resets, check reserved GPU slot names and switch a validated mesh between atlases and scenes.
