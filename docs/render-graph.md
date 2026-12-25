# Plan a frame

The desktop and browser hosts both use [`RenderGraph.ForScene(scene)`](../src/Mantis.Rendering/RenderGraph.cs) to choose the order of work. You can inspect the same plan in a headless test without creating a window or GPU device.

## Draw translucent layers and tint the world

This example takes a white quad in the XY plane at local Z = 0. The identity camera puts depth 0 nearest and 1 farthest. The HUD uses its own identity camera.

```csharp
using System.Numerics;
using Mantis.Rendering;

static Scene Layers(Mesh quad)
{
    var scene = new Scene { PostTint = new Vector3(.8f, .9f, 1f) };
    Instance Layer(float z, Vector4 color) =>
        new(Matrix4x4.CreateTranslation(0, 0, z), color);

    scene.Add(quad, [Layer(.9f, new(0, 0, 1, 1))]);
    scene.Batches.Add(new Batch(quad, [
        Layer(.6f, new(1, 0, 0, .5f)), // Farther, over the blue background.
        Layer(.3f, new(0, 1, 0, .5f))  // Nearer, over the red layer.
    ]) { Passes = RenderPass.Transparent });
    scene.Batches.Add(new Batch(quad, [
        new(Matrix4x4.CreateScale(.1f), new(1, 1, 0, 1))
    ]) { Passes = RenderPass.Overlay });
    return scene;
}
```

The resulting stages are `Opaque → Transparent → PostProcess → Hud`. The yellow HUD keeps its original color. Set `scene.PostTint = null` to remove the full-screen pass. Even `Vector3.One` enables it. Each RGB multiplier must be finite and in [0, 1]. The shader preserves alpha.

Submit transparent batches **back to front**, including instances within each batch. Both renderers preserve submission order within a pass. Transparent fragments test against the opaque depth buffer, blend over the existing color and leave depth unchanged. Setting alpha alone keeps a default batch in the depth-writing pass. If the camera moves, update the order as needed. Reuse unchanged instance arrays and provide a new array whenever data or order changes, since hosts cache uploads by array identity.

## Soften transparent edges

A large blended quad shows a hard line where it cuts through the ground or a prop, because each pixel is either in front of the opaque depth or rejected. Set `Batch.SoftDistance` to fade the batch's alpha over that many world units in front of the nearest opaque surface. This is the usual soft-particle or proximity fade for mist, smoke, dust and light shafts.

```csharp
scene.Batches.Add(new Batch(mist, instances) { Passes = RenderPass.Transparent, SoftDistance = .6f });
```

The fade follows a smoothstep of the gap along each pixel's view ray, so it works with perspective and orthographic cameras. It multiplies the final alpha of legacy surfaces, PBR materials, surface maps and surface shaders alike. The distance must be in (0, 1000] world units on a `Transparent` batch in a scene with `Lighting`. Soft edges read the camera depth after the opaque pass. Without another reason for a prepass, the opaque pass provides it. With contact shadows, occlusion or reflections, the `Depth` prepass draws every batch flagged `Color` except smoke and sky, as it does for an atmosphere. [Camera views](camera-views.md) draw soft batches with hard edges. Keep glass and other surfaces that should meet their frames sharply in a separate batch without a soft distance. [Glasshouse](../samples/Glasshouse) splits its sorted alpha quads into a hard glass shell, soft mist and shafts, then glows.

The [pixel test](../tests/soft-smoke.cs) draws a glowing sheet that leans back into an emissive wall. It compares every pixel of soft, hard and perspective frames with an analytic reference on the desktop and in the browser, with and without multisampling, and checks that the camera depth target is released with the last soft draw. Run it from the repository root after a Release build with `dotnet run tests/soft-smoke.cs -- --out artifacts/soft-review`.

## Keep hands in front of the world

The hands and the weapon of a first-person view stand closer to a wall than the camera's body does, so they reach into it. Set `Batch.FirstPerson` on them:

```csharp
scene.Batches.Add(new Batch(hands, instances) { FirstPerson = true, Passes = RenderPass.Color });
```

They keep the nearest tenth of the depth values for themselves and hide the world wherever they cover it. Fog, ambient occlusion, depth of field, soft edges and temporal anti-aliasing still see them where they are, so they are lit and blurred like anything else at that distance. [Contact shadows](sun-shadows.md) leave them out: the hands neither take one nor throw one on the world behind them. Leave `RenderPass.Shadow` away as well if the arms should not throw a shadow of their own. With `ReceiveSunShadow = false` no shadow of the sun falls on them either, neither from the world nor from themselves. They then stay lit indoors, so set it back to true there.

It works in the main camera with a perspective projection. [Camera views](camera-views.md), such as mirrors, and orthographic cameras draw the batch like any other. Among themselves the hands hide each other as usual. A [resident scene](visibility.md) takes no such batch. World geometry within a tenth of the near plane's distance behind the near plane shares those depths, so do not let the camera get that close.

