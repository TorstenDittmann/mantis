**LIT-03 · Baked indirect light for static surfaces and moving objects**

[Issue #253](https://github.com/TorstenDittmann/mantis/issues/253). A game describes its static geometry and lights in `Game.LightBakes`. `mantis bake` traces the bounces on the CPU into lightmaps and a grid of probes. It needs no GPU. PBR surfaces read them on the desktop and in the browser through `Scene.BakedLight`. The [guide](../baked-light.md) covers settings, leaks and cost.

The [walk](../../tests/baked-light-smoke.cs) covers the requested outcome. A plain gray figure goes from a sunny yard into a white room with one red wall.

- **Bounce color.** Beside the wall its shaded head drew (154, 162, 174) with sky light only and (73, 26, 22) with the bake. Painting the wall blue gave (25, 28, 65).
- **Leaks and seams.** The corner under a sunlit roof stays within 15% of the wall below it. A floor split into two boxes differs by less than 8% across the seam.
- **Rebakes.** The repaint traced 414 of 444 blocks, because most of this small scene sees the wall. [`BakedLightTests`](../../tests/Mantis.Tests/BakedLightTests.cs) and the [command test](../../tests/bake-agent-smoke.cs) require an edited bake to match a bake from nothing byte for byte, and an undone edit to restore the first file.

Verified on Linux x64 with `dotnet test -c Release` (1,231 passed, one skipped), `dotnet run tests/bake-agent-smoke.cs` and `dotnet run tests/baked-light-smoke.cs`, on Lavapipe and Chromium with SwiftShader. At most 196 of 144,000 pixels differed by more than 4/255 between the two. The test scene has 9,064 lightmap texels and 336 probes at 1,024 paths each. It baked in 7 seconds on four cores and takes 424 KB of GPU memory.

`lit.frag` and `lit.vert` changed, so BridgeWakes, First Light, Picket, Verdigris and the built-in particle and impact programs were prepared again. Projects with their own prepared surfaces need one `mantis prepare` before they use `Scene.BakedLight`.

Not measured: physical GPUs, frame cost, large levels, and equal bytes between processor types. Boxes that only touch can show single dark pixels along the join, where the hidden side of a box appears through the crack. The same pixels are wrong without baked light, but less visible. No sample game uses the feature yet. The Courtyard ([#311](https://github.com/TorstenDittmann/mantis/issues/311)) is the next step.
