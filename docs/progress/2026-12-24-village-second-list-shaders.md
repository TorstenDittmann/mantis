**A specular factor, instance data in vertex functions, and a depth range for first-person hands**

No roadmap ID. This is the second half of No Man's Village's [second list](2026-12-24-village-second-list-ground.md), the part that changes the lit shaders. It builds on the [reversed depth](../render-graph.md).

- **[`Surface.specular`](../surface-shaders.md#dull-the-highlight)** scales the highlight of surfaces that are not metal, for leaves and moss that got a pale rim against the sun. It is 1 unless a function sets it.
- **[`Batch.Data` in vertex functions](../surface-shaders.md#move-vertices)** arrives as `i.data` in every pass, with motion vectors for data that changes. The host packs it into the unused row of each transform, so only batches whose function reads it pay, with a second copy of their instances. Levels of a resident page switch at once in such a batch and do not dissolve.
- **[`Batch.FirstPerson`](../render-graph.md#keep-hands-in-front-of-the-world)** keeps hands and weapons in front of the world. The passes that sample depth still find them at their real distance. It works in the main camera with a perspective projection.

The engine's own surfaces and those of the samples have to be prepared again, because the shader templates changed.

Verification, from the repository root after a Release build, on software Vulkan and in Chromium's software WebGPU:

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/first-person-smoke.cs
dotnet run tests/vertex-smoke.cs
dotnet run tests/surface-smoke.cs
dotnet run tests/temporal-smoke.cs
```

All pass. Hands behind a wall match hands in the open to the pixel. With every depth pass on, only 30 to 56 pixels on their outline differ. No hardware GPU has drawn this, and the cost of the second copy of the instances was not measured.