The [pixel test](../tests/first-person-smoke.cs) holds a hand behind a wall and compares it with one in the open, then turns on every pass that reads depth and checks that none tells the difference, on the desktop and in the browser, with one and four samples. Run it with `dotnet run tests/first-person-smoke.cs -- --out artifacts/first-person-review`.

## Select stages

[`Batch.Passes`](../src/Mantis.Rendering/Scene.cs) is a flag mask. The default `Both` is `Color | Shadow`. Use `None` to skip drawing, `Overlay` for HUD-only geometry or `Transparent | Shadow` for a translucent shadow caster. `Transparent` cannot combine with `Color` or `Overlay`. Unknown bits and invalid combinations throw even on an empty batch. A drawable batch needs both instances and mesh indices.

| Stage | When scheduled | Reads | Writes |
| --- | --- | --- | --- |
| `Shadow` | `scene.Lighting` is set, even with no casters | Geometry and atlas | `ShadowDepth` |
| `Views` | `scene.Views` has a [camera view](camera-views.md) | Geometry, atlas and `ShadowDepth` | `ViewColor` |
| `Depth` | [`scene.SunShadows`](sun-shadows.md) has a positive `ContactLength`, or [`scene.AmbientOcclusion`](reflections.md) or [`scene.Reflections`](reflections.md) is set. These read the camera depth before or during the opaque pass | Geometry and atlas | `SceneDepth` |
| `Occlusion` | [`scene.AmbientOcclusion`](reflections.md) is set | `SceneDepth` | `AmbientOcclusion` |
| `Opaque` | Always, including a clear-only frame | Geometry and atlas, plus `ShadowDepth` when lit, `SceneDepth` from the prepass, `AmbientOcclusion` with occlusion and `ViewColor` with views | `OpaqueColor`, `WorldDepth`, `RefractionColor` when a drawable transparent batch is [transmissive](surface-maps.md#refract-through-glass), and `SceneDepth` when there is no prepass but [`scene.Atmosphere`](atmosphere.md), [`scene.DepthOfField`](post-effects.md#depth-of-field), [`scene.Resolve`](accumulation.md) or a drawable [`SoftDistance`](#soften-transparent-edges) batch reads it later |
| `Splats` | `scene.Splats` has a [captured scene](splats.md) | `OpaqueColor` and `WorldDepth` | `SplattedColor`, and the `RefractionColor` and `SceneDepth` that `Opaque` writes in other frames |
| `Transparent` | A drawable batch has `Transparent` | Opaque inputs plus `OpaqueColor` and `WorldDepth`, and `RefractionColor` with transmissive glass | `TransparentColor` |
| `Accumulate` | [`scene.Resolve`](accumulation.md) is set | Geometry, atlas and `SceneDepth` | `AccumulationLayer` |
| `Resolve` | [`scene.Resolve`](accumulation.md) is set | Opaque inputs, `AccumulationLayer` and the latest world color | `ResolvedColor` |
| `Atmosphere` | [`scene.Atmosphere`](atmosphere.md) is set | Opaque inputs, `SceneDepth` and the latest world color | `FoggedColor` |
| `Motion` | [`scene.Temporal`](temporal-antialiasing.md) or [`scene.MotionBlur`](post-effects.md#motion-blur) is set | Geometry and atlas | `MotionVectors` |
| `PostProcess` | `scene.PostTint`, [`scene.HdrExposure`](hdr.md), `scene.Lens`, `scene.Temporal` or `scene.Reflections` is set, or a drawable batch is transmissive | Latest world color, `MotionVectors` with TAA or motion blur, and `SceneDepth` with depth of field | `GradedColor` |
| `Hud` | A drawable batch has `Overlay` | Geometry, atlas and latest color | `HudColor` |

`Shadow` draws only batches flagged `Shadow` and skips water, smoke and sky. With cascades it draws the casters once per cascade tile. `Depth` draws batches flagged `Both` from the camera with the same depth programs. With an atmosphere, depth of field, ambient occlusion, screen reflections or a soft transparent batch it draws every batch flagged `Color` except smoke and sky, so fog stops at the ground even when the ground casts no shadow and every visible surface has a focus distance. `RenderGraph.DepthCoversOpaque(scene)` reports which content the hosts draw. `Accumulate` clears a half-float layer and adds every batch flagged [`Accumulate`](accumulation.md), and `Resolve` blends the project's resolve function over the world with one full-screen triangle. `Atmosphere` blends one full-screen triangle over the resolved world. `Motion` draws every batch flagged `Color` except smoke into its own motion target and depth, and post-processing resolves the [temporal history](temporal-antialiasing.md) and runs the other [post effects](post-effects.md) before bloom. `Occlusion` draws two full-screen triangles from the camera depth. [Screen reflections](reflections.md) trace inside the lit shaders and copy the world color at the start of post-processing for the next frame. `Opaque` clears the world color and draws batches flagged `Color`. After a prepass it keeps the prepass depth and tests with less-or-equal, so a surface the prepass drew passes only where it is the nearest, and each covered pixel is shaded once. Surfaces the prepass skipped, such as non-casters when only contact shadows need depth, still draw and write depth. Without a prepass, it clears depth and, when a later stage reads `SceneDepth`, copies its own depth there. The world depth attachment is multisampled on multisampled lit frames. Its copy into `SceneDepth` averages the four samples inside a triangle, which equals the pixel-center depth a single-sample pass stores, and keeps the nearest sample at edges. `Hud` clears depth, keeps color and uses the basic shader after any tint. Where the prepass drew a batch, `Opaque` only compares its depth, so hidden leaves and [impostors](impostors.md) cost no light.

The graph describes logical stage dependencies. With [shared motion](temporal-antialiasing.md#share-camera-depth), the host writes the motion target alongside the world depth attachment. The logical `Motion` stage remains in the plan with zero draws. Check `motionInDepthPass` and use `passes.depth` for the combined work.

## Inspect dependencies

`ForScene` validates the current scene on each call and selects one of 32,768 cached immutable plans. Camera motion, viewport changes and changing one valid tint to another reuse the same plan when the active stages stay the same. Use `plan.Has(FrameStage.Transparent)` to check a stage and `plan.Produces(FrameResource.RefractionColor)` to check a resource. `plan.Stages` and `plan.Nodes` expose read-only spans in execution order. `PackedStages` packs the stages with the first in the low four bits, so the five original stages encode as `0x54321`. `Depth` has ID 6 and `Views` has ID 7. Both run between `Shadow` and `Opaque`, views first. `Atmosphere` has ID 8 and runs after `Transparent`, so all eight encode as `0x54832671`. `Motion` has ID 9 and runs after `Atmosphere`, so `PackedStages` is a `long`. `Occlusion` has ID 10 and runs between `Depth` and `Opaque`. `Accumulate` has ID 11 and `Resolve` ID 12. Both run after `Transparent` and before `Atmosphere`. `Splats` has ID 14 and runs between `Opaque` and `Transparent`. These stage IDs are separate from the batch flags.

For CPU tools, `RenderGraph.Compile(params RenderNode[] nodes)` schedules one to twelve declarations of the form `new RenderNode(stage, reads, writes)`. The resource masks use `FrameResource`. Only `Geometry` and `Atlas` are external inputs. Every other read must have a single producer. Each stage may appear once and must write at least one known output. Invalid masks, duplicate producers, missing inputs and cycles raise `ArgumentException`. The scheduler selects the first ready node in declaration order and leaves the caller's array intact. Compiling a plan does not install custom GPU passes. The hosts execute the built-in scene plan.

## Track attachment lifetimes

The named colors describe successive versions of the image. Transparent drawing blends in place and the HUD loads the final color. Neither stage needs its own color allocation. `RefractionColor` is the exception: a single-sample copy in the world format. A multisampled opaque pass resolves into it and keeps its samples for blending. Otherwise the host copies the finished opaque color. The copy is released when the last transmissive batch leaves the frame.

Both hosts allocate attachments in [FrameTargets](../src/Mantis.Graphics/FrameTargets.cs):

| Attachment | Allocation |
| --- | --- |
| Base color and depth | Two host-owned targets for the viewport |
| Shadow | One fixed-size depth map while lit |
| Post-processing | One additional sampleable world color while tint is enabled |
| Multisampling | Extra color and depth pair for multisampled lit frames |

Multisampled world draws retain samples through the final world pass. Post-processing resolves to a sampleable texture first. The world uses RGBA8 by default and RGBA16F when HDR is active. Exposure changes reuse the same attachments. The hosts reuse compatible attachments across draws, replace viewport-sized storage on resize and retain the fixed-size shadow map across resizes. Disabling lighting releases the shadow map on the next draw. Clearing both tint and exposure releases the post-processing target. The host releases remaining targets on disposal.

## Diagnose and verify

- **Desktop** exposes `NativeHost.LastPlan`, `TargetCount` and cumulative `TargetReleases`. The latter counts release requests because the driver may still be executing submitted work. Enable `ProfileFrames` for CPU timings in `LastTimings`. Optional stage timings are null when absent.
- **Browser** exposes `window.mantisProfile.stages` and `targetCount` with `?profile=1`. The `passes` timing keys are `shadow`, `color`, `transparent`, `postProcess` and `overlay`. The `color` and `overlay` keys correspond to `Opaque` and `Hud`. See [frame profiling](render-profiling.md) for GPU timing availability.

Run the CPU tests from the repository root for dependency failures, ordering, all 16 plan variants, steady-state allocations and culling.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~RenderGraphTests|FullyQualifiedName~TransparentCullingTests'
```

On Linux, run `dotnet run tests/framegraph-smoke.cs` with the .NET 11 SDK and WebAssembly runtime packs, Xvfb and a Vulkan driver. The script downloads Chromium on first use unless `CHROMIUM_PATH` is set. The [probe](../tests/framegraph-smoke.cs) toggles stages, repeats frames and resizes at review and cinematic quality. It checks pass order, live attachments and releases, opaque occlusion, alpha blending, image orientation and untinted HUD pixels on both backends. The browser presents an opaque canvas, so cross-backend pixel comparisons use RGB.
