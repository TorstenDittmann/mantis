**Rigs without a mesh, coarser terrain tiles, detail for painted ground and buttons with their own text**

No roadmap ID. The rest of today's wishes of No Man's Village, a game made with Mantis.

- **[Figures without a mesh](../animation.md#figures-without-a-mesh).** `new SkinnedModel(bones, clips)` is a rig for a figure that the game draws as rigid pieces. Clips, `BodyIk`, `FootPlanter` and `Ragdoll` move it like any other.
- **[Coarse tiles](../terrain.md#generate-and-stream).** The new `coarseness` of a `Terrain` sets the cells per quad for each tile. A coarse tile reads fewer heights and is flat between them. It meets finer neighbors without a gap, and edits in it keep the full detail. Queries, navigation and physics did not change, because every tile still holds all its samples. For the same reason a coarse tile saves no memory and is still one draw.
- **[Painted ground](../terrain.md#draw).** `TerrainGeometry.ColorDetail` lets a tile keep a finer grid where its vertex colors have edges. It is off by default, because it draws more triangles.
- **[Buttons](../ui.md).** `Button.Style` sets the text style. `WidgetLook` has `HoverText`, `FocusText` and `PressedText`.

Two more wishes were in the engine already: `Terrain.Set` takes many samples at once, and the rain map lowers coarse terrain by its error, so steep ground does not shelter itself.

Verification, from the repository root after a Release build:

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/terrain-smoke.cs
dotnet run tests/fonts-smoke.cs
dotnet run tests/tumble-smoke.cs
```

All pass, on software Vulkan and in Chromium's software WebGPU. No hardware GPU has drawn this.
