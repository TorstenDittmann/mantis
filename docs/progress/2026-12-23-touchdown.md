**Touchdown: a photorealistic tornado in five shots**

No roadmap issue covers this. It is a showcase that was asked for directly.

[Touchdown](../../samples/Touchdown) is a 30-second film in the engine. One wind field drives the funnel, the dust, the cables, the trees and up to 27,000 breakable pieces per shot. Houses, shops, a water tower, a grain elevator and box cars come apart under wind pressure and pile up as rubble. All sounds are made in code. No engine code changed.

What it showed about the engine:

- A single `capture` has no history, so it shows no screen-space reflections. Use `sequence` and take the last of a few frames.
- Surface parameters and globals cannot use the names `kind`, `wet`, `clouds`, `flash`, `camera` or `sun`, because the shader template already does.
- `KHR_texture_transform` is not supported in GLB files, and a material with textures needs `TEXCOORD_0`.
- Thin cables break into dashes under temporal anti-aliasing. The sample keeps them a pixel wide in the distance.

Checked with `mantis check --project samples/Touchdown` and `mantis run --project samples/Touchdown --verify --expect-complete`: 1,800 ticks, the replay completes and repeats.

Next: Torsten reviews the film. Then add it to the README, `visuals.yml`, the examples smoke test and the maintainers' map.
