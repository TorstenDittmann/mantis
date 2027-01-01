**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Reflections, skies and motion tiles**

[ReflectionBuffer](../../src/Mantis.Rendering/Reflections.cs) now publishes cache keys only after successfully building an atlas. Retrying an oversized request used to return the previous valid image. Both the shared atlas and the extension for live probes have regression tests.

[Live reflections](../../src/Mantis.Graphics/LiveReflectionPass.cs) skip probe matching when the list is unchanged and skip scenery scanning for floor-only scenes. Probe dimensions are immutable. Pending updates follow each probe when the list changes, and equal-sized blocks can exchange places. Adding or removing fixed transparent objects schedules an overlay update within the face budget. Material changes can still wait for the regular scenery refresh.

The [floor filter](../../src/Mantis.Graphics/Shaders/livereflection.comp.wgsl) shares six columns between five bilinear taps. Alternating clamped indices keep the two edge samples even for the padding. This reduces reads from 100 to 60 per output. The [motion tile shader](../../src/Mantis.Graphics/Shaders/taa.frag) issues four pairs of motion reads at once with a scalar tail. Regenerate its WGSL with the repository toolchain. The floor shader is handwritten.

[AirModel](../../src/Mantis.Rendering/Skies/AirModel.cs) shares the ray path across light angles. [DaySky](../../src/Mantis.Rendering/Skies/DaySky.cs) reuses the daytime beam, interpolates brightness without building a list, and keeps private scratch storage while published frames keep independent images. The [environment filter](../../src/Mantis.Rendering/EnvironmentMap.cs) builds the BRDF row directly and sizes the tap arrays up front.

Five alternating pairs on Windows, .NET 11 Release, i7-13620H and RTX 5050 Laptop Vulkan. The baseline includes the earlier static and post-processing changes. CPU rows use default tiering. GPU rows use stage timestamps with tiering off.

| Work | Before | After |
| --- | ---: | ---: |
| Initialize 32-pixel sky | 101.74 ms | 42.10 ms |
| New sky and noon frame, size 32 with filter cached | 20.94 ms | 15.81 ms |
| Vary clouds at noon, size 8 | 44.03 µs | 49.36 µs |
| Vary clouds at noon, size 32 | 352.06 µs | 296.50 µs |
| Floor compute, size 512 | 58.26 µs | 49.68 µs |
| Floor compute, size 1024 | 172.38 µs | 140.20 µs |
| TAA post-processing, stationary at 960 × 540 | 0.377 ms | 0.284 ms |
| TAA post-processing, moving object at 1919 × 1079 | 0.972 ms | 0.816 ms |

The 8-pixel noon update took longer in all five pairs despite allocating 38,752 bytes per call, down from 89,400. Repeated unchanged noon calls at size 16 took less time but allocated 296 bytes instead of 176 with default tiering. Each sky retains up to about 2.2 MB of scratch at size 64. Camera pans skip the changed motion search and saw little GPU change. Host draw times overlap GPU work.

Checks include 55 matching CPU sky samples, 54 identical native captures and 2,888 passing tests. The new live reflection fixture checks the appearance and disappearance of a transparent post and the order of equal-sized probes. The regression was visible on the desktop review preset, which rendered zero blue pixels just after addition and left 144 after removal. It now renders 144 and zero.

```sh
dotnet run -c Release benchmarks/sky-scaling.cs
dotnet run -c Release benchmarks/sky-scaling.cs -- check
dotnet run -c Release benchmarks/reflection-scaling.cs
dotnet run -c Release benchmarks/reflection-scaling.cs -- artifacts/reflection-frames
dotnet run -c Release tests/live-reflections-smoke.cs
dotnet run -c Release tests/reflections-smoke.cs
dotnet run -c Release tests/daynight-smoke.cs
dotnet run -c Release tests/temporal-smoke.cs
dotnet run -c Release tests/clouds-smoke.cs
```
