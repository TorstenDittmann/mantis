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
- `meshes` accepts OBJ, static GLB and VOX. `rigs` accepts skinned GLB. The command copies model bytes unchanged and preflights them with the runtime loader. Materials embedded in an external library, texture references and automatic UV rewriting are outside this step.
- [`scenes`](gltf.md) packs static glTF or GLB files with their buffers and images. See `scenesPacked` in the report and `scenes` in the metadata for the outputs and their dependencies.
- [`prefabs`](prefabs.md) maps stable IDs to JSON files that place meshes, sprites and other prefabs. References can override materials by part path. The same preflight runs when preparing the recipe and loading the manifest.
- `license` supplies default credits. Each `licenses` entry overrides the default for one exact input path. The command reports missing credits in `missingLicenses`. It cannot determine ownership or grant rights. Keep any required license texts and attribution visible as their terms require.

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

## Find the output

| File | Contents |
| --- | --- |
| `Assets/manifest.json` | Runtime IDs, sprite rectangles, material tints and model resource paths |
| `Assets/Prepared/atlas.png` | RGBA8 atlas when the recipe includes sprites |
| `Assets/Prepared/<sha256>.<ext>` | Byte-for-byte copies of declared models, rigs and prefab compositions |
| `Assets/Prepared/<sha256>.glb` | Self-contained glTF scene with embedded PNG images when using `scenes` |
| `Assets/Prepared/<filter-key>.mibl` | Versioned environment map and checksum, one per distinct source and filter combination |
| `Assets/Prepared/metadata.json` | Source hashes, byte counts, credits, atlas dimensions, UVs, output digests and build fingerprint |
| `Assets/Prepared/metadata.sha256` | Integrity check for the generated metadata |

The first atlas pixel is opaque white for models that sample UV `(0, 0)`. Sprite coordinates use a top-left origin. In the metadata, `atlas.sprites.coin.rect` is `[x, y, width, height]` and `atlas.sprites.coin.uv` is `[u0, v0, u1, v1]`. To convert an existing normalized texture coordinate into atlas space, interpolate each component between its corresponding bounds. The same two bounds are available at runtime as the UVs of vertices 0 and 2 of `_assets.Sprite("coin")`. Recompute any baked model coordinates when the layout changes.

## Repeat builds and automation

The CLI hashes source bytes and the canonical recipe, ignoring file timestamps, JSON whitespace and object key order. A matching fingerprint and intact output hashes skip rebuilding. Changes to materials, credits or model bytes reuse the atlas. Changes to sprite IDs, paths, PNGs or padding rebuild it. Packing sorts unique paths by descending height and width with an ordinal filename tie-breaker, then tries power-of-two shelf widths and trims empty columns. The PNG carries no timestamps. Use the same tool and .NET runtime version for byte-level reproducibility.

`mantis prepare --check` exits 0 for current outputs, 1 for missing or stale preparation, and 2 for invalid inputs or conflicting edits. JSON reports include `status`, `cached`, `atlasReused`, `fingerprint` and the metadata path. `changed` lists added, removed or modified file dependencies. A recipe-only change can produce an empty file list.

A project MCP server started with `mantis mcp --project DIR` exposes `prepare`. Send `{}` to prepare or `{"check":true}` to check without writing. Stale output during a check is a tool error with a JSON report. The server uses the project selected at startup.

Preparation accepts a missing manifest or the starter `{}` on the first build. Subsequent writes require intact generated files. Before adopting this workflow, move a hand-authored manifest and any existing `Assets/Prepared` directory to a safe place. If a generated file was edited or removed, preserve the remaining pair elsewhere, apply your edits to the sources and rerun `prepare`. Other files in `Assets/` are left alone. When committing outputs, keep Git from changing their bytes on checkout, including line endings in JSON, OBJ and SHA-256 files.

## Limits

The recipe supports 1–4,096 asset IDs total, up to 1 MiB of UTF-8 JSON and 128 MiB of distinct source data. Generated metadata is limited to 16 MiB. Export static, non-interlaced RGB or RGBA PNGs with 8 bits per channel. One atlas must fit within 4,096 × 4,096 pixels including the reserved top row and 0–8 pixels of extruded edge padding per side. The default padding is one pixel. The packer never scales, rotates or crops source images. If no shelf layout fits, reduce the sprite dimensions, padding or count.
