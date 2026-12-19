# Skeletal animation

[Pelagic](../samples/Pelagic) animates a manta with two four-second clips. Use its [GLB](../samples/Pelagic/Assets/manta.glb) to try the workflow. All pose work runs on the CPU and can be tested without a display. The desktop and browser renderers receive the same deformed mesh.

## Import a character

Place the file under `Assets/` and declare it in `Assets/manifest.json`. Use `rigs` for skinned models and `meshes` for static models. If your manifest is generated, put the entry in your [preparation recipe](preparation.md) instead.

```json
{ "rigs": { "manta": "manta.glb" } }
```

Run `mantis check --project samples/Pelagic` from the engine root, or pass your own project. Inspect the rig's metadata for vertex and triangle counts, node count and clip durations in seconds. The manta has 15 nodes including the mesh, 14 joints, 7,978 vertices and 12,878 triangles. The loader sorts nodes parent first. A bone index in C# can differ from both the glTF node index and the joint palette index.

Use `rig.FindBone("Port tip")` to resolve a unique pose node by name after a reload. See [reimport](reimport.md) for an animated socket example.

## Draw one pose

In a generated game, use `Mantis.Game`, `Mantis.Rendering` and `System.Numerics`. Keep this field on `ProjectGame`.

```csharp
private readonly SkinPose _manta =
    Assets.Load(typeof(ProjectGame).Assembly).Rig("manta").CreatePose();
```

In `Draw`, after setting up a scene and camera, sample once before submission.

```csharp
float seconds = Tick / 60f;
_manta.Blend("glide", seconds, "stroke", seconds, 0.25f);
scene.Add(_manta.Mesh, Matrix4x4.Identity, Vector4.One);
```

`Blend` takes absolute seconds for each clip and a weight from zero (first clip) to one (second). Missing channels use their bind value. For one clip, use `_manta.Sample("glide", seconds)`. Both operations wrap time by default. Pass `loop: false` for a one-shot action that holds its last key. `Bind()` restores the initial pose. Sampling from the simulation tick makes a rewind independent of how many frames the renderer skipped.

- The loaded model, bind vertices and index buffer are shared. Create a separate pose for each simultaneous deformation. A scene holds references until submission. Sampling the same pose twice will change earlier draws that reference it.
- Each pose owns its deformed vertices. Sampling updates the existing array and its revision. No extra dirty flag or mesh allocation is needed. Reuse a sampled pose when only its placement changes.
- `Min`, `Max` and `BoneWorld(i)` are relative to the rig before instance placement. For an attachment use `pose.BoneWorld(i) * placement`. Transform all eight bounds corners to get the world-space box under rotation.
- Keep gameplay state, collision and events in the fixed tick. A draw can be skipped entirely during headless replay. If gameplay needs a joint position, sample it from simulation time in the tick.

## Export limits

Use a binary glTF 2.0 file with a single embedded buffer. The [static GLB rules](assets.md#format-limits) for triangle geometry, material colors and external resources also apply. Export one skinned mesh node and one skin. Remove additional static objects, embedded textures, sparse accessors, morph targets and compression. Bind transforms must be representable as translation, rotation and scale.

| Data | Contract |
| --- | --- |
| Skeleton | Up to 1,024 nodes, 64 levels and 256 unique joints with a common root. Every joint and animated node must be in the active scene. Omitted inverse binds default to identity. |
| Influences | One `JOINTS_0` and `WEIGHTS_0` vector per vertex. Use four valid palette indices, including unused slots. Use finite nonnegative weights totaling one within 0.01. The loader normalizes them. |
| Channels | Translation, quaternion rotation (XYZW) and scale. Rotation outputs accept floats or normalized signed or unsigned 8-bit and 16-bit integers. Other tracks use floats. Use increasing key times in seconds and `STEP`, `LINEAR` or `CUBICSPLINE` interpolation. Supply incoming tangent, value and outgoing tangent for each cubic key. |
| Clip limits | Up to 256 clips, 16,384 channels and one million output vectors including tangents. Give clips unique names and match case in C#. |

## Regression checks

Run `dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~AssetRigTests|FullyQualifiedName~SkinningTests'` for palette order, malformed imports, interpolation, weighted positions, normals, bounds and buffer reuse. [Host comparison](../tests/pelagic-smoke.cs) exercises actual uploads, seeking and images. See [test setup](testing.md#visual-checks-without-hardware-acceleration) before running it. Per-vertex deformation costs CPU time and upload bandwidth. Measure the target scene and actor count before setting a frame budget.
