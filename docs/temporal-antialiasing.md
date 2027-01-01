# Temporal anti-aliasing

[Render graph](render-graph.md) · [Color pipeline](hdr.md) · [Testing](testing.md)

Temporal anti-aliasing (TAA) smooths edges that multisampling cannot reach: railings and wires thinner than a pixel, masked foliage and shader-made detail. Each frame moves the camera by a different sub-pixel offset. A motion pass records where every pixel was in the previous frame, and the resolve blends the new frame with that reprojected history. For players who prefer no history at all, there is [simple edge smoothing](edge-smoothing.md).

## Turn it on

```csharp
var scene = new Scene
{
    Lighting = new Lighting(),
    Temporal = new TemporalAntialiasing(), // Feedback 0.9
};
```

TAA requires `Scene.Lighting`. `Feedback` is the history weight, from 0 to `TemporalAntialiasing.MaxFeedback` (0.98). Higher values smooth more and take longer to settle after motion. The main camera uses TAA. [Camera views](camera-views.md) do not.

For a tightly tracked object with tiny luminous details, `new TemporalAntialiasing(.84f) { JitterScale = 0 }` fixes the sample at the pixel center while keeping motion vectors and history. The scale multiplies the host offset, ranges from 0 to 1 and defaults to 1. Lower offsets reduce subpixel coverage, so pair a locked projection with filtered materials or spatial anti-aliasing.

Draw the scene as usual. These sources of motion get correct motion vectors without extra code:

- The camera, from `Scene.ViewProjection` of this frame and the previous one.
- Rigid bodies whose instance array changes in place. When a `DynamicInstances` draw changes, the host keeps the previous pose and updates the other buffer from its own saved revision. The first use of either buffer needs a full upload. Later frames can [replay sparse edits](engine-systems.md) and catch up by block when a large buffer has more than 512 missed edits.
- Rigid bodies whose instance array is replaced by a new array of the same length for the same mesh at the same batch position. The replaced array becomes the previous transforms.
- For fixed placements whose draw positions change as the camera moves, set `Batch.StaticTransforms = true`. This skips slot matching in both directions so another group's transforms cannot create spurious motion. Camera, wind and vertex motion still apply. `LodGroup` carries the flag to each detail level. [Resident pages](visibility.md#resident-scenes) set it automatically.
- Animated meshes that rewrite their vertices and call `Mesh.MarkVerticesChanged()`, including [skinned meshes](animation.md).
- Foliage sway from `Surface.Foliage`, using the previous `Lighting.EyeTime.W`.

## Reconstruct at output resolution

On the WebGPU renderer, enable temporal upscaling on the host and enable temporal AA on each lit scene. The default host keeps the existing spatial scale path.

```csharp
host.TemporalUpscaling = true;
host.Resolution = new ResolutionSettings(null, .75f, .75f);
scene.Temporal = new TemporalAntialiasing();
```

This example shades 1440 × 810 for a 1920 × 1080 output. Color and motion use the smaller grid. The resolve maps each output pixel to a jittered 3 × 3 input neighborhood and reprojects the unjittered coordinate into full-size history. Samples count by their distance in output pixels, so several frames together show detail that no single one has. A pixel without history takes a wider filter. A different motion at a different distance and local color bounds limit old samples on moving edges, while a camera that speeds up keeps them. The output receives grading and the HUD directly. Two HDR history images cost about 32 MiB at 1080p.

Inspect `host.TemporalUpscalingActive` after drawing. A scene can ask for it by itself with `scene.Temporal = new TemporalAntialiasing { Upscale = true }`, which also works in games that do not own their host and with adaptive scales. Motion blur then runs on the larger picture. The geometry keeps the detail levels of the output's size, and materials read textures .8 levels finer, so that hair and leaves keep their thin parts. Native resolution, disabled temporal AA, automatic exposure and depth of field retain their existing paths. A cut or new resolution settings discard old samples. A scale change by the controller stretches them, which softens the picture for a few frames. Thin moving edges and newly uncovered areas can appear softer than native. Keep jitter enabled for subpixel coverage.

Set `Detail` below one when the finished picture does not show every sample, as with a screen function that paints it in strokes. `new TemporalAntialiasing { Upscale = true, Detail = .75f }` draws 1440 × 810 for a 1080p output on every host and multiplies with an adaptive scale, down to its minimum.

For a repeatable windowed comparison, `host.SetFixedOutput(1920, 1080)` pins the final image even if the OS constrains the window. Only the presentation blit fits the drawable. Use `host.SetFixedOutput(0, 0)` to resume following the window. Offscreen hosts use `Resize`.

### How close it comes to native

