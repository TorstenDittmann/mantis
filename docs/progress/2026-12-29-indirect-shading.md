**Probe reads, contact shadows and temporal history**

The shared lit shader now uses the probe grid's power-of-two row width and skips the validity read when the distance sample proves a probe is valid. Both the CPU baker and the live light pass clear the full distance tile inside a wall. The layout stays the same. Run `mantis prepare` to pick up the change in custom surface shaders.

The half-resolution [occlusion filter](../reflections.md) leaves a foreground rail clear when all nearby samples belong to the background. The original test scene transferred up to 11/255 of the pavement shadow onto the rail. All 28 desktop and Chromium [light captures](../../tests/live-light-smoke.cs) matched the original PNGs byte for byte.

Native-resolution [temporal anti-aliasing](../temporal-antialiasing.md) keeps the nearest motion vector it has already read. The optional `Reactive` setting uses the existing neighborhood to clip stale colors from transparent effects. It can increase shimmer on fine detail and defaults to off. The first frame after a flash went from 85/255 mean absolute channel error to zero at the center of the wall on desktop and Chromium at review and cinematic quality. No new passes or render targets.

```sh
dotnet run -c Release tests/live-light-smoke.cs
dotnet run -c Release tests/reflections-smoke.cs
dotnet run -c Release tests/temporal-smoke.cs
dotnet run -c Release benchmarks/shading-scaling.cs -- 1920 1080 150
```

All 2,995 Release tests passed. Outpost verified and completed at tick 270. The baked light, changing live light, live reflections, surface shader, bloom and frame graph checks passed on desktop and Chromium. Verdigris prepared and passed `prepare --check` in a copy. The windowed test used Mesa Lavapipe under Xvfb because the bundled SwiftShader driver could not present to X11. The build stamp tests used a temporary Git repository so they could find a valid HEAD.

In the [Undercroft check](../../tests/undercroft-light-smoke.cs), live light stayed within 0.22/255 of the bake on average, with 99% of pixels within 3/255 from the first tick after the wall broke and after it was repaired.

The [benchmark](../../benchmarks/shading-scaling.cs) ran on the original and updated renderer on SwiftShader at 96 × 54 as a smoke check. All shared modes used identical target bytes. Reactive and regular TAA also used the same amount. An experiment carrying the last depth through reflection refinement failed to show a speedup and was dropped.

Physical GPU results are pending. For a PR comparison, use the same benchmark file and GPU for both checkouts. Alternate runs and compare median stage and CPU submission times, the 95th percentile of frame time and render-target bytes. Older builds skip the reactive row. Compare that row with regular TAA on the same build.
