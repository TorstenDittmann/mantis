**Distant trees keep their haze, and culled batches share the motion pass**

No roadmap ID. No Man's Village, a game made with Mantis, saw the cards of `Impostor.Bake` turn black against a misty morning as soon as one solid batch culled its back faces.

- **Cause.** The program that draws cards into the camera depth found their numbers behind 20 vectors of other data. Scatter, hair and light layers had made that 23, so the cards were missing in the depth and the fog behind them counted as clear sky. It happened in every scene that draws the depth before the opaque pass and the motion vectors apart from it. The culled batch only switched to that path. [`cover.frag`](../../src/Mantis.Graphics/Shaders/cover.frag) has the right count now, and `ShaderFeatureTests` compares the count with [`impostor.vert`](../../src/Mantis.Graphics/Shaders/impostor.vert).
- **[Shared motion](../temporal-antialiasing.md#share-camera-depth).** Materials that cull faces have a motion program that skips the same faces, so they no longer make the host draw the world a second time. `GpuHost.SeparateMotion`, and `separateMotion` in the profile, name the batch that still does.

Verification, from the repository root after a Release build, on software Vulkan and in Chromium's software WebGPU:

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/impostor-smoke.cs
dotnet run tests/vertex-smoke.cs
dotnet run tests/hierarchy-smoke.cs
dotnet run tests/temporal-smoke.cs
```

All pass. The new fog view of the impostor test fails without the fix. No hardware GPU has drawn this.
