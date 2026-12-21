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
