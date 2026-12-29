# Ambient occlusion and reflections

[Render graph](render-graph.md) · [Environment lighting](environment-lighting.md) · [Temporal anti-aliasing](temporal-antialiasing.md) · [Testing](testing.md)

Four features ground lit PBR surfaces in their surroundings. Screen-space ambient occlusion (SSAO) darkens indirect light where surfaces meet. Reflection probes give rooms and streets their own environment maps. Live reflections are probes that the game draws while it runs, so floors and puddles also show moving things that the camera does not see. Screen-space reflections (SSR) mirror what the camera already sees on wet stone, polished floors and windows, and fall back to the live reflections, the probes and the scene environment where the screen has no answer.

## Turn them on

```csharp
var scene = new Scene
{
    Lighting = new Lighting(),
    Environment = Assets.Load<EnvironmentMap>("sky"),
    AmbientOcclusion = new AmbientOcclusion(),        // Radius .5 m, intensity 1
    Reflections = new ScreenReflections(),           // 24 m rays
};
scene.ReflectionProbes.Add(new ReflectionProbe(Assets.Load<EnvironmentMap>("hall"),
    Center: new Vector3(0, 2, 0), Extents: new Vector3(6, 2, 8), Blend: 1.5f));
scene.LiveReflections.Add(crossing);                 // One object, kept by the game
```

Each feature is independent and requires `Scene.Lighting`. They affect batches drawn with [PBR materials](materials.md). Unlit and `Lambert` batches are unchanged.

- `AmbientOcclusion(Radius, Intensity, Samples)` searches `Radius` meters around each pixel. `Intensity` runs from zero to `AmbientOcclusion.MaxIntensity` (4). One darkens a fully enclosed corner to black. `Samples` is up to 16 points per pixel. Zero picks 8, 12 or 16 for review, standard and cinematic quality. Set `HalfResolution` to trace one of each 2 x 2 pixels and spread it to neighbors at the same distance, for slightly softer contacts. A thin foreground surface with no matching depth sample keeps its own ambient light. Only the indirect light (environment, sky and haze terms) is darkened, so sunlight and local lights keep their own [shadows](sun-shadows.md).
- `ScreenReflections(Intensity, MaxDistance, Steps, Thickness, MaxRoughness)` weights traced reflections over the fallback with `Intensity` (0 to 1) and traces rays up to `MaxDistance` meters. `Steps` is up to 64 depth tests per ray. Zero picks 16, 32 or 48 by quality. `Thickness` is how deep a surface in the depth buffer is assumed to be, so a ray more than that far behind it passes. With `VarySteps` the steps shift by pixel and frame, so temporal anti-aliasing can average fewer of them, but thin objects speckle while the view moves fast. Traced reflections fade out toward `MaxRoughness` (default 0.6). Rougher surfaces use the probes and environment only.
- `ReflectionProbe(Map, Center, Extents, Blend, Intensity)` is a box of half-size `Extents` around `Center` with a prepared [environment map](environment-lighting.md) captured at `Center`. Up to `ReflectionProbe.Limit` (4) probes are allowed, every map must match the size of `Scene.Environment`, and probes require `Scene.Environment`.
- `LiveReflection(center, extents, blend, size)` is a box like a probe's, with a picture that the host draws from `center`. See [live reflections](#live-reflections).

## Live reflections

```csharp
// Once: a crossing with a puddle, seen from head height above it.
private readonly LiveReflection _crossing = new(new(0, 1.6f, 0), new(12, 6, 12), blend: 2);

// Every frame.
scene.LiveReflections.Add(_crossing);    // Before StaticGeometry.AppendVisible and the like
```

A live reflection draws the scene from its center into the six faces of a cube. Lit PBR surfaces inside its box reflect that cube in place of the prepared probes and `Scene.Environment`. A car that drives past a puddle stays in the puddle after it has left the picture. Screen reflections still lie over it where they find something. Without them, live reflections work on their own.

[Kerbside](../samples/Kerbside) shows this with a taxi and a guest at a wet kerb. A key switches the live reflection off and on.

![A taxi and a guest who show only in the wet street and the polished stone](kerbside.jpg)

Keep one `LiveReflection` object for each place and add it again every frame. The host keeps the pictures of an object it knows. A new object starts from nothing and draws all six faces in its first frame.

