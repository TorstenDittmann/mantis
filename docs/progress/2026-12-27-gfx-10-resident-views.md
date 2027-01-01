**[GFX-10](https://github.com/TorstenDittmann/mantis/issues/1646) · Resident geometry in secondary cameras**

[Camera views](../visibility.md#secondary-cameras) can use the existing resident mark, prefix and scatter dispatches. Each view gets its own compact ranges and colour arguments. Changing the slot's projection, eye or detail scale invalidates its selection. A view can see a page outside the main frustum or behind a main-camera occluder. The direct path remains the default pending [hardware qualification](../releases.md#candidate-record).

The first [comparison](../../tests/resident-views-smoke.cs) found up to six extra instances across four views even though all the pixels matched. The shader's fixed plane tolerance kept boxes beyond the far plane. The [shader](../../src/Mantis.Graphics/Shaders/resident.comp.wgsl) now scales the tolerance like the CPU's `Geometry.ClipBox`.

**Reproduce**

```sh
dotnet run tests/resident-views-smoke.cs
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/resident-views.cs -- direct
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/resident-views.cs -- gpu
```

The [route](../../tests/Support/ResidentDistrict.cs) scrambles the building order to stress direct runs. One monitor overlaps the main camera, another looks back and two watch distant streets. The camera turns around over frames 30–38, cuts at 50 and loses the tower at 70. The [benchmark](../../benchmarks/resident-views.cs) keeps main GPU culling on, disables count capture and varies only secondary selection. Each case warms up for 20 draws after timestamp calibration, then measures 101 synchronous offscreen draws at 384 × 256 standard with 96 × 64 feeds.

Linux, .NET 11.0.101, wgpu-native 29.0.1.1 over Vulkan on Mesa llvmpipe (LLVM 19.1.7). These software timings include contention for the same CPU. Culling covers secondary page preparation and direct run selection. Submission includes culling and shared compute recording. GPU span sums stage timestamps and gaps. Times are medians in ms except the frame tails. Draws are median total / views, including post passes. Scratch is peak live resident bytes including shared inputs and excluding spare capacity.

**Before**

The original direct path at `bf8023c7d` with only CPU timing instrumentation and the route added.

| Buildings | Views | Cull | Submit | GPU | Draws | Scratch | Frame median / p95 / p99 |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 64 | 0 | 0 | 0.203 | 4.67 | 3 / 0 | 10,736 | 5.06 / 19.13 / 43.43 |
| 64 | 1 | 0.0023 | 0.242 | 6.36 | 10 / 6 | 10,736 | 6.84 / 10.01 / 11.63 |
| 64 | 4 | 0.0023 | 0.335 | 8.20 | 16 / 9 | 10,736 | 8.76 / 12.53 / 18.72 |
| 16,384 | 0 | 0 | 0.227 | 7.64 | 3 / 0 | 2,644,376 | 8.14 / 10.72 / 13.65 |
| 16,384 | 1 | 0.2873 | 0.641 | 12.23 | 379 / 375 | 2,644,376 | 13.17 / 17.72 / 23.27 |
| 16,384 | 4 | 1.1606 | 1.740 | 21.63 | 1,469 / 1,463 | 2,644,376 | 23.92 / 29.70 / 40.01 |

**After**

One pair on the updated renderer, direct first. The zero-view controls run the same code. Their spread shows why these runs cannot establish a hardware threshold.

| Buildings | Views | Selection | Cull | Submit | GPU | Draws | Scratch | Frame median / p95 / p99 |
| ---: | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 64 | 0 | Direct | 0 | 0.130 | 3.80 | 3 / 0 | 10,736 | 4.13 / 7.47 / 16.94 |
| 64 | 0 | GPU | 0 | 0.237 | 5.43 | 3 / 0 | 10,736 | 5.81 / 9.24 / 12.95 |
| 64 | 1 | Direct | 0.0020 | 0.208 | 5.90 | 10 / 6 | 10,736 | 6.28 / 8.21 / 8.62 |
| 64 | 1 | GPU | 0.0005 | 0.195 | 6.53 | 7 / 3 | 16,144 | 7.04 / 11.64 / 17.51 |
| 64 | 4 | Direct | 0.0022 | 0.251 | 7.30 | 16 / 9 | 10,736 | 7.88 / 9.46 / 10.79 |
| 64 | 4 | GPU | 0.0008 | 0.230 | 8.20 | 13 / 6 | 16,144 | 8.65 / 9.89 / 11.09 |
| 16,384 | 0 | Direct | 0 | 0.257 | 8.60 | 3 / 0 | 2,644,376 | 9.09 / 11.09 / 12.84 |
| 16,384 | 0 | GPU | 0 | 0.145 | 8.59 | 3 / 0 | 2,644,376 | 9.06 / 10.13 / 10.75 |
| 16,384 | 1 | Direct | 0.2937 | 0.696 | 11.63 | 379 / 375 | 2,644,376 | 12.70 / 16.10 / 18.51 |
| 16,384 | 1 | GPU | 0.0006 | 0.250 | 12.58 | 7 / 3 | 3,961,504 | 13.07 / 15.03 / 16.53 |
| 16,384 | 4 | Direct | 1.1796 | 1.797 | 21.77 | 1,469 / 1,463 | 2,644,376 | 24.16 / 32.20 / 36.58 |
| 16,384 | 4 | GPU | 0.0012 | 0.338 | 21.00 | 16 / 9 | 7,912,336 | 21.65 / 24.63 / 33.77 |

Render targets used 1,441,792 / 1,515,520 / 1,736,704 bytes for 0 / 1 / 4 views in both modes. The dense route added up to 5,267,960 live bytes for four lists. With only 64 buildings, the off-axis cameras often missed the whole district and peak extra storage was 5,408 bytes.

**Crossover**

Four-view median frame times in ms, repeated with the process order reversed.

| Buildings | Direct 1 | GPU 1 | Direct 2 | GPU 2 |
| ---: | ---: | ---: | ---: | ---: |
| 64 | 7.88 | 8.65 | 9.59 | 9.70 |
| 256 | 9.99 | 11.35 | 12.43 | 12.34 |
| 1,024 | 14.32 | 15.04 | 16.85 | 16.70 |
| 4,096 | 19.77 | 19.74 | 20.66 | 20.95 |
| 16,384 | 24.16 | 21.65 | 25.84 | 22.28 |

Direct won both 64-building trials. Results varied from 256 through 4,096. Only 16,384 buildings with four views improved both medians. Even there the second p99 went from 41.35 to 43.23 ms. One dense view gave mixed results (12.70 to 13.07 and 13.75 to 13.04 ms). Keep GPU views opt-in. Repeat on physical desktop and browser adapters before choosing a default. No hardware crossover has been established.

**Checks**

The new smoke test matched 17 direct and indirect images byte for byte on each of desktop Vulkan and published WebAssembly in Chromium with SwiftShader. The grid identifies markers by position and levels by colour. The test compares near and far eyes, two projection scales, reordered cameras, a partial and zero budget, and removal with the last images still on screen. Main-camera motion buffers matched on both hosts. Picking hit the wall and removing the monitor-only caster removed its shadow there. Native diagnostic triangle counts matched in all three passes. Timed runs and the browser never read visibility counts.

The existing resident, hierarchy, camera view and frame graph probes passed on both hosts. Outpost verified and completed at tick 270. The Release build, 76 focused tests and all 2,838 Release tests passed with Pillow enabled. The first run had 11 build-stamp failures because the sandbox provides an empty Git directory above temporary projects. Pointing `TMPDIR` at a fresh Git repository fixed the environment without changing the tests.
