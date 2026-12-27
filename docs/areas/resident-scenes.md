# Resident scenes, GPU culling and hierarchical detail

**Checks:** [Visibility](../visibility.md#resident-scenes), [instance selection](../../src/Mantis.Graphics/Shaders/resident.comp.wgsl), [depth reduction](../../src/Mantis.Graphics/Shaders/hierarchy.comp.wgsl), `ResidentSceneTests`, `HierarchicalDepthTests` and `LodHierarchyTests`. Run `dotnet run tests/resident-smoke.cs`, `dotnet run tests/resident-views-smoke.cs` and `dotnet run tests/hierarchy-smoke.cs` on native and browser WebGPU.
