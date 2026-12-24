# Draw dense scans as clusters

[Documentation](README.md) · [Photo scans](scans.md) · [Detail streaming](detail-streaming.md) · [Visibility and detail levels](visibility.md)

Experimental. A [photo scan](scans.md) normally switches whole parts between a few levels. As clusters it is cut into pieces of at most 128 triangles, and every place of its surface picks its own detail. A rock wall that starts at your feet and ends at the horizon is fine in front and coarse behind, without cracks between. Only the pieces that the view needs are in graphics memory.

Nothing changes for a game that does not ask for it. Ask for the data in `Art/prepare.json`:

```json
{ "scans": { "cliff": { "source": "cliff_4k.gltf", "clusters": true } } }
```

Then place the scan in a `ClusterScene` instead of a `ResidentScene`:

```csharp
private readonly ClusterStream _stream = new() { GpuBytes = 96L << 20, Ahead = 4 };
private readonly ClusterScene _cliffs = new();

assets.Scan("cliff").AddTo(_cliffs, [new Instance(Matrix4x4.Identity, Vector4.One)]); // once

var scene = new Scene { Details = _details, Clusters = _stream, LodPixelError = 1, ... };
_cliffs.AppendTo(scene);
```

`Scene.LodPixelError` is the error in pixels that the camera allows, as for ordinary levels. Zero draws every triangle. `Scene.Details` still streams the textures.

The ordinary levels stay in the file. A host with `Clusters` off draws them, with the same picture as `AddTo(ResidentScene, ...)`. Start a game with `MANTIS_CLUSTERS=0` to compare the two.

## Settings

| `ClusterStream` | Meaning |
| --- | --- |
| `GpuBytes` | Most graphics memory for clusters, 128 MiB by default. When the view needs more, the places where it shows the least stay coarser. |
| `Loads` | Groups of clusters that load at the same time, 32 by default. |
| `BytesPerFrame` | Most bytes sent with one frame, 4 MiB by default. |
| `Ahead` | Load as if the camera were this much closer, in world units. The default is 1. |
| `Wait` | Load everything before the frame draws, for captures. The picture then depends on the scene alone. |
| `Stats` | Memory, clusters, triangles, missing groups and the time spent choosing. For displays and measurements only. |

## How it works

`mantis prepare` cuts the surface into clusters. It joins about 16 neighbors into a group, simplifies the group to half its triangles while its border stays in place, and cuts the result into clusters again. It repeats this until a few hundred triangles are left. The file keeps every group with the error of its simplified version.

A group draws once it is in memory, everything coarser in the same place is open, and the camera would see the error of the simplified version. That covers the surface exactly once for any set of loaded groups, so a slow disk or a small budget costs detail and never opens a hole.

The processor chooses the clusters of each view. A compute pass gathers their indices into one list for each instance, and the ordinary materials draw it. So lighting, shadows, fog and temporal antialiasing are the same as for other meshes. Each sun cascade chooses by the size of its own texels, or by `SunShadows.LodTexelError` when it is set. Local lights and [camera views](camera-views.md) use the detail of the main camera.

A shadow uses finer clusters when they happen to be in memory. With background loads, shadow edges can differ slightly from a frame with `Wait`.

## Limits

- Scans only, with one UV set and an ordinary opaque or cut-out material. No [surface shaders](surface-shaders.md), and nothing that moves its vertices.
- Clusters outside the view are left out. Clusters behind other things, or facing away, are not.
- One draw for each instance and material. Thousands of small copies are better off as ordinary levels.
- Beside and behind the camera, detail follows the distance alone. A quick turn can show the edge of the picture a little coarser for a moment.
- The coarsest version always loads. Its size is under `clusters` in the report of `mantis prepare`.
- Points between two materials stay in every level, as they do in ordinary levels.
- Nothing bakes the detail of removed triangles into the normal map.
- The lists of one frame must fit one storage binding of the device. Otherwise the host stops with a message that names `Scene.LodPixelError`.

