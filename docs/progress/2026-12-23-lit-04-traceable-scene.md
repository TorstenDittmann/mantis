**LIT-04 · A scene that compute programs can trace**

First of four steps toward [bounced light that follows changes](https://github.com/TorstenDittmann/mantis/issues/254). Nothing draws with it yet.

- [`LightScene`](../../src/Mantis.Rendering/LightScene.cs) packs the opaque shadow casters near a box for storage buffers. Every mesh has a tree over its own triangles, and one more tree covers the placed objects. Moving, adding or removing an object builds only that last tree, without allocating.
- Triangles carry the average of their base color and emission, so tracing reads no textures. Cutout triangles that are mostly hole are left out.
- It takes at most 262,144 triangles and 4,096 objects near the box and says so in the error. Skins and meshes whose vertices change in place do not take part.
- The light baker and `LightScene` share [`BoxTree`](../../src/Mantis.Rendering/BoxTree.cs), which came out of the baker.

Verified on Linux x64: the Release suite passed 1,771 tests with one skipped. [`LightSceneTests`](../../tests/Mantis.Tests/LightSceneTests.cs) trace 4,000 rays through 50 objects, some mirrored, and hit the same surfaces as the baker. A forced bake of Undercroft gave the same bytes as the code before this change and as the files in the repository.

Next: the compute program that traces probes through this scene, and `Scene.LiveLight`.
