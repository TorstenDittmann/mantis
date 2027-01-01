# Mesh memory and streamed uploads

[Documentation](README.md) · [Visibility and detail levels](visibility.md) · [Render profiling](render-profiling.md) · [Detail that loads as the camera moves](detail-streaming.md)

By default a [`Mesh`](../src/Mantis.Rendering/Scene.cs) keeps its `Vertex[]` and `uint[]` in memory for its whole life, and the GPU holds the same 48 bytes per vertex and four bytes per index. That suits meshes that change, get picked or collide. A large static world needs less. The settings here, each off until a game asks for it, cut the memory and spread the cost of an area over frames. They work the same on the desktop and in the browser.

## Compact vertices and 16-bit indices

```csharp
host.CompactGeometry = true; // before the first draw
```

The renderer then packs static meshes as it uploads them. The arrays in the game stay as they are.

| Part | Full | Compact |
| --- | --- | --- |
| Position | 12 bytes | 12 bytes, exact |
| Normal | 12 bytes | 28 bits, within 0.03° |
| Color | 16 bytes | 4 bytes, about as precise as an sRGB texture. 8 bytes for values outside 0 to 1 and for shader data |
| UV | 8 bytes | 4 bytes, within 1/8192. 8 bytes, exact, for UVs far outside 0 to 1, or 4 when V is always zero |
| Vertex | 48 bytes | 24, 28 or 32 bytes |
| Index | 4 bytes | 2 bytes up to 65,536 vertices, else 4 |

Each mesh gets the smallest form that keeps its data. A mesh keeps the full vertex when a value is not finite, when a normal is neither zero nor one unit long, or when a color exceeds the range of a half float. Skinned meshes, interface meshes and meshes that call `MarkVerticesChanged` always do. Meshes with a [surface shader](surface-shaders.md) can hold numbers in their vertex colors. Those stay within 1/2048 up to a value of 32, and a mesh with larger ones keeps the full vertex. Custom vertex functions need no change: they receive the unpacked values.

Positions stay exact, so depth, shadows and motion vectors are the same bit for bit. Colors can differ by one step of 255. Each vertex layout needs its own pipelines, which the [pipeline cache](pipeline-cache.md) stores with the others.

## Keep the CPU copy compressed

```csharp
house.CompressCpuCopy();
```

Picking, decals, simplification and the game's own code can still read `Vertices` and `Indices`. Background threads, up to four, compress both arrays without loss a few seconds after the call. In a game's town of 41 million vertices, they shrank to under a third. Reading them expands them again, a few milliseconds per megabyte, and the result stays for a few seconds. Vertices of a compressed mesh cannot change in place. Browser builds have no background thread and keep the arrays.

Use it for meshes that something still reads now and then. For the rest, drop the copy.

A world that is built faster than the background threads compress holds most of its arrays at once while it loads. Compress on the thread that builds the mesh instead:

```csharp
house.CompressCpuCopy(now: true); // both arrays are compressed when this returns
```

It takes longer to build, and the memory never rises as far. This is 400 meshes of 60,000 vertices each, built by three threads on a 4-core Linux container:

| | Load | Heap after the load | Largest heap | Largest process |
| --- | ---: | ---: | ---: | ---: |
| `CompressCpuCopy()` | 0.3 s, compressed after 3.5 s | 1,236 MB | 1,544 MB | 1,794 MB |
| `CompressCpuCopy(now: true)` | 1.4 s | 326 MB | 884 MB | 1,011 MB |

The first draw expands the arrays again to upload them. Load an area in steps to keep that small too.

## Drop the CPU copy

```csharp
var house = new Mesh(vertices, indices);
house.DropCpuCopy();
```

The renderer lets go of both arrays once they are on the GPU. On the desktop, meshes that no renderer has drawn after two seconds, such as nearer detail levels, wait compressed. The game must not hold the arrays either. `VertexCount`, `IndexCount`, bounds, culling, shadows and detail levels keep working. From the call on, reading `Vertices` or `Indices` throws an error that names the mesh. That is true on every host, also headless and before the upload, so a replay cannot depend on when a frame was drawn. These need the arrays:

