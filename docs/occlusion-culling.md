# GPU occlusion culling

Both hosts leave instances hidden behind nearer geometry out of the main camera's opaque pass. The test runs on the GPU, per instance, against the depth the camera prepass has just drawn. A hidden instance would only have failed the depth test, so the image does not change. The saving is the vertex work of everything behind a wall, a hill or a tree trunk.

## When it runs

The cull runs on frames that draw the camera [depth prepass](render-graph.md), for example with ambient occlusion, an atmosphere, depth of field or soft transparent edges. Frames without a prepass draw as before. Camera views, reflections, shadow passes and debug captures are never occlusion culled.

A batch is tested when it is lit and opaque, draws in the color pass, and its vertices stay within a known distance of its instance transforms:

- Sky, water, smoke, GPU-skinned meshes and batches with `Batch.Bounds` are drawn as before.
- `Surface.Foliage` without a material or shader sways in the built-in vertex program. The host grows its boxes by that sway.
- A mesh with a surface shader vertex function is tested only when its batch sets `VertexReach`: the farthest, in world units, the function moves any vertex from where the instance transform puts it. A batch without it is drawn as before.

```csharp
// Art/wind.glsl adds local.y times a gust of at most 0.18 times the up axis's scale.
scene.Batches.Add(new(grass, blades) { Passes = RenderPass.Color, VertexReach = .18f * bladeHeight * maxScale });
```

An underestimated reach can drop an instance whose moved vertices would have shown. An overestimate only keeps more instances.

## How it works

1. After the depth prepass, a compute pass builds a depth pyramid. Each texel of its first level keeps the deepest of the 2×2 camera depth pixels below it, and of every sample of a multisampled depth. Each further level halves the previous one, down to a single texel.
2. For each tested batch, one GPU thread per instance moves the mesh's box by the instance transform, grows it by the reach, and projects it to the screen. The instance is left out when the box is outside the view, or when its nearest point is deeper than the deepest pyramid depth over the box's rectangle. The test reads the finest level where the rectangle spans at most 3×3 texels.
3. Kept instances are copied into a visible buffer and counted into the batch's indirect draw. The opaque pass draws that.

Kept instances are copied in the order the GPU threads finish, not in array order. Where two coplanar instances overlap, the later one wins the depth tie, so a few such pixels can change from frame to frame. First Light at 1280×720 changed 1 to 11 pixels per frame this way.

## Measure it

- `OcclusionBatches` and `OcclusionInstances` on `GpuHost` report the batches and instances the last frame tested.
- `OcclusionKept` reports how many it kept. The desktop host reads it back on frames that save an image. It is -1 otherwise, and always -1 in the browser.
- The cull's GPU time counts toward the `opaque` stage in [GPU pass timings](render-profiling.md#native-cli-or-mcp). Draw call and triangle counts count every tested instance, as if none were culled.
- Set `OcclusionCulling = false`, or `MANTIS_OCCLUSION_CULLING=0` in the environment, to compare.

`dotnet run tests/occlusion-smoke.cs` draws a wall in front of crates and swaying foliage on Vulkan and in the browser, single-sampled and multisampled. It checks that the frames match with culling on and off, that the desktop keeps only some of the tested instances, and that the browser tests the same ones. Pass `--out DIR` to keep the images.

## Engine pieces

Compute programs in [Api.Compute.cs](../src/Mantis.Gpu/Api.Compute.cs) can read textures with `textureLoad` and take uniform blocks. Render passes can draw indexed primitives from GPU-written arguments with `DrawGPUIndexedPrimitivesIndirect`. Both work on the desktop and in the browser. The shaders are [hiz-seed.comp.wgsl](../src/Mantis.Graphics/Shaders/hiz-seed.comp.wgsl), [hiz-reduce.comp.wgsl](../src/Mantis.Graphics/Shaders/hiz-reduce.comp.wgsl) and [occlusion-cull.comp.wgsl](../src/Mantis.Graphics/Shaders/occlusion-cull.comp.wgsl).
