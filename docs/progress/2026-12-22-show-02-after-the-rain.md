**SHOW-02 · After the Rain, a wet street at night with one recorded walk**

[Issue #312](https://github.com/TorstenDittmann/mantis/issues/312). [After the Rain](../../samples/AfterTheRain/README.md) follows a traveller down a wet cobbled street, past eight lanterns and three that swing on ropes, to a clock tower. The rain has put one lantern out, and the walk lights it again. The same input runs after the rain, in steady rain, in mist and on dry stone. No engine code changed.

The scene joins screen reflections with four computed probes (GFX-07), eight posts of which four at a time cast shadows from one spot view each (LIT-02), and the weather timeline with its finer rain, separate ripples and fog (SKY-02). The figure and the photographed surfaces are the CC0 files of The Courtyard.

`dotnet run tests/after-rain-smoke.cs` on Linux x64 with Lavapipe and SwiftShader in Chromium:

```text
Wet against dry stone: paving 15.6, walls 4.2 of 255. The darkest tenth is 19 in clear air and 45 in mist
The walk changes wet paving by 3.4 and dry paving by 1.0 of 255
Lanterns offscreen: the picture averages 64.0 40.9 23.0 with traced reflections and 65.4 42.3 24.2 without
The shadow handover changes the picture by 3.48, the ticks around it by up to 4.36 of 255
Desktop and browser differ by 0.39 to 0.71 of 255 on average over four frames
```

`mantis audit` reports no errors or warnings in 490,000 triangles.

Open before #312 can close: frame times on a hardware GPU with the [route file](../../tools/routes/after-the-rain.json), and Torsten Dittmann's approval of the look. Next: haze colors and per-light `Scatter` and `Specular` once they are in main. `Specular` can stop a lantern's glint and its traced reflection from adding up on the puddles.
