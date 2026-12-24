**HDR screens and simple edge smoothing**

Two player settings that No Man's Village asked for. There is no roadmap issue for them. The nearest is [GFX-03](https://github.com/TorstenDittmann/mantis/issues/244), the HDR target of the world. Guides: [HDR screens](../hdr.md#show-highlights-on-an-hdr-screen) and [edge smoothing](../edge-smoothing.md).

- `GpuHost.HdrOutput` lets highlights go above white on an HDR screen on macOS, Windows, in the browser and, where the driver offers it, on Linux. Midtones and the interface look as before. `HdrScreen` tells a settings page whether the window's screen shows HDR.
- `GpuHost.SmoothEdges` smooths the finished picture in one pass (FXAA) for players without TAA or MSAA.
- With both off, no program, target or pass is added.

```sh
dotnet run tests/hdr-output-smoke.cs
dotnet run tests/hdr-output-window.cs
```

The first compares eight lamps with the tone curve in double precision, on software Vulkan and in Chromium's canvas. Every lamp was within 0.004. Smoothing lowered the mean squared error of tilted bars from 91.8 to 22.9 on the desktop and from 91.9 to 23.4 in the browser.

On the built-in screen of an M3 Pro MacBook Pro the window check switched HDR on and off without errors. macOS first reported a headroom of 1.2 and raised it to 5.33 within two seconds of the switch, and the host followed it.

Not measured yet: the colors on that screen, and any HDR screen on Windows. The Windows code compiles here and still has to run.

Next: Run the window check when an HDR screen on Windows is at hand, and compare its colors there and on a Mac.
