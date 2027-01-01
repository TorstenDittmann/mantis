# Fog, light shafts and clouds

[Render plan](render-graph.md) · [Sun shadows](sun-shadows.md) · [Local lights](local-lights.md) · [HDR](hdr.md) · [Day and night](day-night.md) · [Doorway test](../tests/atmosphere-smoke.cs) · [Room test](../tests/fog-box-smoke.cs) · [Cloud test](../tests/clouds-smoke.cs)

Sunlight through a doorway lights a beam of fog on the far side of the wall. Fog in the wall's shadow is lit only by the sky. `Scene.Atmosphere` adds this light to a lit scene. It also adds local smoke, glows around lanterns, and a moving cloud layer that shadows the ground and the fog.

[![Fog lit by the sun through a doorway, under moving cloud shadows](atmosphere.jpg)](../tests/atmosphere-fixture.cs)

## Add fog to a scene

Start with a lit scene and its camera. Cascaded [sun shadows](sun-shadows.md) are optional. The fog uses the cascades when they are set, and the single map in `Lighting.LightViewProjection` otherwise.

```csharp
scene.Atmosphere = new Atmosphere
{
    Density = .06f, Height = 0, Falloff = .2f,
    Anisotropy = .5f, Ambient = new(.02f, .02f, .025f), Distance = 40,
    Volumes = [new FogVolume(new(-2, 1.2f, 3), 1.4f, 1.5f, new(.6f, .6f, .6f)) { Drift = new(0, .4f, .1f) }],
    Clouds = new CloudLayer { Coverage = .5f, Towers = .5f, Wind = new(12, 4) }
};
```

Set `Lighting.Haze.W` to zero when you use the atmosphere. Otherwise surfaces receive the old haze as well as the fog.

