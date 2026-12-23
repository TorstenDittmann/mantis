# Hair, fur and skin

[Materials](materials.md) · [Surface shaders](surface-shaders.md) · [Mesh details](mesh-details.md) · [Onsen, a moving portrait](../samples/Onsen) · [Test](../tests/hair-skin-smoke.cs)

Light goes into skin and hair instead of stopping at the surface. Two settings of `PbrMaterial` draw that, and two builders make the meshes for hair and fur. Everything is ordinary opaque geometry: it needs no sorting, casts shadows, follows a skeleton and works on the desktop and in the browser.

[![A snow monkey with the light behind it, first with hard surfaces and then with hair and skin light](hair-fur-skin.jpg)](../samples/Onsen)

*The same meshes and the same light. Left with hard surfaces, right with `Scatter` and `Hair`.*

## Skin

```csharp
var skin = new PbrMaterial(new(.72f, .48f, .38f, 1), 0, .45f)
{
    Scatter = new(.5f, .2f, .1f),
    ScatterDepth = .006f,
};
```

`Scatter` is the share of red, green and blue light that travels below the surface before it leaves again. `ScatterDepth` is how far it gets, in world units: about 6 mm for a face in a scene measured in metres. Scale it with the model.

- Light wraps around the edge of the lit side, red the furthest, so the edge turns warm instead of gray.
- Red light follows the smooth shape of the mesh, and blue light the normal map. Pores stay visible without looking like stone.
- A shadow ends in a red rim, and something that stands closer than the depth hardly casts one.

The diffuse light that leaves never exceeds what arrives. Wax, marble and leaves of a succulent work the same way with other colors. For ears and nostrils, where light shines all the way through, add [`Translucency`](materials.md#let-light-through-leaves-and-cloth).

## Hair

`HairStrands` turns lines into thin tubes and sets `Hair` on their material. `Scatter` picks repeatable places on a mesh, spread evenly over its area.

```csharp
var look = new PbrMaterial(new(.23f, .12f, .06f, 1), 0, .3f) { Hair = new HairShading(Depth: .03f) };
var strands = HairStrands.Scatter(scalp, 20_000, density: v => v.Color.W)
    .Select(root => new HairStrand(Comb(root), Width: .0004f) { Root = new(.6f) }).ToArray();
Mesh near = HairStrands.Build(strands, look);
Mesh far = HairStrands.Build(strands, look, keep: .3f, segments: 2);
```

`Comb` is yours: it returns the points of one hair from root to tip.

| `HairShading` | Default | Meaning |
| --- | ---: | --- |
| `Depth` | 0.03 | World units of hair that let about a third of the light through. Smaller is denser. |
| `Backlight` | 1 | Strength of the glow when a light stands behind the hair. 1 is measured hair. |
| `Lean` | 0.035 | Tilt of the scales in radians. It pulls the white and the colored highlight apart. |
| `Upright` | false | Strands stand along the normal, as in a fur shell, instead of along V |

`BaseColor` is the color of a strand and `Roughness` the width of its highlights: 0.2 is sleek and 0.5 dull. Hair takes neither `Metallic` nor `Scatter`. `new HairShading()` holds the defaults. To shade hair cards or an imported groom, set `Hair` yourself and let V run along the strands.

A strand shows a white highlight, a second one in its own color, and light that shines through from behind. Light among many strands gets deeper in color. Shadows count how much hair lies in front instead of being on or off, so a head of hair is bright outside and dark within.

## Fur

`FurShells` stacks copies of a surface with holes between the hairs. Use it for short, dense coats, and add strands from `HairStrands` on top where the outline shows.

```csharp
Atlas hairs = FurShells.Map(256, 40, variation: .6f);
Mesh coat = FurShells.Build(body, look, hairs, length: .03f, tiling: 9, shells: 24,
    comb: v => new(0, -.8f, 0), cover: v => v.Color.W);
```

All shells are one mesh and one draw. `cover` shortens the fur down to bare skin at 0, and `comb` bends the tips. Shell k repeats the vertices of the source in the same order, so for a skinned part repeat its joints and weights `shells + 1` times. A vertex function reads the height of a shell from the vertex color: `-.5 * log2(i.color.a)` runs from 0 at the skin to 1 at the tip. Onsen [sways its fur](../samples/Onsen/Art/sway.glsl) that way.

The holes are alpha cutouts and strands can be thinner than a pixel. Turn on [temporal anti-aliasing](temporal-antialiasing.md) to smooth both, or multisampling for strands.

## Pay less from afar

Hair costs triangles, and fur costs pixels, because each shell covers the ones below. Build two or three levels and pick one by distance:

- `keep` builds fewer strands and makes them wider, so the hair stays as dense. Every share contains the smaller ones, so nothing jumps to another place.
- `segments` straightens strands. Two are enough for a head that is 100 pixels high.
- 24 to 32 shells for a portrait, about 10 across a table and 6 beyond.
- Four shells are enough to cast the shadow of a coat. Draw them in a batch with `RenderPass.Shadow` and the coat itself with `RenderPass.Color`.

In [Onsen](../samples/Onsen), five monkeys seen from 3.6 m or more at 1280 × 720 took these times. The times come from Mesa's software driver on a shared cloud machine, so compare them with each other only:

| Level of detail | Shells, strands | Triangles in view | Opaque pass | Frame |
| --- | --- | ---: | ---: | ---: |
| 0, for a portrait | 26, all | 13.2 million | 1853 ms | 5754 ms |
| 1, from 1.15 m | 11, 40 % | 4.4 million | 738 ms | 2380 ms |
| 2, from 2.6 m | 6, 30 % with two segments | 2.3 million | 446 ms | 1709 ms |

Most of the cost is geometry. In the portrait, the light of skin and hair itself added 6 % to the opaque pass and 3 % to the frame, compared with the same meshes as hard surfaces.

Materials without `Scatter` and `Hair` cost what they did before. The renderer compiles the light of skin and hair only into the programs that draw them.

## Surface functions

The factors of a [surface shader](surface-shaders.md) take the same settings, and the function can change them per pixel: `s.scatter`, and `s.strand`, the direction of the hair in the world. Give the factors a nonzero `Scatter`, or a `Hair`, to turn the effect on. The function cannot turn it on by itself, because the renderer picks the program by the factors. Surfaces that were prepared before these settings existed need one `mantis prepare`, and the renderer says so.

## Limits

- Scattering is computed at each pixel from the light, normal and shadow there. Light does not bleed across a gap or from one mesh to another.
- Hair does not collide or simulate by itself. Move strands with a skeleton or a [vertex function](surface-shaders.md#move-vertices).
- Reflection probes and the environment light hair softly, without the glow from behind.
- [Impostors](impostors.md) keep neither setting.

The hair model follows Marschner et al., "Light Scattering from Human Hair Fibers" (2003), with the fits of Karis, "Physically Based Hair Shading in Unreal" (2016). `dotnet run tests/hair-skin-smoke.cs` compares both models with a scalar reference on the desktop and in Chromium.
