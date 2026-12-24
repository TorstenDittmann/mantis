# Hardware ray tracing (prototype)

This prototype answers NEXT-02: can ray queries replace shadow maps, screen-space reflections or the tracer of live
light? It is not part of the shipped engine. It needs a patched graphics library, which
[tools/ray-query](../tools/ray-query/README.md) describes.

## Answer: not yet

Traced shadows and reflections look better, but they need a graphics library that Mantis patches itself, leave browsers
out, and cost time and memory. Measured on an RTX 5050 laptop at 1920x1080, see [the record](ray-tracing/windows.md):

| Part | Picture | Time of a frame, submission and wait | Verdict |
|---|---|---|---|
| Sun shadows | Much closer to a 64-ray reference than shadow maps | 8.3 to 10.6 ms with the noise filter, 8.7 ms without it | Worth another look once the library supports it |
| Reflections | Lamps, door and walker show clearly in wet ground, with some moving specks | 8.8 to 9.7 ms | The largest gain. It needs a noise filter |
| Live light | The same, pixel for pixel | No change | No reason to switch |

- **Changing geometry:** following 1,152 moving pieces costs about 0.3 ms of CPU time, and building all 45,000 triangles of
  Tumbledown again about 0.4 ms of CPU time and 0.5 ms of waiting. Many new meshes at once caused a stall of 37 to 49 ms while
  the game started. Single frames of 5 to 20 ms remain unexplained. The moment of a break was not measured by itself.
- **Memory:** the process takes 140 to 310 MB more.
- **Mac:** unknown. The first try hung because of the loop described below. The fix has not run on a Mac.

Look again when wgpu-native builds acceleration structures itself, or when browsers get ray queries.

```sh
MANTIS_WGPU=path/to/libwgpu_native.dylib MANTIS_RAYS=shadows,reflections mantis run --project samples/Courtyard
```

`MANTIS_RAYS` is a list:

| Word | Effect |
|---|---|
| `shadows` | One ray for each pixel to a point on the sun's disk, then a noise filter |
| `reflections` | One ray for each pixel of a glossy surface, in place of the screen-space march |
| `bounce` | Live light asks the hardware for its hits instead of its own box tree |
| `nomaps` | Leaves out the sun's shadow maps |
| `raw` | Leaves out the noise filter |
| `reference` | 64 rays for each pixel, to judge the filter |
| `nohistory` | Reflections light every hit themselves instead of reading the last frame, to check that light |
| `sharp`, `still` | A sun without a radius, and noise that does not change |
| `rebuild`, `replace` | Build every mesh, or the object structure, again in each frame, to time that work |

`MANTIS_RAYS_LOG=FILE` writes one line of timings for each frame. Without `MANTIS_RAYS`, frames take the shipped path.


## One call to `rayQueryProceed`

Never write `while (rayQueryProceed(&query)) {}`. For Metal, naga 29.0.3 traces the whole ray in `rayQueryInitialize` and
lets `rayQueryProceed` return a flag that nothing clears, so the loop never ends. A first test on a Mac hung in the
graphics driver and the computer restarted. Every ray here treats geometry as opaque, so one call finishes the traversal.

## Limits

- Browsers have no ray queries.
- Cutout foliage counts as solid or is left out.
- Reflections of places that the last frame did not show take the average color of their triangle, with sun and
  ambient light but without lamps. The first frame has nothing to look up, so judge reflections from the end of a
  `sequence`, never from one `capture`.
- Shadows of moving objects reuse older frames as if the objects stood still.
- Transparent surfaces read the shadow of what lies behind them, and fog still needs the shadow maps.
- Reflections have no noise filter besides temporal anti-aliasing.
