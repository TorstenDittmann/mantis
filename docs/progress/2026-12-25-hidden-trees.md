**Rendering · Hidden leaves and impostors cost no light**

A frame with a depth prepass should light only the nearest surface of each pixel. No Man's Village found two kinds of draws that did not follow that on its graphics card:

- An [impostor](../impostors.md) writes its own depth, so the depth test comes after its program. Every tree behind a hill or another tree was lit in full. Its program now compares with the camera depth itself. It does so once before it reads the baked views, with the nearest depth that they can give, and once with the depth that it found.
- A program that cuts pixels out, such as leaves with an alpha mask, and also writes depth is tested after it ran. The opaque pass now draws such a surface with a copy of its program that only compares depth.

Both apply only where the prepass of this frame drew the same batch. These keep the old programs: camera views, live reflections, frames without a prepass, skies, smoke, materials without depth, and batches without a shadow whose depth only a soft transparent draw asks for. Such a draw comes and goes, and a program built for it would stall the game.

The impostor's own test needs one sample per pixel. With multisampling the camera depth holds the nearest sample only, and the others may still show the tree. There an impostor is drawn as before.

On the software driver, the wood of 2,400 impostors at 1920 × 1080 with a prepass takes 258 ms a frame, before 422 ms. The software driver tests leaves early anyway, so they gain nothing there: 330 ms, before 310, which is noise.

The village tried both by hand on an RTX 5050 laptop at 1080p with Vulkan. Its dam went from 64 to 95 frames per second. This version of the change has not been measured on a graphics card.

1,483 pictures of 13 rendering tests are the same bit for bit before and after, and so are 408 more with `MANTIS_MSAA=1`.

```sh
dotnet run tests/impostor-smoke.cs
dotnet run tests/shader-stalls.cs
```

`impostor-smoke` now also draws a wood and a hedge with and without a prepass that nothing reads. No pixel may differ, on the desktop or in the browser.

Turning the last effect that needs a prepass on or off during play builds these programs once for the new state.
