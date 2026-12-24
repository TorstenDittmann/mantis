# Import photo scans

[Documentation](README.md) · [glTF scenes](gltf.md) · [Detail streaming](detail-streaming.md) · [Asset preparation](preparation.md) · [Captured scenes](splats.md)

A photo scan is one dense mesh with large textures. As a glTF scene it would load whole and draw every triangle at every distance. The `scans` section of `Art/prepare.json` splits it into parts, simplifies each part into levels and keeps the fine data in the file until the camera needs it. The [Kopje sample](../samples/Kopje) builds a hill from one scan.

```json
{
  "scans": {
    "boulder": { "source": "boulder_2k.gltf", "triangles": 16384, "lod": [0.25, 0.06], "collision": true }
  },
  "licenses": {
    "boulder_2k.gltf": {
      "title": "Namaqualand Boulder 02",
      "author": "Greg Zaal and Rico Cilliers",
      "license": "CC0-1.0",
      "source": "https://polyhaven.com/a/namaqualand_boulder_02"
    }
  }
}
```

```csharp
private readonly DetailStream _details = new() { Ahead = 6 };
private readonly ResidentScene _rocks = new();

assets.Scan("boulder").AddTo(_rocks, Matrix4x4.CreateTranslation(3, 0, 0)); // once, or with an array of instances

var scene = new Scene { Details = _details, ... };
_rocks.AppendTo(scene);
```

Each part of each instance draws the coarsest level whose error stays within `Scene.LodPixelError` pixels. `Scan.Collider` answers ray queries and never waits for a load. `Scan.Meshes` has the levels of each part when a game wants to place them itself. [Detail streaming](detail-streaming.md) explains the budgets, what loads first and what captures do.

## Settings