- `center` is where it looks from. Choose an open place at about the height of what should be reflected, close to the reflecting floor. What the center cannot see is missing from the reflection.
- `extents` is half the size of the box in which surfaces reflect it, and `blend` the width of the transition inside the box. The picture itself also shows what lies outside the box.
- `size` is 32, 64, 128 (default) or 256 pixels along each edge of a face. One pixel of a 128 face covers about 0.7 degrees, or 6 cm at a distance of 5 m.
- `Intensity` multiplies its light.
- `Layers` chooses which batches it shows. Leave out what surrounds the center, such as a closed car, by giving that batch another `Batch.Layers` bit.
- `LodError` (1 to 64) multiplies `Scene.LodPixelError` for the picture. Water with waves can show distant trees from a coarser level. With 4, a wood costs a fraction of its triangles.
- `Smallest` leaves out batches that would be smaller than this many pixels of the picture. Zero, the default, shows everything.

A scene accepts up to `LiveReflection.Limit` (4). Earlier ones take precedence where they overlap. They require `Scene.Lighting` and `Scene.Environment`.

### Mirrors for flat floors

```csharp
// Once: polished stone at a height of 10 cm, and a wet road below it.
private readonly LiveReflection _stone = LiveReflection.Floor(new(0, .1f, 5), new(13, .03f, 4));
private readonly LiveReflection _road = LiveReflection.Floor(new(0, 0, -3), new(40, .03f, 4));
```

`LiveReflection.Floor` is for a level floor or still water that people look at closely. It does not draw a cube. It draws the world above the floor once, as the camera sees it upside down. The reflection is then as sharp and as complete as the world itself, and it is always current. Use a cube for everything else: walls, cars, waves and scattered puddles at different heights.

- `center` lies on the floor. Its height is the height of the mirror. What lies lower is left out. A kerb or a puddle that stands higher would cover the reflection from below, so give it a mirror of its own.
- `extents` limits the surfaces that reflect it. Keep Y small, so that a step does not show the mirror of the floor beside it. `blend` works to the sides only.
- `size` is 256, 512, 1024 (default) or 2048 pixels along each edge of the picture. The picture covers the view of the camera, whatever its shape.

Only surfaces that face up reflect it. Their normals may tilt a little, as between slabs or on moving water, and the reflection follows them. Roughness blurs it, more so for things that are far from the floor. A mirror covers screen reflections, because it knows more. It does not count for the budget, and rests when its box is out of view, when the camera is below the floor and for orthographic cameras. Camera views do not show it.

Set `Every` to 2 to draw a mirror in every second frame only (up to 4). In between the last picture stays, and each surface finds its place in it for the camera of now, so a mirror of still things does not lag when the camera walks or turns. Only what moves is a frame late. The picture then covers 6 percent more than the view, for what comes in at the edges when the camera turns. All mirrors in view rest together, by the smallest `Every` among them.

A mirror costs one more camera with the draws, shadows and lights of the main one, at `size` × `size` pixels, and one blur of its picture. It takes 19 bytes for each pixel, plus 11 in the environment image, and shares its depth and color targets with other mirrors of the same size.

### Budget and age

`Scene.LiveReflectionBudget` is the most faces that one frame draws, six by default.

Each face keeps a picture of what stands still, and draws what moves over a copy of it. A batch stands still when it has the same mesh, instances, passes and layers as in the frame before. [Skinned](animation.md) meshes, dynamic instances and changing vertices always count as moving. Every frame, one turn of the budget draws the scenery of the face whose scenery is oldest. The other turns go to faces with changes, longest wait first.

- With `budget` turns and `faces` faces in which something moves, a reflection of it is at most `faces / (budget - 1)` frames old, rounded up. With one probe and the default budget it is always current. With a budget of 3, it is at most three frames old.
- When something still is removed or starts to move, its faces count as changed in the same frame.
- Other changes to scenery, such as light that changes or a [surface shader](surface-shaders.md) that moves vertices, arrive with the scenery turn: within 6 frames with one probe, and 24 with four.
- A probe whose box no camera sees waits and costs nothing. It catches up when its box comes into view.

After `ResetHistory()`, which the templates call after a replay seek, the next frame draws every face, whatever the budget. A seek then shows the picture that playing shows, as long as the budget kept the reflections current. With 4x MSAA a few pixels at edges can differ, because a kept picture holds one color for each pixel.

### How it finds the reflection

A plain cube map places everything at one distance. Live reflections also keep distances. The lit shader follows the mirror ray through them, so a car is reflected where it stands and touches the ground at its wheels. The probe sees only one side of a thing. The shader assumes that things are about as deep as they are wide, up to a meter, and shows the visible side for the hidden one. Reflections in rough surfaces read blurred pictures, and are sharper close to the thing they show.

The pixels of a probe are larger than those of the picture, so edges in a mirror-like surface look soft or show steps. Use a mirror for a floor that must be sharp. Nothing is known about what a thing hides from the probe. A ray that ends there shows a blurred picture of what is beside the thing.

