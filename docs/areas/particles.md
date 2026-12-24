# Particle emitters

**Guide:** [Particle emitters](../particles.md).

**Read first:** [Effects](../../src/Mantis.Rendering/ParticleEffect.cs), [emitters](../../src/Mantis.Rendering/ParticleEmitter.cs), [sets](../../src/Mantis.Rendering/ParticleSet.cs), [GPU program](../../src/Mantis.Rendering/Particles/motion.glsl) and the batch bounds test in [GpuHost.cs](../../src/Mantis.Graphics/GpuHost.cs).

**Checks:** Run `ParticleTests`, then `dotnet run tests/particles-smoke.cs` with glslang and naga installed. After editing the GLSL, run `dotnet run tools/particle-shaders.cs` and commit the new `particles.surface.gz`. A change to `lit.vert`, `lit.frag` or `accum.vert` also needs it.
