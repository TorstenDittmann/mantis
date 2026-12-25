**Rendering · Live reflections are lit from their own camera**

A face of a [live reflection](../reflections.md) has light clusters and shadow cascades of its own. Since those faces share the programs of the main camera, asking which programs that needs wrote the main camera's block over the one of the face. So a reflection was lit with the lights and cascades of whatever the player looked at. Now the host asks first.

In `live-reflections-smoke` the pictures change by at most 7 of 255. A seek now draws the same frame as playing. Before, both differed by 1 of 255, and the test expects 0 from here on.

```sh
dotnet run tests/live-reflections-smoke.cs
```

Open: no picture with many local lights around a live reflection, where the difference is largest.
