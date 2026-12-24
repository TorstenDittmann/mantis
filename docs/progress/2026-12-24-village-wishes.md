**Smoke that fades out, placed puffs, hedges that grow together, camera pictures in the HUD and textures for screen effects**

No roadmap ID. No Man's Village, a game made with Mantis, asked for six things in the engine, and Torsten asked for all of them. These are the first four. Lights for chosen layers and area lights follow in a change of their own.

- **Outline of smoke.** The noise in a puff could add gas at the outline of the ball, where the ball has no thickness, and end it in a hard arc. The gas now thins out over the outer fifth of the radius. Every game with fire, smoke or dust looks a little softer.
- **[`PuffField`](../fire-and-smoke.md#place-the-puffs-yourself)** draws puffs that the game places, with a position, size, color, cover, seed, heat and wear each. It sorts them and draws one batch. A field with the numbers of an emitter draws the same pixels as the emitter.
- **[Impostors](../impostors.md)** write the depth of the leaf they show. In a hedge of nine trees the crowns mix as those of the meshes do. The share of each tree in blocks of 24 pixels differs by 4% from the meshes, and by 13% with the flat cards from before.
- **[`Hud.Image`](../camera-views.md#show-a-camera-in-the-hud)** and `ImageView` show a `RenderTexture`.
- **[Screen functions](../screen-shaders.md#declare-textures)** declare up to four textures. Prepared screens from before stay as they are.

The programs of the particles and puffs are prepared again. The template of surfaces and screens did not change, so games need not prepare theirs.

Verification, from the repository root after a Release build, on software Vulkan and in Chromium's software WebGPU:

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/vfx-smoke.cs
dotnet run tests/impostor-smoke.cs
dotnet run tests/views-smoke.cs
dotnet run tests/screen-smoke.cs
dotnet run tests/particles-smoke.cs
```

All pass. No hardware GPU has drawn this.

Next: a layer mask and a caster mask for local lights, an exponent for their falloff, and area lights.
