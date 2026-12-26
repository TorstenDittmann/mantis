**Rendering · Far trees behind a hill cost no light, and hedges can shed snow**

Findings 37 to 39 from No Man's Village.

**Hidden cards.** The programs of an [impostor](../impostors.md) write their own depth, so the GPU ran them for every card behind a hill and threw the result away. Now [impostor.vert](../../src/Mantis.Graphics/Shaders/impostor.vert) puts the card's depth in front of its leaves, and the pixels only write one further away. The host says so with `@early_depth_test(less_equal)` where wgpu has the feature. Browsers do not have it and keep the test that the color program makes itself. A trial of the same idea took the village's dam from 131.8 to 148.8 fps standing and from 127.4 to 135.4 moving, on an RTX 5050 laptop at 1080p. This version is not measured on a graphics card yet.

**Snow.** A bake keeps one normal per texel. Leaves whose normals lean up for softer light turned a whole hedge white. `ImpostorSample.Snow` now says how much of the snow a sample holds. Only a bake that uses it takes more memory, a ninth. Stored files stay valid.

**Documentation.** [Mesh memory](../mesh-memory.md#draw-a-new-mesh-without-a-stutter) tells what the first draw of a new mesh costs, [terrain](../terrain.md) how many plants share a draw, and [impostors](../impostors.md) when one row of views is enough.

`compile.sh` changes `lit.frag` for cards on the way, because every prepared surface holds a hash of that file.

```sh
dotnet run tests/impostor-smoke.cs
dotnet run tests/season-smoke.cs
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~Impostor
```

Of 193 pictures of the two tests, 192 are identical to before. In the other one, a pixel differs by 1 of 255. With four samples 112 of 113 are identical, and so is a view from inside a wood with cards at every distance.
