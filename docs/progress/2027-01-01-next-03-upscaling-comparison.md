**NEXT-03 · Temporal upscaling compared with native on moving foliage and particles**

[#266](https://github.com/TorstenDittmann/mantis/issues/266) still needed a repeatable comparison of moving foliage and particles that runs on every platform. [`tests/upscale-smoke.cs`](../../tests/upscale-smoke.cs) adds it on the desktop and in the browser.

## What it compares

Grass that the CPU bends, masked leaves on swinging twigs, sparks, smoke, a box, a thin spinning pole and the camera all move. The test draws native resolution with TAA, then 75%, 67% and 50% with plain stretching and with temporal upscaling. Each picture is compared with a 4 × 4 supersampled one of the same tick for error, flicker and trails. The HUD must equal the native one. After a camera cut, each run must match a run that never drew the earlier shot, pixel for pixel. The [guide](../temporal-antialiasing.md#how-close-it-comes-to-native) has the numbers.

## What it found

After a cut, grass kept errors of up to 57 of 255 steps for several frames with temporal upscaling. The camera already started without motion on a reset frame, but meshes and instances that change in place still wrote a jump from the earlier shot, and the next frame compared its own motion with that jump. `PreviousBuffer` in [TemporalPass.cs](../../src/Mantis.Graphics/TemporalPass.cs) and the skinned path in [GpuSkinning.cs](../../src/Mantis.Graphics/GpuSkinning.cs) now give such objects no motion on a reset frame. The test found no difference in any mode afterwards. The skinned path has the same change but is not part of this scene.

## Verify

`dotnet run -c Release tests/upscale-smoke.cs -- --out NEW_DIRECTORY` passed on Vulkan with Lavapipe and in Chromium with SwiftShader. It takes about 80 seconds and needs no shader tools.

## Remaining

These are software renderers at 384 × 216. They say nothing about GPU cost. The cost of temporal upscaling against native at 1080p still needs a run on real hardware.