The [upscaling test](../tests/upscale-smoke.cs) moves grass, masked leaves, sparks, smoke, a box, a thin pole and the camera at once and compares each picture with a 4 × 4 supersampled one. These are mean errors in 8-bit steps at 384 × 216 on Vulkan with Lavapipe. The browser differs by at most .06.

| World | Grass | Leaves | Particles | Box and pole |
| --- | ---: | ---: | ---: | ---: |
| Native with TAA | 6.15 | 4.15 | 1.47 | .60 |
| 75%, temporal upscaling | 6.22 | 4.37 | 1.50 | .60 |
| 75%, stretched | 7.40 | 7.30 | 1.77 | .95 |
| 67%, temporal upscaling | 6.50 | 4.66 | 1.60 | .66 |
| 67%, stretched | 7.66 | 8.43 | 1.88 | 1.08 |
| 50%, temporal upscaling | 7.47 | 5.82 | 1.88 | .75 |
| 50%, stretched | 8.44 | 11.04 | 2.12 | 1.34 |

In this scene 75% is close to native everywhere, and half scale still beats stretching but breaks up blades and poles thinner than a render pixel. No trail stays on the plain wall, and the HUD equals the native one. TAA dims small sparks at every scale, native included. After a cut, temporal upscaling needs a few frames to settle and is closer to the reference than stretching from the second frame on.

Run `dotnet run tests/temporal-upscale.cs` on a hardware device for scale, history, HUD, resize and disocclusion checks, and `dotnet run -c Release tests/upscale-smoke.cs -- --out NEW_DIRECTORY` for the comparison and its pictures.

## Reset the history

A history reset draws one frame without jitter or blending, exactly as it looks without TAA, and starts again. Objects and deformed vertices have no motion in that frame, so nothing from before the reset reaches the next one. Hosts reset automatically on the first frame, a new output size or fixed scale, a change between HDR and RGBA8 storage, a failed frame and when TAA is turned back on. Two cases need the game or host:

