# The Workshop assets

Every imported asset is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) except the font, so the sample can be redistributed without conditions. The credits are a courtesy.

All models and photographed surfaces come from [Poly Haven](https://polyhaven.com/license).

| Use | Models |
| --- | --- |
| Tools that can be taken | `wooden_hammer_01`, `cross_pein_hammer`, `handsaw_wood`, `wooden_axe_03`, `vintage_hand_drill`, `hand_plane_no4`, `brass_blowtorch`, `small_oil_can_01`, `Ukulele_01`, `wooden_stool_01`, `wooden_bucket_01` |
| Furniture | `bench_vice_01`, `old_drill_press`, `vintage_wooden_drawer_01`, `wooden_bookshelf_worn`, `painted_wooden_shelves`, `wooden_crate_01`, `wooden_ladder`, `wooden_broom` |
| On the shelves and the bench | `can_rusted`, `oil_tin`, `cleaner_tin_01`, `brass_pot_01`, `book_encyclopedia_set_01`, `binder_notebook`, `flathead_screwdriver`, `screwdrivers_02`, `rusted_hacksaw`, `metal_toolbox`, `wooden_lantern_01`, `wicker_basket_01` |
| Yard and plants | `fern_02`, `shrub_03`, `shrub_04` (leaves), `potted_plant_04`, `planter_pot_clay`, `watering_can_metal_01` |

| Surface | Textures | Function |
| --- | --- | --- |
| Walls | `whitewashed_brick`, `damaged_plaster` | [wall.glsl](Art/wall.glsl) |
| Boards, beams, floor, bench, door | `rough_wood`, `wood_table_worn` | [wood.glsl](Art/wood.glsl) |
| Iron, brass, enamel | `rust_coarse_01` | [metal.glsl](Art/metal.glsl) |
| Yard | `grass_path_2`, `forest_ground_04` | [ground.glsl](Art/ground.glsl) |

[Art/forge.cs](Art/forge.cs) downloads the sources, evens out the brightness of the surfaces and packs each model with textures of up to 2,048 pixels into `Assets/props` and `Assets/surfaces`. It needs ffmpeg. `mantis prepare` compiles the surface functions:

```sh
dotnet run samples/Workshop/Art/forge.cs -- SOURCES samples/Workshop/Assets
mantis prepare --project samples/Workshop
```

The code makes everything else: the room, the boards, the lamp, the music box, the plans, the cobwebs, the grass, the sky and every sound, including the tune.

`ui.ttf` is the interface font of The Courtyard. Its license is in [ui-OFL.txt](Assets/ui-OFL.txt).
