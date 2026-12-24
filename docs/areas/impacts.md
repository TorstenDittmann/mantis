# Impact effects

**Guide:** [Impact effects](../impacts.md).

**Read first:** [Recipes](../../src/Mantis.Rendering/ImpactEffect.cs), [the event set](../../src/Mantis.Rendering/ImpactEffects.cs), the [ribbon](../../src/Mantis.Rendering/Impacts/ribbon.glsl) and [distortion](../../src/Mantis.Rendering/Impacts/distortion.glsl) programs and the Crossing's [shell](../../samples/Crossing/Impact.cs).

**Checks:** Run `ImpactTests`, then `dotnet run tests/impacts-smoke.cs`. After editing the GLSL, run `dotnet run tools/particle-shaders.cs` and commit the new `.surface.gz` files.
