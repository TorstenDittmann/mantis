**Lit windows glow evenly in fog, and puffs can be wider than high**

No roadmap ID. Two wishes of No Man's Village, a game made with Mantis.

- **[Area lights in fog](../local-lights.md#light-with-an-area).** Fog took a rectangle for a cone from its middle, so a lit window had a bright spark in front of the glass. It now uses the solid angle of the rectangle and the mean direction of its light, and gathers its samples where a ray passes the rectangle. The same holds for fog volumes, rain and snow. Other lamps keep their pixels. The shadow still starts at the middle.
- **[`Puff.Height`](../fire-and-smoke.md#place-the-puffs-yourself).** A puff in a `PuffField` can be a flat bank or a tall column. It keeps its size in the world, so it looks round from above, its lumps are not drawn out with it, and its shadow has its shape. The default of 0 draws a ball as before.

The programs of the particles and puffs are prepared again. The template of surfaces and screens did not change, so games need not prepare theirs.

Verification, from the repository root after a Release build, on software Vulkan and in Chromium's software WebGPU:

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/air-shadows-smoke.cs
dotnet run tests/vfx-smoke.cs
dotnet run tools/particle-shaders.cs -- --check
```

All pass. The first test compares a window from the side, a window from the front and a long tube with a sum over their rectangles: 0.1 to 0.4 levels apart on average, and at most 5.3 at the 99th percentile. Shadows of flat and tall puffs are compared with exact rays. No hardware GPU has drawn this.
