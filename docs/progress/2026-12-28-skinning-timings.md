**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Skinning and motion matching**

The [compute shader](../../src/Mantis.Graphics/Shaders/skin.comp.wgsl) reads and writes the three groups of four floats in a 48-byte vertex. Palette indices and weights occupy two groups in the original 32 bytes. The six bindings, palette order and dispatch size are unchanged.

[CPU skinning](../../src/Mantis.Rendering/Skinning.cs) reuses the normal transform across runs of vertices following a single joint. A part with shapes reads [its table](../../src/Mantis.Rendering/MorphTarget.cs) once for the deformation and skips empty ranges. Unit scale skips a matrix product. Four hot loops request optimized JIT code from first use. This trades some compilation cost and dynamic profiling for earlier optimized execution.

A dropped rig or unavailable bind copy also blocks cached picking. A failed switch to CPU leaves the GPU pose usable. Modes and both blend parents are checked before changing the current pose. [Root travel](../../src/Mantis.Rendering/RootMotion.cs) counts elapsed cycles with an integer so the loop advances even at normalized times beyond 2⁵³.

[Motion matching](../../src/Mantis.Rendering/MotionMatcher.cs) reuses the decay of each update for every bone. A single-key looping clip stays at time zero. [Database construction](../../src/Mantis.Rendering/MotionDatabase.cs) reuses equal pose samples and the list of velocity bones. Extrapolation beyond a non-looping clip rejects more than one million 1/30-second slices to avoid a stalled floating-point loop. The caller can supply a shorter horizon or step.

Five alternating process pairs on Windows, .NET 11 Release, i7-13620H and RTX 5050 Laptop Vulkan. The before build includes the preceding weather work. The CPU rows below use default runtime settings after at least 180 ms and 128 updates of warm-up per case. The GPU rows use timestamps around Compute for a single part. Motion matching and GPU runs use DOTNET_TieredCompilation=0.

| Work | Before | After |
| --- | ---: | ---: |
| CPU rigid, 65,536 vertices | 0.546 ms | 0.400 ms |
| CPU single joint per vertex, 65,536 | 0.520 ms | 0.403 ms |
| CPU up to four joints, 65,536 | 0.695 ms | 0.671 ms |
| CPU four with shapes, 65,536 | 0.848 ms | 0.811 ms |
| Compute rigid, 262,144 | 111.36 µs | 43.28 µs |
| Compute single joint per vertex, 262,144 | 111.54 µs | 43.29 µs |
| Compute up to four joints, 262,144 | 113.22 µs | 57.90 µs |
| Compute four with shapes, 262,144 | 109.52 µs | 82.93 µs |
| Compute four with shapes, 1,024 | 4.64 µs | 4.70 µs |
| Build database for 128 bones | 0.298 ms | 0.225 ms |
| Match 1,200 ticks for 128 bones | 1.045 ms | 0.637 ms |

The large four-joint CPU case was faster in three pairs. The 1,024-vertex morph compute case regressed in four. The short runner can measure different JIT tiers. To reproduce the extra warm-up, run the same update loop for at least 180 ms and 128 updates per case before the three warm-up batches in Time. GPU timestamps do not include the rest of the frame.

Twelve vertex and bounds hashes over eight poses per case and 48 PNG captures matched the preceding build. All 106,176 output words in 14 direct WebGPU shader checks agreed. The motion benchmark hashes 121 saved states for each rig. All matched. The test suite passed all 2,900 Release tests. Outpost matched its earlier trace. One earlier WebRoom timeout passed on rerun.

The desktop and Edge skinning, mesh memory, retained pose and hair fixtures passed. Pelagic default export failed with MSB4022 in the installed WebAssembly SDK 11.0.1. A diagnostic copy using --no-aot passed the same 1,440-tick and rewind checks with maximum native/web RMS channel error 1.18 out of 255. The repository test still uses the default export.

```sh
dotnet run -c Release benchmarks/skin-scaling.cs
dotnet run -c Release benchmarks/skin-scaling.cs -- check
dotnet run -c Release benchmarks/skin-scaling.cs -- gpu
dotnet run -c Release benchmarks/skin-scaling.cs -- gpu artifacts/skin-frames
dotnet run -c Release benchmarks/matching-scaling.cs
dotnet run -c Release tests/skinning-smoke.cs
dotnet run -c Release tests/mesh-memory-smoke.cs
dotnet run -c Release tests/pose-smoke.cs
dotnet run -c Release tests/hair-skin-smoke.cs
dotnet run -c Release tests/pelagic-smoke.cs
```
