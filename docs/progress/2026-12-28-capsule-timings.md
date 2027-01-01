**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Character movement and edge smoothing**

[Capsule movement](../../src/Mantis.Core/CharacterCapsule.cs) compacts contacts in their original order. It samples surface velocities after the shoves and reuses them during projection. [Mover rays](../../src/Mantis.Core/RigidMover.cs) keep the first part on a tie without sorting the candidates. [Convex distance](../../src/Mantis.Core/RigidDistance.cs) stores the indices and weights needed for witness reconstruction and reserves the face scratch space only when reducing a tetrahedron. The inner search requests optimized JIT code on first use, which skips dynamic profiling there.

[Capsule snapshots](../../src/Mantis.Core/CapsuleState.cs) keep the 241-byte little-endian layout and the original digest. Restore now rejects trailing bytes, invalid ground flags and negative stuck counts before changing state. Saving still allocates the returned array. The [smoothing shader](../../src/Mantis.Graphics/Shaders/smooth.frag.wgsl) searches four samples at a time on each edge, retaining the first qualifying endpoint. This can cost extra texture reads on short edges.

Medians across five alternating Release process pairs on Windows, .NET 11, i7-13620H and RTX 5050 Laptop Vulkan. The baseline includes the preceding rigid body and occlusion changes. CPU times use default tiering. PostProcess timestamps include grading and use DOTNET_TieredCompilation=0.

| Work | Before | After |
| --- | ---: | ---: |
| Move on uneven terrain | 8.040 µs | 3.178 µs |
| Move on a floor with periodic jumps | 1.530 µs | 1.108 µs |
| Move among 1,024 pillars | 1.029 µs | 1.095 µs |
| Save character | 0.468 µs | 0.181 µs |
| Restore character | 0.362 µs | 0.058 µs |
| Tilted bars, 1919 × 1079 | 0.3166 ms | 0.2419 ms |
| Uniform field, 1919 × 1079 | 0.1210 ms | 0.1237 ms |
| Fine lines, 960 × 540 | 0.0813 ms | 0.0822 ms |

Pillars regressed in all five default runs. With tiering off they improved from 1.082 to 1.036 µs. The terrain gain with tiering off was 2.6%. Movement timings exclude world stepping. All six paths measured zero managed bytes per move on the calling thread, down from 32–67. All nine path and cast hashes and all 48 native PNGs matched. A PNG cannot validate values above white.

The Release build and 494 focused tests passed. Desktop and Edge smoothing lowered the bar error. The HDR test subsequently failed the standard canvas comparison against the desktop. The physics web smoke passed the initial 180 CPU contacts and failed on the default web export with MSB4022 in WebAssembly SDK 11.0.1.

```sh
dotnet run -c Release benchmarks/capsule-scaling.cs
dotnet run -c Release benchmarks/capsule-scaling.cs -- check
dotnet run -c Release benchmarks/smoothing-scaling.cs
dotnet run -c Release benchmarks/smoothing-scaling.cs -- artifacts/smoothing
dotnet run -c Release tests/hdr-output-smoke.cs
dotnet run -c Release tests/physics-web-smoke.cs
```
