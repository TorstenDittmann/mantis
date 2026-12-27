# Prepare an atlas and game assets

`mantis prepare` packs individual PNGs into one texture and produces a [runtime asset manifest](assets.md). It runs offline, without a graphics device or a build of the game. Existing games with a hand-written manifest can keep using it.

## Start with a generated game

In a project created with `mantis new`, create `Art/` next to `Game.csproj`. Save two PNGs as `Art/coin.png` and `Art/gate.png`. Create `Art/prepare.json`.

```json
{
  "sprites": { "coin": "coin.png", "gate": "gate.png" },
  "materials": { "gold": "#ffca45", "ghost": "#ffffff80" },
  "padding": 1
}
```

From the project directory, run the following commands. When running from elsewhere, append `--project DIR`.

```sh
mantis prepare
mantis prepare --check
mantis check
```

The first command validates and publishes the files. The second checks freshness without writing. The third builds the project and checks the embedded assets. Run `prepare` after changing the recipe or a source and rebuild the game to pick up the results.

A [game-owned host](game-loop.md#prepare-and-watch-with-the-cli), an executable project on `Mantis.Native` such as [Picket](../samples/Picket), prepares the same way: keep `Art/` next to its project file and pass `--project DIR`. There `mantis check` validates the assets without building or running the game.

In your game class, keep a reference to the prepared assets.

```csharp
private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
```

In `Draw`, use the same atlas for all batches. This draws a gold-tinted coin using its authored aspect ratio.

```csharp
scene.Texture = _assets.Atlas;
var coin = _assets.Metadata.Single(a => a.Kind == "sprite" && a.Id == "coin");
var shape = Matrix4x4.CreateScale(coin.Width / (float)coin.Height, 1, 1);
scene.Add(_assets.Sprite("coin"), shape, _assets.Material("gold"));
```

## Models, tints and credits

The following example includes a static mesh, a skinned model and license notes. Supply the correct rights and attribution for your own sources.

```json
{
  "sprites": { "sail": "textures/sail.png" },
  "materials": { "sea": "#40849a" },
  "meshes": { "boat": "models/boat.obj" },
  "rigs": { "ray": "models/ray.glb" },
  "license": "Original artwork by the project authors",
  "licenses": { "textures/sail.png": "CC0-1.0, sail texture by the project authors" }
}
```

- `sprites` maps stable IDs to individual PNGs. Two IDs referencing the same path share one rectangle.
- `materials` maps IDs to `#RRGGBB` or `#RRGGBBAA` tint multipliers.
- [Sculta-Pipe](sculta.md) programs can appear in `scenes` and `meshes`. Mantis compiles these sources into GLBs with the configured external compiler before loading the result. Read `scultaVersion` and `scultaCompiled` in the report.
- `meshes` accepts OBJ, static GLB and VOX. `rigs` accepts skinned GLB. String paths copy model bytes unchanged and preflight them with the runtime loader. Use a [mesh object](mesh-details.md) such as `{"source":"urn.obj","lod":[0.5,0.2],"collision":true}` to bake tangents, detail levels and a ray collider offline. Materials embedded in an external library, texture references and automatic UV rewriting are outside this step.
- [`scenes`](gltf.md) packs static glTF or GLB files with their buffers and images. See `scenesPacked` in the report and `scenes` in the metadata for the outputs and their dependencies.
- [`scans`](scans.md) splits dense photo scans into parts with levels that load as the camera needs them.
- [`splats`](splats.md) packs captured scenes from PLY or glTF with coarser levels and hand-placed colliders.
- [`prefabs`](prefabs.md) maps stable IDs to JSON files that place meshes, sprites and other prefabs. References can override materials by part path. The same preflight runs when preparing the recipe and loading the manifest.
- [`surfaces`](surface-shaders.md) maps IDs to GLSL surface functions with optional named parameters. Preparation needs glslang and SPIRV-Cross only when a surface source, its parameters or the engine template changes. Read `surfacesCompiled` and `shaderTools` in the report.
- [`screens`](screen-shaders.md) maps IDs to GLSL screen functions with up to eight named parameters. They compile like surfaces. Read `screensCompiled` in the report.
- `sounds` maps IDs to WAV or Ogg Vorbis files. `prepare` copies each one and checks its header with the runtime loader. Games play them with `Assets.Sound(id)`, as in the [audio guide](audio.md#load-recorded-sounds). An entry is a path, or `{ "path": "theme.ogg", "stream": true, "loopStart": 12.0, "loopEnd": 96.0 }` with the same settings as in the manifest.
- [`particles`](particles.md) maps IDs to JSON particle effects. `prepare` validates each one and copies it. Games read them with `Assets.Particles(id)`.
- [`texts`, `dialogues` and `captions`](dialogue.md) map IDs to the words of each language, conversations and subtitles. `prepare` checks them together. The `texts` field of the result lists [missing translations](dialogue.md#find-missing-translations).
- [`resolves`](accumulation.md) maps IDs to GLSL resolve functions that read the accumulation layer, with up to eight named parameters. They compile like screens. Read `resolvesCompiled` in the report.
- `license` supplies default credits. Each `licenses` entry overrides the default for one exact input path. An entry can also be an object with `title`, `author`, `license` and `source`, and then [reaches the exported game](scans.md#credits). The command reports missing credits in `missingLicenses`. It cannot determine ownership or grant rights. Keep any required license texts and attribution visible as their terms require.

All input paths are relative to `Art/`. Use forward slashes, ASCII letters, numbers, underscores, periods, spaces and hyphens. Match filename case. Absolute paths, path traversal, symbolic links and case collisions are rejected. Keep private sources outside `Assets/`. Generated games embed the entire `Assets/` tree, including metadata and license notes, for both desktop and browser exports.

## Bake a lighting panorama

Put a Radiance RGBE panorama such as `studio.hdr` in `Art/`. Add an `environments` object to the recipe. Each ID can name a file or specify the face size and sample count.

```json
{
  "environments": {
    "studio": "studio.hdr",
    "preview": { "source": "studio.hdr", "size": 16, "samples": 32 }
  }
}
```

The short form uses size 32 and 128 samples. Supported sizes are 1–256 and sample counts 1–4096. Record credits alongside the other sources. Run `mantis prepare` on a CPU and rebuild the game. Load the checked map once through the same asset collection as your other resources.

```csharp
var map = _assets.Environment("studio");
scene.Environment = new EnvironmentLighting(map, Rotation: .25f, Intensity: 1f);
```

Use a lit PBR scene. See [environment lighting](environment-lighting.md) for orientation and shading. The source stays in `Art/`. The game embeds only the resulting `.mibl` and metadata. The output name depends on the source SHA-256, filter version, size and sample count. Identical inputs share one output even across aliases. Changing an unrelated sprite, another environment or a credit reuses matching maps. The result includes the ID count in `environments` and the first ID for each newly calculated map in `environmentsBaked`. A stale `--check` can perform a bake in memory but never publishes files.

The [decoder](../src/Mantis.Cli/Projects/Radiance.cs) reads flat RGBE and per-channel run-length encoding, including both axis orders and all axis directions. It normalizes pixel order to top-down rows. It leaves gamma and exposure metadata unapplied. Convert XYZE and old-style RGBE repeat markers first. The header limit is 16 KiB. Each dimension is limited to 16,384 pixels with up to 8,388,608 pixels total. Values outside the finite nonnegative half-float range are rejected. Unique prepared environment files must fit in 128 MiB.

## Prepare large textures

Add a `textures` section to prepare the images of every `scenes` entry offline. Without it, scenes keep embedded PNGs up to 4,096 pixels and hosts build mipmaps at load time.

```json
{
  "scenes": { "hall": "hall.glb" },
  "textures": { "formats": ["bc"], "anisotropy": 8 },
  "targets": {
    "web": { "textures": { "formats": ["astc", "bc"], "anisotropy": 4, "maxSize": 4096 } }
  }
}
```

Each image becomes an `Assets/Prepared/<sha256>.mtex` file beside the scene GLB. The file holds the full mip chain once per listed format, in order of preference. The GLB refers to it by name with the `image/vnd.mantis.texture` MIME type. Hosts upload the first format the GPU supports. Otherwise they decode the first chain on the CPU and upload RGBA8 levels. They never generate mipmaps for a prepared image.

| Setting | Choices | Default |
| --- | --- | --- |
| `formats` | One to four of `bc`, `astc`, `etc2` and `rgba8` | `["bc", "astc"]` for `web`, `["astc"]` for `phone`, `["bc"]` otherwise |
| `anisotropy` | 1–16 samples for trilinear and linear-mipmap samplers | 8 |
| `maxSize` | Power of two from 1 to 8,192. Larger sources halve until they fit | 8,192 |
| `press` | Quantizer steps for [small web downloads](#press-textures-for-the-web), such as `{ "color": 8, "data": 16, "normal": 10 }` | Off |

| Family | Color and data maps | Normal maps | Hosts |
| --- | --- | --- | --- |
| `bc` | BC7, 1 byte per texel | BC5 RG, 1 byte per texel | Desktop GPUs with the WebGPU `texture-compression-bc` feature |
| `astc` | ASTC 4x4, 1 byte per texel | ASTC 4x4 | Mobile and Apple GPUs with the WebGPU `texture-compression-astc` feature |
| `etc2` | ETC2 RGBA8 with EAC alpha, 1 byte per texel | EAC RG11, 1 byte per texel | Kept for future targets. The hosts have no ETC2 path yet and use the RGBA8 fallback |
| `rgba8` | Uncompressed, 4 bytes per texel | Uncompressed | Every host |

Preparation reads the material that uses each image to pick its role. Base color and emissive maps filter in linear light and stay sRGB. Each mask material's base color keeps its alpha-test coverage at every level, so cutout foliage and fences do not thin out at a distance. Normal maps store X and Y only. Every level is renormalized and the shader rebuilds Z. Other maps filter as linear data. An image shared by a normal map and another slot is treated as data. The first mask cutoff applies to a shared color image. GPUs take block formats only when both sides of the full-size image are divisible by four, so preparation stretches other images by up to three texels. Images with a side below four texels use the RGBA8 fallback.

The report's `textures` object lists `count`, newly `encoded` files, `diskBytes`, `downloadBytes`, `fallbackGpuBytes` and `formats` with stored and resident bytes per encoding. `items` holds the same values per file, with the source size and role. Download bytes estimate a server's deflate compression. GPU bytes count every level of one encoding without alignment or driver overhead. The metadata keeps the same values under `textures`. `mantis check` shows each map's anisotropy and prepared role, levels and formats under `mappedMaterials`.

The texture settings, source digest, role, cutoff and encoder version name each file. Unchanged images reuse their files across runs, scenes and targets. Changing a setting encodes again. On four CPU cores the test prepared its 2K, 4K and 8K sets of three maps in about one minute for BC and two minutes for BC plus ASTC.

The [texture test](../tests/textures-smoke.cs) measured three 2K, 4K and 8K maps: color, normal and cutout.

| Maps | Formats in the files | Disk MB | Download MB | Resident GPU MB | RGBA8 fallback GPU MB |
| --- | --- | ---: | ---: | ---: | ---: |
| 3 × 2K | BC (desktop default) | 16.8 | 4.5 | 16.8 | 67.1 |
| 3 × 4K | BC | 67.1 | 17.8 | 67.1 | 268.4 |
| 3 × 8K | BC | 268.4 | 69.7 | 268.4 | 1,073.7 |
| 3 × 2K | ASTC and BC (web default) | 33.6 | 8.9 | 16.8 | 67.1 |
| 3 × 4K | ASTC and BC | 134.2 | 34.9 | 67.1 | 268.4 |
| 3 × 8K | ASTC and BC | 536.9 | 136.6 | 268.4 | 1,073.7 |
| 3 × 2K | RGBA8 and ETC2 | 83.9 | 17.1 | 16.8 with ETC2, 67.1 without | 67.1 |
| 3 × 4K | RGBA8 and ETC2 | 335.5 | 66.1 | 67.1 with ETC2, 268.4 without | 268.4 |

A host keeps one chain resident, so extra formats only cost disk and download. The download column assumes the web server compresses the files. Keep 8K maps for desktop targets. A browser needs a download over 100 MB and a GPU with BC or ASTC support for one 8K set, so use `maxSize` 2048 or 4096 in the `web` target.

### Press textures for the web

GPU blocks hold 8 bits per texel and hardly compress, so sharp textures make up most of a large game's download. With `press`, preparation also stores the levels above 256 texels in a form of 0.5 to 3 bits per texel, made from the original pixels. A web export sends that form instead of the BC blocks, and the page turns it into BC blocks in a worker while the game runs. Desktop builds, phones and previews use the blocks as before.

```json
{ "textures": { "formats": ["bc"], "press": { "color": 8, "data": 16, "normal": 10 } } }
```

Each number is a step from 1 to 64 in units of an 8-bit channel. The largest errors stay near half a step, and the average error is about a quarter of it. A smaller step keeps more and downloads more. An empty object uses the steps above. The blocks lose something themselves, most in data maps with four unrelated channels, so a step of 20 there is lost in what BC7 already changed. Compare pictures of your game with both forms before you choose larger steps.

In [At the Mountains of Madness](../samples/Madness/README.md) this took 90 textures from 375 MB to about 105 MB. A browser needs about 1.5 seconds of one worker for a 2,048 × 2,048 map with four channels. Up to three workers share the work.

## Round models

Tools write the numbers of a model as 32-bit floats, whose lower half is noise. `"models": { "round": true }` rounds every rig: positions to 1/65,536 of the largest coordinate, directions to 1/2,048, texture coordinates and animation to 1/32,768 and weights to 1/1,024. The files keep their size, but a web export packs them to about two thirds. The rigs of At the Mountains of Madness went from 26 MB to 17 MB.

## Find the output

| File | Contents |
| --- | --- |
| `Assets/manifest.json` | Runtime IDs, sprite rectangles, material tints and model resource paths |
| `Assets/Prepared/atlas.png` | RGBA8 atlas when the recipe includes sprites |
| `Assets/Prepared/<sha256>.<ext>` | Byte-for-byte copies of declared models, rigs and prefab compositions |
| `Assets/Prepared/<sha256>.glb` | Self-contained glTF scene with embedded PNG images when using `scenes` |
| `Assets/Prepared/<sha256>.mscan` | Parts and levels of a photo scan when using `scans` |
| `Assets/Prepared/<sha256>.mtex` | Prepared texture with mip chains per GPU format when using `textures` |
| `Assets/Prepared/<filter-key>.mibl` | Versioned environment map and checksum, one per distinct source and filter combination |
| `Assets/Prepared/metadata.json` | Source hashes, byte counts, credits, atlas dimensions, UVs, output digests and build fingerprint |
| `Assets/Prepared/metadata.sha256` | Integrity check for the generated metadata |

The first atlas pixel is opaque white for models that sample UV `(0, 0)`. Sprite coordinates use a top-left origin. In the metadata, `atlas.sprites.coin.rect` is `[x, y, width, height]` and `atlas.sprites.coin.uv` is `[u0, v0, u1, v1]`. To convert an existing normalized texture coordinate into atlas space, interpolate each component between its corresponding bounds. The same two bounds are available at runtime as the UVs of vertices 0 and 2 of `_assets.Sprite("coin")`. Recompute any baked model coordinates when the layout changes.

## Select assets for an export

A game can use the same IDs across platforms while shipping smaller images, meshes and environment maps to the browser. Leave out `--target` for a universal build. A universal build uses only the base recipe and can be exported to either host.

```json
{
  "sprites": { "portrait": "portrait.png", "star": "star.png" },
  "scenes": { "door": "door.glb", "steps": "steps.glb" },
  "environments": { "sky": { "source": "sky.hdr", "size": 64 } },
  "targets": {
    "web": {
      "sprites": { "portrait": "portrait-small.png" },
      "scenes": { "door": "door-low.glb" },
      "environments": { "sky": { "source": "sky.hdr", "size": 16 } }
    }
  }
}
```

The `web`, `desktop` and `phone` sections overlay the base recipe by ID. An override replaces one complete entry, including any omitted environment settings that revert to their defaults. Unmentioned entries such as `star` and `steps` are inherited. You can override `padding`, the whole `textures` object and individual entries in `sprites`, `scenes`, `meshes`, `rigs`, `materials`, `prefabs`, `particles`, `environments` and `licenses`. Use target-specific license entries for loose files referenced only by that variant.

```sh
mantis prepare --project MyGame --target web
mantis prepare --project MyGame --target web --check
mantis export web --project MyGame --out dist-web
mantis prepare --project MyGame --target desktop
mantis export desktop --project MyGame --out dist-desktop
```

There is one active manifest. Switching targets replaces the prepared files, so finish one export before preparing another. Headless checks use the same active set as a visual host. Export verifies the managed receipt, rejects the wrong target and checks for changed inputs if the recipe is present. A project distributed without the source recipe can use its intact prepared files. Hand-authored manifest projects need no preparation. Keep source art in `Art/` because the default project embeds everything under `Assets/`.

## Repeat builds and automation

The CLI hashes the first two numbers of its version, the active target, source bytes and effective recipe, ignoring file timestamps, JSON whitespace and object key order. A matching fingerprint and intact output hashes skip rebuilding. Changes to materials, credits or model bytes reuse the atlas. Changes to sprite IDs, paths, PNGs or padding rebuild it. Packing sorts unique paths by descending height and width with an ordinal filename tie-breaker, then tries power-of-two shelf widths and trims empty columns. The PNG carries no timestamps. Use the same tool and .NET runtime version for byte-level reproducibility.

`mantis prepare --check` exits 0 for current outputs, 1 for missing or stale preparation, and 2 for invalid inputs or conflicting edits. JSON reports include `status`, `cached`, `atlasReused`, `fingerprint` and the metadata path. `changed` lists added, removed or modified file dependencies. A recipe-only change can produce an empty file list.

Read `toolVersion` and `target` to identify the cache entry. `outputs.written`, `outputs.reused` and `outputs.removed` compare file paths and SHA-256 digests against the previous generation. Paths are relative to `Assets/` and include the runtime manifest. They exclude the receipt and metadata. With `--check` the comparison is a prediction. Reused means identical output bytes, even when a changed tool regenerated the data. Use `meshesBaked`, `scenesPacked`, `atlasReused` and `environmentsBaked` to see which conversions ran. `toolVersion` holds the first two numbers of the version of Mantis. When they change, the conversion cache is no longer used. Prepare once more after such an upgrade. For byte comparisons keep the same .NET runtime and optional Pillow version.

A project MCP server started with `mantis mcp --project DIR` exposes `prepare`. Send `{}` to prepare or `{"check":true}` to check without writing. Stale output during a check is a tool error with a JSON report. The server uses the project selected at startup.

Preparation accepts a missing manifest or the starter `{}` on the first build. Subsequent writes require intact generated files. Before adopting this workflow, move a hand-authored manifest and any existing `Assets/Prepared` directory to a safe place. After a merge, [prepare again](#merge-branches-that-both-prepared-assets). If a generated file was edited or removed, preserve the remaining pair elsewhere, apply your edits to the sources and rerun `prepare`. Other files in `Assets/` are left alone. When committing outputs, keep Git from changing their bytes on checkout, including line endings in JSON, OBJ and SHA-256 files.

## Merge branches that both prepared assets

When two branches both change art, Git reports conflicts in `Assets/manifest.json` and under `Assets/Prepared`. Leave those files as they are:

1. Resolve `Art/prepare.json` and the other sources in `Art/`. They are the only files here that a person edits.
2. Run `mantis prepare` with the target that the branches used. It sees the unfinished merge in `metadata.sha256`, checks every prepared file against what either branch recorded, and writes a manifest and a receipt for both. Meshes, textures, environment maps and shaders that one of the branches converted are used again, so most merges need no shader compiler. Scenes, scans and the atlas are packed again.
3. Add `Assets/` to the merge and commit it.

Any style of conflict marker works. A changed file that neither branch recorded is still refused.

If somebody resolved the conflicts by taking one side, the receipt matches that side and files of the other are left over. Run `mantis prepare --rebuild`. It drops files with names that `prepare` gives, if the receipt does not list them with their content, and prepares again. It stops at any other file in `Assets/Prepared`. A project MCP server takes `{"rebuild":true}`.

## Recover an interrupted publication

Preparation stages the new files on the project's filesystem and verifies their hashes. The previous manifest and prepared directory remain recoverable until the new manifest is installed. A process exit can leave a journal in `.mantis-prepare/`. This directory may contain the only complete copy of the previous generation.

1. Leave `.mantis-prepare/` and `Assets/` together. A read-only check reports the interruption and exits 2.
2. Run `prepare` again with the intended target and without `--check`. Under the project lock the CLI verifies both generations. It restores an unfinished update or retains the committed pair. This happens before reading the recipe, even if that recipe now has errors.
3. If hashes or directory contents disagree, preserve both directories for inspection. The CLI refuses to replace unknown files or follow symbolic links. Once recovery succeeds, verify with `prepare --check` using the same target.
4. A process stopped before activation or after retirement may leave a separate `.mantis-prepare-<guid>/` directory. The engine ignores these. Once no prepare process is running and the active generation passes verification, inspect the leftover folder before moving it aside.

The [interruption test](../tests/prepare-recovery-smoke.cs) kills the process after individual moves, including during recovery. It covers process interruption. It does not establish durability during a filesystem failure or power loss. The [export test](../tests/asset-targets-smoke.cs) detaches the source directory and compares the packaged images and replay state on both platforms.

## Limits

The recipe supports 1–4,096 asset IDs total, up to 1 MiB of UTF-8 JSON and 1 GiB of distinct source data. Generated metadata is limited to 16 MiB. Packed scene images may reach 4,096 × 4,096 pixels, or 8,192 × 8,192 with a `textures` section. One prepared texture may hold 1 GiB and all prepared textures 2 GiB. Export static, non-interlaced RGB or RGBA PNGs with 8 bits per channel, or indexed PNGs with 8 bits per pixel. One atlas must fit within 4,096 × 4,096 pixels including the reserved top row and 0–8 pixels of extruded edge padding per side. The default padding is one pixel. The packer never scales, rotates or crops source images. If no shelf layout fits, reduce the sprite dimensions, padding or count.
