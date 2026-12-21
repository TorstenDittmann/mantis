# The Courtyard assets

Every imported asset is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), so the sample can be redistributed without conditions. The credits are a courtesy.

## The traveller

| Part | Source | Author |
| --- | --- | --- |
| Body, skeleton, skin, eyes, hair, jacket and trousers | [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) through [MPFB 2.0.18](https://extensions.blender.org/add-ons/mpfb/) | MakeHuman team |
| Ankle boots | [Shoes 01](https://static.makehumancommunity.org/assets/assetpacks/shoes01.html) | MRT (toigo) |
| Newsboy cap | [Hats 01](https://static.makehumancommunity.org/assets/assetpacks/hats01.html) | jujube |
| Idle, walk, jog, sprint, crouch, jump and pick-up clips | [Universal Animation Library](https://opengameart.org/content/universal-animation-library) Standard | Quaternius |

[Art/traveller.py](Art/traveller.py) assembles the figure, retargets the clips to its skeleton and solves the trellis climb and the pull up onto the terrace. [Art/wardrobe.py](Art/wardrobe.py) dyes the clothes and packs the textures. The traveller stands 1.8 m tall, faces +Z and has 53 bones with Unreal-style names.

To rebuild, unpack the three asset packs into one folder, install MPFB into Blender 4.5 and run:

```sh
blender -b --python samples/Courtyard/Art/traveller.py -- PACKS AnimationLibrary_Godot_Standard.glb UAL2_Standard.glb samples/Courtyard/Assets/traveller.glb
python3 samples/Courtyard/Art/wardrobe.py PACKS samples/Courtyard/Assets/wardrobe.glb
```

`PACKS` holds `clothes`, `eyes`, `hair`, `eyebrows`, `eyelashes` and `skins`, and must also be MPFB's user data folder.

## Plants, furniture and building materials

All of these come from [Poly Haven](https://polyhaven.com/license).

| Use | Models |
| --- | --- |
| Square and terrace | `island_tree_01` (the olive), `potted_plant_01`, `potted_plant_02`, `planter_pot_clay`, `flower_gazania`, `periwinkle_plant`, `planter_box_02`, `fern_02`, `outdoor_table_chair_set_01`, `wine_barrel_01`, `wooden_crate_02`, `watering_can_metal_01`, `painted_wooden_bench` |
| Hall | `vintage_cabinet_01`, `ArmChair_01`, `WoodenChair_01`, `vintage_grandfather_clock_01`, `lantern_chandelier_01`, `fancy_picture_frame_01`, `fancy_picture_frame_02`, `carved_wooden_plate`, `wicker_basket_01` |
| Shop window and tables | `antique_ceramic_vase_01`, `ceramic_vase_01`, `ceramic_vase_03`, `brass_vase_02`, `brass_candleholders`, `jug_01`, `book_encyclopedia_set_01` |

| Surface | Texture |
| --- | --- |
| Plaster | `red_plaster_weathered` |
| Dressed stone, setts, flagstones and clay | `worn_rock_natural_01`, `rock_boulder_dry`, `rock_surface` |
| Timber and painted wood | `rough_wood`, `fine_grained_wood` |
| Roof tiles and soil | `clay_roof_tiles_02`, `farm_soil` |

The ivy uses the leaves of `potted_plant_01`. The cypress branchlet is drawn by [Art/scenery.py](Art/scenery.py).

[Art/props.py](Art/props.py) reduces the scans, from 1.6 million triangles to 66,000 for the olive, and turns single leaves into flat cards. [Art/scenery.py](Art/scenery.py) removes the photographs' own color where the masonry sets it, shrinks the textures and packs two scenes. To rebuild:

```sh
cd samples/Courtyard/Art
python3 scenery.py fetch SOURCES
blender -b -P props.py -- SOURCES SHAPES
python3 scenery.py masonry SOURCES ../Assets/masonry.glb
python3 scenery.py props SOURCES SHAPES ../Assets/scenery.glb
```
