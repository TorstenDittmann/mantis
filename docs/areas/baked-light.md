# Baked indirect light

**Read first:** [Guide](../baked-light.md), [tracer](../../src/Mantis.Rendering/LightTracer.cs), [baker](../../src/Mantis.Rendering/LightBaker.cs) and `lit.frag`.

**Checks:** Run `BakedLightTests`, `dotnet run tests/bake-agent-smoke.cs` and `dotnet run tests/baked-light-smoke.cs`. Raise `LightBaker.Algorithm` when traced values change.
