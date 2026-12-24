# Detail that loads as the camera moves

**Checks:** [Guide](../detail-streaming.md), [choice and budgets](../../src/Mantis.Rendering/DetailStream.cs), [loading in the renderer](../../src/Mantis.Graphics/DetailStreaming.cs), [stored meshes and levels](../../src/Mantis.Rendering/StoredGeometry.cs), `DetailStreamTests` and `dotnet run tests/detail-streaming-smoke.cs` on native and browser WebGPU. Add `-- --native` for the desktop alone, or `-- --measure` for standbys, memory and frame times.
