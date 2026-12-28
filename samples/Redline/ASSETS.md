# Redline Rally assets

## Driving sounds

The nine WAVs in `Assets/Audio/` are original Sound-generated effects made for this project. The engine uses separate idle, low-load exhaust and sustained high-load intake layers. Road, rain and tire scrub supply the running textures. The short shift, turbo and impact samples play as events. Neither car uses manufacturer recordings.

The game files are 24 kHz 16-bit PCM. The impact, road and rain retain stereo. The source takes were trimmed, high-pass filtered, equalized and gain matched. Sustained sections use phase-matched overlapping ends. The baked loops include the crossfade, so use the entire file. Retune engine pitch and cockpit filtering in `Audio.cs` if replacing a layer. These WAVs are registered in the asset manifest. No separate runtime audio codec or network service is needed.

## Surface maps

The loose source images live in `Art/Masters/` and `Art/Tiles/`. Their 19 runtime maps are in `Assets/Surfaces/`. The bake converts moss, snow and wet soil heights to normal maps and limits the six crowd atlases to 512 pixels on their longest side. Each file contains mip levels for BC7 colour or BC5 normals and a compressed representation for web streaming. Mantis uses the content hashes in `Assets/surfaces.txt` to separate small previews from the higher detail levels during export.

From the repository root, run the generator for the image you have changed, then rebake and check the results. The wrap tool uses librsvg, Cairo, DejaVu Sans and ImageMagick on Linux. The road and spray tools require ImageMagick 7 and a full checkout.

```sh
dotnet run tools/redline-road.cs
dotnet run tools/redline-wrap.cs
dotnet run tools/redline-spray.cs
dotnet run -c Release tools/redline-textures.cs
dotnet run -c Release tools/redline-textures.cs -- --check
```

The bake reports obsolete hashes. Review and remove those superseded files in `Assets/Surfaces/` before checking, then commit the updated index, bakes and masters together. Regenerate the smaller tiling detail maps with `python3 samples/Redline/Art/textures.py` using NumPy and Pillow. Add `--masters` to regenerate the 4096 × 4096 reference versions in `Art/Masters/`.

## Prepared scenery

Six original CC0 scenes live with their import recipe in `Art/Scans/`. Mantis prepares their meshes and 30 shared material maps in `Assets/Scans/`. This keeps the original scene files out of the browser package and avoids rebuilding texture pyramids during launch. Keep the scene keys in `Assets/manifest.json` in sync. The road, flake and wrap maps still use the separate surface bake above.

After building the Release CLI, run these from the repository root to regenerate, then verify the installed files.

```sh
dotnet run -c Release tools/redline-scans.cs
dotnet run -c Release tools/redline-scans.cs -- --check
```

## Sources and models

The forest models and ground textures are CC0 assets by Poly Haven, packaged by the Mantis Wilderness sample. Sources include fir_tree_01, fir_sapling_medium, fern_02, dead_tree_trunk, tree_stump_01, rock_moss_set_01, rocky_trail and forrest_ground_01. See https://polyhaven.com/license and samples/Wilderness/ASSETS.md for source links and processing notes. The font is Chakra Petch Bold Italic under the SIL Open Font License. The Lynx RS, Kestrel GT and wheels are original Sculta models under MIT.

Snow, wet soil and rock surface pairs are CC0 Poly Haven scans (snow_02, brown_mud_03, rock_face_03) from samples/Slipface. The rock pair remains in the masters for authoring. The roadside now uses the forest atlas for both boulders and exposed rock. See samples/Slipface/ASSETS.md.

The 1024 × 1024 flake.jpg and twill.jpg detail maps are original MIT assets generated with Art/textures.py. These seamless finishes tile independently of the livery.

Edit the pressed panels, lamp housings and lenses in `Art/lynx.sculta` and `Art/kestrel.sculta`. The `Signal` material identifies the stop lamps. The swept spokes, gravel tread and fixed `Caliper` are in `Art/wheel.sculta`. Keep the parts at a shared origin so the game can group them by finish before deformation. Mantis bends the included Chakra Petch lettering around the sidewall at load time.

Follow the [Sculta setup](../../docs/sculta.md#install-the-optional-compiler) for the locked compiler. Run `dotnet run tools/sample_models.cs -- --project Redline --write` at the repository root to update the three matching GLBs, then `dotnet run tools/sample_models.cs -- --check` to compare every sample against its source.

The meadow grass patch, grass clump, sugar maple, plane tree and hay barn are CC0 models from Tevy, packaged by the Mantis Touchdown sample. See https://tevy.dev/models/meadow-grass-patch, https://tevy.dev/models/grass-clump, https://tevy.dev/models/sugar-maple, https://tevy.dev/models/plane-tree and https://tevy.dev/models/hay-barn.

The ocean.jpg and scarlet.jpg 4096 × 2048 wrap atlases are original MIT assets. Their lettering was rasterized using DejaVu Sans Bold. Rebuild with tools/redline-wrap.cs.

Timber Pass uses forest-track.jpg (4096 × 4096 albedo) and forest-normal.jpg (2048 × 2048 tangent-space normal). The composite combines the Wilderness gravel and moss with CC0 Poly Haven concrete_debris, gravel_stones and brown_mud scans packaged by the Touchdown sample. The original tread and compaction patterns are generated by tools/redline-road.cs. See samples/Touchdown/ASSETS.md for links.

The original spray.png dirt mask is generated with `dotnet run tools/redline-spray.cs` from the repository root with ImageMagick 7. The windscreen beads are procedural Mantis geometry and material data. Both are MIT licensed.

The stand uses six CC0 rigs, their colour atlases and sampled poses from Mantis Metropolis. Run `dotnet run tools/redline-crowd.cs` from a full Mantis checkout to rebuild stands.bin and fan-*.jpg. The following source list is reproduced from samples/Metropolis/ASSETS.md.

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
