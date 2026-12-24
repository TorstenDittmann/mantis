# Pipeline cache and first-use stalls

**Checks:** [Pipeline cache](../pipeline-cache.md), [desktop cache](../../src/Mantis.Gpu/Api.PipelineCache.cs), [browser cache](../../src/Mantis.Gpu/Browser/gpu.js), [planning](../../src/Mantis.Graphics/Prepare.cs), [program pool](../../src/Mantis.Graphics/PipelinePool.cs), `dotnet run tests/shader-stalls.cs` and `dotnet run tests/pipeline-cache-smoke.cs`. For `Game.Loading`, `dotnet run tests/loading-steps.cs -c Release`. A change to the recipe encoding raises `RecipeFormat` in Api.PipelineCache.cs and `CACHE_FORMAT` in gpu.js.
