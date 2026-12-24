**Engine audit, finer depth for far scenery, December 24, 2026.**

- The camera's depth now runs from 1 at the near plane to 0 at the far one. With 32-bit floats that keeps depth fine at every distance: two surfaces 500 metres away stay apart when five millimetres lie between them, even with the near plane at half a centimetre. Before, they needed more than a metre there.
- A held weapon or hand therefore needs no layer of its own. Bring the near plane as close as the hand and draw both in one scene. [Camera rigs](../cameras.md#pick-the-near-and-far-planes) explains it.
- Nothing changes for code that builds a projection. `Scene.ViewProjection` and `CameraPose` keep 0 at the near plane, and [`ReversedDepth`](../../src/Mantis.Rendering/ReversedDepth.cs) flips the matrix where a host hands it to the GPU. Shadow maps of the sun and of lamps keep their direction.
- **Run `mantis prepare` once.** Project surfaces and resolve functions compiled by an earlier version compare depth the wrong way round, so the engine refuses them and says so. Their formats are now `mantis.surface/3` and `mantis.resolve/2`. Screen functions keep working.
- With multisampling, contact shadows no longer speckle hills that are seen at a low angle. The camera depth kept the nearest of four samples wherever two triangles met, which can lie metres in front of the pixel's center. It now takes the mean unless the pixel really straddles an edge.
- A waterfall uploads its sheet only when the water changes course. The clock of the falling streaks moved into its instances.
- [Splats](../splats.md) sort, hide and blend against the same reversed depth.
- Scenes without `Scene.SmokeShadows` get shaders without its code, which software renderers would otherwise pay for in every pixel. The setting decides, not the number of puffs, so the first puff compiles nothing.
- Two builds that run at the same time no longer fail because one copies the wgpu library while the other reads it.

```sh
dotnet test tests/Mantis.Tests --filter "ReversedDepthTests|WaterGeometryTests"
dotnet run tests/geometry-smoke.cs
dotnet run tests/reflections-smoke.cs
dotnet run tests/resident-smoke.cs
dotnet run tests/splats-smoke.cs
dotnet run tests/air-shadows-smoke.cs
dotnet run tools/particle-shaders.cs -- --check
```

`geometry-smoke.cs` draws the two far surfaces on the desktop and in the browser. It fails with the earlier depth.

The guards for surfaces that lack a newer feature, `legacy.vert` and `legacymapped.vert` can no longer be reached by a prepared file. They can go in a later change.
