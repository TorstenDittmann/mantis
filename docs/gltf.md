# Import a textured glTF scene

[Threshold](../samples/Threshold) opens an original Blender door in a 16-second loop. The painted wood uses two UV sets. The arch and glass stay fixed while the leaf, brass handle and three hinges move together. This guide uses the same import path and public C# API.

## Start with a GLB

Copy [courtyard.glb](../samples/Threshold/Assets/courtyard.glb) to a new project's `Assets/` folder. In a hand-authored `Assets/manifest.json`, declare the scene.

```json
{ "scenes": { "entrance": "courtyard.glb" } }
```

A direct GLB needs one embedded buffer and embedded images: [JPEGs](assets.md#read-a-picture-yourself) or static, non-interlaced 8-bit RGB, RGBA or indexed PNGs. A PNG may end in up to three zero bytes, as three.js writes them. The `meshes` section still flattens an untextured GLB for earlier games. The [rig loader](animation.md) handles animated skeletons separately.

For a named material override on one node, use [`ModelScene.WithMaterial`](reimport.md#keep-game-bindings-in-c). The original model and its other instances keep their factors.

## Prepare a folder from Blender

When exporting glTF Separate, put the glTF, BIN and texture files together under `Art/`. Use the original directory structure. In a project with a generated manifest, put this recipe in `Art/prepare.json`.

```json
{
  "scenes": { "entrance": "external/courtyard.gltf" },
  "license": "Original Mantis Threshold artwork, MIT"
}
```

Use that credit for the supplied doorway. Record the actual source and license for each asset you add. A source GLB can also go through this path.

```sh
mantis prepare --project MyGame
mantis prepare --project MyGame --check
mantis check --project MyGame
```

Use one [manifest workflow](preparation.md) per project. Preparation protects hand-authored manifests from replacement. The packer reads local resources relative to the source file and accepts base64 data URIs. It rejects remote resources, absolute paths, traversal, symbolic links and case collisions. Stick to portable filenames. Check `missingLicenses` for any loose image or buffer that needs a credit.

The CLI writes self-contained files under `Assets/Prepared/<sha256>.glb`. Each scene in `metadata.json` records its importer format, source paths and output path. Editing a referenced image changes its source hash. Only the affected scenes appear in `scenesPacked`. The CLI validates the resulting manifest through the same loader used by games before publishing it. A failed validation leaves the previous assets in place.

The .NET path handles 8-bit RGB, RGBA and indexed PNGs directly. Palette entries without a `tRNS` value stay opaque. Packing still converts JPEGs to PNG. For JPEG, grayscale, packed 1/2/4-bit indexed, interlaced or other supported PNG inputs, install Pillow for the Python 3 interpreter on PATH. Verify with `python3 -I -c "from PIL import Image"` or `python -I` on Windows. Only offline preparation calls that interpreter. It converts to static RGBA8. Animated images and 16-bit RGB PNGs with a transparency key require re-export as static RGBA. The latter can lose alpha if two 16-bit colors become identical at 8 bits.

### Load texture levels as needed

With a [`textures`](preparation.md#prepare-large-textures) section, a scene can leave the sharper levels of its textures in the file until the camera needs them:

```json
{ "textures": {}, "scenes": { "entrance": { "source": "external/courtyard.gltf", "stream": true } } }
```

`prepare` measures how large each texture appears on the surface, so nothing else needs a setting. Set [`Scene.Details`](detail-streaming.md) on every frame. Without it the textures stay blurred. Geometry still loads whole. For dense geometry, import the file as a [scan](scans.md).

## Move a named node

Use a [lit scene](materials.md#start-with-constant-factors). Mantis keeps glTF's right-handed, Y-up space and metre scale. System.Numerics uses row vectors, so the world matrix is local times parent. This example uses the doorway's authored hinge offset.

```csharp
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

var assets = Assets.Load(typeof(ProjectGame).Assembly);
ModelScene model = assets.Scene("entrance");
int hinge = model.FindNode("LeafPivot");
Matrix4x4 closed = model.Nodes[hinge].Local;
var changes = new Dictionary<int, Matrix4x4>
{
    [hinge] = Matrix4x4.CreateRotationY(-MathF.PI / 2) * closed
};
Batch[] open = model.Instantiate(localOverrides: changes);
scene.Batches.AddRange(open);
```

Pass `placement` to position the entire hierarchy. Cache the resulting batches until the pose changes. For the original pose, call `model.AppendTo(scene)` directly. When rebuilding a frame, first remove the previous draws. See [Garden.Draw](../samples/Threshold/Game.cs) for a moving hinge.

`FindNode` requires a unique active name. Use node indices for duplicate names. Nodes keep file order, including inactive nodes. Active primitives follow the authored hierarchy. Repeated mesh references reuse geometry. A `ModelPrimitive` links a node and material slot to its mesh. Blended and transmissive surfaces draw after opaque geometry. Call `scene.SortTransparent(eye)` to order them back to front. See [glass](surface-maps.md#refract-through-glass).

## Reuse a pose for animation

Create one pose per independently moving copy. Resolve names once. A local transform replaces
the imported matrix, so multiply the animation by the authored transform to preserve the pivot.

```csharp
var pose = model.CreatePose();
int hinge = model.FindNode("LeafPivot");
var closed = pose.GetLocal(hinge);

void DrawDoor(Scene scene, Matrix4x4 placement, float angleRadians)
{
    pose.SetPlacement(placement);
    pose.SetLocal(hinge, Matrix4x4.CreateRotationY(angleRadians) * closed);
    pose.AppendTo(scene);
}
```

Clear or reuse the scene's draw list each frame. `SetLocal` and `SetPlacement` queue edits.
`AppendTo` and `GetWorld` apply pending edits once, including affected descendants. A
singular or nonfinite composed transform fails before any updated instance is published.
Use `Reset` to restore authored local transforms and identity placement.

Pose creation reserves storage for transforms and one instance buffer per drawable node.
Unmoved nodes share the model's original arrays. Once a node moves its material slots share
one private buffer. The renderers upload that buffer when its revision changes or it
returns to residency. Pose updates and appends require no managed allocations after
the scene list has sufficient capacity.

Batches submitted by a pose are live. Render them before the next `AppendTo` or `GetWorld`
on the same pose. Use `model.Instantiate` for retained snapshots, static geometry and
LOD bounds. Ordinary instance arrays stay immutable. For manually animated batches,
construct a `DynamicInstances` buffer, call `Bind(mesh)` and edit through its indexer
between frames. Never write directly to `Batch.Instances`.

For particle groups with a fixed count, allocate one `DynamicInstances(count)` up front. Fill the entries before the first draw. The [fountain](../samples/Threshold/Fountain.cs) reuses two such buffers. A live array cannot supply bounds for `StaticGeometry` or `LodGroup` because the next edit could invalidate those bounds.

## Inspect a scene on a CPU

CLI and project MCP expose the same `prepare` and `check` operations. For the supplied film, run `mantis check --project samples/Threshold` or start `mantis mcp --project samples/Threshold` and call `check` with `{}`.

| Field | Threshold result |
| --- | --- |
| `assets[].Kind`, `Id` | `scene`, `courtyard` |
| `Nodes`, `Materials`, `Primitives` | 10 active nodes, 8 material slots in use, 17 primitive draws |
| `Triangles` | 18,151 unique triangles. Instancing the straps brings the submitted doorway to 19,623. |
| `Diagnostics` | Empty for this asset. Optional extensions with core fallbacks are listed by name. |
| `mappedMaterials["3d"]` | Eight settings. The oak uses a repeating sRGB base on UV0 and a clamped linear roughness texture on UV1. |
| `renderGraph["3d"]` | Shadow, opaque, transparent and post-processing stages |

Inspect [texture slots](surface-maps.md) for channel meanings, filtering and alpha behavior. A browser or desktop profile of the film should show 1,747,620 live material texture bytes for five 256 × 256 images with complete mip chains.

## Scope and limits

- Static glTF 2.0 triangle lists, indexed or unindexed. Positions, normals, two UV sets and one linear vertex color set are supported. Missing normals generate flat faces. Tangent inputs are validated for layout. The shader computes its own tangent frame.
- Core metallic-roughness materials include all five texture roles, alpha modes and double-sided lighting. `KHR_materials_transmission`, `KHR_materials_ior` and the thickness factor of `KHR_materials_volume` import as [refractive glass](surface-maps.md#refract-through-glass), and the two factors of `KHR_materials_clearcoat` as a [clear coat](materials.md#cover-paint-with-a-clear-coat). Their textures and volume attenuation are ignored. Required extensions fail by name. Optional extension resources that would need repacking are rejected. Sparse accessors, compressed geometry, skinning, morph targets and animation tracks are outside the static scene loader.
- Each GLB allows up to 128 MiB with at most 8 MiB of JSON. The recipe limits source files to 1 GiB combined and packed scenes to 128 MiB. Each embedded image can be up to 4096 × 4096. [Prepared textures](preparation.md#prepare-large-textures) raise this to 8192 × 8192, move images out of the GLB and share a separate 2 GiB budget. A manifest shares limits of 128 MiB encoded images, 128 MiB decoded images, 65,536 nodes, 65,536 primitive instances, one million vertices and three million indices across distinct scene paths. Count both input positions and expanded corners when planning flat shading. Hierarchy depth is limited to 64.
- Run the [Blender round trip](../tests/reimport-blender.py) for a full reference comparison. The [ordinary unit run](../tests/Mantis.Tests/CourtyardTests.cs) uses a checked-in [reference](../tests/courtyard-reference.json) and needs no Blender installation. The [CLI and MCP test](../tests/scene-assets-smoke.cs) covers stale inputs, rollback, cache hits, a single-image edit and byte-identical clean builds.
