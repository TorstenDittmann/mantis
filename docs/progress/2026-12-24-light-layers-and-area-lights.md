**Lights for chosen layers, shadows without the wearer, beams that carry, and area lights**

No roadmap ID. These are the last of the wishes from No Man's Village, after [the first four](2026-12-24-village-wishes.md). [The guide](../local-lights.md) describes them.

- **`Batch.Layers` and `LocalLight.Layers`.** Sixteen layers. A light reaches the batches that share one with it. `SkinPose.AddTo` takes the layers too. A light without layer 1 stays out of fog, baked and live light.
- **`LocalLight.ShadowLayers`** picks who casts into the shadow. The kept shadow maps notice when it or a batch's layer changes.
- **`LocalLight.Falloff`** is the power of the distance, 2 by default.
- **`LocalLight.Area`** is a rectangle that shines to one side. The diffuse light is the exact integral over the rectangle, with the sphere of the same size for the part below the horizon. The highlight stretches the rectangle by the width of the GGX lobe and integrates the same way, so it needs no table.

Lights that use none of this take the same texels and draw the same way as before. Where one light does, three more texels per light follow the shadow matrices.

The surface template changed, so the samples and the engine's own programs are prepared again. A game's surfaces prepared by an older SDK keep working until a light uses one of these, and then the frame names the surface to prepare.

On a matte floor the light of a rectangle is on average 5% from the sum over 2,400 small lamps, and 7% for a window that ends at the floor. The highlight on satin is within 5%. Above a roughness of 0.65 the highlight of large, near lights is an estimate and can be off by a third.

Verification, from the repository root after a Release build, on software Vulkan and in Chromium's software WebGPU:

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/area-lights-smoke.cs
dotnet run tests/local-lights-smoke.cs
dotnet run tests/many-lights-smoke.cs
dotnet run tests/shadow-pool-smoke.cs
dotnet run tests/baked-light-smoke.cs
dotnet run tests/live-light-smoke.cs
```

The night market of Gaslight, with hundreds of plain lamps in view, took 57 and 60 ms per frame before and 59 and 62 ms after, in two alternating runs of 60 frames at 640 × 360 on software Vulkan. No hardware GPU has drawn this, and the cost of area lights on hardware is not measured.

Next: soft shadows for area lights, if a game asks.
