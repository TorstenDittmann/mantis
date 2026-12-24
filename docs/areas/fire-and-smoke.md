# Fire, smoke and explosions

**Guide:** [Fire, smoke and explosions](../fire-and-smoke.md).

**Read first:** [Library](../../src/Mantis.Rendering/EffectLibrary.cs), [lasting effects](../../src/Mantis.Rendering/VisualEffect.cs), the [smoke and fire](../../src/Mantis.Rendering/Particles/puff.glsl) and [haze](../../src/Mantis.Rendering/Particles/haze.glsl) programs and their [noise](../../src/Mantis.Rendering/Particles/BillowNoise.cs).

**Checks:** Run `VisualEffectTests`, then `dotnet run tests/vfx-smoke.cs`. For [smoke shadows](../../src/Mantis.Rendering/SmokeShadows.cs), run `SmokeShadowTests` and `dotnet run tests/air-shadows-smoke.cs`. The layout of the maps must stay the same there and in `lit.frag` and `fog.frag`. After editing the GLSL, run `dotnet run tools/particle-shaders.cs` and commit the new `.surface.gz` files.
