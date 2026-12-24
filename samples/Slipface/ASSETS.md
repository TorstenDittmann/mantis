# Slipface assets

Every picture, scanned stone and sound is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), so the sample can be redistributed without conditions. The credits are a courtesy. The typeface has its own free license.

## Ground and materials

All of these come from [Poly Haven](https://polyhaven.com/license). [Art/textures.py](Art/textures.py) keeps the detail around a middle gray, and the shaders give the color.

| File in `Assets` | Use | Source |
| --- | --- | --- |
| `sand` | Sand between the ripples | [`sand_02`](https://polyhaven.com/a/sand_02) |
| `crust` | Dry crust of the lake | [`mud_cracked_dry_03`](https://polyhaven.com/a/mud_cracked_dry_03) |
| `mire` | Wet mud below it | [`brown_mud_03`](https://polyhaven.com/a/brown_mud_03) |
| `rock` | Slopes and mountains | [`rock_face_03`](https://polyhaven.com/a/rock_face_03) |
| `snow` | Snow | [`snow_02`](https://polyhaven.com/a/snow_02) |
| `metal` | Paint and rust of the truck | [`green_metal_rust`](https://polyhaven.com/a/green_metal_rust) |
| `planks` | Wood | [`weathered_planks`](https://polyhaven.com/a/weathered_planks) |
| `linen` | Canvas and scarves | [`rough_linen`](https://polyhaven.com/a/rough_linen) |
| `wool` | Felt of the ger | [`curly_teddy_natural`](https://polyhaven.com/a/curly_teddy_natural) |
| `camp.glb` | The boulders in it | [`namaqualand_boulder_05`](https://polyhaven.com/a/namaqualand_boulder_05), [`namaqualand_boulder_06`](https://polyhaven.com/a/namaqualand_boulder_06), [`boulder_01`](https://polyhaven.com/a/boulder_01), [`rock_07`](https://polyhaven.com/a/rock_07) |

## Sound

Most sounds come from the sound effects library of the USC School of Cinematic Arts, recorded for films from the 1930s to the 1980s, restored by Craig Smith and marked CC0 1.0 on the pages of the [Internet Archive](https://archive.org/details/sound-effect-libraries-red-gold-sunset-editorial), read on December 24, 2026. [Art/sound.py](Art/sound.py) cuts, filters and levels them.

| File in `Assets/Sound` | Recording | Collection |
| --- | --- | --- |
| `idle` | R19-48-Old Large Truck Start Idle Out | [Red Library, Trucks](https://archive.org/details/Red_Library_Trucks) |
| `pull` | R20-30-Truck Drives in Low Gear | [Red Library, Trucks](https://archive.org/details/Red_Library_Trucks) |
| `work` | R03-32-Old Truck Engine Working Hard | [Red Library, Trucks](https://archive.org/details/Red_Library_Trucks) |
| `rattle`, and part of `thud0` to `thud2` | METLMvmt_Fender flapping on damaged car; bouncing | [SSE Library, Metal](https://archive.org/details/SSE_Library_METAL) |
| `spin` | VEHSkid_Car skid on dirt; no engine | [SSE Library, Vehicles](https://archive.org/details/SSE_Library_VEHICLES) |
| `lever0` to `lever2` | VEHMisc_Car gear shift lever | [SSE Library, Vehicles](https://archive.org/details/SSE_Library_VEHICLES) |
| `sand`, `shovel0` to `shovel6` | R08-57-Digging with Shovel | [Red Library, Tools](https://archive.org/details/Red_Library_Tools) |
| `sand` | DIRTMvmt_Falling rock & dirt debris | [SSE Library, Dirt and Sand](https://archive.org/details/SSE_Library_DIRT_SAND) |
| `thud0` to `thud2` | R28-55-Thumps on Large Hollow Wooden Surface | [Red Library, Impacts](https://archive.org/details/Red_Library_Impacts) |
| `in`, `out` | R18-50-Air Hisses in Waves | [Red Library, Air and Industry](https://archive.org/details/Red_Library_Air_Industry) |
| `desert` | WIND_Gusty desert wind | [SSE Library, Wind](https://archive.org/details/SSE_Library_WIND) |
| `dog0` to `dog2` | R29-56-Large Dog Barks Outdoors | [Red Library, Dogs](https://archive.org/details/Red_Library_Animals_Dogs) |

`snow`, `crust`, `pass`, `whistle` and `scarf` are cut from clips of [The Expedition](../Expedition/ASSETS.md#sound), whose recordings are CC0 1.0 as well: snow and gravel steps by HyperFoley and Nox_Sound, mountain wind by kyles, whistling gusts by SignatureSoundsOrg and a flag by felix.blume.

## Typeface

`Art/ui.ttf` is Barlow Condensed Medium by [The Barlow Project Authors](https://github.com/jpt/barlow), under the SIL Open Font License 1.1. [Assets/ui-OFL.txt](Assets/ui-OFL.txt) is its license.

## Made here

[Art/truck.py](Art/truck.py) models the truck and [Art/camp.py](Art/camp.py) the ger, the poles and the yard, with [Art/shapes.py](Art/shapes.py). The land, the mountains and the sky are functions in the sample's code. They and the shaders in [Art](Art) are part of Mantis and ship under the repository's [MIT license](../../LICENSE).

## Rebuild

Needs Blender's `bpy` module, NumPy, SciPy, Pillow and FFmpeg. `SCANS` holds the textures of Poly Haven, `STONES` its boulders as glTF, and `RECORDINGS` the `.wav` files named above without their folders.

```sh
cd samples/Slipface/Art
python3 textures.py SCANS ../Assets
python3 truck.py ../Assets/truck.glb
python3 camp.py STONES ../Assets/camp.glb
python3 sound.py RECORDINGS ../Assets/Sound
cd ../../..
mantis prepare --project samples/Slipface
```
