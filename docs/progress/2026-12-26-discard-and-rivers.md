**Rendering · What a surface discards leaves the camera depth, and rivers take few draws**

Two findings from No Man's Village.

**Discard.** A [surface function](../surface-shaders.md) could `discard` a pixel, but the camera depth came from a shared program that did not know about it. The world behind failed the depth test there, and the clear color showed. Now [CutSurfaces.cs](../../src/Mantis.Graphics/CutSurfaces.cs) draws the depth and the motion vectors of such surfaces with a copy of their own program that stops after the function. Prepared surfaces work as they are. Shadows still follow the mesh and its mask.

**Rivers.** `WaterGeometry` laid a row every 0.8 units and a column every 0.6, in a draw for every 32 units. [WaterGeometry.Rivers.cs](../../src/Mantis.Rendering/Waters/WaterGeometry.Rivers.cs) now joins them into stretches of about 320 units and leaves out what lies between its neighbors. A winding river of 3 km takes 10 draws and 18,000 triangles instead of 95 draws and 236,000 triangles. Active ripples bring back the fine grid where they are.

```sh
dotnet run tests/cut-smoke.cs
dotnet run tests/water-smoke.cs
dotnet run tests/flood-smoke.cs
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~WaterGeometry
```

The cut test compares a sheet whose function cuts a slot with a mesh that lacks it, on the desktop and in the browser. It fails without the change. Of the 28 pictures of the water test, 26 are identical to before. In the other two, of the river that widens, single glints of the sun move, and the mean difference is 0.1 of 255. The 28 pictures of the flood test are identical.

Next: measure both on the village's maps.
