# Live indirect light

**Read first:** [Guide](../live-light.md), [scene packing](../../src/Mantis.Rendering/LightScene.cs), [schedule](../../src/Mantis.Rendering/LiveLight.cs), [host pass](../../src/Mantis.Graphics/LiveLightPass.cs) and [compute program](../../src/Mantis.Graphics/Shaders/livelight.comp.wgsl), which follows the rules of the baker's tracer.

**Checks:** Run `LightSceneTests`, `LiveLightTests`, `dotnet run tests/live-light-smoke.cs`, `dotnet run tests/live-light-change-smoke.cs` and `dotnet run tests/undercroft-light-smoke.cs`, which compares [Undercroft](../../samples/Undercroft) with a bake through its breach.
