# Game assets

Put the files your game ships in `Assets/` beside `Game.csproj`. The generated project embeds that directory in the game assembly. Larger games can [ship it as asset packs](#ship-assets-in-packs) beside the executable and load levels in the background. Desktop, WebAssembly and headless sessions use the same loader. A deployed build includes **every file** matched by the resource glob, even if the manifest never mentions it. Keep private source files and working copies outside this directory.

Choose one source of truth. Either maintain the manifest directly or use [asset preparation](preparation.md) to generate it from source files in `Art/`. The same runtime loader validates both workflows.

## Declare the assets

Use `Assets/manifest.json` to give files stable IDs. A project with no assets can use `{}`. This example needs a PNG at least 64 pixels wide and 32 high, plus a model in `Assets/models/`.

```json
{
  "atlas": "tiles.png",
  "sprites": {
    "coin": [0, 0, 32, 32],
    "door": [32, 0, 32, 32]
  },
  "meshes": { "portal": "models/portal.obj" },
  "materials": {
    "gold": "#ffcb37",
    "frost": "#d2eeffb0"
  }
}
```

IDs are case-sensitive within each section. Start with an ASCII letter or digit, then use letters, digits, dots, underscores or hyphens. Paths are relative to `Assets/` and use forward slashes. Match filename case on every platform. Rename a file by changing its path in the manifest and keeping its ID.

The `texts`, `dialogues` and `captions` sections hold a game's [conversations and translations](dialogue.md).

## Draw from C#

Load the assets once in your game class. The loader caches a successful load for the assembly. Rebuilding the game picks up changed resources.

```csharp
private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
```

Sprites and legacy mesh batches share a scene atlas. [glTF scenes](gltf.md) carry their own material textures. For example, with a camera and scene already set up in `Draw`, select the graphic and add one instance.

```csharp
scene.Texture = _assets.Atlas;
var shape = is3D ? _assets.Mesh("portal") : _assets.Sprite("door");
scene.Add(shape, Matrix4x4.Identity, _assets.Material("gold"));
```

The example uses `Mantis.Game` and `System.Numerics`. Treat shared mesh arrays and atlas pixels as immutable. For repeated objects, pass a retained `Instance[]` to `scene.Add` so the renderer can reuse the GPU buffers. A new array signals changed instances.

## Format limits

| Entry | Supported data |
| --- | --- |
| `atlas` | One non-interlaced, 8-bit RGB, RGBA or indexed PNG, 1–4096 pixels on each axis. RGB becomes opaque RGBA. Palette transparency is preserved. Convert lower bit depths, grayscale or animated images to static RGBA before import. |
| [`scenes`](gltf.md) (.glb) | Static glTF scenes with hierarchy, independent textures, samplers and multiple materials. Prepare external images before loading. |
| [`scans`](scans.md) (.mscan) | Prepared photo scans in parts with levels. Read `assets.Scan(id)`. |
| [`splats`](splats.md) (.msplat) | Prepared Gaussian splats with levels and colliders. Read `assets.Splats(id)`. |
| [`environments`](preparation.md#bake-a-lighting-panorama) (.mibl) | A prepared lighting map for a PBR scene. Read `assets.Environment(id)` and share the map across draws. |
| [`prefabs`](prefabs.md) (.json) | Static mesh and sprite compositions, including nested references with transforms and local material overrides. Inspect leaf IDs through `assets.Prefab(id).Parts`. |
| `sprites` | `[x, y, width, height]` in integer pixels from the top left of the atlas. A sprite is an unlit, centered unit square in XY. Scale its transform to the desired aspect ratio. |
| [Sculta-Pipe](sculta.md) in `Art/` | Prepare a `.sculta` program as a named GLB scene or as a flat mesh. The runtime manifest points to the generated GLB or mesh detail file. |
| [`meshes`](mesh-details.md) (.mlod) | Prepared static levels, signed tangents and an optional local-space ray collider. Use `assets.Details(id)` for the full chain. `assets.Mesh(id)` returns level zero. With `{ "path": "….mlod", "stream": true }` the finer levels [load as the camera needs them](detail-streaming.md), through `assets.Streamed(id)`. |
| `meshes` (.obj) | OBJ positions (`v`), optional UVs (`vt`) and normals (`vn`), triangles and convex quads. Positive and relative indices are supported. Groups are flattened. Export normals for smooth surfaces. Missing normals use the triangle normal. Disable material library export and apply a tint in C#. |
| `meshes` (.glb) | Static binary glTF 2.0 with a single embedded buffer. The loader flattens the active scene, applies node transforms and accepts indexed or unindexed triangles. Missing normals give [flat faces](shapes.md#low-poly-games). Export normals for smooth surfaces. UV0 is preserved and vertex colors and material base color combine into display RGB. Bake textures into the scene atlas and remap UV0 before export. Embedded images, external resources, required extensions, compression, morph targets, skins and clips are unsupported. |
| `rigs` (.glb) | Skinned and rigid meshes under one skeleton, up to four influences per vertex, [morph targets](faces.md), named clips and embedded PNG or JPEG textures. An object with `path` and `"materials": true` also [keeps the materials of a rig without textures](animation.md#keep-the-textures-of-a-rig). See [skeletal animation](animation.md) for bind transforms, export limits and blending. |
| `meshes` (.vox) | MagicaVoxel 150 with one SIZE, XYZI and RGBA chunk. Coordinates keep their original axes, centered on the size box. Index zero is empty. The loader removes internal faces and merges adjacent coplanar faces with matching palette indices. |
| [`fonts`](fonts.md) (.ttf, .otf, .woff, .woff2) | One font face per ID, with TrueType or CFF outlines, including CID-keyed CJK fonts. Read `assets.Font(id)` and combine faces into a `Typeface`. Collections load their first face. |
| [`sheets`](2d.md#load-levels-and-sprites) (.aseprite, .ase) | Sprites with clips, events and slices. Read `assets.Sheet(id)`. |
| [`maps`](2d.md#load-levels-and-sprites) (.tmx, .tmj, .ldtk) | Orthogonal Tiled maps and LDtk projects with their tile sets and images. Read `assets.Map(id, level)`. |
| `materials` | RGBA multipliers written as `#RRGGBB` or `#RRGGBBAA`. Alpha defaults to 255. |
| [`sounds`](audio.md#load-recorded-sounds) (.ogg, .wav) | Ogg Vorbis, or WAV in 8, 16, 24 or 32-bit PCM or 32 or 64-bit float, mono or stereo, 8 to 192 kHz. Loading reads headers only. Short clips decode on first playback and long ones stream. |

For lit world draws, [pack a metallic-roughness atlas](materials.md) from matching RGBA8 images and assign `Mesh.Material`. This is an opt-in C# workflow. Use the `scenes` section for textured static GLBs and `rigs` for textured characters. The `meshes` section keeps its original flattening behavior.

OBJ texture coordinates use a bottom-left origin and the loader flips V for the atlas. Mantis samples the atlas with nearest filtering and clamped edges. Untextured geometry uses UV `(0, 0)`. Reserve a white pixel there when combining colored geometry and sprites. An omitted atlas defaults to a white pixel.

## Validate and inspect

`Assets.Load` validates every declared asset, including unused ones. It rejects unsupported sections, missing files, duplicate properties, invalid sprite rectangles and malformed model or image data. OBJ syntax errors include a line number. Lookups for unknown IDs fail when the code requests them. Exercise gameplay branches that choose IDs dynamically.

`Assets.Metadata` exposes each asset's kind, stable ID, source and relevant details such as pixel bounds, triangle counts or tint. For in-memory tests, `Assets.Load(manifestStream, open)` accepts a callback that maps a relative path to a fresh stream or returns `null` for a missing asset. The loader closes each returned stream. The caller owns the manifest stream.

## Read a picture yourself

`Assets.ReadPng` and `Assets.ReadJpeg` turn a stream into an `Atlas` with RGBA8 pixels, for pictures without a manifest entry such as a loading screen. Neither needs a graphics device, so a background thread can call them.

```csharp
using var file = Assets.Open(typeof(ProjectGame).Assembly, "loading/harbor.jpg")!;
Atlas picture = Assets.ReadJpeg(file);
```

`ReadJpeg` reads baseline and progressive files with 8 bits per channel, in grayscale, YCbCr or RGB, up to 4,096 pixels on each side. Pass a second argument to raise or lower that limit, up to 8,192. The result is opaque and within 3 of 255 levels of libjpeg in the tests. It ignores embedded color profiles and the EXIF orientation, so save photos upright and in sRGB. CMYK, 12-bit, lossless and arithmetic-coded files throw an `InvalidDataException`, and so do files that are cut short.

JPEG suits photos and painted pictures. Keep PNG for normal maps, masks, pixel art and anything with transparency.

## Ship assets in packs

A game with hundreds of megabytes of assets should not decode them all before its first frame. Add `Assets/packs.json` to split the files into groups, such as one per level:

```json
{ "groups": { "town": ["town/"], "forest": ["forest/", "shared/pine.glb"] } }
```

Each entry is a folder ending in `/` or a file, relative to `Assets/`. The longest match wins. Every file that matches no group, including `manifest.json` and `packs.json`, is in the **core** group. Group names use lowercase letters, digits, `-` and `_`.

`Assets.Load` loads only the core group. Load the others when the game needs them:

```csharp
var assets = Assets.Load(typeof(ProjectGame).Assembly);
AssetLoad town = assets.LoadGroup("town");      // starts in the background, or returns the running load

// In Draw, each frame: show a loading screen until it completes.
if (!town.IsCompleted) return DrawLoading(town.Progress);
var hut = town.Assets.Mesh("hut");              // same IDs as before; core IDs resolve too

assets.Unload("town");                           // between levels
assets.FetchAhead("harbor");                     // the level after this one
```

When two systems need the same group, give each a separate `using var lease = assets.AcquireGroup("town", token);` and await `lease.Task` or poll progress. Keep the lease for the entire time the group is in use. Cancelling one lease leaves other leases intact. Disposing the last one releases the group. A manual `LoadGroup` also pins it until `Unload` and a manual `AssetLoad.Cancel` still stops that shared load. Use leases for all owners that need independent cancellation.

`FetchAhead` tells a browser which group is next. The page downloads its files into the browser's cache while nothing else loads, sharper texture levels included, so the later `LoadGroup` hardly waits for the network. Nothing is decoded or kept in memory. On a desktop it does nothing.

`AssetLoad` reports `Progress` from 0 to 1 by bytes, `Task` completes with the group's `Assets`, and `Cancel()` or a cancelled token stops it. A failed or cancelled load is forgotten, so a later `LoadGroup` starts again. A group's lookups fall back to the core assets, so its prefabs can use core meshes and materials. Sprites follow the atlas and materials always stay in the core group. `Unload` drops the group. Its meshes, textures and GPU buffers are freed once the game stops drawing and holding them. `LoadedGroups` lists the groups that are ready.

Keep gameplay independent of when a load finishes, so replays stay deterministic. Start a load from a tick if you like, but enter the level through an explicit input, or check completion only in `Draw`. `mantis check` loads every group and labels each asset with its `group`. When files are broken, it prints a line for each of them, in every group. `LoadAllGroups()` does the same in a test, and `AssetLoad.Wait()` blocks on one group in tools. Never wait in a browser game, because the download needs the page's thread.

**Exports.** With `packs.json` present, `mantis export desktop` stops embedding `Assets/` and writes `core.mpak` plus one `.mpak` per group: in `assets/` beside the executable, or in `Contents/Resources/assets` of a macOS app. Pass `--assets embedded` or `--assets packs` to choose explicitly. Web exports write [separate files](#web-exports) instead, and download a group's files when the game loads it. `--assets packs` writes packs to the web site's `assets/` folder. A pack stores each file unchanged with its SHA-256, and loading checks the hash. Desktop games read the packs from disk. Browser games with packs fetch `core.mpak` before the game starts, with its download on the page's loading bar, and each group's pack when it loads. Every kind uses the same IDs as the embedded build, and `Assets.Source` reports `embedded`, `packs`, `files`, `directory` or `callback`. To export packs or separate files, a project's `Game.csproj` needs the `MantisAssetPacks` condition that new projects have. Projects made before it can copy the two lines from [the template](../templates/game/Game.csproj). A project can also embed files from other folders by giving them a `LogicalName` that starts with `Assets/`, as [Spanbreaker](../samples/Spanbreaker/Game.csproj) does with a film's assets. The export then ships everything that a development build embeds.

Development builds keep embedding `Assets/`, and `mantis play --watch` reloads groups too: after an edit, every group the running game had loaded is loaded again from the new files before the game is rebuilt. `Assets.LoadPacks(directory)` reads packs directly, for example in a test of an export.

Measured with [a 400 MB set](../tests/asset-packs-measure.cs) of 100 static GLB meshes in four 100 MB level groups, on a 4-core Linux container, median of three fresh processes:

| Variant | Until core assets are ready | Until loaded | Peak memory |
| --- | --- | --- | --- |
| Embedded, everything at start | 4,166 ms | 4,170 ms | 1,284 MB |
| Packs, core group only | 119 ms | 122 ms | 70 MB |
| Packs, core then one level | 121 ms | 1,512 ms | 290 MB |
| Packs, every group at once | 136 ms | 1,748 ms | 1,143 MB |

Groups decode in parallel on desktop, which is why loading all four is faster than the embedded build.

## Web exports

`mantis export web` writes each asset as its own file in the site's `assets/` folder, so the page can start before everything has arrived. It needs no setup in new projects.

- **Names.** A file is named by the hash of its content, and the page checks that hash. A second visit takes unchanged files from the browser's cache, also after a new release at the same address. `index.html` names the index that maps asset paths to files.
- **Compression.** The export compresses a file with gzip when that saves at least 5%, because many hosts do not compress model and texture files themselves. Models and environments travel with their numbers in another order, which packs 15 to 40% smaller. The game puts them back without loss. Prepared surfaces and screens repeat the engine's shader template, so the export writes each line once into a file that they share, and gives the variables of their WGSL functions short names. That took 88 surfaces from 6 MB to 0.9 MB. The host only has to serve `.bin` and `.json` files.
- **Textures.** A prepared texture (`.mtex`) larger than 256 texels starts as a preview of 256 texels or less. The scene starts with previews, and the page then loads the sharper levels in the background, one texture per frame. It loads only the encoding that the player's GPU samples, such as BC on a desktop and ASTC on a phone. [Pressed textures](preparation.md#press-textures-for-the-web) download as a fraction of their blocks, which a worker of the page restores. If one fails to load, its preview stays. While the game runs, sharper levels leave the page's memory once the GPU has them. A texture that nothing drew for a while can show its preview for a moment when it returns, until the browser's cache has delivered the file again.
- **Groups.** The core group loads before the game starts, beside the runtime. The files of [a group](#ship-assets-in-packs) load when the game calls `LoadGroup`.

A page with `?capture=1`, and a film paused with `?tick=N`, wait for every texture, so their pictures match an embedded build. Preview pixels are for display. A game that reads `Atlas.Pixels` of a prepared texture in a tick would see different values, so keep gameplay data in another file.

Read data without a manifest entry with `Assets.Open(assembly, "heights.raw")`. It works for embedded assets and every kind of export. Reading the assembly's resources directly fails when the assets are not embedded, and the export prints a note when it finds such code.

`window.mantisAssets` counts the files, their downloaded bytes and the textures that are expected, sharp or missed. Pass `--assets embedded` for a site whose game assembly holds everything, for example when a script loads the runtime files itself. A project whose `Game.csproj` lacks the `MantisAssetPacks` condition still exports that way.

Downloads of the largest sample scenes, ahead-of-time runtime not included (about 18 MB before the host's compression), in MB:

| Scene | Assets embedded | Before the scene starts | Sharp textures afterwards |
| --- | ---: | ---: | ---: |
| Threshold | 49.1 | 5.8 | 10.1 |
| Clerestory | 49.1 | 6.9 | 11.1 |
| First Light | 48.1 | 5.8 | 23.7 |
| Outpost | 26.4 | 1.2 | 5.7 |
| The Crossing | 39.1 | 22.7 | 3.1 |

The Crossing gains least because its character GLB holds 13.6 MB of PNG textures, which load whole. [Prepare such textures](preparation.md) to stream them.

See [The Crossing manifest](../samples/Crossing/Assets/manifest.json) for a mixed scene. Its [asset guide](../samples/Crossing/ASSETS.md) lists source files, dimensions, orientations and texture preparation. Use `mantis check --project samples/Crossing` to inspect IDs, vertex counts and triangle counts. An unsupported model fails preflight with its ID and source path.
