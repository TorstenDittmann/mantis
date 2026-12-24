# The Metropolis assets

Every imported model, scan, clip and sound is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The credits are a courtesy. The letters on the signs come from typefaces under the [SIL Open Font License](https://openfontlicense.org/), which puts no conditions on pictures made with them. The typefaces themselves are not in the repository. So the sample can be redistributed without conditions.

## People

| Part | Source | Author |
| --- | --- | --- |
| Bodies, skeleton, eyes, most skins and hair, suits and casual clothes, `shoes01` to `shoes06` | [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) through [MPFB 2.0.18](https://extensions.blender.org/add-ons/mpfb/) | MakeHuman team |
| Bobs, wool trousers, sweater, tucked shirt, long skirt, suits, flats and ankle boots (`toigo_*`) | [Hair 01](https://static.makehumancommunity.org/assets/assetpacks/hair01.html), [Shirts 01](https://static.makehumancommunity.org/assets/assetpacks/shirts01.html), [Pants 01](https://static.makehumancommunity.org/assets/assetpacks/pants01.html), [Skirts 01](https://static.makehumancommunity.org/assets/assetpacks/skirts01.html), [Suits 01](https://static.makehumancommunity.org/assets/assetpacks/suits01.html), [Shoes 01](https://static.makehumancommunity.org/assets/assetpacks/shoes01.html) | MargaretToigo |
| Hair bun | Hair 01 | RehmanPolanski |
| Polo shirt | Shirts 01 | namuhekam |
| Cargo trousers | Pants 01 | Cortu |
| One skin | [Skins 01](https://static.makehumancommunity.org/assets/assetpacks/skins01.html) | OnlyTheGhosts |
| Walk, run, idle, talk and sitting clips | [Universal Animation Library](https://opengameart.org/content/universal-animation-library) Standard | Quaternius |

[Art/people.py](Art/people.py) dresses eleven people, adds bags, straps and phones, bakes one atlas with grime and shade for each, builds three levels of detail (about 9,000, 1,700 and 440 triangles) and retargets the clips. Unpack the asset packs into one folder that is also MPFB's data folder, install MPFB into Blender 4.5 and run:

```sh
samples/Metropolis/Art/people.sh blender PACKS AnimationLibrary_Godot_Standard.glb samples/Metropolis/Assets
```

## Vehicles and street furniture

These are models from [tevy.dev](https://tevy.dev) (CC0), version 1: `lattice-tv-tower`, `elevated-expressway-straight`, `horizontal-traffic-signal`, `walk-signal`, `city-street-lamp`, `highway-street-light`, `pedestrian-guardrail-straight`, `vending-machine-bank`, `city-litter-bin`, `concrete-planter`, `ginkgo-tree`, `red-paper-lantern-string`, `skate-helmet`, `motor-scooter`, `delivery-scooter`, `city-taxi`, `hatchback`, `estate-car`, `suv`, `kei-van`, `delivery-van` and `non-step-city-bus`.

The number in a file name is its level of detail at the source. [Art/models.mjs](Art/models.mjs) downloads a level and writes a plain GLB with JPEG or PNG pictures. [Art/vehicles.mjs](Art/vehicles.mjs) packs each vehicle into one body and one wheel for two levels, with the colors in the vertices, so that each vehicle type draws at once. They are Node scripts because the Meshopt and Basis decoders are JavaScript libraries. `node Art/models.mjs OUT kei-van:1 kei-van:2` and `node Art/vehicles.mjs OUT Assets kei-van:1:2` rebuild the same bytes as the checked-in file.

These are scanned models from [Poly Haven](https://polyhaven.com/models) (CC0): `bar_chair_round_01`, `cardboard_box_01`, `exterior_aircon_unit`, `plastic_crate_02`, `potted_plant_01`, `potted_plant_02`, `security_camera_01`, `standing_chalkboard_01`, `trashbag`, `utility_box_01`, `utility_box_02` and `water_manhole_cover`. [Art/props.py](Art/props.py) downloads and reduces them in Blender 4.5. It also takes the photos of goods for the posters, from the Poly Haven models it lists under `ARTICLES`.

```sh
blender -b --python samples/Metropolis/Art/props.py -- CACHE samples/Metropolis/Assets CACHE/articles
```

## Walls and ground

[tools/metropolis-pictures.cs](../../tools/metropolis-pictures.cs) downloads these scans from [Poly Haven](https://polyhaven.com/textures) (CC0). The color goes into one picture. The normal and roughness go into a second one that ends in `-detail`.

| Picture | Scan |
| --- | --- |
| `asphalt` | `asphalt_02` |
| `paving` | `concrete_pavement_02` |
| `tile-white`, `tile-dark`, `tile-red` | `long_white_tiles`, `rectangular_facade_tiles`, `exterior_wall_cladding_02` |
| `granite`, `concrete`, `plaster` | `granite_tile_03`, `concrete_wall_006`, `painted_plaster_wall` |
| `panel`, `shutter` | `concrete_tile_facade`, `painted_metal_shutter` |
| `corrugated`, `bitumen` | `corrugated_iron_02`, `bitumen` |

## Rooms, far towers and signs

The same script makes three more sheets.

| Picture | Made from |
| --- | --- |
| `rooms` | Sixteen [Poly Haven panoramas](https://polyhaven.com/hdris) (CC0): `comfy_cafe`, `warm_bar`, `phone_shop`, `decor_shop`, `witsand_woolshop`, `cowboy_town_saloon`, `warm_restaurant_night`, `gym_01`, `poly_haven_studio`, `hotel_room`, `lythwood_room`, `billiard_hall`, `reading_room`, `yoga_room`, `anniversary_lounge` and `newman_lobby` |
| `towers`, `towers-night` | [ambientCG](https://ambientcg.com) (CC0) `Facade018B`, `Facade020B`, `Facade021B` and `Facade025B` |
| `signs` | Drawn by the script with invented names, the photos of goods from `props.py`, the panorama `lythwood_room`, and typefaces from [Google Fonts](https://fonts.google.com) under the SIL Open Font License |

The script expects the typefaces as TTF files in `CACHE/fonts`: Anton, Bebas Neue, Black Ops One, Dela Gothic One, DotGothic16, Hachi Maru Pop, Kaisei Decol, Kaushan Script, Lobster, Mochiy Pop One, Monoton, Noto Sans JP, Oswald, Pacifico, Playfair Display, Potta One, Rampart One, Reggae One, Righteous, RocknRoll One, Shippori Mincho, Train One, Yuji Syuku, Yusei Magic and Zen Kaku Gothic New.

```sh
dotnet run tools/metropolis-pictures.cs -- CACHE samples/Metropolis/Assets
```

## Sounds

These are recordings from [Freesound](https://freesound.org). The page of each one says [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), checked on 2026-12-24. [tools/metropolis-sounds.cs](../../tools/metropolis-sounds.cs) fetches them, checks the license again, cuts them, closes the loops and sets their levels. It needs ffmpeg.

| Sound | Recording | Author |
| --- | --- | --- |
| `street` | [Shopping Street Ambience](https://freesound.org/s/451734/) | florianreichelt |
| `voices` | [Medium Crowd Walla](https://freesound.org/s/867051/) | IENBA |
| `crossing` | [Japan_Tokyo_Roppongi_Crossing_Screeches_Chatter_Traffic.wav](https://freesound.org/s/364901/) | RutgerMuller |
| `avenue` | [Avenue Ambience Manhattan](https://freesound.org/s/875636/) | manhattanfw |
| `pier` | [bubble lapping  wave on concrete pier](https://freesound.org/s/838025/) | bruno.auzet |
| `wind` | [mountain wind heavy strong gusts Swiss Alps.flac](https://freesound.org/s/454092/) | kyles |
| `scooter` | [Scooter engine loop](https://freesound.org/s/747916/) | Dmitry_mansurev64 |
| `start` | [Aprilla SR-50 ( scooter sound )](https://freesound.org/s/591372/) | dif1891 |
| `step0` to `step5` | [Footsteps on Stone - Variations](https://freesound.org/s/784301/) | SecureSubset |
| `cuckoo` | [CuckooSignal.wav](https://freesound.org/s/98154/) | hrhk |
| `chirp` | [Traffic light crossing alert tweet.MP3](https://freesound.org/s/349395/) | macdaddyno1 |
| `horn` | [ship horn.wav](https://freesound.org/s/208714/) | monotraum |

```sh
dotnet run tools/metropolis-sounds.cs -- CACHE
```

## Made by the sample

The houses, shops, bridge, road markings, puddles, dirt, far shore, water and sky are generated by the sample's code and the shaders in [Art](Art).