- **Camera cuts.** Increase `Scene.CameraShot` when the camera jumps to a new shot. A teleport or a scripted cut otherwise blends the old view into the new one until motion clipping removes it. A [camera director](cameras.md#blend-and-cut) does this on every `Cut`.
- **Replay seeks.** Call `NativeHost.ResetHistory()` or `WebRenderer.ResetHistory()` after `GameSession.Seek`. The desktop and web host templates already do this.

`NativeHost.TemporalResets` and `TemporalResetReason` report the count and the last reason: `start`, `resize`, `format`, `cut`, `request`, `settings` or `failure`. The same values come from `WebRenderer.TemporalResets` and `TemporalResetReason`.

## How it is drawn

The render graph adds a `Motion` stage (ID 9) after the opaque and atmosphere stages. It writes the `MotionVectors` resource, which the post-process stage reads.

1. The host shifts `Scene.ViewProjection` by the frame's jitter for every pass, including shadows, clusters and views, and restores the unjittered camera after the frame. Offsets follow the Halton (2, 3) sequence over eight frames. The auto preset does not multisample such a scene. A world that is multisampled by choice uses half the offset, since the samples already cover each pixel.
2. By default the motion pass draws depth-writing `Color` batches, except smoke, into an RGBA16F target with its own depth. It stores the change in normalized device coordinates since the previous frame, without jitter, the window depth and a coverage flag. Mapped alpha cutouts discard the same texels as the lit pass. Pixels that no surface covers, such as a sky that skips depth, store the motion of a point infinitely far away, which follows the camera's rotation alone. An orthographic camera leaves them without motion.
3. The resolve runs at the start of post-processing, before bloom and the tone curve. It takes the motion of the nearest surface in a 3 × 3 neighborhood, samples the history with a five-tap Catmull-Rom filter, clips it to the variance of the current neighborhood in YCoCg and blends with luminance weights. Pixels whose neighborhood is still keep half of their unclipped history, so features thinner than a pixel survive. Motion nearby, in this frame or around the history's position in the previous frame, clips fully, so moving objects leave no trail and newly revealed surfaces take the new color at once.

At native resolution the resolve checks current motion first. If it already reaches a quarter pixel, history is fully clipped. If clipping did not change history, the weight has no effect. In either case the shader skips nine previous-frame motion samples and up to 96 more samples on rings of radius 3, 6 and 12 pixels. Otherwise it checks the previous 3 × 3 neighborhood and stops the ring search as soon as it finds motion that requires full clipping.

Where nothing moves, that search would never stop early. A small step before the resolve therefore stores the fastest motion in each tile of 32 × 32 render pixels, for this frame and the previous one. A pixel reads the tiles around it and leaves out the searches that cannot find anything, so a player who stands still pays for them only near things that move. The picture is the same. The step reads each motion vector of both frames once. While the camera moves, hardly any pixel searches, so the step is left out as soon as points 10 units away move a quarter pixel in a frame. The [upscaling path](#reconstruct-at-output-resolution) uses a separate filter.

[Motion blur](post-effects.md#motion-blur) reads the same motion vectors. With `Scene.MotionBlur` and no `Scene.Temporal`, the motion stage runs without jitter or history targets.

Transparent batches have no motion of their own. They use the motion of the surface behind them, so fast glass or particles can smear. Water and surface functions that move vertices in the shader are not tracked.

For a scene with bright particles or flashes, try `scene.Temporal = new TemporalAntialiasing { Reactive = true };`. At native resolution the resolve tightens history clipping when the old color falls well outside the colors in the current 3 × 3 neighborhood. It uses the samples already in hand. This can clear a flash in one frame, but may increase shimmer on details thinner than a pixel. Leave it off for scenes where those details matter more. Reconstruction at a larger output size already responds to changes in brightness and ignores this switch.

## Share camera depth

Set `ShareDepth` on the scene's settings, `scene.Temporal = new(.9f) { ShareDepth = true }`, to write velocity in an existing full, single-sample camera depth prepass. Code that owns the host can set `GpuHost.FuseMotion = true` for every scene instead. A lit scene using ambient occlusion or hierarchical depth is a good candidate. The shader uses the jittered camera matrix for coverage and the two unjittered cameras for velocity. With hierarchical depth the late draws load both depth and motion from the occluders. This can change rounding at moving edges.

Check `GpuHost.MotionInDepthPass` after drawing. Multisampling, depth-writing sky geometry and solid draws without a depth test keep the separate pass, which draws the whole world once more. One such batch is enough, and `GpuHost.SeparateMotion` names it. Materials that cull faces share the pass. A custom sky with `DepthWrite = false`, and the dome of [DaySky](day-night.md), draws in neither depth nor motion and allows the world to share the prepass. Its pixels follow the camera's rotation, so the sky needs no geometry of its own there. Clouds or stars that move within such a sky have no motion vectors. Switching paths preserves temporal history. Run `mantis prepare` on the project to rebuild its surface programs after updating the engine.

`GpuHost.ReuseDepthVertices` independently enables position sharing in the depth, shadow and motion passes. Static meshes with at least 20% repeated positions get a second index buffer. Masked surfaces, custom vertex functions, skinned meshes and meshes with vertex updates keep their original indices. Check `DepthIndexBytes` in the [profile](render-profiling.md) when weighing the memory cost.

## Check the status

`NativeHost.TemporalStatus` and the browser profile `temporalStatus` read `off`, `active` or `fallback`. Fallback means the motion or history targets could not be allocated, and the frame was drawn without TAA. `NativeHost.TemporalFrame` counts frames since the last reset and `TemporalJitter` gives the current offset in pixels. `mantis check` reports `temporal["3d"]` with the feedback and camera shot, or null. Native benchmark receipts include `temporalStatus` and `temporalResets`.

## Cost

The motion pass draws the opaque geometry once more with a small shader. Memory per pixel is two RGBA16F motion targets, a 32-bit depth and two history targets in the world format: 36 bytes with HDR and 28 bytes without. A 1920 × 1080 HDR frame adds about 75 MB. The motion tiles add 16 KB to that. `NativeHost.TargetBytes` and the profile's `textures.targetBytes` include it.

## Verify

```sh
dotnet run tests/temporal-smoke.cs
```

The [temporal test](../tests/temporal-smoke.cs) draws a [fixture](../tests/temporal-fixture.cs) of sub-pixel railings, slanted bars, masked foliage, a moving box, replaced instance arrays and a deforming mesh on the desktop and in the browser at review and cinematic quality. It checks:

- Motion vectors against a CPU projection at camera, rigid, replaced-array, cutout and deformed-vertex probes.
- Railing and foliage error against a 4 × 4 supersampled reference after 24 still frames, and frame-to-frame flicker against plain jitter.
- The empty background around a tower while the camera turns slowly, turns fast and stops, against the same frames without TAA, and its motion vectors against distant points.
- The wall exposed by a moving box against the plain wall, including a fast sweep and sudden stop.
- The first frame after a transparent flash over a still wall, with and without `Reactive`.
- Camera cuts, replay seeks, resizes and turning TAA off and on: the reset frame must equal the same frame drawn without TAA, and the reported reason must match. A camera jump without a new shot must differ.

[`TemporalTests`](../tests/Mantis.Tests/TemporalTests.cs) cover jitter, history resets, replaced arrays and render graph plans. The desktop renderer uses WGSL through WebGPU on Metal.
