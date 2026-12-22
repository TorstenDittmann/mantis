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

The second line switches off the spotlight without changing any shadow slot. A scene accepts up to 1,024 local lights. At most four of them may request shadows, including disabled ones, and each such request keeps its atlas row in array order. Shadows default to off. An empty array is the default. Only PBR surfaces receive local lighting. The legacy flash and non-PBR surface effects keep their existing behavior.

Two more values set how a light looks rather than how far it reaches:

```csharp
scene.LocalLights[0] = scene.LocalLights[0] with { Scatter = .05f, Specular = 0 };
```

`Scatter` is its share in the fog and `Specular` the strength of its highlight. Both are 1 by default. See [intensity, range and cone](#choose-intensity-range-and-cone).

## Light many lamps

Every lamp, strip segment and sign can be its own `LocalLight`. Each frame the host sorts the lights into a clustered grid: 16 × 9 screen tiles times 24 distance slices from the eye, spaced exponentially out to the farthest lit point. A pixel only evaluates the lights listed for its cluster, so a hall of a hundred small lamps costs a few lights per pixel rather than a hundred. Lights with zero intensity or outside the view are skipped. With a perspective camera the host also trims each light to the tile cones its sphere can reach. The light records and cluster lists travel to the GPU as one RGBA32F texture, 256 texels wide, uploaded every lit frame on the desktop and in the browser.

Keep ranges tight. Per-pixel work grows with how many ranges overlap there, not with the scene total. Model a strip as a row of short-range point lights. Only the first four shadow requests get shadows, so give them to the sources that matter most.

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

[Gaslight](../samples/Gaslight) walks a night market lit by 888 lamps, rises on a crane and ends high above the street, with 337 to 854 lamps in view. Four swinging gate lanterns update 24 shadow faces every frame. Benchmark the whole route on the device you want to measure:

```sh
mantis benchmark --project samples/Gaslight --quality review --tick 0 --frames 1199 --width 1920 --height 1080
```

`measurements.localLights` summarizes the route: mean `buildMs`, the most `visible` lamps, the most `assignments`, the longest list and `overflowFrames`. Neither host reports GPU pass time yet: `gpuStatus` is `unavailable`.

The [route test](../tests/light-route-smoke.cs) draws nine route frames and a deliberate overflow frame over a bare floor on the desktop and in the browser. It adds every lamp at each sampled floor pixel without clusters and requires both hosts to match that sum within 3/255. The overflow frame must differ from the sum, which shows the comparison can see missing light. Run it with `--hardware` on a machine with a GPU to use the default Vulkan or Metal device and a hardware browser. `--out DIR` keeps the frames and a `route.json` report.

On software Vulkan (llvmpipe) at 320 × 180 the whole route took a median of 19.3 ms per frame. Building the clusters took 3.0 ms on average, and the longest list held 169 lamps. These are software renderer times from the earlier SDL and WebGL hosts. Neither measured GPU time, and their timings say nothing about hardware. After the first frame, WebAssembly built the same clusters in 7–29 ms per frame in Chromium, so on the web the CPU cost of clustering is significant at this scale.

## Choose intensity, range and cone

- Intensity is a nonnegative linear RGB vector. At distance `d` and range `r`, irradiance before incidence and visibility scales with `max(0, 1 - (d/r)^4)^2 / max(d², 0.0001)`. Range must be at least 0.01. A fragment at the light center has no defined direction and receives no contribution.
- A spotlight points outward from its source. Its direction is normalized when packing uniforms. The two angles are half angles in radians, with `0 ≤ inner < outer < π/2`. The cone fades smoothly between the cosines of the two angles.
- `Specular` scales the light's highlight and leaves its diffuse light alone. It is 1 by default. Set it to 0 for lamps and fires whose reflection should not glint on every wet cobble. Metals have no diffuse light, so a light with `Specular = 0` does not show on them. A project surface prepared by an older SDK needs `mantis prepare` before it can draw with another value than 1.
- `Scatter` scales the light in [fog](atmosphere.md), on top of `Atmosphere.LocalLights`. It is 1 by default. A lamp in a room can use 0.05 while the street lamps outside keep their glow. It also scales the light on falling rain and snow.
- The same metallic-roughness response applies to sunlight and local illumination. `SunExposure.W` scales their sum, ambient and emission, so [dim the sun with `Scene.SunLight`](materials.md#dim-the-sun-or-moon) instead. Use `Scene.HdrExposure` for manual exposure before tone mapping.

## Budget shadows

The existing shadow stage draws the sun once. Each enabled, shadowed spotlight adds one projection. A point light adds six. The hosts clear a single depth atlas and draw the caster list into each active tile. The shader samples four depths, clamping at tile edges. This first implementation submits the same caster batches for every active projection. Keep small decorative meshes and noncasting surfaces on `RenderPass.Color` to limit that cost. Set `Scene.LocalShadowBudget` to cap the projections per frame. Lights nearest the eye keep their shadows first. See [the budget rules](sun-shadows.md#budget-local-shadows).

| Quality | Tile edge | Atlas storage when active |
| --- | ---: | ---: |
| Review | 128 px | 1.5 MiB |
| Standard and cinematic | 256 px | 6 MiB |

The atlas holds six columns by four rows. The engine releases it on the first frame with no active local shadows. A change of color or position reuses it. Memory figures assume four bytes per depth sample and exclude driver padding.

## Inspect and verify

Run `mantis check --project samples/Lamplighter` or call MCP `check` with `{}`. Read `localLights["3d"]` for the authored positions, ranges, RGB intensities, scatter, specular, spot parameters and shadow requests at tick zero. For actual work, inspect `measurements.lastFrame.localShadowFaces` in a native [profile](render-profiling.md) or `window.mantisProfile.localShadowFaces` in the browser. The shadow pass counts include the sun. The local face count excludes it.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~LocalLightTests'
dotnet run tests/local-lights-smoke.cs -- --out artifacts/courtyard-probe
dotnet run tests/many-lights-smoke.cs -- --out artifacts/hall-probe
```

Use the [visual test dependencies](testing.md#visual-checks-without-hardware-acceleration) and an unused output directory. The [fixture](../tests/local-lights-fixture.cs) moves a caster through two point lights and a tilted spot. The [reference](../tests/local-lights-smoke.cs) checks twelve floor positions over sixteen frames per backend. It tests penumbra, falloff, shadow occlusion and atlas release. A difference above three levels per channel from the analytic prediction or two levels between host images fails the test. The [hall fixture](../tests/many-lights-fixture.cs) lays out 117 lamps on a grid and checks 21 floor probes against the summed analytic prediction, with every third lamp dimmed, in perspective, and with four shadowed sources among the lamps.
