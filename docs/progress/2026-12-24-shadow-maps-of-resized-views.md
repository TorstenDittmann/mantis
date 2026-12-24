**Rendering · A view that changes its shape fits its shadow maps again**

Since [cascades hold while a view zooms](2026-12-24-held-shadow-maps.md), a split-screen player who got the whole window kept the maps of the small pane. The picture then differed from the same view drawn alone, by up to 22 of 255, and `panes-smoke` failed. A scene now fits every map again when the aspect ratio of its camera changes by more than 0.1%. Turning, moving and zooming leave the ratio as it is and still keep the maps.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~SunShadowTests
dotnet run tests/panes-smoke.cs
dotnet run tests/cascades-smoke.cs
```
