**macOS windows render one pixel per point**

On Retina displays the desktop host rendered the window's size in points times `backingScaleFactor`. A 1280 × 720 window drew 2560 × 1440 pixels, and a full-screen window on a 14-inch MacBook Pro drew about 3024 × 1964. That was two to four times the work of the same window on Windows or Linux at 100 % scaling, for detail the scene's shading rarely needs.

- [CocoaWindow](../../src/Mantis.Platform/MacOS/CocoaWindow.cs) reports the content size in points as `PixelSize`, and its CAMetalLayer keeps `contentsScale` at 1. Core Animation magnifies the drawable to the display, so the window keeps its size on screen. `DisplayScale` still reports the backing scale.
- The [platform README](../../src/Mantis.Platform/README.md) describes it.

Verified on macOS arm64 (Metal, 2× display): `mantis play --project samples/Foundry` opened a 1280 × 720 point content area and reported `width: 1280, height: 720` in its summary, which was 2560 × 1440 before. `dotnet test -c Release` passes.

Open: no setting brings native Retina resolution back. Captures, benchmarks and offscreen hosts were never affected.
