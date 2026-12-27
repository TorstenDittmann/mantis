# Courtyard GPU frame times

[The Courtyard](../../samples/Courtyard/README.md) now exercises four changes to the shared renderer. The game, render size, material data, samples and replay stay the same.

- The opaque pass cannot sample the refraction copy that is produced after it finishes. Clear its availability in the pass uniforms so the existing shader specialization can omit transmission. The transparent pass still sees the copy.
- Plain opaque mapped meshes use the simple depth, shadow and motion programs when coverage follows from face culling alone. The rasterizer follows the batch winding. Masks, mixed single-sided winding, impostors and custom shaders keep their original paths.
- After the last reader of the current HDR image, swap it with reflection history. This removes a 16,588,800-byte copy per 1920 × 1080 frame with RGBA16F screen reflections. Both images were already allocated.
- Expose constant kernel indices and independent 4 × 4 neighbor reads to the shader compiler. Preserve the occlusion sample count, radius, depth test and summation order. Regenerate WGSL from `ssao.frag` with the pinned translator.

**Measure**

Compare the original engine at `94d17b6f6` to this version including the earlier [renderer work](2026-12-27-renderer-scaling.md). Use Release, the same game and desktop host and a fixed preset.

```powershell
$env:DOTNET_TieredCompilation = '0'
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll benchmark --project samples/Courtyard --seed 2 --tick 0 --frames 2731 --width 1920 --height 1080 --quality standard
```

On an RTX 5050 Laptop GPU with Vulkan, three alternating pairs gave the following medians of each run's statistic. The benchmark draws one frame per tick and waits for the GPU. The first draw and five warmups are outside the measured route.

| Time | Original | Patched |
| --- | ---: | ---: |
| Median offscreen frame | 7.38 ms | 6.43 ms |
| p95 frame | 9.93 ms | 8.33 ms |
| p99 frame | 12.34 ms | 11.18 ms |
| First draw | 1.86 s | 2.76 s |

One more pipeline compiled. The most expensive mapped pipeline took 651–909 ms to build. Keep first draw and late pipeline construction visible when comparing changes. The first interaction prompt also remains a long frame. A [frame trace](../frame-traces.md) at tick 749 shows substantial managed compilation during scene preparation.

In separate per-pass timestamp captures the mean GPU span across 2,730 complete frames fell from 5.66 to 4.84 ms. Opaque shading accounted for 0.41 ms of the 0.82 ms saved. Motion, depth and occlusion together saved another 0.35 ms. Post-processing rose by 0.014 ms. All eight route sections used less total GPU time.

**Check output**

All six runs finished at tick 2731 with the same state and 693,005,104 uploaded bytes. All 54 PNGs matched byte for byte in nine-frame sequences starting at ticks 71, 1852, 1995 and 2520 in rain, 174 in daylight and 1852 on dry stone. The [reflection check](../../tests/reflections-smoke.cs) changes the color of a post and tests for the exact one-frame delay in its reflection. The [temporal fixture](../../tests/temporal-fixture.cs) checks both single-sided and double-sided opaque mapped geometry. Run these tests on desktop and web alongside the [game check](../../tests/courtyard-smoke.cs).
