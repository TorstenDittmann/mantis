# The Crossing assets

The eight models in [the manifest](Assets/manifest.json) are available under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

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

The truck, cart and sandbags come from [Grab3D](https://grab3d.com/license/). We used vertex colors to give the truck weathered forest green paint and opaque blue-grey glass and to preserve the cart’s wheel and cargo colors. The radio, crate, ammo box and barrel use the 1K glTF originals from [Poly Haven](https://polyhaven.com/license). The Spitfire is the unmodified MagicaVoxel file from OpenGameArt.

For each GLB, we reduced triangle counts in Blender, applied object transforms and combined the parts into one indexed mesh. We remapped the UV coordinates to [field-kit.png](Assets/field-kit.png). The 1536 × 1536 atlas packs ten diffuse maps, including the truck tailgate, cart tailboard and radio accessories. The white top-left texel lets untextured geometry use vertex colors. The GLBs contain no separate materials or embedded images.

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