For a floor that people see from one side, place the center low over the floor on the side of the camera. It then sees things from below, as the floor does, and little hides behind them.

### Cost

Scenes without live reflections run the same programs as before and draw nothing for them.

A frame draws its faces like small [camera views](camera-views.md), with draws only for batches that a face sees. Each frame that draws a face also blurs that probe once in a compute pass. Lit pixels inside a box take up to 56 steps through the distances, most of them where the ray comes close to something, and read the pictures twice. Outside the boxes a pixel pays only a comparison.

One probe takes 3.3 MB at size 128 without MSAA and HDR, plus 1.4 MB in the environment image. `NativeHost.LiveReflectionBytes` and the profile's `liveReflections.bytes` report the first number. `LiveReflectionFaces` and `LiveReflectionAge` report the faces of the last frame and the age of the oldest one. The browser profile has them as `liveReflections` with `probes`, `faces`, `scenery`, `age` and `bytes`.

## How it is drawn

The render graph adds an `Occlusion` stage (ID 10). Both features need the camera depth prepass, so the `Depth` stage runs when either is set. SSR also turns on post-processing.

1. **Occlusion.** After `Depth`, a full-screen pass rebuilds each pixel's position and normal from the camera depth. It tests a fixed hemisphere of points, rotated by a 4 × 4 pattern, against the depth buffer and fades occluders that are farther than the radius. A second pass averages each 4 × 4 block with depth-aware weights, which removes the pattern. The `AmbientOcclusion` resource is read only by the opaque pass. Glass, camera views and the transparent pass keep their own ambient term.
2. **Probes.** Probe maps are stacked below the scene environment in one atlas, eight rows per map, uploaded once per set of maps. Each lit pixel weighs the probes in list order: a probe's weight is one inside its box by at least `Blend` meters, falls linearly to zero at its faces and takes only what earlier probes left. The remainder goes to `Scene.Environment`. Reflection rays are box-projected, so the map is read where the ray leaves the box, not along the ray from the capture point. Diffuse irradiance uses the same weights.
3. **Screen reflections.** The opaque and transparent lit shaders march the mirror direction through the camera depth prepass in quadratically growing steps, then refine the hit with six bisection steps. The hit is shaded from the previous frame's world color, reprojected with the previous camera, and blurred for rough surfaces. Confidence falls near the screen edge, with ray length, with roughness and for rays that point toward the camera. The rest comes from the live reflection, probe and environment result.
4. **Live reflections.** The `Views` stage draws the chosen faces after the shadow maps, with the scene's own programs. A full-screen pass turns each face into linear light and inverse distance. A compute program writes the sharp picture and five blurred ones, one for each step of 0.2 in roughness, and a copy places them in the environment atlas. The mirror of a floor is drawn the same way, from below the floor with the near plane in the floor. It is upside down in the world and in the picture, so triangles keep their front. Its blurred pictures halve in size down to 8 pixels. It is drawn without the jitter of TAA, and each pixel finds the same place in it in every frame, because TAA cannot follow what moves inside a reflection.

The previous frame's world color is copied at the start of post-processing, before tone mapping, so reflections stay in the world's HDR range. The camera depth prepass alternates between two images, so each frame also has the previous depth.

### Fallback

A ray falls back to the live reflections, then the probes and then the environment when it:

- leaves the screen or reaches `MaxDistance` without a hit,
- passes behind geometry by more than `Thickness`,
- lands on a surface that the previous frame did not see. The hit's reprojected depth is compared with the previous depth, so a pillar that just moved does not leave its old reflection behind.

### Reset the history

Hosts reset the reflection history on the first frame, a new output size or fixed scale, a change between HDR and RGBA8 storage, a camera cut (`Scene.CameraShot`), a call to `NativeHost.ResetHistory()` or `WebRenderer.ResetHistory()`, a change of reflection settings and a failed frame. A reset frame draws exactly as it would without SSR, with probes and the environment only, and tracing resumes on the next frame. When [dynamic resolution](dynamic-resolution.md) moves the scale, tracing continues with the previous frame at its old size. The desktop and web templates already call `ResetHistory()` after a replay seek. `NativeHost.ReflectionResets` and `ReflectionResetReason` report the count and the last reason (`start`, `resize`, `format`, `cut`, `request`, `settings` or `failure`), as do `WebRenderer.ReflectionResets` and `ReflectionResetReason`.

## Check the status

