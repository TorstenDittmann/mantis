# Light a courtyard

[Lamplighter](../samples/Lamplighter) moves an amber point source with a swinging lantern. A blue spotlight illuminates the stone arch. The moon remains visible when the lanterns go dark. The film keeps the exposure fixed, so you can see how each light affects the same surfaces.

## Place lights in a scene

Start with a scene that has [lighting and PBR materials](materials.md#start-with-constant-factors). Each light uses the same world units as the meshes. Local lights work with both the default RGBA8 path and [HDR](hdr.md).

```csharp
var lamp = new Vector3(-1, 2, 0);
var source = new Vector3(3, 4, 2);
var door = new Vector3(2, 1, -3);

scene.LocalLights = [
    LocalLight.Point(lamp, new Vector3(24, 10, 2), 6, shadows: true),
    LocalLight.Spot(source, new Vector3(12, 40, 90), 10,
        door - source, .2f, .45f, shadows: true)
];
```

Keep the array for subsequent frames. Assign lights **before** selecting static, voxel or distance-based geometry. The selection code retains casters inside the sunlight volume or overlapping a shadowed local source's range, including objects outside the camera.

```csharp
scene.LocalLights[0] = scene.LocalLights[0] with { Position = newPosition };
scene.LocalLights[1] = scene.LocalLights[1] with { Intensity = Vector3.Zero };
```

The second line switches off the spotlight. A scene accepts up to 1,024 local lights, and any of them may ask for a shadow. [The budget](#budget-shadows) decides which ones get it. Shadows default to off. An empty array is the default. Only PBR surfaces receive local lighting. The legacy flash and non-PBR surface effects keep their existing behavior.

Two more values set how a light looks rather than how far it reaches:

```csharp
scene.LocalLights[0] = scene.LocalLights[0] with { Scatter = .05f, Specular = 0 };
```

`Scatter` is its share in the fog and `Specular` the strength of its highlight. Both are 1 by default. See [intensity, range and cone](#choose-intensity-range-and-cone).

## Light many lamps

Every lamp, strip segment and sign can be its own `LocalLight`. Each frame the host sorts the lights into a clustered grid: 16 × 9 screen tiles times 24 distance slices from the eye, spaced exponentially out to the farthest lit point. A pixel only evaluates the lights listed for its cluster, so a hall of a hundred small lamps costs a few lights per pixel rather than a hundred. Lights with zero intensity or outside the view are skipped. With a perspective camera the host also trims each light to the tile cones its sphere can reach. The light records and cluster lists travel to the GPU as one RGBA32F texture, 256 texels wide, uploaded every lit frame on the desktop and in the browser.

Keep ranges tight. Per-pixel work grows with how many ranges overlap there, not with the scene total. Model a strip as a row of short-range point lights. Let every lamp that should cast ask for a shadow, and set the budget to what the scene can afford.

The cluster lists may fill at most 2,048 rows of the light texture, a texture height every supported device allows. That holds about two million light-cluster pairs, far more than tight ranges need. If a frame needs more, every list is cut to the same length and keeps its lowest light indices, so put the lights that matter first. The cut pairs are reported as overflow, and pixels in those clusters miss some light.

Each frame reports its clusters. On the desktop read `NativeHost.LocalLightCount`, `VisibleLocalLights`, `LocalLightAssignments`, `PeakClusterLights`, `LocalLightOverflow`, `LocalLightBytes` and `LocalLightBuildMs`. The [native benchmark and browser profile](render-profiling.md#inspect-one-frame) carry the same values under `localLights`.

| Field | Meaning |
| --- | --- |
| `count` | Lights in the scene, lit or not |
| `visible` | Lights with nonzero intensity whose range reaches the view |
| `assignments` | Light-cluster pairs kept. Their sum bounds the shading work |
| `peakPerCluster` | The longest list before any cut, the most lights a single pixel can loop over |
| `overflow` | Pairs cut to fit the texture. Zero unless ranges are very wide |
| `bytes` | Light records and cluster lists uploaded this frame |
| `buildMs` | CPU time to assign lights to clusters, included in submission time |

## Walk a route past hundreds of lamps

[Gaslight](../samples/Gaslight) walks a night market lit by 888 lamps, rises on a crane and ends high above the street, with 337 to 854 lamps in view. Four swinging gate lanterns update up to 24 shadow faces every frame. Benchmark the whole route on the device you want to measure:

```sh
mantis benchmark --project samples/Gaslight --quality review --tick 0 --frames 1199 --width 1920 --height 1080
```

`measurements.localLights` summarizes the route: mean `buildMs`, the most `visible` lamps, the most `assignments`, the longest list and `overflowFrames`. Neither host reports GPU pass time yet: `gpuStatus` is `unavailable`.

The [route test](../tests/light-route-smoke.cs) draws nine route frames and a deliberate overflow frame over a bare floor on the desktop and in the browser. It adds every lamp at each sampled floor pixel without clusters and requires both hosts to match that sum within 3/255. The overflow frame must differ from the sum, which shows the comparison can see missing light. Run it with `--hardware` on a machine with a GPU to use the default Vulkan or Metal device and a hardware browser. `--out DIR` keeps the frames and a `route.json` report.

On software Vulkan (llvmpipe) at 320 × 180 the whole route took a median of 19.3 ms per frame. Building the clusters took 3.0 ms on average, and the longest list held 169 lamps. These are software renderer times from the earlier SDL and WebGL hosts. Neither measured GPU time, and their timings say nothing about hardware. After the first frame, WebAssembly built the same clusters in 7–29 ms per frame in Chromium, so on the web the CPU cost of clustering is significant at this scale.

## Choose intensity, range and cone

- Intensity is a nonnegative linear RGB vector. At distance `d` and range `r`, irradiance before incidence and visibility scales with `max(0, 1 - (d/r)^4)^2 / max(d², 0.0001)`. Range must be at least 0.01. A fragment at the light center has no defined direction and receives no contribution.
- A spotlight points outward from its source. Its direction is normalized when packing uniforms. The two angles are half angles in radians, with `0 ≤ inner < outer < π/2`. The cone fades smoothly between the cosines of the two angles.
- `Specular` scales the light's highlight and leaves its diffuse light alone. It is 1 by default. Set it to 0 for lamps and fires whose reflection should not glint on every wet cobble. Metals have no diffuse light, so a light with `Specular = 0` does not show on them.
- `Scatter` scales the light in [fog](atmosphere.md), on top of `Atmosphere.LocalLights`. It is 1 by default. A lamp in a room can use 0.05 while the street lamps outside keep their glow. It also scales the light on falling rain and snow.
- The same metallic-roughness response applies to sunlight and local illumination. `SunExposure.W` scales their sum, ambient and emission, so [dim the sun with `Scene.SunLight`](materials.md#dim-the-sun-or-moon) instead. Use `Scene.HdrExposure` for manual exposure before tone mapping.

## Carry a beam further

A light fades with the square of the distance, as light does. `Falloff` sets another power, from 0 to 4:

```csharp
var torch = LocalLight.Spot(chest, new Vector3(9, 8, 6), 45, ahead, .12f, .4f, shadows: true) with { Falloff = 1 };
```

Two is the default. At 1 the light at 40 meters is 1/40 of that at one meter instead of 1/1600, and at 0 the beam stays even until the range fades it out. The light one unit from the source is the same for all, so lower `Falloff` first and leave the intensity alone. The fog and bounced light follow it.

A shadowed light hundreds of units away needs `Near`, the distance below which nothing casts its shadow. Set it just short of the first caster, so that the shadow stays fine enough in depth. [Lightning bolts](weather.md#lightning-bolts) do this.

## Put a light inside its lamp

A light in the middle of a flame or a glass is shut in by it: the mesh casts the shadow, and nothing around is lit. Give the flame and the glass a layer of their own and leave it out of `ShadowLayers`, as shown [below](#choose-what-a-light-reaches). Someone who stands right next to a lamp gets very bright, because the light grows with the square of the distance. Put the light a little above the flame, lower `Falloff`, or give people their own weaker light through `Layers`.

How bright a lamp looks also depends on the exposure. `HdrExposure` is in stops, so 1 doubles the light and 0 leaves it. A `DaySky` sets it from the hour, and an intensity that fits a night scene with a fixed exposure burns white at dusk. Choose the hour first and the lamps after it, or hold the exposure down with [`Frame.Gain`](day-night.md#limits).

## Choose what a light reaches

`Batch.Layers` puts a batch in one or more of sixteen layers, one bit each. Layer 1 is the default. `LocalLight.Layers` says which layers the light reaches, and `LocalLight.ShadowLayers` which layers cast into its shadow. Both are all layers by default.

```csharp
const int World = 1, Soldiers = 2, Wearer = 4;
pose.AddTo(scene, placement, Vector4.One, layers: World | Soldiers);
arms.AddTo(scene, placement, Vector4.One, layers: Wearer);

scene.LocalLights = [
    rim with { Layers = Soldiers },                        // Lights the soldiers and nothing else.
    torch with { ShadowLayers = LocalLight.AllLayers & ~Wearer }  // Passes the arms and the gun of whoever carries it.
];
```

- A batch gets a light, or casts its shadow, if it shares at least one layer with it. So put what a light leaves out in a layer of its own, as the arms are above. The other lamps still light and shade them, because lights take all layers unless told otherwise.
- The sun, the sky and reflections reach every layer.
- Fog, rain, [baked](baked-light.md) and [live](live-light.md) light belong to layer 1. A light without it adds nothing there.
- [Resident scenes](visibility.md#resident-scenes) keep batches of different layers in pages of their own.

## Light with an area

`LocalLight.Area` is a rectangle that shines to one side: a window, a neon sign, a screen or a long tube.

```csharp
LocalLight.Area(sign, new Vector3(6, 1, 3), 12, direction: Vector3.UnitZ, width: 3, height: .6f)
```

Nearby surfaces get soft light from the whole rectangle, and smooth ones mirror its shape. The intensity is that of a small light one unit in front, spread over the rectangle, so a wider light of the same intensity is dimmer per area. `Up` turns the rectangle. The light draws no rectangle of its own, so place a mesh with an emissive material there. A mirror shows the light with the radiance `intensity / (width × height)`, and an emissive color of that value matches it.

- Its shadow starts at the middle of the rectangle and has a hard edge, and it takes six projections of [the budget](#budget-shadows) like a point light.
- `Falloff` applies on top of the shape. The range and the shadow count from the middle.
- The highlight stretches the rectangle to the width of the GGX lobe. It stays within a few percent of the exact one on smooth surfaces. Above a roughness of 0.65 it blends to the highlight of the nearest point, which can be off by a third where the light is large and close.
- In fog the whole rectangle glows, so a lit window has an even haze in front of it and no bright spot. Smoke and walls still shade that haze as if the light came from the middle.
- Live light takes it for a wide spotlight with a soft edge, and hair and skin for a light from its average direction. A light bake samples four points on it.

An area light costs more per pixel than a point light. Use it where the shape shows.

## Shape the light of a lamp

Real lamps are brighter in some directions than in others. A `LampPattern` tells how much light a point light or spotlight sends each way:

```csharp
var slats = LampPattern.FromPicture(atlas, scale: .7f);          // Blinds, a slide or a wire cage
var washer = LampPattern.FromIes(text, "wall-washer");           // A measured lamp from its maker
var beam = LampPattern.FromProfile((down, around) => MathF.Exp(-down * down / .1f));

lamp = LocalLight.Spot(position, color, 12, -Vector3.UnitY, .9f, 1) with { Pattern = slats, Up = Vector3.UnitX };
```

Surfaces, [fog](atmosphere.md), [live light](live-light.md) and [light bakes](baked-light.md) all take it. Make a pattern once while loading and share it between lamps.

- **Pictures** tint and block light. White passes all of it. A spotlight throws the picture along its direction with the top toward `Up`. At `scale: 1` its edges touch the cone and the cone cuts the corners. A point light wears the picture like a lampshade.
- **IES files** hold measurements that lamp makers publish. Mantis reads type C photometry from ANSI/IES LM-63 files, which covers almost all of them. Angle 0 points along `Direction`, and the horizontal angle 0 to `Up`. `Candela` gives the measured peak.
- **Profiles** come from a function of the angle away from the direction and the angle around it, both in radians.
- `Intensity` applies to the brightest direction of a profile and to white in a picture.
- `Direction` also turns a point light with a pattern. It points down when it is zero. Direction and `Up` must not be parallel.
- One scene can show `LampPattern.Limit` (16) different patterns at a time. Each takes 1.6 MB of GPU memory in the light texture, and a lamp with a pattern costs up to two more groups of texture reads per pixel. Area lights take none.
- Far away a pattern fades to a coarser version, so it does not shimmer. Live light uses the average color of a pattern.

A pattern shapes the light inside the cone of a spotlight and does not replace its shadow. Something in front of the lamp still blocks it.

[Lacquer](../samples/Lacquer) has one of each: window blinds, a wire basket, a measured wall washer and the low beam of a headlamp. `dotnet run tests/coat-pattern-flare-smoke.cs` compares floors and fog below such lamps with a calculated picture.

## Budget shadows

A spotlight's shadow takes one projection and a point light's takes six. `Scene.LocalShadowBudget` caps the projections of a frame. The default is 24, enough for four point lights or 24 spotlights, and the most is `LocalLight.ShadowFaceLimit`, 96. Lights over the budget still light the scene without a shadow.

```csharp
scene.LocalLights = [.. lamps.Select(l => LocalLight.Point(l.Position, l.Color, 7, shadows: true))];
scene.LocalShadowBudget = 48;
```

**Who gets a shadow.** Each frame ranks the lights that ask by brightness and by size on screen, so near, strong and far-reaching lights win. Lights outside the view rank lower the further out they lie, and take no tiles. They still hold some of the budget, because freeing it at once would pop another shadow while the camera turns. A frame can therefore draw fewer projections than the budget allows. Lights that a [camera view](camera-views.md) sees count as well.

**Fading.** A shadow is at full strength while its light ranks well above the one that would take its place, and fades to nothing as the two draw level. The strength depends only on the current scene, so a seek shows the same shadows as playing up to the tick. Two lights that rank exactly the same with room for only one both go without. A [camera cut](temporal-antialiasing.md) switches shadows at once, as it should.

**What it costs.** A light keeps its shadow map while it stands still. A projection is drawn again only when the light moves, when a caster inside that projection appears, leaves, moves or deforms, or when a [resident](visibility.md#resident-scenes) level of detail there switches. A wall that breaks redraws the lights that reach it, in the same frame. Changing a light's color redraws nothing. Replacing one cell of a resident page leaves lights elsewhere on the page alone. These casters redraw their projections every frame:

- a vertex function, unless its batch sets [`ShadowMotion`](sun-shadows.md#cache-static-casters)
- the built-in sway of `Surface.Foliage`
- a cutout that shows a live camera view

Each drawn projection submits only the casters inside it. Keep small decorative meshes and noncasting surfaces on `RenderPass.Color` to limit the cost further. A fire that flickers in color is free, while one that also moves draws six projections a frame. Leave `Shadows` off for a light that lasts a few ticks, such as a muzzle flash. It would take a place from another light for that moment.

The shadow stage draws the sun first and then the local projections into one depth atlas of six columns. A point light takes a row and a spotlight one tile. The shader blends four depth samples and stays inside the tile. The atlas has four rows up to a budget of 24, and one more for every six projections above it:

| Quality | Tile edge | Budget up to 24 | Budget of 48 | Budget of 96 |
| --- | ---: | ---: | ---: | ---: |
| Review | 128 px | 1.5 MiB | 3 MiB | 6 MiB |
| Standard and cinematic | 256 px | 6 MiB | 12 MiB | 24 MiB |

`Scene.LocalShadowSize` sets the tile edge itself: 128, 256 or 512 pixels, at any quality. A tile covers the whole cone of a spotlight, so a narrow cone also gives a sharper shadow. Use 512 where a shadow is the subject of the picture, such as a figure thrown on a wall. It takes four times the memory of 256: 24 MiB up to a budget of 24.

The engine releases the atlas on the first frame with no active local shadows. Memory figures assume four bytes per depth sample and exclude driver padding.

## Inspect and verify

Run `mantis check --project samples/Lamplighter` or call MCP `check` with `{}`. Read `localLights["3d"]` for the authored positions, ranges, RGB intensities, scatter, specular, layers, falloff, spot and area parameters and shadow requests at tick zero. For actual work, inspect `measurements.lastFrame.localShadowFaces` in a native [profile](render-profiling.md) or `window.mantisProfile.localShadowFaces` in the browser. The shadow pass counts include the sun. The local face count excludes it. `localShadowRedraws` tells how many of those projections the frame drew, and `localShadowsDropped` how many lights in view asked and got no shadow. Set `GpuHost.CacheLocalShadows` to false to draw every projection every frame, for comparison.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~LocalLightTests|FullyQualifiedName~LocalShadowTests'
dotnet run tests/local-lights-smoke.cs -- --out artifacts/courtyard-probe
dotnet run tests/many-lights-smoke.cs -- --out artifacts/hall-probe
dotnet run tests/shadow-pool-smoke.cs -- --out artifacts/street-probe
dotnet run tests/area-lights-smoke.cs -- --out artifacts/area-probe
dotnet run tests/coat-pattern-flare-smoke.cs -- --out artifacts/pattern-probe
```

Use the [visual test dependencies](testing.md#visual-checks-without-hardware-acceleration) and an unused output directory. The [fixture](../tests/local-lights-fixture.cs) moves a caster through two point lights and a tilted spot. The [reference](../tests/local-lights-smoke.cs) checks twelve floor positions over sixteen frames per backend. It tests penumbra, falloff, shadow occlusion and atlas release. A difference above three levels per channel from the analytic prediction or two levels between host images fails the test. The [hall fixture](../tests/many-lights-fixture.cs) lays out 117 lamps on a grid and checks 21 floor probes against the summed analytic prediction, with every third lamp dimmed, in perspective, and with four shadowed sources among the lamps. The [street fixture](../tests/shadow-pool-fixture.cs) lights a night street with 30 lamps that all ask for a shadow. It breaks and rebuilds a wall, moves a cart and a lamp, changes the budget and moves the camera. The [test](../tests/shadow-pool-smoke.cs) checks how many projections each step redraws, and that every frame matches one reached from the other direction with nothing kept. The [area lights test](../tests/area-lights-smoke.cs) compares rectangles over a floor with the sum of 2,400 small lamps, and checks layers, casters and falloff.
