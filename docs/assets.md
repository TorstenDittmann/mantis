# Game assets

Put the files your game ships in `Assets/` beside `Game.csproj`. The generated project embeds that directory in the game assembly. Desktop, WebAssembly and headless sessions use the same loader. A deployed build includes **every file** matched by the resource glob, even if the manifest never mentions it. Keep private source files and working copies outside this directory.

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
| `atlas` | One non-interlaced, 8-bit RGB or RGBA PNG, 1–4096 pixels on each axis. RGB becomes opaque RGBA. Convert indexed, grayscale or animated images to static RGBA before import. |
| [`scenes`](gltf.md) (.glb) | Static glTF scenes with hierarchy, independent textures, samplers and multiple materials. Prepare external images before loading. |
| [`environments`](preparation.md#bake-a-lighting-panorama) (.mibl) | A prepared lighting map for a PBR scene. Read `assets.Environment(id)` and share the map across draws. |
| [`prefabs`](prefabs.md) (.json) | Static mesh and sprite compositions, including nested references with transforms and local material overrides. Inspect leaf IDs through `assets.Prefab(id).Parts`. |
| `sprites` | `[x, y, width, height]` in integer pixels from the top left of the atlas. A sprite is an unlit, centered unit square in XY. Scale its transform to the desired aspect ratio. |
| [Sculta-Pipe](sculta.md) in `Art/` | Prepare a `.sculta` program as a named GLB scene or as a flat mesh. The runtime manifest points to the generated GLB or mesh detail file. |
| [`meshes`](mesh-details.md) (.mlod) | Prepared static levels, signed tangents and an optional local-space ray collider. Use `assets.Details(id)` for the full chain. `assets.Mesh(id)` returns level zero. |
| `meshes` (.obj) | OBJ positions (`v`), optional UVs (`vt`) and normals (`vn`), triangles and convex quads. Positive and relative indices are supported. Groups are flattened. Export normals for smooth surfaces. Missing normals use the triangle normal. Disable material library export and apply a tint in C#. |
| `meshes` (.glb) | Static binary glTF 2.0 with a single embedded buffer. The loader flattens the active scene, applies node transforms and accepts indexed or unindexed triangles. Normals, UV0, vertex colors and material base color are supported. Bake textures into the scene atlas and remap UV0 before export. Embedded images, external resources, required extensions, compression, morph targets, skins and clips are unsupported. |
| `rigs` (.glb) | One skinned mesh, one joint palette, up to four influences per vertex and named clips. See [skeletal animation](animation.md) for bind transforms, export limits and blending. |
| `meshes` (.vox) | MagicaVoxel 150 with one SIZE, XYZI and RGBA chunk. Coordinates keep their original axes, centered on the size box. Index zero is empty. The loader removes internal faces and merges adjacent coplanar faces with matching palette indices. |
| `materials` | RGBA multipliers written as `#RRGGBB` or `#RRGGBBAA`. Alpha defaults to 255. |
| [`sounds`](audio.md#load-recorded-sounds) (.ogg, .wav) | Ogg Vorbis, or WAV in 8, 16, 24 or 32-bit PCM or 32 or 64-bit float, mono or stereo, 8 to 192 kHz. Loading reads headers only. Short clips decode on first playback and long ones stream. |

For lit world draws, [pack a metallic-roughness atlas](materials.md) from matching RGBA8 images and assign `Mesh.Material`. This is an opt-in C# workflow. Use the `scenes` section for textured GLBs. The `meshes` section keeps its original flattening behavior.

OBJ texture coordinates use a bottom-left origin and the loader flips V for the atlas. Mantis samples the atlas with nearest filtering and clamped edges. Untextured geometry uses UV `(0, 0)`. Reserve a white pixel there when combining colored geometry and sprites. An omitted atlas defaults to a white pixel.

## Validate and inspect

`Assets.Load` validates every declared asset, including unused ones. It rejects unsupported sections, missing files, duplicate properties, invalid sprite rectangles and malformed model or image data. OBJ syntax errors include a line number. Lookups for unknown IDs fail when the code requests them. Exercise gameplay branches that choose IDs dynamically.

`Assets.Metadata` exposes each asset's kind, stable ID, source and relevant details such as pixel bounds, triangle counts or tint. For in-memory tests, `Assets.Load(manifestStream, open)` accepts a callback that maps a relative path to a fresh stream or returns `null` for a missing asset. The loader closes each returned stream. The caller owns the manifest stream.


See [The Crossing manifest](../samples/Crossing/Assets/manifest.json) for a mixed scene. Its [asset guide](../samples/Crossing/ASSETS.md) lists source files, dimensions, orientations and texture preparation. Use `mantis check --project samples/Crossing` to inspect IDs, vertex counts and triangle counts. An unsupported model fails preflight with its ID and source path.
