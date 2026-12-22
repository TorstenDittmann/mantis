**VFX-02: reusable fire, smoke, explosions, sparks, embers, dust and motes**

`EffectLibrary` builds ready effects for a size, described in [Fire, smoke and explosions](../fire-and-smoke.md).

- Two particle looks. `Puff` is a ball of noisy gas with thickness, sun and local light scattering, heat and erosion. `Haze` bends the opaque world. Both move with the existing GPU program, and puffs sort from far to near.
- `VisualEffect` and `VisualEmitter` run lasting effects with a flickering light. `ImpactEffect.Light` and `ImpactEffects.Lights()` light PBR scenes from blasts. `Brighten` matches an effect to the exposure.
- `TransparentOrder` now sorts particle batches by `Batch.Bounds`. It used to read their launch data as placements.
- The example in the day-night guide had an exposure of zero and drew black. It is fixed.
- [Tinderbox](../../samples/Tinderbox) blows up a breakable store with them.

Check it with `VisualEffectTests`, `dotnet run tests/vfx-smoke.cs` and the Tinderbox block of `dotnet run tests/examples-smoke.cs`. The render check passes with lavapipe on the desktop and SwiftShader in Chromium. No hardware GPU was timed.

Next: smoke that casts shadows, fog that knows the depth of smoke, and wind shared with foliage are separate work.