## Measurements

`dotnet run tests/clusters-smoke.cs` draws the boulder of the [Kopje sample](../samples/Kopje) on the desktop and in the browser. It compares clusters with every triangle and with the ordinary levels, in front of a background that would show through a crack. It also covers shadows, temporal antialiasing, background loads and a budget of 1 MiB.

The table compares both for one [Coastal Cliff 04](https://polyhaven.com/a/coastal_cliff_04) with 1,537,926 triangles at 480 × 320 and an error of one pixel. No pixel showed through in any view.

| | Far away | In between | Close up |
| --- | ---: | ---: | ---: |
| Triangles, ordinary levels | 92,639 | 151,622 | 249,498 |
| Triangles, clusters | 10,950 | 153,550 | 110,092 |
| Difference to every triangle, ordinary levels | 0.05 | 1.23 | 0.61 |
| Difference to every triangle, clusters | 0.07 | 1.01 | 1.07 |
| Graphics memory, clusters in use | 0.6 MB | 8.2 MB | 23.7 MB |

Differences are averages per channel, of 255. The ordinary levels keep 92,639 triangles in memory at all times, the clusters 747. Close up, the ordinary levels hold about 15 MB of loaded geometry on top of that. So clusters save triangles, and memory only from far away. Their buffer grows by doubling and held 29 MB, and the lists took 3 MB more, or up to 19 MB with two cliffs, three sun cascades and a spotlight.

Preparing the cliff with clusters takes 49 s and adds 29.6 MB to its file. The boulder takes 9 s and 2.1 MB.

`-- --measure PREPARED_ASSETS WIDTH HEIGHT` moves the camera and prints frame times. This is one run with two cliffs, sun cascades and a spotlight at 320 × 180. It used a software renderer with four processor cores, so the times only compare with each other:

| Median and 95% frame time | Ordinary levels | Clusters |
| --- | ---: | ---: |
| Far away, standing still | 63, 87 ms | 37, 53 ms |
| Coming in | 819, 1,327 ms | 484, 914 ms |
| Close up, standing still | 412, 1,016 ms | 535, 998 ms |
| Going back | 712, 1,120 ms | 414, 746 ms |

Choosing what to load and draw took up to 13 ms of a frame on the way in and up to 45 ms in the first frame. Such a frame also copies up to 4 MiB. A camera that stands still costs about 0.1 ms.

One run on a graphics card, an RTX 5050 laptop with a Core i7-13620H, at 1920 × 1080. It draws two copies of a computed rock wall of 1,537,600 triangles with the same lights (`-- --measure-dense 1920 1080`). Medians of the first of two rounds, with the part spent waiting for the graphics card in brackets:

| | Every triangle | Ordinary levels | Clusters |
| --- | ---: | ---: | ---: |
| Far away, standing still | 3.3 (1.4) ms | 3.3 (0.8) ms | 1.4 (0.8) ms |
| Coming in | 4.8 (2.6) ms | 8.9 (2.0) ms | 4.8 (2.0) ms |
| Close up, standing still | 2.6 (1.7) ms | 2.9 (1.6) ms | 4.1 (2.1) ms |
| Going back | 3.6 (2.7) ms | 3.5 (2.0) ms | 5.1 (2.2) ms |

The second round agreed within 0.4 ms, apart from every triangle on the way back, which took 5.7 ms. In this run the ordinary levels finished their loads before each frame and the clusters loaded in the background, so the two do not compare fairly while the camera comes in. Choosing clusters took up to 9 ms in a frame that moves, and 22 to 208 ms in the first frame that needs them. The clusters used 47 MB, and their lists 52 MB more. The card ran below full speed, because the test pauses to stay near 60 frames per second.

So a graphics card like this one draws a few million triangles easily, and clusters only pay off from far away. Close up they cost more than they save. Prefer ordinary levels. A whole city has not been compared yet.
