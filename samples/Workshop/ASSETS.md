# The Workshop assets

Every imported asset is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) except the font, so the sample can be redistributed without conditions. The credits are a courtesy.

All models and photographed surfaces come from [Poly Haven](https://polyhaven.com/license).

| Use | Models |
| --- | --- |
| Tools that can be taken | `wooden_hammer_01`, `cross_pein_hammer`, `handsaw_wood`, `wooden_axe_03`, `vintage_hand_drill`, `hand_plane_no4`, `brass_blowtorch`, `small_oil_can_01`, `Ukulele_01`, `wooden_stool_01`, `wooden_bucket_01` |
| Furniture | `bench_vice_01`, `vintage_wooden_drawer_01`, `wooden_bookshelf_worn`, `painted_wooden_shelves`, `wooden_crate_01`, `wooden_ladder`, `wooden_broom` |
| Plants | `fern_02`, `shrub_03`, `potted_plant_04` |

| Surface | Texture |
| --- | --- |
| Floor | `wood_planks_dirt` |
| Walls | `whitewashed_brick`, `white_plaster_rough_01` |
| Boards, beams and trunks | `rough_wood` |
| Bench top and the music box | `wood_table_worn` |
| Yard | `grass_path_2` |

[Art/forge.cs](Art/forge.cs) downloads the sources, reduces each model to between 600 and 9,000 triangles, evens out the brightness of the surfaces and writes `props.glb` and `surfaces.glb`. It needs ffmpeg:

```sh
dotnet run samples/Workshop/Art/forge.cs -- SOURCES samples/Workshop/Assets
```

The code makes everything else: the room, the boards, the lamp, the music box, the plans on the wall, the trees, the hedge, the sky and every sound, including the tune.

`ui.ttf` is the interface font of The Courtyard. Its license is in [ui-OFL.txt](Assets/ui-OFL.txt).
