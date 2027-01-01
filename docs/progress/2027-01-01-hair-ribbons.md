**[First Light builds its hair on the GPU #124](https://github.com/TorstenDittmann/mantis/issues/124)**

[HairRibbons](../../src/Mantis.Rendering/HairRibbons.cs) draws flat ribbons around guides that a game simulates itself. A [compute kernel](../../src/Mantis.Graphics/Shaders/ribbons.comp.wgsl) in the skinning pass writes the vertices, and shadows, depth and motion vectors read them as they do a skinned rig. First Light's 672 fibres now follow its 112 guides this way. The solver, its state and the replay did not change.

These are means over 12 frames from tick 1500 at 480 × 270, `review` quality, on Mesa Lavapipe with 4 cores. Both builds ran side by side, so compare the times only with each other:

| For each draw | Before | After |
| --- | ---: | ---: |
| Hair upload | 1,548,288 bytes | 43,136 bytes |
| Cape upload | 108,192 bytes | 108,192 bytes |
| All uploads | 1,696,085 bytes | 190,933 bytes |
| Scene on the CPU | 1.86 ms | 1.40 ms |
| Compute pass | none | 1.01 ms |
| Frame, 95th percentile | 2,664 ms | 2,624 ms |

The new [hair check](../../samples/FirstLight/Checks/Hair.cs) keeps the old formula. Over 100 frames from five parts of the film, every vertex lies within 1.4 micrometres of it. Posing the guides takes 17 microseconds on the CPU, and building every vertex there takes 900 to 1,100 more.

Desktop captures of both builds at ticks 840 and 1020, which show the hair close up, differ by more than 8 of 255 in 27 of 518,400 and 128 of 921,600 pixels. At tick 1860 none do. The [skinning check](../../tests/skinning-smoke.cs) now puts a plume of ribbons on each character. It compares them with vertices from the CPU through two cascades, occlusion and temporal antialiasing, and it compares their motion vectors, on the desktop and in the browser.

```sh
dotnet run --project samples/FirstLight/Checks -c Release -- hair
dotnet run --project samples/FirstLight/Checks -c Release -- tally
dotnet run tests/skinning-smoke.cs
```

Frame times on a physical graphics card remain unmeasured. The cape still uploads its 2,254 vertices, which are now most of what a draw sends.
