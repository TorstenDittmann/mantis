# Detail that loads as the camera moves

[Documentation](README.md) · [Mesh memory](mesh-memory.md) · [Visibility and detail levels](visibility.md) · [Mesh detail](mesh-details.md) · [Photo scans](scans.md)

A large world holds more fine meshes and sharp textures than fit in memory. A `DetailStream` keeps them in their files, loads what the camera is about to need on worker threads, and stays within one budget for graphics memory and one for processor memory. Meanwhile the next coarser mesh or a blurred texture draws. It works the same on the desktop and in the browser.

```csharp
private readonly DetailStream _details = new() { GpuBytes = 256L << 20, CpuBytes = 64L << 20, Ahead = 20 };

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    var scene = new Scene { Details = _details };
    _details.Wait = blend == 1; // captures, seeks and paused frames, see below
    ...
}
```

Keep one object for the whole game and set it on every scene. A frame without it lets go of everything that was loaded.

## Meshes

Add `"stream": true` to a mesh with [prepared levels](mesh-details.md):

```json
{ "meshes": { "boulder": { "source": "boulder.glb", "lod": [0.3, 0.05], "collision": true, "stream": true } } }
```

```csharp
var boulder = assets.Streamed("boulder");
Mesh[] levels = boulder.Levels(new PbrMaterial(Vector4.One, 0, .8f)); // finest first, once per material
rocks.Add(new(levels[0], placements), 0, 15);
rocks.Add(new(levels[1], placements), 15, 60);
rocks.Add(new(levels[2], placements), 60);
```

The game reads and checks the file once when it loads its assets. Then only the coarsest level and the collider stay in memory. Streamed meshes do not count toward the 128 MiB limit of prepared meshes. The tangents of the finer levels are not kept.

Each level names the next one as its `Mesh.Standby`. While a level loads, its standby draws at the same places, with the same detail ranges. A standby can itself be on its way, and then its own standby draws. A mesh without any draws nothing until it is there. A level that draws only as somebody's standby never loads for that alone.

For geometry from another place, such as a generator or a format of your own, give the loading function yourself:

```csharp
var cliff = new Mesh(new StoredGeometry(vertexCount, indexCount, bounds, token => LoadCliff(7, token), "cliff 7"))
    { Material = stone, Standby = coarseCliff };
```

It must return equal data each time, may run on any thread and should stop when its token asks for it. Counts and bounds are needed up front because culling uses them before the data is there. The mesh cannot change in place. Reading its `Vertices` loads them at once, so picking, decals and `MeshReducer` work but wait for the file.

## Textures

```csharp
var bark = Assets.StreamedImage(typeof(ProjectGame).Assembly, "Trees/bark.mtex", span: 2, preview: 64);
var maps = new SurfaceMaps(new TextureMap(bark, Anisotropy: 8));
```

