# The Storm's assets

Every imported model and texture is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), so the sample can be redistributed without conditions. The credits are a courtesy.

The ship, the containers, the bridge, the tanker, the harbour, the town and the cranes are built by the scripts in [Art/](Art). The parts below come from [Poly Haven](https://polyhaven.com/license).

| Use | Models |
| --- | --- |
| Bridge | `binder_notebook`, `binoculars`, `clipboard`, `desk_lamp_arm_01`, `fire_alarm`, `hanging_industrial_lamp`, `korean_fire_extinguisher_01`, `life_jacket`, `modified_thermos`, `plastic_thermos`, `seadogs_compass`, `wall_clock` |
| Breaker, buoys and breakwaters | `power_box_01`, `lateral_sea_marker`, `namaqualand_boulder_03` |

| Surface | Textures |
| --- | --- |
| Steel and paint | `blue_metal_plate`, `metal_plate`, `metal_plate_02`, `rusty_metal_03`, `rusty_metal_04`, `rusty_metal_05`, `rusty_metal_sheet`, `container_side`, `painted_concrete` |
| Bridge | `concrete_wall_006`, `fabric_leather_01`, `worn_planks` |
| Harbour and island | `concrete_wall_006`, `aerial_grass_rock`, `grey_roof_01` |

`ripples.png`, `foam.png` and `clouds.png` are computed by [water.py](Art/water.py). All sounds and the score are computed in [Sounds.cs](Sounds.cs).

The text uses [Barlow Condensed](https://github.com/jpt/barlow) by Jeremy Tribby under the [SIL Open Font License](Art/BarlowCondensed-OFL.txt). The lettering on the models uses Aileron by Sora Sagano, the font inside Pillow. The names on the containers are made up.

[Ship.cs](Ship.cs) and [Harbour.cs](Harbour.cs) hold the measures that the simulation uses, and the scripts repeat them. Build the models again after a change there:

```sh
cd samples/Storm/Art
pip install bpy numpy pillow
python3 scans.py SOURCES
python3 water.py
for name in ship cargo bridge world; do python3 $name.py SOURCES ../Assets/$name.glb; done
mantis prepare --project ..
```
