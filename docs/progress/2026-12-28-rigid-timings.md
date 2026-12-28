**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Rigid bodies and ambient occlusion**

[Convex primitives](../../src/Mantis.Core/RigidShapes.cs) share face loops and edge tables across sizes. Rebuilding a hull still computes its own planes, volume, centroid and inertia. The point cloud builder reuses triangle normals and boundary storage. A moved hull keeps the same connectivity. A cut now builds the cap using only vertices on surviving faces. This prevents a tangent tip from replacing a boundary edge, while a diagonal cut can still follow an existing edge. The extra scratch space uses up to 1,024 bytes on the stack.

[Contact tests](../../src/Mantis.Core/RigidCollision.cs) project onto four planes together and keep the first separating plane and original tie order. The edge scratch area now fits the uncut 64-vertex limit. It can use 6,768 bytes of stack instead of 4,608. Larger cuts retain the heap fallback. The [tree](../../src/Mantis.Core/BoxTree.cs) skips redundant axes for single-axis sweeps. Two traversals request optimized JIT code on first use, adding compilation work and skipping dynamic profiling there. A nearest ray no longer sorts candidates. The lowest part slot breaks ties. The endpoint remains open for a nearest ray and closed for all hits.

Insertion now rejects empty shapes and unknown motion values. Layer lookups validate both indices. Very large finite rotations are rescaled before normalization if the squared length overflows.

[Ambient occlusion](../../src/Mantis.Graphics/Shaders/ssao.frag) groups adjacent taps and keeps the requested count and accumulation order. A depth of one now saturates at the highest 24-bit value. Rounding an already exact high integer up used to overflow into the next byte. The blur reads grouped samples and rounds the stored normalized bytes to integers.

Five alternating Release process pairs on .NET 11, Windows, i7-13620H and RTX 5050 Laptop Vulkan. Before includes the preceding skinning work. CPU times use default tiering. GPU timestamps cover the Occlusion stage with DOTNET_TieredCompilation=0.

| Work | Before | After |
| --- | ---: | ---: |
| Build ellipsoid, 62 vertices | 20.90 µs | 4.26 µs |
| Build hull, 2,048 input points | 181.63 µs | 74.59 µs |
| Nearest diagonal ray, 4,096 bodies | 25.69 µs | 11.35 µs |
| Pile tick, 96 bodies and floor | 1.237 ms | 0.904 ms |
| Full trace, 960 × 540, 12 samples | 0.184 ms | 0.167 ms |
| Full trace, 1919 × 1079, 16 samples | 1.093 ms | 1.028 ms |
| Half trace, 1919 × 1079, 16 samples | 0.433 ms | 0.426 ms |

Pile allocations fell from 85,968 to zero measured bytes per step on the calling thread. The short vertical ray was faster in only two pairs with default tiering. The GPU runs preceded the final hull clipping fix and used the same renderer and shaders. Four of 16 host Draw medians rose despite lower GPU stage times. At 960 × 540 with a single half-resolution tap, Draw rose from 0.3364 to 0.3497 ms. These synthetic timings cannot predict total frame time.

All 12 check hashes matched. A separate randomized comparison across 16 worlds matched for both builds with hardware intrinsics enabled and disabled. The Release suite passed 2,906 tests. Outpost matched its earlier trace through tick 270. The desktop and browser reflection fixture passed. Across 48 captures, 249 of 62,136,024 pixels changed, with a largest channel difference of 3/255. Repeated captures on the new build matched. A direct WebGPU comparison over 32 cases matched for occlusion and blur with 3,136 near-plane depth codes corrected.

The default rigid stress web export failed with MSB4022 in WebAssembly SDK 11.0.1 because MonoTargetsTasksAssemblyPath was empty. A separate diagnostic run with --no-aot in Edge matched all 13,021 states including the initial state, all query answers and all 12 saves byte for byte. The repository test retains its default export.

```sh
dotnet run -c Release benchmarks/rigid-scaling.cs
dotnet run -c Release benchmarks/rigid-scaling.cs -- check
dotnet run -c Release benchmarks/occlusion-scaling.cs
dotnet run -c Release benchmarks/occlusion-scaling.cs -- artifacts/ao
dotnet run -c Release tests/reflections-smoke.cs
dotnet run -c Release tests/rigid-stress-web-smoke.cs
```
