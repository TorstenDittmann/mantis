**Rendering · Smoke from the accumulation layer takes the fog in front of it**

Smoke that a resolve function draws was fogged up to the surface behind it, so a column near the camera faded with the hill on the horizon. [`ResolveEffect.AtDistance`](../accumulation.md#stand-in-fog) names the channels of the layer that hold the distance and the weight. The effect then draws into a target of its own, and the fog pass blends it over the world with the fog up to its distance. Prepared functions stay valid, and effects without the call draw as before.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~AccumulationTests
dotnet run tests/accumulation-smoke.cs
```

The smoke test compares splats in even fog with the closed form, at full and half resolution, on the desktop and in Chromium. The largest error is 2 of 255.

Not measured: the cost of the second march on hardware.

Limit: one distance per pixel, so two layers of smoke far apart share their weighted mean.