| Setting | Default | Effect |
| --- | ---: | --- |
| `Density` | 0.02 | Extinction per world unit at `Height`. Zero leaves only the volumes and clouds. |
| `Height` | 0 | Height with full density. Fog below it keeps that density. |
| `Falloff` | 0.12 | Exponential density falloff per unit above `Height`. Zero gives uniform fog. |
| `Albedo` | (0.9, 0.92, 0.95) | Share of extinguished light that is scattered, per channel. |
| `Anisotropy` | 0.55 | Henyey-Greenstein asymmetry in [-0.9, 0.9]. Positive values brighten fog when the camera looks toward a light. |
| `SunIntensity` | 1 | Scale for scattered sunlight, on top of the color in `Scene.SunLight`. Zero removes light shafts. A scene whose sun direction is zero scatters no sunlight either. |
| `Ambient` | (0.05, 0.06, 0.075) | Unshadowed linear sky light scattered in every direction. |
| `LocalLights` | 1 | Scale for scattered point and spot lights, times the `Scatter` of [each light](local-lights.md#choose-intensity-range-and-cone). |
| `Distance` | 80 | Longest marched path. Surfaces and sky beyond it get the fog of this distance. |
| `Steps` | 0 | Samples per pixel. Zero uses the quality tier: 12 for review, 24 for standard and auto, 48 for cinematic. |
| `HalfResolution` | false | One ray for each 2 x 2 pixels instead of one for every pixel, for about a quarter of the samples. See [Half resolution](#half-resolution). |
| `Volumes` | none | Up to 1,024 spheres of smoke and [boxes of dust](#fill-a-room-with-dust). A frame draws the eight that matter most. |
| `Clouds` | null | A layer of [clouds](#clouds). |

Cloud shadows reach every lit surface, including camera views and [surface shaders](surface-shaders.md), even where no fog is visible.

All motion follows `Lighting.EyeTime.W`. Pass the tick's game time, not a wall clock, and a seek shows the same clouds and smoke.

## Fill a room with dust

A `FogVolume` is a sphere of smoke whose density fades to zero at its radius. `FogVolume.Box` makes a box, which can fill a room up to its walls:

```csharp
var dust = FogVolume.Box(center: new(0, 1.5f, -3), halfExtents: new(3, 1.5f, 3),
    density: .25f, albedo: new(.9f, .8f, .7f), softness: .3f) with
{
    Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .4f)
};
scene.Atmosphere = new Atmosphere { Density = .01f, Volumes = [dust] };
```

The box adds nothing outside its faces, so dust does not reach the street or the next room. The density rises from zero over `softness` units inside each face. Make the box as large as the room, or push a face into the wall by the softness to keep the dust dense up to that wall. Sunlight through a window draws shafts in it, because every sample looks up the sun's shadow map. A lamp with a shadow [does the same](#lamps-behind-walls).

| Setting | Sphere | Box | Effect |
| --- | --- | --- | --- |
| `Billows` | 1 | 0 | How uneven the density is, from even air to smoke. |
| `Drift` | (0, 0.3, 0) | (0, 0.3, 0) | Movement of the billows in units per second. |
| `Rotation` | unused | none | Turns the box around its center. |
| `Softness` | unused | 0.25 | Distance inside each face over which the density rises. Zero gives hard faces. |

Walking through a door does not pop. The fog a ray crosses grows with its length inside the box, and the samples move with it.

**More than eight volumes.** List every dusty room of a village and let each frame choose. Volumes rank by size on screen and by how much they hide, and the one around the eye comes first. A volume near the limit fades with its rank. The choice depends only on the frame, so a seek shows the same fog. Volumes outside the view or beyond `Distance` are not drawn. Those just outside the view can still hold a place, as with [shadows](local-lights.md#budget-shadows), so a frame may draw fewer than eight. Two volumes that rank exactly the same with room for one both fade out.

## Lay mist on the ground

`Atmosphere.Mist` draws mist that fills hollows and leaves ridges free. A `GroundMist` says where it lies: the height of its surface and an amount for each point of a square grid. Make it once for a level. A `MistLayer` says how it looks in one frame.

```csharp
// Points two units apart. Hollows narrower than about 40 units fill, and level land gets .5 units.
var ground = GroundMist.Over(land.Height, corner: new(-256, -256), spacing: 2, side: 256, reach: 40, depth: .5f);

scene.Atmosphere = new Atmosphere
{
    Mist = new MistLayer(ground)
    {
        Density = .12f, Travel = wind * seconds, Churn = seconds * .03f,
        Wakes = [new(player, playerEarlier, radius: 1.5f)]
    }
};
```

- `Rise` lifts and sinks the whole surface, so mist can climb at dusk and thin out by day.
- `Billows` tears the sheet into banks and wisps. With zero the mist is even, and `DensityAt` returns its exact density.
- `Travel` and `Churn` move the billows. Give the distance, not the speed, so that a seek shows the same mist and a change of wind moves nothing at once.
- Up to six `Wakes` part the mist around bodies. It closes again along the line to where the body has been.
- Outside its grid there is no mist. Let the amount fall to zero at the border.

Mist takes the steps of the fog, and it reads its map and two layers of noise at each step below its surface.

## How it is drawn

The plan adds `Atmosphere`, which runs after transparent draws and before post-processing. It reads the camera depth, which the opaque pass provides, or the `Depth` prepass when contact shadows, occlusion or reflections need one anyway. One full-screen triangle marches each view ray from the eye to that depth or to `Distance`. Each sample adds the fog, the volumes, sunlight from the shadow map, cloud transmittance, sky light and the local lights listed in the pixel's light cluster. Light scattered over a step is integrated against that step's extinction. The pass blends `world × transmittance + scattered light` over the world.

A room is short next to `Distance`, so evenly spaced samples would mostly miss it. When a ray crosses boxes, up to half its samples go between the first box it enters and the last one it leaves. The step count does not change. Rays that cross no box keep even steps.

A screen-locked dither offsets the first sample of each pixel. A still camera sees the same offsets every frame, so fog does not flicker. Neighboring pixels cover the gaps between steps, which leaves fine grain at 12 steps instead of bands. With [temporal anti-aliasing](temporal-antialiasing.md) the offset moves by eighths of a step from frame to frame, so the grain averages away. The sun's shadow and the cloud shadow are only looked up when sunlight reaches the fog, so a scene with `SunIntensity` 0 does not pay for them.

### Clouds

[![Clouds at noon, at sunset, in a storm and from above](clouds.jpg)](../tests/clouds-fixture.cs)

Clouds have a shape in all three dimensions. Sunlight passes through them, so edges near the sun shine and thick bases turn gray. They cast shadows on the ground, on themselves and in the fog. Mountains can reach into them, and a camera can fly through and above them.

| `CloudLayer` | Default | Meaning |
| --- | ---: | --- |
| `Coverage` | 0.5 | Share of the ground that lies under clouds, from 0 to 1. |
| `Towers` | 0.4 | Growth, from 0 for a low, flat sheet to 1 for storm clouds that rise through the whole layer. |
| `Base` | 600 | Height of the undersides. |
| `Thickness` | 600 | Height of the layer above `Base`. |
| `FeatureSize` | 800 | Width of the largest clouds. |
| `Density` | 0.03 | Extinction per world unit inside a cloud. |
| `Wind` | (12, 4) | Movement on X and Z in units per second. |
| `Travel` | null | How far the clouds have moved. Null means `Wind` times the time. |
| `Shadow` | 1 | How much clouds dim direct sunlight, from 0 to 1. |
| `Strokes` | 0 | Width in radians of the brush strokes that the clouds are painted with, from 0.001 to 0.2. Zero draws them as they are. |

The defaults suit a world where one unit is a meter. For a small world, scale `Base`, `Thickness` and `FeatureSize` together, and divide `Density` by the same factor.

[`DaySky`](day-night.md) gives the clouds the light of the hour, and the [weather](weather.md#clouds) sets their cover, growth and path.

A change of `Wind` alone moves the whole sky at once, because the default travel is wind times time. Use [`WeatherTimeline.Clouds`](weather.md#clouds) for wind that changes, or set `Travel` yourself.

Prepare your project again before you use clouds. A surface prepared by an older SDK cannot show their shadows, and the frame then names the surface to prepare.

### Lamps behind walls

A [local light](local-lights.md) made with `shadows: true` lights only the air it can see. A lantern behind a grate or a door left ajar draws shafts, and the air in the next room stays dark. Fog, dust in a `FogVolume` and falling rain and snow all read the lamp's own [shadow map](local-lights.md#budget-shadows), so there is nothing to turn on and no map to draw twice.

A lamp without `Shadows` still shines through walls into the fog. Turn its shadow on, or give it a low [`Scatter`](local-lights.md#choose-intensity-range-and-cone). The same goes for a lamp that the shadow budget leaves out. Its shadow in the fog fades together with the one on the ground.

### Steps and grain

The glow of [local lights](local-lights.md) in the fog needs no steps. Each lamp near the ray is summed on its own with five samples, spread by the angle at which the lamp sees the ray, so its halo is smooth at any step count. A lamp with a shadow takes another 8 to 40 samples, more with more `Steps`, to find which part of the ray it lights. Low step counts show as grain at the edges of its shafts. Without sunlight and volumes, sky light needs no steps either, and `Steps` has no effect. Shelters from rain and snow still need steps for the haze. Lamps light `Volumes` at every step, and there few steps show as grain close to a lamp.

The renderer tests up to 64 lamps directly. For larger lists it walks the distance slices of each screen tile when the grid is sparse or has lost entries to overflow. If a complete grid averages more assignments per tile than there are lamps, the renderer can skip repeated visits by testing each lamp once. For perspective views it first checks which lamps can reach each tile’s cone of rays. When that rules out at least a quarter of the tests, the fog shader reads a bit mask per tile. Otherwise it tests the whole list directly.

The masks follow the cluster indices in the same light texture. Each group of 96 lamps costs 144 RGBA32F texels (2,304 bytes before row padding). If there is no space the direct path still works. The masks keep scene order and the original indices into the shadow atlas and smoke maps. They add no draw or compute pass. The surface, precipitation and volume shaders still use their distance slices.

For a fixed view with sparse, dense and truncated lists, run `dotnet run tests/fog-lights.cs -c Release -- artifacts/fog-lights 320 120 3`. The last three arguments set the width, measured frames and trials. The [probe](../tests/fog-lights.cs) records a PNG and timings for each case. The truncated case deliberately saturates every cluster and ends its march in the first slice. Read [frame traces](frame-traces.md) for the GPU split. The light build time includes mask construction, and the light upload byte count includes row padding.

Clouds take their own steps, 24 plus twice `Steps` across the layer, and four times shorter ones inside a cloud. A short way through the layer, to a hill inside it for example, takes fewer: none is shorter than the density and the size of the clouds need. They fade into the sky with distance.

An HDR world adds linear light before exposure and grading. An 8-bit world holds display colors, so the fog blends as a display color, like the old haze. Its strength is one minus the transmittance.

### Half resolution

`HalfResolution` marches one ray for each 2 x 2 pixels into a half-size RGBA16F image. The pass over the world then blends the four rays around each pixel. A ray counts when little fog lies between its end and the pixel's own surface, so a tree in front of far mountains keeps a sharp edge. A pixel that no ray fits, such as a thin twig, is marched on its own. Rays on both sides of the edge of a fog box are never blended, so no dust leaks past a wall. Rain and snow are drawn at full resolution. Clouds are always drawn at half resolution, except where a hill or a building stands inside them.

Without volumes the pass first tries 4 x 4 rays with the weights of a cubic spline, which hides the grain of long steps, and falls back to four where too few of them fit. Rays that end behind thick fog count even when their length differs.

Edges of light shafts and of lamp beams get about two pixels softer, and the grain between steps gets finer. Use it for wide, soft fog at 1080p and above. Hosts without RGBA16F targets march every pixel. `AtmosphereHalfResolution` on the host says whether the last frame used it.

## Limits

- The fog stops at the camera depth. Without a prepass that is the opaque pass's depth, so every batch flagged `Color` counts. With a prepass, an atmosphere makes it draw every batch flagged `Color` except smoke and sky surfaces, so those batches also cast [contact shadows](sun-shadows.md#contact-shadows) while the atmosphere is on.
- Transparent surfaces receive fog for the opaque surface behind them. Effects from the accumulation layer can [take the fog at their own distance](accumulation.md#stand-in-fog).
- A lamp without a shadow lights the fog behind walls. Spotlight cones and [lamp patterns](local-lights.md#shape-the-light-of-a-lamp) are always respected.
- The fog's own volumes cast no shadows. [Smoke made of particles](fire-and-smoke.md#let-smoke-cast-shadows) can.
- Camera views do not draw the atmosphere. Their surfaces still receive cloud shadows.
- The scene has one cloud layer. It repeats, but only after many clouds.
- Clouds are not in [reflections](reflections.md), and they have no motion vectors.
- The map of cloud shadows covers about 18 times `FeatureSize` around the camera. Further out, the ground gets the average light.
- Cloud shadows fade out as the sun nears the horizon. The moon casts them too while it is the light of the scene.
- Native Metal shaders were generated but not run on Apple hardware.

## Cost

Each sample takes one shadow map tap. Cloud shadows add one read of their map, a volume with billows adds two and a local light adds one record read inside a volume, and one shadow map tap if it has a shadow. Outside volumes a lamp with a shadow takes 4 + `Steps` / 2 taps for each pixel it can reach, but no fewer than 8 and no more than 40. The march runs at full resolution unless `HalfResolution` is set.

Median frame times at 1280 × 720 for the [doorway](../tests/atmosphere-fixture.cs) on llvmpipe 20.1 (software Vulkan, review quality, cascades), measured on the earlier SDL host:

| Steps | Frame | Atmosphere |
| ---: | ---: | ---: |
| none | 43 ms | 0 |
| 12 | 110 ms | +67 ms |
| 24 | 149 ms | +106 ms |
| 48 | 292 ms | +249 ms |

A smoke volume with a lantern doubled the 48-step frame to 589 ms. These are software renderer times. They show the relative cost of each tier, not hardware performance. The browser profile reports the pass as `passes.atmosphere`, and the desktop host reports it as `AtmosphereMs`. Read `atmosphereSteps` in a browser profile or `NativeHost.AtmosphereSteps` for the step count in use.

## Verify

`AtmosphereTests` cover the plan, validation, the uniform layout and the choice among many volumes. The [doorway test](../tests/atmosphere-smoke.cs) renders a wall with a sunlit doorway on the desktop and in the browser. It integrates the same fog for every pixel on the CPU, with 600 samples and analytic occlusion by the wall, and composes it over the host's own fog-free frame. It compares 4 × 4 blocks at 12, 24 and 48 steps, without sunlight and with the single map. It holds half resolution to the same reference and compares it with full resolution pixel by pixel. It integrates a lamp and a spotlight on the CPU and compares every pixel. It checks that temporal anti-aliasing reduces the grid of steps in a lamp inside a volume. It then checks the shafts, cloud shadows and their motion, exact repeats, smoke, a lantern, scenes without a sun direction, HDR and desktop against browser, and prints the median frame time for each tier.

The [cloud test](../tests/clouds-smoke.cs) draws hills under clouds at noon, at sunset and in a storm. It looks down from the direction of the sun to check that each cloud covers its own shadow. It also checks the cover, the movement between two ticks and over a minute, exact repeats after a seek, lightning, and views from above and inside the layer, all on the desktop and in the browser.

```sh
dotnet run tests/atmosphere-smoke.cs -- --out artifacts/atmosphere
dotnet run tests/fog-box-smoke.cs -- --out artifacts/fog-box
dotnet run tests/ground-mist-smoke.cs -- --out artifacts/ground-mist
```

The [room test](../tests/fog-box-smoke.cs) fills a turned room with dust and compares it with its own CPU reference at 12, 24 and 48 steps. It checks that no pixel changes next door or beside the door on the street, and follows the fog over 51 steps of a walk through the door.

The [mist test](../tests/ground-mist-smoke.cs) compares mist over a floor with a CPU reference, with and without a body that parts it. It checks that nothing changes where no mist lies, that billows travel and that a repeat draws the same picture.

They need the .NET SDK with the WebAssembly packs, and a Vulkan driver; the first run restores Playwright and needs Chromium.
