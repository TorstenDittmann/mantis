**Rendering · Gusts can draw small ripples on the sea**

Calm water near the eye was as smooth as glass between its long waves. [`WaterLook.Ripple`](../water.md) adds three layers of small ripples in patches that wander with the wind. They fade before they are smaller than a pixel. The default of 0 draws the sea as before.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~Water
dotnet run tests/water-smoke.cs
```

Not measured: the cost of the three more texture reads on hardware.
