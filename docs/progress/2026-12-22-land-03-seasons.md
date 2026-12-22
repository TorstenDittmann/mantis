**LAND-03 · Seasons for plants**

- [Issue #283](https://github.com/TorstenDittmann/mantis/issues/283). The wind came in [an earlier step](2026-12-22-land-03-wind.md). This adds the seasonal variation.
- **[Season](../../src/Mantis.Core/Season.cs)** is one value for the whole scene, made from years, a calendar day or a `DaySky`. Each plant keeps its own date within a spread. Gameplay reads the same state in C#.
- **`seasonLeaf`** colors and drops leaves in a vertex function, so colors, shadows, occlusion and motion vectors follow. [season.glsl](../../src/Mantis.Graphics/Shaders/season.glsl) uses three free numbers of the wind's block. Surfaces prepared before stay valid, and only functions that call it depend on it.
- **`LeafOrder`** gives each leaf of a mesh its place in the order of falling.
- **Impostors** with `ImpostorOptions.Season` turn, thin out and stand bare. Their images hold a second set of views without leaves. A bake also counts how many leaves lie behind each other, because a card that dropped its pixels one for one looked bare weeks too early.
- **Kept sun shadows** follow the season: `ShadowVertexMotion.Fixed` now allows a function that reads it, and `FoliageLayer.ShadowMotion` passes that on.

Verified on Linux x64 with llvmpipe and Chromium's software WebGPU. `dotnet run tests/season-smoke.cs` draws five dates. The GPU and C# agree in all but 0.01% of the pixels. Impostors cover 99 to 107% of what their meshes cover, and their mean color differs by at most 6.4 of 255. A wood whose trees dissolve into impostors changes by at most 0.5 of 255 on average. `dotnet test -c Release` passes.

Not done: physical hardware, and a sample scene that uses the seasons. Next: let one of the terrain samples run through a year.
