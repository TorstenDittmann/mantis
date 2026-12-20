**SCALE-01 and SCALE-02 · Current-frame occlusion and hierarchical levels of detail**

[Hierarchical depth](../visibility.md#hierarchical-depth) in `bd8a306` splits the main camera prepass. Ordinary opaque draws and marked resident walls supply depth first. Two reductions take the maximum over all samples. The GPU compacts remaining detail against this frame's depth even if only a door has moved. The depth pyramid takes 1.92 MB at 1600 × 900.

[Hierarchical detail](../visibility.md#hierarchical-detail) in `424bb7c` composes individual mesh levels with nested proxies. Blocks carry a link to shared ancestor tests on the same page. A camera crossing changes the selected instances without repacking. [Edit and picking tests](../../tests/Mantis.Tests/LodHierarchyTests.cs) exercise changing bounds, pruning and invalidation. Existing [mesh reduction](../../src/Mantis.Rendering/MeshReducer.cs) can supply an individual mesh level. The new [cluster builder](../../src/Mantis.Rendering/LodProxy.cs) fits repeated volumes to a grid. Check openings and rotated silhouettes before using it.

## Reproduction

Run `dotnet run tests/hierarchy-smoke.cs` on a native GPU and Chrome. The [fixture](../../tests/hierarchy-fixture.cs) covers a closed door, gap, closure, demolition, rebuild, teleport, turns, a native resize and toggling Hi-Z. It then approaches and retreats across two switches in a terrace, with replacement and removal while far away. On Metal and Chrome SwiftShader at 1× and 4× MSAA all 19 frames agreed pixel for pixel between CPU selection and GPU selection with Hi-Z. With the door shut the camera kept one wall and rejected all 231 columns. All 231 remained shadow casters.

The terrace used eight houses at 6 units, two merged proxies at 8 and 13.99, then one at 14. Camera and shadow geometry each fell from 96 to 24 to 12 triangles. After demolition the return trip drew 24 then 84 triangles. The occupied-pixel mask matched full geometry throughout. At 4× MSAA on Chrome, merged boxes changed shading on up to 236 pixels per frame, with a maximum channel difference of 68/255. The original and proxy geometry had identical RGB on Metal and single-sample Chrome.

## Measurements

Local comparison outside the [candidate record](../roadmap/06-release.md#candidate-record). Same external district as the [resident baseline](2026-12-20-resident-scene.md), Apple M3 Pro on Metal, macOS 27.2.1, wgpu-native 29.0.1.1, standard quality, 1600 × 900, four 2048² cascades, effects on and TAA off. Each cell lists GPU frustum, then Hi-Z, then Hi-Z plus nested detail. The last mode also moves crown cells into resident pages. It uses 2 m bins for distant crown blocks and building clusters. Shadow submissions remain independent. No external project or assets are required by Mantis.

| View | Offscreen frame (ms) | Opaque triangles (M) | GPU opaque pass (ms) | GPU shadows (ms) |
| --- | ---: | ---: | ---: | ---: |
| Spawn | 51.77 / 40.30 / 29.43 | 8.33 / 4.66 / 2.90 | 29.55 / 20.64 / 12.20 | 6.78 / 6.54 / 7.39 |
| Walk | 51.42 / 41.53 / 31.56 | 7.87 / 4.45 / 2.91 | 25.29 / 17.20 / 10.41 | 6.94 / 6.91 / 6.73 |
| Aerial | 51.67 / 52.33 / 44.77 | 7.86 / 7.43 / 6.49 | 27.66 / 25.76 / 20.71 | 5.56 / 5.86 / 5.34 |

Two rounds, reversed order, 84 timed frames per view per round after 20 warm-up frames. Excluded capture. Frame times include GPU waits and compute. GPU pass times cover their render work only. Triangle counts came from a separate readback run. Hi-Z preserved every captured draw-ID pixel. With proxies, 4,900 aerial pixels (0.34%) changed by more than 8/255 in at least one RGB channel relative to Hi-Z. Spawn and walk had one and five such pixels. Geometry plus scratch at spawn grew from 348 MB to 350 MB to 459 MB. The elevated view made Hi-Z alone slightly slower on average. Both features are opt-in.

In a separate control the hierarchy kept the original distant geometry, then switched to the generated proxies. Aerial frame time went from 50.22 to 45.18 ms. The difference was smaller at spawn (31.01 to 29.83 ms) and on the walk (31.96 to 31.66 ms). Most street savings came from making additional placements eligible for GPU visibility.

Run `dotnet build -c Release`, `dotnet test -c Release --no-build` and the Outpost verification from AGENTS.md. All 1,030 tests passed and Outpost verified at tick 270. The resident, temporal, cascade and camera view regressions also passed. The frame graph check used an offscreen Metal launcher in place of Linux Xvfb and passed all 14 frames per quality on both hosts. The Outpost export smoke passed with the expected native driver adjusted to Metal. Browser software results cover correctness only. Linux Vulkan and Windows were not tested locally. Next measure level residency and eviction under a memory budget (SCALE-03).
