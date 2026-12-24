**ART-08, REL-06, LIT-04, SCALE-03, LAND-03 · Checks on real graphics hardware**

The open checks of [reference pictures](https://github.com/TorstenDittmann/mantis/issues/223), [supported systems](https://github.com/TorstenDittmann/mantis/issues/237), [live bounce light](https://github.com/TorstenDittmann/mantis/issues/254), [detail streaming](https://github.com/TorstenDittmann/mantis/issues/262) and [wind and seasons](https://github.com/TorstenDittmann/mantis/issues/283) that needed a graphics card.

- The live light, streaming and scan tests take `--measure` with a frame size, so they can run at a real resolution.
- The streaming and scan tests wait for loads that are on their way. On fast graphics cards the camera walked past details before they had loaded, and the tests failed.
- `.gitattributes` keeps the line endings of `samples/*/Art`. Git for Windows converted them, and prepared assets then counted as stale.
- [Supported systems](../supported-systems.md) lists operating systems, browsers, controllers and tried hardware.

Results are in the [hardware record](../hardware/windows-webgpu-2026-12-24.md), measured on an RTX 5050 laptop. Reproduce them with:

```sh
dotnet run tests/live-light-smoke.cs -- --measure 1920 1080 300
dotnet run tests/detail-streaming-smoke.cs -- --measure 1920 1080
dotnet run tests/scan-smoke.cs -- --measure 1620 1080
```

Live light traces in at most 0.55 ms a frame. Reading its probes costs 2 to 12 ms, the same as reading a bake.

Remaining:

- No speed was measured on the Mac.
- `wind` has not passed on hardware. naga is missing on the Windows laptop, and on the Mac a package cache got in the way.
- Nobody has approved the pictures or set tolerances, so there are no reviewed references.
- No physical controller, Safari, Firefox, AMD card or Linux graphics card was tried, and no budgets for memory, startup and download size exist.

Next: review the pictures for ART-08 and agree on budgets for REL-06.