`NativeHost.OcclusionStatus` reads `off` or `active`. `NativeHost.ReflectionStatus` reads `off`, `active` or `reset`, where `reset` is a frame drawn without history. `ReflectionProbes`, `ReflectionSteps` and `OcclusionSamples` give what the last frame used. The browser profile reports the same values as `occlusionStatus`, `reflectionStatus`, `reflectionProbes`, `reflectionSteps`, `occlusionSamples` and `reflectionBytes`. `mantis check` reports `reflections["3d"]` with the occlusion, screen reflection and probe settings, or null. Native benchmark receipts include `occlusionStatus`, `reflectionStatus` and `reflectionResets`. Desktop `FrameTimings` include `OcclusionMs`.

## Cost

Occlusion tests 8–16 depth samples per pixel and blurs 16 more. `HalfResolution` tests them for a quarter of the pixels. Reflections add up to 64 depth tests and six refinements per lit pixel that traces, and probes add one or two atlas reads per probe in reach. Memory per pixel is two RGBA8 occlusion images (8 bytes), plus a history copy in the world format and a second 32-bit depth for reflections (12 bytes with HDR, 8 without). A 1920 × 1080 HDR frame with both adds about 41 MB, which `NativeHost.TargetBytes` and the profile's `textures.targetBytes` include. Each probe adds one environment map to the atlas. Hardware timings are not measured yet.

## Verify

```sh
dotnet run tests/reflections-smoke.cs
dotnet run tests/live-reflections-smoke.cs
```

The [reflection test](../tests/reflections-smoke.cs) draws a [fixture](../tests/reflections-fixture.cs) on the desktop and in the browser at review and cinematic quality: a red lamp post on a mirror or wet stone floor in front of a wall with a glass pane, a gray block for contact occlusion, and a metal panel where a warm and a cool probe meet. It checks:

- Contact darkening on the floor beside the block, and that open floor, the block's top and the wall change by at most 2/255.
- A one-pixel rail over a dark contact stays within 1/255 of its unoccluded color at half resolution.
- That the traced reflection of the lamp post covers at least 60% of its mirrored silhouette below the post, with no red outside it and none without tracing.
- The offscreen fallback: with the post above the screen edge the floor shows the probe and environment, equal to a frame without SSR.
- Disocclusion: after an occluder moves, revealed pixels show the fallback, not the old object, and trace again on the next frame.
- Resets: the first SSR frame in SDR and HDR, the first frame with the post offscreen, and a replay seek with `ResetHistory()` (reason `request`) draw within 1/255 of the same frame without SSR. The traced frames after them report `active`.
- A probe transition: nine positions across the blend band must match the linear blend of the two probes within 0.02.
- HDR history, and a six-frame pan across wet stone with TAA, AO, SSR and probes together. The desktop and browser must agree on every shot within 12/255 at the 99th percentile.

The [live reflection test](../tests/live-reflections-smoke.cs) draws a red car and a green person that pass a polished floor and a puddle, on the desktop and in the browser at review quality. It checks:

- That both reflections cover the place of the mirrored world, with the pair in the picture, after the camera has turned away from it, with HDR and with screen reflections.
- That a frame after `ResetHistory()` matches the frame that playing drew.
- That no reflection is older than the bound above with a budget of 3, and that it catches up when the pair stops.
- That a removed car, person or post leaves the reflection in the same frame.
- That mirrors of the floor and the water cover the same places, and stand still under TAA while the world stands still.
- That frames without a live reflection have none of its work in the profile.

[`LiveReflectionTests`](../tests/Mantis.Tests/LiveReflectionTests.cs) cover its plan, validation, cameras and room in the atlas. [`ReflectionTests`](../tests/Mantis.Tests/ReflectionTests.cs) cover plans, validation, probe weights, box projection, the atlas, history resets and the uniform layout.

## Limitations

- A `ReflectionProbe` uses a prepared map and does not see moving objects. Use a `LiveReflection` for those.
- A live reflection shows what the draw list holds. A game that leaves out what is behind the camera also leaves it out of the reflection. [`StaticGeometry`, `LodGroup`](visibility.md), voxels and terrain tiles keep what a live reflection in view shows, if it is in the scene before their `AppendVisible`. [Terrain foliage](terrain.md) does not.
- Live reflections leave out fog, clouds and light shafts, first-person batches and the interface. Reflecting surfaces inside them show the probes and the environment.
- Things that the center of a live reflection cannot see are missing from it, such as the back of a parked car. Place the center where it sees what matters.
- With [split screen](split-screen.md), each pane draws its own live reflections.
- Screen reflections show the previous frame, so a fast object reflects one frame late.
- SSR sees only what the camera depth prepass sees: the back of an object, anything offscreen and anything behind the glass is the fallback.
- Only lit PBR surfaces reflect and receive occlusion. Camera views draw without either.
- Metal shaders are generated with SPIRV-Cross and have not been run on Apple hardware.
