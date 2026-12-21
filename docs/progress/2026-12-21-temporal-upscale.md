# NEXT-03 · Temporal reconstruction

The WebGPU host can resolve a scaled, jittered world into output-sized color history. It reuses the motion pass, clips reprojected samples in weighted YCoCg and draws the HUD after the resolve. Native scale and existing projects retain the original path. See [usage and limitations](../temporal-antialiasing.md#reconstruct-at-output-resolution).

On Apple M3 Pro with Metal, `dotnet run tests/temporal-upscale.cs` exercised native, half, three-quarter and two-thirds scale. The check compares feedback with the same jitter phase at zero feedback, verifies an exact one-pixel HUD line, removes a foreground surface and tests a camera cut and an odd-sized resize. The existing temporal smoke test passed in the desktop and browser renderers. The browser check covers the default TAA path.

The roadmap item remains open for repeatable cross-platform moving foliage and particle measurements. Dynamic scale changes currently discard previous samples. Automatic exposure, motion blur and depth of field continue to use render-sized history and spatial scaling.
