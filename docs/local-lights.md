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

## Light many lamps

Every lamp, strip segment and sign can be its own `LocalLight`. Each frame the host sorts the lights into a clustered grid: 16 × 9 screen tiles times 24 distance slices from the eye, spaced exponentially out to the farthest lit point. A pixel only evaluates the lights listed for its cluster, so a hall of a hundred small lamps costs a few lights per pixel rather than a hundred. Lights with zero intensity or outside the view are skipped. With a perspective camera the host also trims each light to the tile cones its sphere can reach. The light records and cluster lists travel to the GPU as one RGBA32F texture, 256 texels wide, uploaded every lit frame on SDL and WebGL.

Keep ranges tight. Per-pixel work grows with how many ranges overlap there, not with the scene total. `SdlHost.VisibleLocalLights` and `SdlHost.LocalLightAssignments` report the visible lights and light-cluster pairs of the last frame. Model a strip as a row of short-range point lights. Only the first four shadow requests get shadows, so give them to the sources that matter most.

## Choose intensity, range and cone

- Intensity is a nonnegative linear RGB vector. At distance `d` and range `r`, irradiance before incidence and visibility scales with `max(0, 1 - (d/r)^4)^2 / max(d², 0.0001)`. Range must be at least 0.01. A fragment at the light center has no defined direction and receives no contribution.
- A spotlight points outward from its source. Its direction is normalized when packing uniforms. The two angles are half angles in radians, with `0 ≤ inner < outer < π/2`. The cone fades smoothly between the cosines of the two angles.
- The same metallic-roughness response applies to sunlight and local illumination. `SunExposure.W` scales their sum, ambient and emission. Use `Scene.HdrExposure` for manual exposure before tone mapping.

## Budget shadows

The existing shadow stage draws the sun once. Each enabled, shadowed spotlight adds one projection. A point light adds six. The hosts clear a single depth atlas and draw the caster list into each active tile. The shader samples four depths, clamping at tile edges. This first implementation submits the same caster batches for every active projection. Keep small decorative meshes and noncasting surfaces on `RenderPass.Color` to limit that cost. Set `Scene.LocalShadowBudget` to cap the projections per frame. Lights nearest the eye keep their shadows first. See [the budget rules](sun-shadows.md#budget-local-shadows).

| Quality | Tile edge | Atlas storage when active |
| --- | ---: | ---: |
| Review | 128 px | 1.5 MiB |
| Standard and cinematic | 256 px | 6 MiB |

The atlas holds six columns by four rows. The engine releases it on the first frame with no active local shadows. A change of color or position reuses it. Memory figures assume four bytes per depth sample and exclude driver padding.

## Inspect and verify

Run `mantis check --project samples/Lamplighter` or call MCP `check` with `{}`. Read `localLights["3d"]` for the authored positions, ranges, RGB intensities, spot parameters and shadow requests at tick zero. For actual work, inspect `measurements.lastFrame.localShadowFaces` in a native [profile](render-profiling.md) or `window.mantisProfile.localShadowFaces` in the browser. The shadow pass counts include the sun. The local face count excludes it.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~LocalLightTests'
node tests/gpu-timer.mjs
python3 -B tests/local-lights-smoke.py --out artifacts/courtyard-probe
python3 -B tests/many-lights-smoke.py --out artifacts/hall-probe
```

Use the [visual test dependencies](testing.md#visual-checks-without-hardware-acceleration) and an unused output directory. The [fixture](../tests/local-lights-fixture.cs) moves a caster through two point lights and a tilted spot. The [reference](../tests/local-lights-smoke.py) checks twelve floor positions over sixteen frames per backend. It tests penumbra, falloff, shadow occlusion and atlas release. A difference above three levels per channel from the analytic prediction or two levels between host images fails the test. The [hall fixture](../tests/many-lights-fixture.cs) lays out 117 lamps on a grid and checks 21 floor probes against the summed analytic prediction, with every third lamp dimmed, in perspective, and with four shadowed sources among the lamps.