- [picking](picking.md) in views that show the mesh, and [decals](decals.md) on it
- colliders, navigation and voxel conversion built from it
- `MeshReducer` and `LodProxy`, and building a [detail hierarchy](visibility.md) from it
- [light baking](baked-light.md)
- a [rain map](weather.md#shelter-from-the-scene) that the mesh shelters. `RainMap.Casters` can leave it out

Do that work first, use a simpler mesh for it, compress the copy instead, or give the mesh a way to load its data again:

```csharp
house.DropCpuCopy(() => LoadHouse("mill"));
```

The function must return equal data each time and can run on any thread. The result is shared, and let go a few seconds later.

It also decides what happens on the GPU. With a reload function, buffers that leave the scene are released like any others, and the mesh loads again when it returns. Without one the renderer keeps the buffers until the mesh itself is collected, and counts those out of the scene in `GpuHost.PinnedBytes`. A second renderer, or one created after a lost device, cannot draw a mesh without a reload function and says so. A page whose device was lost begins again then, and the player goes on from the last save.

Meshes that wrap the same arrays share them, so dropping one drops all. Give a mesh its material and surface shader variants before you drop it: a variant that needs more precise colors cannot get them from a copy that is gone. Meshes whose vertices change in place cannot drop their copy.

A rig gives up the vertices, indices, weights and shapes of all its parts at once:

```csharp
var model = assets.Rig("knight");
model.DropCpuCopy();
var pose = model.CreatePose(SkinningMode.Gpu);
```

Poses in `SkinningMode.Gpu` need nothing else, also those created later. Poses on the CPU, picking and cloth read the vertices, so they throw. There is no reload function: the buffers stay on the GPU until the model is collected. `SkinPart.With` gives a part another surface shader, before and after the drop, and shares all geometry with the first.

`Mesh.WithTriangles` draws a mesh with the triangles of another one over the same vertices, also after the drop. Make coarser index lists while the arrays are here, drop those meshes too, and each distance costs only indices:

```csharp
var far = new Mesh(house.Vertices, coarseIndices);
house.DropCpuCopy();
far.DropCpuCopy();
scene.Add(house.WithTriangles(far), place, Vector4.One);
```

`Mesh.WithShading` draws a mesh with another surface shader instance, before and after the drop. Use it when a value of the shader changes with every picture, instead of `new Mesh(house.Vertices, house.Indices)`, which reads the arrays.

It keeps the material, the maps and the skin of the first mesh. Keep the mesh it returns instead of making one per frame. `VertexIdentity` and `IndexIdentity` are keys for tables about geometry that outlive the arrays.

The [geometry audit](geometry-audit.md) skips the index check of dropped meshes and reports them as `droppedCpuCopy`.

## Drop the pixels of images

An [`Atlas`](../src/Mantis.Rendering/Scene.cs) keeps its pixels too, and an image from the asset pipeline keeps every encoding it was loaded with. Materials only need them for the upload:

```csharp
var bark = LoadBark();
bark.DropCpuCopy(LoadBark);
var maps = new SurfaceMaps(BaseColor: new(bark));
```

The renderer lets go of the bytes once a material has put the image on the graphics card. The image itself, its size and the materials that use it stay as they are. Whatever reads `Pixels` or `TextureChain.Data` later loads the image again: picking through a cutout, [light baking](baked-light.md), software rendering, or the next upload after the image left the scene.

Images always need the reload function, because their textures leave the graphics card with the materials that use them. It must return a new image with the same size, encodings and bytes. It can run on any thread, also in the middle of a draw, so read from disk or a compressed copy and not from the network. The result stays for a few seconds.

Use it for images that only materials draw. One that is also a `Scene.Texture` loads its pixels again for each upload there. The game must not hold the arrays either. The pixels of a dropped image cannot change, and render textures and `Atlas.White` have nothing to drop.

## Let go of a rig

`Assets` decodes every rig in the manifest once and keeps it. A game that builds its own `SkinnedModel` from a rig, with other shaders or a common skeleton, holds both. Skinned vertices take 48 bytes and their weights 32, so that adds up for detailed figures:

```csharp
var model = Dress(assets.Rig("knight"));
assets.ReleaseRig("knight");
```

The garbage collector then frees whatever the new model does not share. Drop the copy of the new model as well, as [above](#drop-the-cpu-copy), if only the GPU deforms it. Models and poses made before stay intact. The next `assets.Rig("knight")` reads the file again. Rigs that share one file go together.

## Draw a new mesh without a stutter

The renderer sorts the triangles of a mesh when it first uploads it. That takes 20 to 100 ms for a mesh of 40,000 triangles, on the thread that draws. Call `GpuHost.Preload` for new meshes while the game shows a loading screen, above all for skinned ones, which `Stream` leaves out. Stream the static ones.

## Stream an area

`GpuHost.Preload` uploads everything with the next draw. `Stream` spreads it:

```csharp
host.StreamBytesPerFrame = 2 << 20; // 4 MiB by default, 64 KiB at least
UploadArea next = host.Stream(area.Batches);

// Each frame, until the area is on the GPU:
host.Draw(scene);
if (next.Ready)
{
    scene.Batches.AddRange(area.Batches);
    // After the first draw that shows it:
    next.Dispose();
}
```

All streamed areas together upload at most the budget with each frame. Large buffers and images go in pieces. On the desktop a worker thread sorts triangles, packs vertices and measures bounds a few frames ahead. The browser has one thread and prepares each mesh when its turn comes, so the budget limits its uploads but not that work.

The area holds its uploads until it is disposed. Dispose it once the scene draws the batches, or to give up on it. `UploadedBytes` on the area reports its progress and `GpuHost.StreamedBytes` the last frame. An error while preparing, such as a reload function that throws, comes out of `Ready`.

A batch that is drawn before its area is ready appears at once and complete. Its missing uploads then go with that frame, outside the budget. Pictures therefore never depend on the speed of the machine, and captures and replays need no special handling. For the same reason `Ready` depends on the renderer: use it to decide when to show something or when to open a loading door, never in simulation code.

`Stream` covers what `Preload` covers: static geometry, instances and 2D material images, in the lighting mode of the next draw. It skips interface meshes, skins, revised arrays, 3D textures and pipelines.

## Measure it

The [frame profile](render-profiling.md) reports `geometryBytes`, `pinnedBytes`, `uploadedBytes` and `streamedBytes`. To compare the settings on a generated town, run:

```sh
dotnet run tests/mesh-memory-smoke.cs -- --measure 300
```

On a four-core Linux machine with a software Vulkan driver, entering an area of 300 houses with 4.65 million vertices took:

| | GPU geometry | Managed heap once drawn | Largest upload in a frame | Worst frame |
| --- | --- | --- | --- | --- |
| Default, with `Preload` | 331 MB | 439 MB | 331 MB | 2,375 ms |
| `CompactGeometry` | 166 MB | 439 MB | 165 MB | 3,021 ms |
| and `DropCpuCopy` | 166 MB | 7 MB | 165 MB | 3,174 ms |
| and `Stream` at 4 MiB per frame | 166 MB | 5 MB | 2.2 MB | 14 ms, ready after 136 frames |

The heap includes the sorted indices that the renderer keeps for meshes with a CPU copy. Without streaming, packing makes the frame that uploads slower. These numbers show the change on one machine and are not a hardware claim.

`dotnet run tests/mesh-memory-smoke.cs` draws a yard that needs every layout on both backends. It requires compact frames to stay within 2 of 255 of full ones, and dropped, reloaded and streamed frames to match them exactly.
