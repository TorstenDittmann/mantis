**GFX-09 · [Floor mirrors](../reflections.md#mirrors-for-flat-floors), December 24, 2026.**

- `LiveReflection.Floor` draws the world above a flat floor upside down for the main camera. The reflection is as sharp as the world and current in every frame.
- Live reflections no longer vary their rays from frame to frame under TAA. That was meant to smooth edges and showed as shimmer.
- [Kerbside](../../samples/Kerbside) uses two mirrors in place of one probe. In the still part of its reflection, 1.7% of the pixels jumped from frame to frame before, and 0.04% do now.

```sh
dotnet run tests/live-reflections-smoke.cs
```

Frame times on real graphics hardware are not measured yet.
