**Stabilize subpixel highlights**

[Specular antialiasing](../materials.md#reduce-shimmer-on-glossy-surfaces) is optional and off by default. It estimates a lower bound for GGX width from the normal derivatives before the alpha test. The sun and local lights share one squared width per pixel. A spare channel in the lighting block carries the setting. The disabled shader variant can drop the filter. Custom surface shaders pick up the change on the next `mantis prepare`.

The [pixel check](../../tests/specular-aa-smoke.cs) moves a glint through 16 positions within a pixel. The reference averages 64 unfiltered samples per pixel in linear light. On native Vulkan and Chromium WebGPU with SwiftShader, summed absolute error fell 50% and the range of total highlight brightness fell 62–65% across the curved and normal-mapped patches. Mean brightness stayed within 1% of the reference. The flat and wider highlights matched within 1/255. Draw calls, upload bytes and render-target bytes were identical with the filter off and on after warm-up.

The first normal map gave the larger patch fewer than half as many distinct byte values as pixels. Native Mesa Lavapipe rounded enough samples to distort the reference. The fixture now spans 128 steps across 128 pixels and scales the normal strength to keep the slope. Lavapipe also passed with `MANTIS_SPECIALIZE=0`, reducing absolute error 46–50% and retaining 99.3% of the reference brightness.

```sh
dotnet run -c Release tests/specular-aa-smoke.cs
dotnet run -c Release benchmarks/shading-scaling.cs -- 1920 1080 150 glossy glossy-aa glossy-aa glossy
```

All 2,995 Release tests passed. Outpost verified and completed at tick 270. The Foundry web export passed its 720-tick replay and lighting checks. The PBR, mapped, skin and hair, custom surface, local and area lights, fog box, pipeline cache and impostor checks passed on desktop and Chromium. Verdigris prepared and passed `prepare --check` in a copy.

In an isolated SwiftShader run at 256 × 144 with 60 measured frames per row, the median opaque stage took 64.66 and 63.08 ms with filtering off and 64.15 and 64.23 ms with it on. All four rows used 4,784,128 target bytes. These software timings overlap. The filter can soften tiny glints and cannot smooth variation introduced later by custom surface functions or weather.

Physical GPU cost remains unmeasured. Compare the two [benchmark](../../benchmarks/shading-scaling.cs) modes on the same device, checking opaque GPU time, CPU submission, p95 frame time and target bytes. Use the benchmark-only commit `9bed7d4a2` to check for regressions when the feature is off. It runs the same glossy scene and skips the unsupported `glossy-aa` mode.
