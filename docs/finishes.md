# Bake 4K detail finishes

[Surface maps](surface-maps.md) · [Sculta models](sculta.md) · [Prepare assets](preparation.md)

A finish is a seeded, tileable set of PBR detail maps: hammered brass, cast iron, crackled glaze, stone, wood grain and more. Describe the finishes in `Art/finishes.json`, and Mantis bakes them into compressed textures when a build needs them. The textures are generated, not committed. Only the short recipe goes into Git.

Glasshouse, Clerestory, Lamplighter, Threshold, Ornithopter, Foundry and Astrolabe use finishes on their Sculta models.

## Write the recipe

```json
{
  "size": 4096,
  "finishes": {
    "brass": { "pattern": "hammered", "seed": 3, "relief": 0.9, "wear": 0.8 },
    "stone": { "pattern": "stone", "seed": 9, "scale": 1, "relief": 1.3 }
  },
  "license": "Original procedural finishes by the project authors, MIT"
}
```

| Setting | Meaning | Default |
| --- | --- | --- |
| `pattern` | `hammered`, `cast`, `brushed`, `glaze`, `stone`, `grain`, `leaf`, `plaster`, `leather` or `cloth` | Required |
| `seed` | Whole number. The same recipe always bakes the same pixels | 1 |
| `scale` | Feature density, 0.25–8 | 1 |
| `relief` | Normal map strength, 0–4 | 1 |
| `wear` | Tarnish, dirt in cavities and roughness variation, 0–1 | 0.5 |

Finish IDs use up to 32 lowercase letters, digits and hyphens. Each finish produces three maps. Base color stays close to white, so it multiplies a mesh's vertex colors and one finish can be used for every enamel and metal on a model. The normal map carries the relief. The data map holds occlusion in red, a roughness multiplier in green and a metallic multiplier in blue.

## Bake for each target

| Target | Size | Encodings | Five finishes |
| --- | --- | --- | --- |
| `desktop` | `size`, default 4,096 | BC7 and BC5 | About 335 MB |
| `web` | At most 1,024 | BC and ASTC | About 42 MB |
| `phone` | At most 1,024 | ASTC | About 21 MB |

`mantis play`, `capture`, `sequence` and `benchmark` bake the desktop maps when they are missing or stale. `mantis export` bakes for its target. The first 4K bake of five finishes takes about a minute on four cores. Later builds reuse the files until the recipe, target or engine filter changes. Override the defaults for one target with a `"web"`, `"desktop"` or `"phone"` object holding `size` and `formats`. To bake by hand, run:

```sh
mantis finishes --project DIR [--target desktop|web|phone] [--size N] [--check]
```

`--check` returns 1 when the files are stale and writes nothing. Outputs go to `Assets/Finishes/`, so the game embeds them like other assets. Add `Assets/Finishes/` to the project's `.gitignore`.

## Dress a mesh

```csharp
var assembly = typeof(ProjectGame).Assembly;
var plain = new Mesh(source.Vertices, source.Indices) { Material = new PbrMaterial(Vector4.One, .6f, .3f) };
var brass = Finishes.Apply(plain, Finishes.Find(assembly, "brass"), tile: .4f);
```

`Finishes.Find` returns null when a build has no baked finish, and `Apply` then returns the mesh unchanged. The game still runs and draws with its plain factors. Otherwise, `Apply` projects each triangle along its dominant normal axis into UV1, using one texture tile every `tile` model units. It splits only the vertices shared by faces that project differently. The mesh needs a lit PBR material without a packed atlas region, as with any [surface maps](surface-maps.md).

For an imported scene, use `ModelScene.WithFinish`. It skips primitives that already have their own maps:

```csharp
var clock = assets.Scene("clock").WithFinish(_ => (Finishes.Find(assembly, "brass"), .4f));
```

Instances share the projected UVs, so a scaled instance also scales its texture. Use finishes for models, not for unit cubes stretched into walls.

The [unit tests](../tests/Mantis.Tests/FinishTests.cs) cover target defaults, recipe validation, deterministic and seamless tiles for every pattern, and the projection. The Glasshouse, Clerestory, Lamplighter, Foundry, Ornithopter and Astrolabe web smoke tests export with 1K finishes and render them in the browser. The web size keeps a whole scene under the 100 MB request limit of common static hosts such as yeet.page. Web exports [stream finishes as separate files](assets.md#web-exports), and a browser downloads one of the two encodings. Crossing and Lamplighter set `"web": { "size": 512 }`, from when a single `Game.wasm` held all finishes and had to stay under the 50 MB that yeet.page accepts per file.
