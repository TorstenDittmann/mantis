# The Storm's assets

Every imported asset is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), so the sample can be redistributed without conditions. The credits are a courtesy.

The boat, the pier, the crane, the lighthouse and the houses are built by the scripts in [Art/](Art). The parts below come from [Poly Haven](https://polyhaven.com/license).

| Use | Models |
| --- | --- |
| Boat | `lifebuoy`, `old_tyre`, `Barrel_01`, `wooden_crate_01`, `plastic_crate_03`, `industrial_wall_lamp`, `portable_searchlight` |
| Buoys and drums | `ocean_buoy`, `Barrel_01` |
| Shore | `namaqualand_cliff_01`, `rock_face_01`, `boulder_01`, `rock_09` |

| Surface | Textures |
| --- | --- |
| Timber | `weathered_planks`, `worn_planks`, `rough_wood`, `wood_trunk_wall` |
| Iron and paint | `rusty_painted_metal`, `worn_corrugated_iron`, `rusty_metal_02`, `green_metal_rust`, `blue_metal_plate`, `painted_concrete` |
| Stone, roofs and ground | `rock_face_03`, `seaworn_stone_tiles`, `concrete_wall_006`, `grey_roof_01`, `aerial_grass_rock` |

The person at the wheel is [the Courtyard's traveller](../Courtyard/ASSETS.md) from MakeHuman, posed anew and dressed in oilskins. The lettering uses Aileron by Sora Sagano, the font inside Pillow.

[Harbour.cs](Harbour.cs) sets the size of every piece of the pier, and `harbour.py` builds one model for each size. Build the models again after a change there:

```sh
cd samples/Storm/Art
pip install bpy numpy pillow
python3 scans.py SOURCES
python3 boat.py SOURCES ../Assets/boat.glb
python3 harbour.py SOURCES ../Assets/harbour.glb
```

[Scenes.cs](Scenes.cs) loads both files when they are first drawn. The headland is made in [Models.cs](Models.cs) from the same ground that the simulation uses.
