# Skeletal animation

[Pelagic](../samples/Pelagic) animates a manta with two four-second clips. Use its [GLB](../samples/Pelagic/Assets/manta.glb) to try the workflow. Pose sampling runs on the CPU and can be tested without a display. Vertex deformation runs on the CPU by default or on the GPU per pose. The desktop and browser renderers share one WebGPU renderer and receive the same result.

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
- A rig with several mesh parts exposes them as `pose.Meshes` in node order. `pose.Mesh` is the first part. Call `pose.AddTo(scene, placement, color)` to add every part with one shared instance array.
- Keep gameplay state, collision and events in the fixed tick. A draw can be skipped entirely during headless replay. If gameplay needs a joint position, sample it from simulation time in the tick.

## Skin on the GPU

Create the pose with `rig.CreatePose(SkinningMode.Gpu)`, or set `pose.Mode` later. Sampling then computes only the joint palette on the CPU. Each mesh part keeps its bind vertices and weights on the GPU, and a compute pass writes the deformed vertices once per frame for every pose whose palette changed. Nothing else changes in your draw code.

- A pose sampled to the same palette as the previous frame is not deformed or uploaded again.
- Bounds are conservative: each joint keeps the bind-space box of the vertices it influences, and the pose box is the union of those boxes under the palette. Culling uses these bounds for the camera, every sun cascade and local shadow faces. A skin that no pass can see is not deformed until it becomes visible.
- GPU-skinned meshes always count as moving shadow casters, so [cached cascades](sun-shadows.md#cache-static-casters) redraw them every frame while static casters stay cached.
- Picking, geometry audits and `GpuSkin.Deformed()` use a CPU copy computed only on request. Temporal antialiasing keeps the previous deformed buffer for motion vectors.
- The CPU mode is the reference. Use it when a game reads deformed vertices every frame.

## State machines

An `AnimatorGraph` describes parameters and layered state machines for one rig. Build it once and call `CreateAnimator()` for each character. [Drillyard](../samples/Drillyard) drives a jointed mannequin through walking, strafing, running, jumping, crouching, reloading and backpedaling, all while turning.

```csharp
var move = new BlendSpace("vx", "vz", [
    new("idle", Vector2.Zero),
    new("walk_fwd", new(0, 1.4f)), new("walk_back", new(0, -1.4f)),
    new("walk_left", new(1.4f, 0)), new("walk_right", new(-1.4f, 0)),
    new("run_fwd", new(0, 3.6f))
]) { MatchSpeed = true };
var body = new AnimatorLayer("body",
    [new("move", move), new("crouch", crouch), new("jump", new ClipMotion("jump")) { Loop = false }],
    [
        new("move", "crouch", .3f, Condition.IsTrue("crouch")) { MatchPhase = true },
        new("crouch", "move", .3f, Condition.IsFalse("crouch")) { MatchPhase = true },
        new("move", "jump", .15f, Condition.IsTrue("jump")),
        new("jump", "move", .15f, Condition.IsTrue("grounded")) { ExitTime = .5f },
    ]);
var upper = new AnimatorLayer("upper",
    [new("ready", null), new("reload", new ClipMotion("reload")) { Loop = false }],
    [new("ready", "reload", .15f, Condition.IsTrue("reload")), new("reload", "ready", .25f) { ExitTime = .95f }])
    { Mask = new BoneMask(rig, ("spine", .5f), ("chest", 1)) };
var graph = new AnimatorGraph(rig, [
    new("vx", ParameterKind.Float), new("vz", ParameterKind.Float), new("crouch", ParameterKind.Bool),
    new("grounded", ParameterKind.Bool, 1), new("jump", ParameterKind.Trigger), new("reload", ParameterKind.Trigger)
], [body, upper]);
```

Set parameters and call `animator.Update(1 / 60f)` in `OnTick`. Call `animator.Apply(pose)` when drawing, or in the tick when gameplay reads a joint. Use a pose with `SkinningMode.Gpu` for gameplay so it computes only the joint palette. `Evaluate(span)` copies the blended local transforms without deforming anything.

- **Transitions.** Each update advances the active states and fades, then takes at most one transition per layer. Any-state transitions (`From` null) are checked first, in order, and never restart the current state. A transition fires when all of its conditions pass and, with `ExitTime`, once the source has played that many cycles since it began. A trigger stays set for one update.
- **Cross-fades.** Weights follow a smoothstep over the duration and always sum to one. A transition that interrupts a fade starts from the current weights, so the pose never jumps. `MatchPhase` starts the target at the source's phase in its cycle, which keeps the feet in step from a walk into a crouch walk. A layer keeps up to eight fading states and drops the faintest beyond that.
- **Blend spaces.** `Directional`, the default, interpolates by angle around the origin and by distance from it with polar gradient bands. Put the idle clip at the origin. `Cartesian` suits axes that are not directions. All clips play at one normalized time. With `MatchSpeed`, positions are root velocities and the blended cycle plays faster or slower until its speed equals the parameters. Along an axis the direction matches too. Between clips of different cycle lengths, the longer cycle pulls the direction toward itself, so give clips in one ring similar cycles.
- **Layers.** The first layer overrides the bind pose. An upper layer replaces the result by its weight times a `BoneMask`. A state with a null motion lets the layers below show through, so fading into and out of it fades the layer. `LayerBlend.Additive` adds the layer's difference from the bind pose, such as a landing dip on any stance. `SetLayerWeight` scales a layer at runtime.
- **Seeking.** `Capture()` returns every parameter, state, time and fade weight, and `Restore` resumes exactly. Store it from `ICheckpointableGame` so a [replay seek](projects.md) lands inside a fade with the same pose as an uninterrupted run.

### Inspect foot sliding

`FootSlide` measures a foot that should be planted. Feed it the foot's world position each tick. A foot is in contact while it is within `ContactHeight` of the ground and its height changes by less than a quarter of a unit per second. The meter reports the horizontal distance, peak speed and number of contact samples. Drillyard exposes both feet, the active states, their weights and the largest joint change per tick in its state, so `mantis inspect` and traces show sliding and transition pops.

`dotnet run tests/drillyard-smoke.cs` replays the drill. It prints the slide for each segment and for its steady ticks: the same velocity and a single state, which excludes starts, stops and fades. On a steady stride, a planted foot slides only because the body turns about the root. Typical peaks are 0.1 to 0.28 m/s at 0.4 to 0.8 rad/s. Starts and stops reach 1.5 to 2.8 m/s on a few ticks, because a blend from idle to a stride moves a planted foot. Correcting that needs foot locking or IK, which is [`ANIM-05`](https://github.com/TorstenDittmann/mantis/issues/296), or dedicated start and stop clips. The test then checks that the largest joint change per tick within 30 ticks of a state change stays within 25% of the largest elsewhere. Finally it seeks through checkpoints into every fade, forward and back, and compares 45 following ticks with an uninterrupted run.

## Export limits

Use a binary glTF 2.0 file with a single embedded buffer. The [static GLB rules](assets.md#format-limits) for triangle geometry, material colors and external resources also apply. Export up to 64 mesh nodes and 64 skins under one armature, with at most one million vertices and three million indices in total. A mesh node without a skin becomes a rigid part that follows its parent node, such as a helmet. Parts are named after the node, then the mesh, and appear in node order. Remove embedded textures, sparse accessors, morph targets and compression. Bind transforms must be representable as translation, rotation and scale.

| Data | Contract |
| --- | --- |
| Skeleton | Up to 1,024 nodes, 64 levels and 256 unique joints with a common root. Every joint and animated node must be in the active scene. Omitted inverse binds default to identity. |
| Influences | One `JOINTS_0` and `WEIGHTS_0` vector per vertex. Use four valid palette indices, including unused slots. Use finite nonnegative weights totaling one within 0.01. The loader normalizes them. |
| Channels | Translation, quaternion rotation (XYZW) and scale. Rotation outputs accept floats or normalized signed or unsigned 8-bit and 16-bit integers. Other tracks use floats. Use increasing key times in seconds and `STEP`, `LINEAR` or `CUBICSPLINE` interpolation. Supply incoming tangent, value and outgoing tangent for each cubic key. |
| Clip limits | Up to 256 clips, 16,384 channels and one million output vectors including tangents. Give clips unique names and match case in C#. |

## Regression checks

Run `dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~AssetRigTests|FullyQualifiedName~SkinningTests|FullyQualifiedName~GpuSkinningTests'` for multi-mesh imports, palette order, malformed imports, interpolation, weighted positions, normals, bounds and buffer reuse. [Host comparison](../tests/pelagic-smoke.cs) exercises actual uploads, seeking and images. See [test setup](testing.md#visual-checks-without-hardware-acceleration) before running it. Add `FullyQualifiedName~AnimatorTests` for blend weights, matched speeds, transitions, interrupted fades, masks, additive layers, snapshots and checkpointed seeks. `dotnet run tests/skinning-smoke.cs` compares GPU and CPU deformation on Vulkan and in the browser at known poses, including silhouettes, motion vectors, culled skins and cached cascades, then measures a crowd. Pass `--crowd N` to change the default of 300 characters and `--out DIR` to keep the images.

CPU deformation costs CPU time and upload bandwidth for every vertex. On Lavapipe, 300 Pelagic mantas cost 77 ms of pose time and 149 MiB of uploads per frame on the CPU, against 3.2 ms and 263 KiB on the GPU, which keeps 149 MiB of deformed buffers resident instead. These are software numbers. Measure the target scene, actor count and hardware before setting a frame budget.