A [prepared texture](preparation.md#prepare-large-textures) already holds its smaller levels. Those up to `preview` texels stay in memory. `span` is how many world units the whole image covers at an instance scale of one, such as the distance between two repeats. It decides how many levels a distance needs. When meshes with different UVs share an image, give the largest span. Material textures, the textures of [surface shaders](surface-shaders.md) and [global textures](surface-shaders.md#share-global-values) all stream. Global textures count as right in front of the camera.

Levels arrive together: the image is sent again with all levels it needs, and then replaces the smaller one. Both are in memory for a moment. Textures inside a glTF scene stream with [`"stream": true`](gltf.md#load-texture-levels-as-needed) on the scene, and those of [photo scans](scans.md) always do.

Web exports with separate files, the default, already fetch the sharper levels of a texture in the background, one texture per frame and only in the encoding the device samples. There `StreamedImage` leaves the work to them and `span` has no effect. See [web exports](assets.md#web-exports).

## Plants

[`TerrainFoliage`](terrain.md#place-plants-on-workers) places the plants of new terrain tiles on worker threads when its `Background` is set. It uses `Loads`, `Ahead` and `Wait` from here, counts its own loads, and has its own limit for memory.

## What loads first, and what leaves

Detail in view comes first, then detail in range behind the camera, then what comes into range within `Ahead` world units, each nearest first. Use at least the distance the camera covers while a detail loads. The uploads share the [budget of streamed areas](mesh-memory.md#stream-an-area), `GpuHost.StreamBytesPerFrame`.

Nothing is thrown away just because the camera turned. Detail leaves when something nearer needs its place, the longest unused first. When the view itself needs more than `GpuBytes`, the farthest detail keeps its standby. Loads stop when the camera no longer needs them. `CpuBytes` covers loads and data that waits for its upload. The rest keeps detail that already left the graphics memory, or soon may, for a return without another read. A single detail larger than that loads alone.

Levels that [blend](visibility.md) stay a fifth beyond the end of their range. They load, and keep their place, for that whole distance.

Neither budget covers standbys and previews, nor the instance lists.

A detail that cannot load keeps its standby, and the game goes on. Mantis prints a line with its name, sets `DetailStream.Error`, and tries again after 2 and 10 seconds and then every minute. `DetailStream.Stats.Failed` counts the failures. A frame with `Wait` throws from `Draw` instead, once for each detail, because its picture would be wrong.

## Replays, captures and gameplay

What has loaded depends on the disk and the processor, so **gameplay must never read it**. Use the collider, which is always there, and never the drawn level.

With `Wait` a frame finishes everything it needs before it draws. Its picture then depends on the scene alone, also when the budget is too small for all of it. Hosts draw captures, seeks, paused and replayed frames with a blend of 1.

`DetailStream.Stats` counts the fallbacks, their longest time, memory and its peaks, uploads, reads, stopped loads and evictions. It is for displays and measurements. A loading screen can draw the first view behind it until `Fallbacks` and `Loading` are zero.

A browser build has no worker threads. It loads one detail with each frame, on the page's thread, so keep single details small there.

## Measurements

`dotnet run tests/detail-streaming-smoke.cs -- --measure` walks an 84 m lane of 60 boulders with 37,632 triangles each and six textures, 42 MB of geometry in all. Each read waits 12 ms, like a slow disk. The walk back is twice as fast. One run on a software renderer with four processor cores, at 160 × 96 without shadows, so the frame times only compare with each other:

| | Everything in memory | 256 MiB GPU, 64 MiB CPU | 14 MiB GPU, 16 MiB CPU |
| --- | ---: | ---: | ---: |
| Longest time with a standby, from a cold start | none | 459 ms | 519 ms |
| Frames with a standby: start, out, back | none | 7 of 30, 0 of 61, 0 of 31 | 7 of 30, 44 of 61, 16 of 31 |
| Sent on the way out and back | 1.9 MB | 45.8 MB | 88.8 MB |
| Most graphics memory for detail | all of it | 50.7 MB | 14.7 MB |
| Most processor memory for detail | all of it | 53.7 MB | 16.7 MB |
| Reads, returns without a read, evictions | none | 82, 0, 0 | 150, 11, 119 |
| Worst frame: start, out, back | 27.6, 16.6, 2.7 ms | 44.0, 16.4, 2.9 ms | 46.2, 16.5, 4.9 ms |

The first column uploaded everything before its first frame. The memory rows count loaded detail alone. On an RTX 5050 laptop at 1920 × 1080 the longest time with a standby was 233 ms with room for everything and 472 ms with the tight budget. The [hardware record](hardware/windows-webgpu-2026-12-24.md#detail-streaming) has the frame times.

`dotnet run tests/detail-streaming-smoke.cs` walks the same lane on both backends. Wherever the camera rests, the picture is identical to one drawn with everything in memory, with and without `Wait`, with room for a third of the lane, and after jumps that stop loads. It also checks the budgets and a file that cannot be read.