| Setting | Meaning |
| --- | --- |
| `source` | A `.gltf` or `.glb` file below `Art/`, with everything it refers to. A plain path instead of the object uses the defaults. JPEG textures need [Python with Pillow](gltf.md#prepare-a-folder-from-blender). |
| `triangles` | The most triangles in one part, 256 to 262,144. The default is 16,384. Small parts load in smaller steps and follow the camera more closely, but cost more draws. |
| `lod` | One to four decreasing fractions of the source triangles. The default is `[0.25, 0.06]`. |
| `collision` | Keep a mesh for ray queries, off by default. It is the finest level with at most 250,000 triangles. The report names its error. |
| `clusters` | Add the data to draw the scan [as clusters](clusters.md) (experimental), off by default. It makes the file larger. |

The [`textures`](preparation.md#prepare-large-textures) section applies to scans too. Without one they use its defaults. Scenes and scans from the same file share their textures.

## What happens to the surface

- Positions snap to a grid whose step is about 1/256 of the median edge, 0.03 mm for the boulder. Vertices that end up equal become one.
- The surface splits by material and then in space, so parts are compact.
- Points that several parts share stay in every level. Neighbors with different levels meet without cracks. Very small parts consist mostly of such points and simplify less than asked.
- Simplification only merges a point into a neighbor, together with its partner on the other side of a UV seam. It keeps open borders and refuses folds, thin triangles and mirrored UVs.
- The error of a level is measured: the farthest any removed source point lies from the simplified surface.
- The result does not depend on the machine or the number of threads. An unchanged source and recipe reuse the last result.

`mantis prepare` reports parts, triangles and error of each level, the grid step, collision and size under `scans`.

## Credits

A scan needs an entry in `licenses` with at least `title`, `author`, `license` and `source`. Without it `prepare` stops. `licenseUrl` and `changes` are optional. `changes` defaults to a note about the split, the levels and the compression, because several licenses ask for one. Other source files can use the same form, or the [plain text](preparation.md#models-tints-and-credits) that stays in the project.

These credits go into the asset manifest and so into every build:

- `assets.Credits` lists them for a credits screen. `credit.ToString()` is one line with title, author and license.
- `mantis export` writes them to `ASSETS.txt`, beside the page of a web export and in `licenses/` of a desktop export.

Mantis cannot check whether a license allows your use. Read its terms.

## Limits

- One UV set, vertex colors, and opaque or cut-out materials. Blended materials and glass are refused by name.
- 48 million indices for each source, 1 GiB for all sources of a recipe, 512 MiB for a prepared scan, 4,096 parts.
- The coarsest level of every part and the collider stay in memory.
- A shadow map without [cascades](sun-shadows.md) draws the finest level in memory. Set `SunShadows.LodTexelError` so that cascades pick a level of their own.
- Shading normals come from the source. Nothing bakes the detail of removed triangles into the normal map.
- A scan has faults of its own, such as open undersides and loose shards. Preparation keeps them.

## Measurements

`dotnet run tests/scan-smoke.cs` draws the boulder far away and close up, on the desktop and in the browser, and compares it with the untouched source file, with the same file as a whole prepared scene, and with a budget too small for all of it. It also exports the sample and compares the exported close-up with the desktop.

| Average difference per channel, of 255 | Far away | Close up |
| --- | ---: | ---: |
| Prepared scene and source: texture compression alone | 0.03 | 1.50 |
| Scan and prepared scene: splitting, grid and levels | 0.12 | 0.18 |
| Scan with a 12 MiB budget and with everything | 0 | 0.16 |

`--measure` and `--measure-cliff` start far away, come in close, go back and come in again. The cliff is [Coastal Cliff 04](https://polyhaven.com/a/coastal_cliff_04) from Poly Haven, which the script downloads. One run on a software renderer with four processor cores, at 320 × 214, so frame times only compare with each other. The tight budgets are 12 MiB for the GPU and 12 MiB beside it:

| | Boulder | Boulder, tight | Cliff | Cliff, tight |
| --- | ---: | ---: | ---: | ---: |
| Triangles by level | 97,964 / 24,490 / 5,876 | | 1,537,926 / 384,398 / 92,639 | |
| Error by level | 0 / 7 / 23 mm | | 0 / 0.14 / 0.54 m | |
| Parts, prepared file | 6, 5.9 MB | | 94, 21.7 MB | |
| Time to prepare | 5 s | | 24 s | |
| Longest time with a standby | 0.8 s | 14.6 s | 5.8 s | 10.5 s |
| Frames with a standby: start, in | 3 of 30, 9 of 46 | 3 of 30, 40 of 46 | 3 of 30, 38 of 46 | 3 of 30, 41 of 46 |
| Frames with a standby: back, in again | 0 of 31, 0 of 31 | 25 of 31, 22 of 31 | 10 of 31, 0 of 31 | 21 of 31, 18 of 31 |
| Sent: start and in, back, in again | 24.6, 0.1, 0.1 MB | 18.4, 3.2, 7.4 MB | 96.9, 4.8, 4.5 MB | 26.2, 7.8, 14.3 MB |
| Most graphics memory for detail | 22.0 MB | 12.6 MB | 77.5 MB | 12.6 MB |
| Most processor memory for detail | 27.1 MB | 11.5 MB | 51.0 MB | 12.6 MB |
| Reads, evictions | 21, 0 | 29, 19 | 99, 0 | 122, 69 |
| Worst frame: in, in again | 521, 516 ms | 334, 331 ms | 404, 416 ms | 379, 380 ms |

Frames that load are no slower than the same frames afterwards. The software renderer shares the four cores with the loads, which makes the times with a standby long. The cliff's largest error is the worst of all its 94 parts, and each part switches by its own.

On an RTX 5050 laptop at 1620 × 1080 the boulder showed a standby for at most 121 ms with room for everything and 1.15 s with the tight budget, and no frame after the start took longer than 14 ms. The [hardware record](hardware/windows-webgpu-2026-12-24.md#detail-streaming) has the rest. The cliff has not been measured on a graphics card.
