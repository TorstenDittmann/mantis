# Cascade sun shadows

[Meridian](../samples/Meridian) walks the same path through a sundial yard twice, first at noon and then at sunset. Fence pickets, pergola slats, a two-centimeter gnomon and a one-centimeter wire keep their shadows from the near fence to the far wall. The camera can move without shadow edges crawling.

## Turn on cascades

Start with a lit scene. Assign `SunShadows` after the camera and lighting, and before selecting static, voxel or distance-based geometry.

```csharp
scene.ViewProjection = camera.ViewProjection(aspect, .1f, 90);
scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 40), new(camera.Eye, 0),
    new(sun, 1), default, default);
scene.SunShadows = new SunShadows { Distance = 45, Softness = .03f, ContactLength = .35f };
```

Without `SunShadows` the hosts keep the single map in `Lighting.LightViewProjection`. Existing games render as before. With cascades the hosts fit their own maps to the camera and use `Lighting.EyeTime` as the eye. Set it to the camera position. The single matrix is then unused for drawing.

| Setting | Default | Effect |
| --- | ---: | --- |
| `Cascades` | 4 | One to four maps. Each occupies a square tile of one depth atlas. |
| `Distance` | 60 | View depth covered by the last cascade, limited by the camera's far plane. Shadows fade out at the end. |
| `SplitBlend` | 0.75 | 1 places splits logarithmically and 0 uniformly. Higher values give the nearest cascade more detail. |
| `Transition` | 0.15 | The share of each cascade's depth range that blends into the next one. |
| `Softness` | 0.04 | Penumbra radius in world units. A cascade never filters with less than 1.5 of its own texels. |
| `ContactLength` | 0.3 | Ray length toward the sun for contact shadows. Zero removes the depth prepass. |
| `Resolution` | 1024 | Tile edge in pixels, a power of two from 256 to 2048. |
| `CasterReach` | 40 | Distance toward the sun behind each slice from which casters still reach it. |
| `StableTexels` | true | Snap maps to whole texels. Turn it off only to measure shimmer. |

## How the cascades stay stable

`SunCascades.Fit` splits the camera frustum by view depth and encloses each slice in a sphere. A sphere has the same size at any camera rotation, so turning the camera never rescales a map. The radius is rounded up to 1/16 unit to absorb rounding noise. The map origin then moves in whole texels in light space. A texel covers the same patch of ground from frame to frame, and edges do not shimmer as the camera moves. Each slice starts early enough to contain the previous cascade's transition band. In that band the shader samples both maps and blends them with a smoothstep.

The function is pure. The desktop host, the browser host and the CPU culling helpers call it with the same inputs and get the same matrices. `CascadeBuffer` packs them for both shaders.

Each cascade uses 12 fixed Poisson taps with the radius given by `Softness`. Because the pattern is fixed to the shadow map, it moves with the ground rather than the screen. The normal offset is 1.4 texels and the constant depth bias 0.6 texels, so thin casters still reach the depth test. A wide filter on a tilted face would otherwise compare its outer taps with the face itself. The shader derives the receiver's depth slope in the map from screen derivatives of its world position. Each tap is compared with that plane at its own offset. The correction is limited to four filter radii at grazing angles.

## Contact shadows

Depth bias can detach a shadow from the object that casts it. With `ContactLength` above zero the plan adds a `Depth` stage before `Opaque`. It draws batches flagged `Both` into a sampled camera depth target. The lit shader marches eight steps toward the sun in screen space. A caster less than one ray length in front of a step darkens the sun term. Only casters seen by the camera contribute. Batches flagged `Color` only, such as the ground, never cast contact shadows.

## Budget local shadows

`Scene.LocalShadowBudget` caps local shadow projections per frame. A point light costs six and a spotlight one. Shadowed lights closest to the eye, measured to their range, keep their shadows first. Ties keep array order. A light that does not fit still lights the scene without a shadow. Read `LocalShadowsDropped` on the desktop or `localShadowsDropped` in a browser profile. The default of 24 fits every slot.

## Memory and profiles

The atlas holds `Cascades × Resolution` by `Resolution` 32-bit depth texels. Four 1024 tiles take 16 MiB. Reducing the count replaces the atlas, so a disabled cascade frees its tile. Removing `SunShadows` restores the square map. The depth prepass adds one full-resolution depth target, which is released when contact shadows are off.

Each cascade draws only the casters inside its own projection. Both hosts test every block of 64 instances against the cascade's matrix and skip the rest, see [instance blocks](visibility.md#instance-blocks-per-pass). GPU culling with indirect draws remains `GFX-08`. `passes.shadow.cascades` lists draw calls and triangles per cascade in atlas order on both hosts. The shadow totals also include local light faces. `passes.depth` reports the prepass, and `shadowCascades` the active count. See [frame profiling](render-profiling.md).

## Verify

`SunShadowTests` cover splits, slice containment, texel snapping under rotation and drift, validation, the uniform layout, budgets and cascade culling. The [cross-host test](../tests/cascades-smoke.py) renders a yard with thin poles and a plate at noon and sunset with two, three and four cascades. It compares floor pixels with an analytic ray cast against the casters. Pixels near shadow edges are skipped. It moves a downward camera one pixel per frame and counts changed pixels with and without texel snapping. It also checks contact shadows, budgets, per-cascade counts, attachment sizes, and desktop against browser.

```sh
python3 -B tests/cascades-smoke.py --out artifacts/cascades
```

Both renderers in that test are software implementations. Hardware cost per cascade has not been measured yet.
