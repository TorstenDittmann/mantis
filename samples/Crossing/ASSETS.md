# The Crossing assets

## The courier

[traveller.glb](Assets/traveller.glb) and [wardrobe.glb](Assets/wardrobe.glb) are copies of the [Courtyard](../Courtyard/ASSETS.md) sample's traveller: the figure, clips and textures. Every source is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The body, skeleton, skin, eyes, hair, jacket and trousers come from the [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) through [MPFB](https://extensions.blender.org/add-ons/mpfb/), by the MakeHuman team. The [ankle boots](https://static.makehumancommunity.org/assets/assetpacks/shoes01.html) are by MRT (toigo) and the [cap](https://static.makehumancommunity.org/assets/assetpacks/hats01.html) by jujube. The clips are from the [Universal Animation Library](https://opengameart.org/content/universal-animation-library) by Quaternius. The figure stands 1.8 m tall, faces +Z and has 53 bones and about 67,000 triangles.

## Original Sculta models

The 18 [Sculta-Pipe programs](Art) and their matching GLBs are original Mantis artwork under the [MIT license](../../LICENSE). The [manifest](Assets/manifest.json) loads one flat mesh for each program. A joint can move all its buckles, seams and other details with a single transform. Mantis uses the exported base colors with its own lighting and shared atlas.

| Models | How the scene uses them |
| --- | --- |
| [scarf](Art/scarf.sculta), [rucksack](Art/rucksack.sculta) | [Courier](Courier.cs) ties the scarf to the neck, animates its two tails and straps the pack to the chest. |
| [transport](Art/transport.sculta), [awning](Art/awning.sculta) | The canvas tilt, spare wheel and insignia mount on the truck. A striped canopy covers the cart’s cargo. |
| [tuning](Art/tuning.sculta), [case-straps](Art/case-straps.sculta), [corner-irons](Art/corner-irons.sculta) | The radio has a whip antenna and headphones. The small cases have webbing and brass clasps. Corner shoes reinforce the stacked crates. |
| [cooperage](Art/cooperage.sculta), [barricade](Art/barricade.sculta) | Studded hoops and brass taps fit the barrels. Two sets of warning boards brace the ends of the sandbag wall. |
| [kestrel](Art/kestrel.sculta), [airscrew](Art/airscrew.sculta) | [Presentation](Presentation.cs) banks both aircraft and rotates each propeller 4.25 m forward of its aircraft origin. |
| [steeple](Art/steeple.sculta), [dial](Art/dial.sculta), [fanlight](Art/fanlight.sculta), [basin](Art/basin.sculta) | The [square](VillageSquare.cs) reuses one clock face on four sides of the tower. The two fountain pools and four animated jets use separate surfaces. |
| [lampstand](Art/lampstand.sculta), [lantern](Art/lantern.sculta), [leaves](Art/leaves.sculta) | Lamp frames surround emissive panes on the bridge and along the street. The [landscape](Landscape.Trees.cs) rotates, scales and tints the same 20-triangle cluster for tree crowns and hedges. |

### Edit a model

Run these commands from the engine root. Change `model` to the stem of any file in [Art](Art). [Sculta 0.4.7](../../docs/sculta.md) is an optional GPL-3.0-or-later compiler. The checked-in GLBs let the game run without it.

```sh
bun install --cwd tools/sculta --frozen-lockfile --ignore-scripts
model=kestrel
bun tools/sculta/node_modules/sculta-3d/bin/sculta.mjs eval --strict --scene --json \
  --out "samples/Crossing/Assets/$model.glb" "samples/Crossing/Art/$model.sculta"
mantis check --project samples/Crossing
mantis capture --project samples/Crossing --tick 1856 --out artifacts/kestrel.png
```

Each program declares metres or millimetres. The exported GLB uses metres and Y up. Sculta’s +Y becomes −Z in the game, the forward direction of the aircraft and the gear.

## Third-party models

The eight models below are available under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

| Mesh ID | Original model | Artist | File |
| --- | --- | --- | --- |
| `truck` | [Vintage Truck](https://grab3d.com/models/vehicles/vintage-truck/) | Grab3D | [truck.glb](Assets/truck.glb) |
| `cart` | [Horse Cart](https://grab3d.com/models/vehicles/horse-cart/) | Grab3D | [cart.glb](Assets/cart.glb) |
| `sandbags` | [Sandbags](https://grab3d.com/models/city/sandbags/) | Grab3D | [sandbags.glb](Assets/sandbags.glb) |
| `radio` | [Vintage Radio Transceiver](https://polyhaven.com/a/vintage_radio_transceiver) | Mateusz Sadek | [radio.glb](Assets/radio.glb) |
| `crate` | [Wooden Military Crate](https://polyhaven.com/a/wooden_military_crate) | Prabhjinder Singh | [crate.glb](Assets/crate.glb) |
| `ammo` | [Ammo Box](https://polyhaven.com/a/ammo_box) | DanKit | [ammo.glb](Assets/ammo.glb) |
| `barrel` | [Wine Barrel 01](https://polyhaven.com/a/wine_barrel_01) | James Ray Cock | [barrel.glb](Assets/barrel.glb) |
| `spitfire` | [Voxel Spitfire](https://opengameart.org/content/voxel-spitfire) | GameStudioJukaaa | [spitfire.vox](Assets/spitfire.vox) |

The truck, cart and sandbags come from [Grab3D](https://grab3d.com/license/). We used vertex colors to give the truck weathered forest green paint and opaque blue-grey glass and to preserve the cart’s wheel and cargo colors. The radio, crate, ammo box and barrel use the 1K glTF originals from [Poly Haven](https://polyhaven.com/license). The unmodified Spitfire remains in the manifest for VOX import and [mesh preparation tests](../../tests/Mantis.Tests/MeshPreparationTests.cs). The flyover uses the original Kestrel model.

For each CC0 GLB, we reduced triangle counts in Blender, applied object transforms and combined the parts into one indexed mesh. We remapped the UV coordinates to [field-kit.png](Assets/field-kit.png). The 1536 × 1536 atlas packs ten diffuse maps, including the truck tailgate, cart tailboard and radio accessories. The white top-left texel lets untextured geometry use vertex colors. The GLBs contain no separate materials or embedded images.

### Placement

The GLBs use metres, with Y up and the origin at the center of the base. The truck grille, cart shafts, radio dials, crate latches and barrel bung face +Z. The ammo case has its latch on the narrow +Z face. The sandbag wall runs along X.

| Mesh ID | Width X | Height Y | Depth Z | Triangles |
| --- | ---: | ---: | ---: | ---: |
| `truck` | 1.982 | 2.019 | 5.445 | 6,221 |
| `cart` | 1.849 | 1.740 | 3.882 | 5,418 |
| `sandbags` | 1.939 | 0.342 | 0.766 | 4,182 |
| `radio` | 0.574 | 0.434 | 0.414 | 9,648 |
| `crate` | 1.242 | 0.465 | 0.520 | 5,192 |
| `ammo` | 0.087 | 0.177 | 0.258 | 3,066 |
| `barrel` | 0.742 | 0.879 | 0.756 | 3,459 |
