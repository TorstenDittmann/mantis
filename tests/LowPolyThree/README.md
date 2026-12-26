# Three.js comparison

Use the [C# runner](../low-poly-three.cs) with the desktop benchmark’s exported scene data.
The browser needs `index.html`, `bench.js`, the scene files `grid.json`, `smooth.json` and
`faceted.json`, and `three.module.js` and `three.core.js` from the `build` directory of
[`three@0.187.0`](https://www.npmjs.com/package/three/v/0.187.0). Serve them together from
one local HTTP origin. Keep generated JSON and npm files out of source control.

For a manual run, open a URL like `index.html?scene=grid&width=640&height=360&instanced=0&sync=1`.
Inspect `window.result` when the page finishes. An `error` property means the run failed.
Verify `renderer` identifies the intended hardware and `samples` is 1. Call `window.png()`
to redraw the fixed scene once and get a PNG data URL outside the measurement.

| Parameter | Default | Effect |
| --- | --- | --- |
| `scene` | `grid` | `grid`, `smooth` or `faceted` |
| `width`, `height` | 1920, 1080 | Drawing buffer pixels, no device-pixel-ratio multiplier |
| `instanced` | 1 | One InstancedMesh per group, or 0 for individual objects sharing geometry |
| `shadows`, `shadowSize` | 1, 1024 | One directional map redrawn each frame in the forest. The grid has no shadows |
| `warmup`, `frames` | 60, 180 | Discard warmup, record the next frames |
| `sync` | 0 | Use animation callbacks for pacing. Set 1 to wait with a one-pixel readback every frame |
| `unlit` | 0 | Set 1 to inspect raw vertex and instance tints without lighting or output encoding |

## What matches

Both paths use the exported indexed positions, normals, RGB, transforms and instance tints.
System.Numerics rows map directly to Three.js columns. Vertex normals carry the intended
creases, so recomputing flat normals in the material would change the smooth control.
Meshes are static, opaque and double-sided. This page disables frustum culling to submit
all instances. Check the native pass counts for block culling before comparing results.

The grid uses the same 640 × 360 orthographic view, directional vertex lighting and
display-space tints as [scene.vert](../../src/Mantis.Graphics/Shaders/scene.vert). Three’s
normal shader chunk handles nonuniform scale. A constant white atlas lookup is omitted.

Fir Hollow uses the [grove’s](../low-poly-grove.cs) orthographic camera, sun direction,
sun color, 32-unit shadow region, depth and normal biases, material factors and emission.
Match it against the Mantis comparison mode without ambient occlusion, environment, grading,
HDR or MSAA. MeshStandardMaterial uses linear inputs and sRGB output with no tone mapping.
Sun intensity π and ambient intensity 0.12π compensate for Three’s Lambertian 1/π factor.
The BRDFs, orthographic view vectors and shadow filters still differ. Three uses five rotated
hardware PCF samples. Mantis uses five fixed depth comparisons and fades at shadow-map edges.

## How to read the numbers

- `cpuMs` measures JavaScript time in WebGLRenderer.render, including driver backpressure
  and the shadow query boundary when available. It excludes the explicit readback.
- `frameMs` includes time to the next animation callback or the synchronous pixel readback.
  The first measures browser scheduling. The second includes a transfer and process
  synchronization cost that Mantis’ queue wait does not have. Neither measures scanout.
- `gpuMs` sums WebGL2 elapsed-time queries split after Three’s shadow draw. The first
  interval includes any earlier GPU setup in the render call. The second includes the
  remaining color work. Presentation and the explicit readback are outside both queries.
  Unsupported timers, disjoints and timeouts give null GPU times. Inspect `gpuStatus`.
- Each summary includes mean, median, nearest-rank p95 and sample count. `rawMs` holds
  individual observations. Draws and triangles include shadows.
- `geometryBytes` and `instanceBytes` count the input buffer arrays. `jsHeapBytes` is
  Chromium’s reported heap after timing, if available. Neither measures process working
  set, GPU residency or browser-wide memory.
