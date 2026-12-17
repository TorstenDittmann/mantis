# Build a scene from reusable parts

A prefab is an ordered list of static meshes, sprites and other prefabs. The asset loader compiles each definition once, resolves the materials and exposes the resulting parts by stable path. You can inspect the composition without a graphics device.

## Two doors, one source

In a [generated game](projects.md), put a door panel mesh in `Art/board.obj`. This example assumes a panel centered at its origin. Create `Art/prepare.json` with the following IDs.

```json
{
  "meshes": { "board": "board.obj" },
  "materials": { "oak": "#805530", "red": "#cc3828", "blue": "#386aca" },
  "prefabs": { "door": "door.json", "entry": "entry.json", "court": "court.json" }
}
```

Define the shared panel in `Art/door.json`.

```json
{
  "nodes": [
    { "id": "panel", "mesh": "board", "material": "oak", "translation": [0, 1, 0] }
  ]
}
```

Place the door inside an entrance in `Art/entry.json`.

```json
{
  "nodes": [
    { "id": "door", "prefab": "door", "scale": [1.2, 1, 1] }
  ]
}
```

Place two entrances in `Art/court.json`. Override a material by the **relative path of a leaf** inside the referenced prefab.

```json
{
  "nodes": [
    { "id": "west", "prefab": "entry", "translation": [-4, 0, 0], "overrides": { "door/panel": "red" } },
    { "id": "east", "prefab": "entry", "translation": [ 4, 0, 0], "overrides": { "door/panel": "blue" } }
  ]
}
```

Run `mantis prepare` from the project directory. The [preparation command](preparation.md) fingerprints the source files and ID mappings, copies the JSON to content-addressed files and preflights the complete manifest before publishing. A game with a hand-authored [asset manifest](assets.md) can instead put the same declarations and files directly under `Assets/`. Paths in either manifest are relative to its directory. Inside a prefab all references use IDs.

## Place and inspect

Use `Mantis.Game`, `Mantis.Rendering` and `System.Numerics`. Create the placement once during initialization.

```csharp
var assets = Assets.Load(typeof(ProjectGame).Assembly);
var court = assets.Prefab("court");
var west = court["west/door/panel"]; // MaterialId == "red"
var batches = court.Instantiate(Matrix4x4.CreateTranslation(0, 0, -8));
```

Retain `assets` and `batches`. In the game's draw method, append them to the new scene.

```csharp
scene.Texture = assets.Atlas;
scene.Batches.AddRange(batches);
```

`Instantiate()` uses identity placement by default. Adjacent parts with the same mesh share one batch and retain authored order. Reuse the returned arrays unchanged across frames. Each batch defaults to `RenderPass.Both`. Use [pass flags](render-graph.md) to opt into transparency or HUD drawing. To animate a door separately, iterate `court.Parts` and build individual draws from each part's `Mesh`, `Transform` and `Tint`. Part transforms are relative to the prefab root, before the placement transform.

## Authoring rules

- A file contains one `nodes` array. Each node has a unique sibling `id` and exactly one of `mesh`, `sprite` or `prefab`. IDs are case-sensitive. Start with an ASCII letter or digit, then use ASCII letters, numbers, `_`, `-` or `.`. Slashes separate path segments. Reordering nodes leaves their paths intact.
- A mesh or sprite may specify a `material` tint. Omitting it uses white. A prefab reference may supply `overrides` mapping descendant leaf paths to material IDs. An outer override wins over an inner one. Missing paths and unknown materials fail preflight, including overrides hidden by an outer layer.
- Supply any combination of `scale` [x, y, z], `rotation` [x, y, z, w] as a unit quaternion, and `translation` [x, y, z]. Defaults are identity. They apply in that order. Alternatively, use `matrix` with 16 row-major `Matrix4x4` values and last column [0, 0, 0, 1]. Translation occupies the first three entries of the last row. With .NET row vectors the final transform is `leaf * parent * ... * placement`. All values must be finite.
- The loader allows 4,096 prefabs, 1–4,096 nodes per file, 32 levels including the root, 128 characters per ID inside a prefab and 512 characters per part path. JSON is limited to 1 MiB per definition and 8 MiB total. All compiled definitions together may contain 65,536 parts. Each expanded copy counts, even when the child was already compiled.

## Verify an edit

Change the shared panel height in `Art/door.json`. Run `mantis prepare --check`. Exit 1 with `"changed":["door.json"]` identifies the stale source and leaves existing outputs alone. Run `mantis prepare` and rebuild the game. Both panel transforms update while the red and blue overrides survive. An unchanged check returns 0. Invalid input returns 2. A dependency cycle reports the chain of IDs, source paths and offending nodes, and preserves the last valid outputs.

The [CPU regression tests](../tests/Mantis.Tests/PrefabTests.cs) exercise the shared edit, override precedence, transform order, source diagnostics and expansion limits. Run them from the engine checkout.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~PrefabTests
```
