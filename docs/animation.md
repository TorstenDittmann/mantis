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

## Keep the textures of a rig

Embedded JPEG and 8-bit RGB, RGBA or indexed PNG textures stay on the rig's meshes with the factors, samplers and alpha mode of their glTF material, as in a [scene](gltf.md). Every pose carries them in `Mesh.Maps`. Such a mesh needs a [lit scene](materials.md#start-with-constant-factors). Primitives of one node that use a textured material become a part for each such material. The first part keeps the node's name and the others append the material's name. `AddTo` puts a blended or refractive part in the transparent pass.

A rig without textures bakes the color of each material into display colors and has no `Mesh.Material`, so that earlier games look the same. A scene with [HDR](materials.md) or a [day sky](day-night.md) refuses it, which includes the 3D templates. Set `materials` to keep the factors of every glTF material and the linear vertex colors, with or without textures:

```json
{ "rigs": { "manta": { "path": "manta.glb", "materials": true } } }
```

Primitives of one node with different materials then become parts, as textured ones do. The same object works in a [preparation recipe](preparation.md), and `Assets.ReadRig(stream, materials: true)` does it without a manifest.

A texture that cannot be read, such as an interlaced or 16-bit PNG, is left out instead of failing the load. `rig.Diagnostics` and the asset metadata from `mantis check` name the image. The surface then shows its base color factor. `prepare` copies a rig unchanged, so export its images in one of those formats.

To load a rig without a manifest, call `Assets.ReadRig(stream)`. It takes the same files as the `rigs` section and leaves the stream open.

## Pose a rig yourself

`Sample` and `Blend` cover one or two clips and an [animator](#state-machines) covers layered states. For blending rules of your own, work on local transforms and hand the result to a pose.

```csharp
Bone[] local = [.. rig.Bones];                          // Start from the bind pose.
walk.Sample(local, seconds);                            // Writes every channel of the clip.
Bone[] over = [.. local];
wave.Sample(over, waveSeconds, loop: false);            // Bones that the clip does not move keep the walk.
foreach (int bone in wave.Tracks.Select(t => t.Bone).Distinct())
    local[bone] = Bone.Lerp(local[bone], over[bone], weight);
pose.SetLocal(local);
```

`walk` and `wave` are entries of `rig.Clips`. `MotionClip.Sample` changes only the clip's own channels, which `MotionClip.Tracks` lists by bone index and path. `SkinPose.SetLocal` takes one transform per bone in `rig.Bones` order and works in both skinning modes. Keep the parents of `rig.Bones` and unit rotations. In a game, keep the arrays and the list of bones in fields instead of creating them every frame.

## Skin on the GPU

Create the pose with `rig.CreatePose(SkinningMode.Gpu)`, or set `pose.Mode` later. Sampling then computes only the joint palette on the CPU. Each mesh part keeps its bind vertices and weights on the GPU, and a compute pass writes the deformed vertices once per frame for every pose in view whose palette changed. Nothing else changes in your draw code.

- [Morph targets](faces.md) are blended in the same pass before the skeleton. A pose uploads one weight per shape.
- A pose sampled to the same palette and weights as the previous frame is not deformed or uploaded again.
- Bounds are conservative: each joint keeps the bind-space box of the vertices it influences, and the pose box is the union of those boxes under the palette. Culling uses these bounds for the camera, camera views, live reflections, every sun cascade and local shadow faces. A skin that no pass can see uploads no palette and is not deformed until it becomes visible, and a new one has no deformed vertex buffer until then. [Prepare](pipeline-cache.md) still deforms the whole scene behind a loading screen.
- GPU-skinned meshes always count as moving shadow casters, so [cached cascades](sun-shadows.md#cache-static-casters) redraw them every frame while static casters stay cached.
- Picking, geometry audits and `GpuSkin.Deformed()` use a CPU copy computed only on request. Temporal antialiasing keeps the previous deformed buffer for motion vectors. In the frame a character comes into view it has none, so its motion vectors hold its placement's and the camera's motion without the clip's.
- The CPU mode is the reference. Use it when a game reads deformed vertices every frame.

### Share parts between characters

`part.With(mesh)` returns the same part with another mesh, and shares joints, weights and shapes. Wrap the same arrays to give a second character the same robe in another color without a second copy in memory or on the GPU:

```csharp
var robe = rig.Parts[0];
var red = robe.With(new Mesh(robe.Mesh.Vertices, robe.Mesh.Indices) { Material = redCotton });
```

The mesh can have vertices of its own, such as a shorter hem, as long as there is one for each vertex of the part. What hangs on a single bone, such as a hat or tied hair, needs no skin at all: draw it as an ordinary mesh at the inverse bind matrix times `pose.BoneWorld(bone)` times the placement. That saves its weights and the deformed copies.

### Skin a crowd in one draw

A pose per person means a draw per person. For hundreds or thousands of people in clips that nobody has to control, skin them in a surface's [vertex function](surface-shaders.md#move-vertices) instead. `SkinPart.Influences` gives the joints and weights of each vertex, as indices into `SkinPart.Palette`.

1. Sample each clip at a fixed rate. Write the matrix of every palette joint, inverse bind times `BoneWorld`, into one row of a texture per frame. Texture channels have 8 bits, so spread each number over two of them.
2. Put joints and weights into the vertex colors.
3. Give each instance its row in `Instance.Color`. A second row and a share blend two clips, for someone who stops walking.
4. Read the rows with `texelFetch` in the vertex function. Bind the texture as a project global if the material needs [surface maps](surface-shaders.md#read-surface-maps), for example the alpha of hair.

[The Metropolis](../samples/Metropolis) draws 3,000 people of ten bodies and three levels of detail this way. [Models.cs](../samples/Metropolis/Models.cs) writes the texture and [people-move.glsl](../samples/Metropolis/Art/people-move.glsl) reads it. Shadows, occlusion and motion vectors follow, because every pass runs the vertex function.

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

Set parameters and call `animator.Update(1 / 60f)` in `OnTick`. Call `animator.Apply(pose)` in the tick when gameplay reads a joint, and [blend two ticks](#blend-between-ticks) when drawing. Use a pose with `SkinningMode.Gpu` for gameplay so it computes only the joint palette. `Evaluate(span)` copies the blended local transforms without deforming anything.

- **Transitions.** Each update advances the active states and fades, then takes at most one transition per layer. Any-state transitions (`From` null) are checked first, in order, and never restart the current state. A transition fires when all of its conditions pass and, with `ExitTime`, once the source has played that many cycles since it began. A trigger stays set for one update.
- **Cross-fades.** Weights follow a smoothstep over the duration and always sum to one. A transition that interrupts a fade starts from the current weights, so the pose never jumps. `MatchPhase` starts the target at the source's phase in its cycle, which keeps the feet in step from a walk into a crouch walk. A layer keeps up to eight fading states and drops the faintest beyond that.
- **Blend spaces.** `Directional`, the default, interpolates by angle around the origin and by distance from it with polar gradient bands. Put the idle clip at the origin. `Cartesian` suits axes that are not directions. All clips play at one normalized time. With `MatchSpeed`, positions are root velocities and the blended cycle plays faster or slower until its speed equals the parameters. Along an axis the direction matches too. Between clips of different cycle lengths, the longer cycle pulls the direction toward itself, so give clips in one ring similar cycles.
- **Layers.** The first layer overrides the bind pose. An upper layer replaces the result by its weight times a `BoneMask`. A state with a null motion lets the layers below show through, so fading into and out of it fades the layer. `LayerBlend.Additive` adds the layer's difference from the bind pose, such as a landing dip on any stance. `SetLayerWeight` scales a layer at runtime.
- **Seeking.** `Capture()` returns every parameter, state, time and fade weight, and `Restore` resumes exactly. Store it from `ICheckpointableGame` so a [replay seek](projects.md) lands inside a fade with the same pose as an uninterrupted run.

For starts, stops and sharp turns, see [motion matching](motion-matching.md).

### Inspect foot sliding

`FootSlide` measures a foot that should be planted. Feed it the foot's world position each tick. A foot is in contact while it is within `ContactHeight` of the ground and its height changes by less than a quarter of a unit per second. The meter reports the horizontal distance, peak speed and number of contact samples. Drillyard exposes both feet, the active states, their weights and the largest joint change per tick in its state, so `mantis inspect` and traces show sliding and transition pops.

`dotnet run tests/drillyard-smoke.cs` replays the drill. It prints the slide for each segment and for its steady ticks: the same velocity and a single state, which excludes starts, stops and fades. On a steady stride, a planted foot slides only because the body turns about the root. Typical peaks are 0.1 to 0.28 m/s at 0.4 to 0.8 rad/s. Starts and stops reach 1.5 to 2.8 m/s on a few ticks, because a blend from idle to a stride moves a planted foot. [Foot placement](#foot-placement) locks such a foot. Drillyard leaves it out to measure the animator alone. The test then checks that the largest joint change per tick within 30 ticks of a state change stays within 25% of the largest elsewhere. It also compares three ways to [stop and turn](motion-matching.md#what-it-costs). Finally it seeks through checkpoints into every fade, forward and back, and compares 45 following ticks with an uninterrupted run.

## Full-body IK

`BodyIk` corrects an animated pose so that hands and feet meet the world. Give it the bone that carries the body, the spine bones that may bend, and up to one goal per limb and tick. [Scramble](../samples/Scramble) crosses stairs, a ramp and rubble, climbs a ladder and turns a wheel with both hands, using only an idle and a flat walk clip.

```csharp
var ik = new BodyIk(rig, "hips", ["spine", "chest"],
[
    new("left foot", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ) { Contact = new(0, -.06f, .05f) },
    new("right foot", "thigh.R", "shin.R", "foot.R", Vector3.UnitZ) { Contact = new(0, -.06f, .05f) },
    new("left hand", "arm.L", "forearm.L", "hand.L", new(.5f, -.6f, -.6f)) { Contact = new(0, -.07f, 0) },
    new("right hand", "arm.R", "forearm.R", "hand.R", new(-.5f, -.6f, -.6f)) { Contact = new(0, -.07f, 0) }
]);
ik.Solve(animator, pose, placement, [new(ik.Limb("left hand"), handle) { Rotation = grip }]);
foreach (var contact in ik.Contacts)
    if (!contact.Reachable) Report(contact.Limb, contact.Error);
```

- **Limbs.** `Contact` is the point that touches, such as the sole or palm, in the end bone's frame. `Normal` and `Forward` are the end bone's axes away from the surface and from heel to toe, +Y and +Z by default. The pole says where the knee or elbow points in the bind pose, in rig space. Point an arm's pole out, down and back.
- **Order.** The hips move first so the feet reach. The spine then bends toward hands that are out of reach, and the hips help with the rest while the feet keep priority. Last, each limb is solved analytically and keeps its animated bend where possible. `MaxHipShift` and `MaxSpineTurn` limit the body.
- **Out of reach.** A limb hits its target exactly up to 97% of its length. Beyond that it eases toward full extension, so a target that leaves reach slows the limb instead of snapping the knee or elbow. `Contacts` lists the distance, the angle error and `Reachable` for each goal, measured on the solved skeleton in world units. `Error` ignores the weight, so a half-blended goal reports the distance that is left.
- **State.** The solver keeps nothing between calls. Solve again when drawing or after a seek and get the same pose. Keep one per character, because it owns scratch buffers. Scales on the limbs and their ancestors must be uniform.

### Foot placement

`FootPlanter` turns a stride made for flat ground into foot goals on real ground. Update it once per fixed tick with the animated local pose, the character's placement and a ground query.

```csharp
animator.Evaluate(local);
planter.Update(local, placement, (Vector3 p, float up, float down, out GroundHit hit) =>
    Physics3D.FindGround(p, up, down, solids, platforms, ramps, out hit), motor.Grounded, 1 / 60f);
ik.Solve(local, pose, planter.Placement, planter.Goals);
```

- **Planting.** A foot that the animation holds within `ContactHeight` of the ground is locked where it landed. It does not slide or turn with the body, and it rides a moving platform. When the animation drags it past `MaxDrift` or `MaxTwist`, it takes a small catch-up step, one foot at a time.
- **Swinging.** A swinging foot keeps its animated height above the ground below it. It rises early for a step it will reach within `LookAhead` seconds. Heel and toe are probed too, and the sole tilts to a slope.
- **The body.** `CharacterMotor` steps up a stair within one tick. `planter.Placement` spreads that over several ticks, so solve and draw with it instead of the raw placement.
- **In the air.** Pass `grounded: false` to return the feet to the animation. A fall off a stair's edge lasts a few ticks, so treat a short one as grounded.
- **Inspect.** `Contacts` reports whether each foot is planted, the ground under it, its gap to that ground and its drift from the animation. `Capture` and `Restore` belong in a [checkpoint](projects.md). Call `Reset` after a teleport.

### Ladders and two-handed objects

A `LimbReach` eases one limb onto a hold and off it again, follows a moving hold exactly and approaches a new hold over `Seconds`. For a wheel, crate or lever, derive both grips from the object's pose. The hands then stay on it however it moves.

```csharp
goals[0] = left.Update(holding ? wheel.Child(new(.2f, 0, 0)) : null, 1 / 60f);
goals[1] = right.Update(holding ? wheel.Child(new(-.2f, 0, 0)) : null, 1 / 60f);
```

`Ladder.Hold` gives each limb a rung from the climber's height alone, so climbing down reverses climbing up. Give a hand and the opposite foot phase 0 and the other two .5. For a plain wall or ledge, pass the [`HandContacts`](physics.md#climb-hang-and-mantle) of `CharacterMotor.Move` to the reaches instead. Use `rung.Over(planted)` to layer a ladder goal over a planted foot, which blends between them while the climber steps on or off.

`dotnet run tests/scramble-smoke.cs` replays the course and prints foot slip, the gap of planted feet, how far a sole sinks into the ground, the error of reachable goals and the largest joint movement per tick for each section.

## Figures without a mesh

A game that draws a figure as rigid pieces on its joints needs no skinned mesh. Give the bones alone, and clips if there are any:

```csharp
var rig = new SkinnedModel([new("hips", -1, new(0, .9f, 0), Quaternion.Identity, Vector3.One), /* ... */]);
var pose = rig.CreatePose();
ik.Solve(local, pose, placement, goals);
Matrix4x4 thigh = pose.BoneWorld(rig.FindBone("thigh.L")) * placement;
```

`Animator`, `BodyIk`, `FootPlanter` and `Ragdoll` work as with any rig. `AddTo` draws nothing, and `Mesh` throws.

## Ragdolls

A `Ragdoll` hands a character's pose to rigid bodies on an impact and back to its animation afterward. [Tumble](../samples/Tumble) falls down stairs, is hit again while it gets up and walks on.

```csharp
var ragdoll = new Ragdoll(world, rig,
[
    new("hips", RigidShape.Box(new(.14f, .09f, .09f), new(0, .92f, 0))),
    new("chest", RigidShape.Box(new(.18f, .22f, .11f), new(0, 1.3f, 0))) { Swing = .5f, Twist = .4f },
    RagdollPart.Limb("thigh.L", new(.1f, .88f, 0), new(.1f, .48f, 0), .06f, .06f) with { Swing = 1.1f, Cone = new(.25f, -.7f, .7f) },
    RagdollPart.Limb("shin.L", new(.1f, .46f, 0), new(.1f, .08f, 0), .05f, .05f) with { Axis = Vector3.UnitX, Upper = 2.4f },
    // ...
]);

// Each tick:
if (hit) { ragdoll.Fall(); ragdoll.Push(impulse, point); }
world.Step();
animator.Evaluate(local);
ragdoll.Apply(local, placement);
if (ragdoll.Mode != RagdollMode.Limp) ik.Solve(local, placement, planter.Goals);
ragdoll.Track(local, placement);
```

- **Parts.** Give shapes, axes and directions in rig space, as they lie in the bind pose. A part hangs from the nearest part above it. `Axis` makes a hinge for a knee or elbow. The others are ball joints with a cone, which leans toward `Cone`, and a twist. Placements may only turn and move.
- **Falling.** `Fall` starts the bodies in the last shown pose at its speed, so nothing jumps. It works while walking and at any moment of getting up. The muscles hold the pose for `BraceTime` and then go limp. `Aim` points them at another pose, such as a flailing clip. A limb that the shown pose put inside a static body starts on its near side.
- **Getting up.** `Rest` tells where the hips lie, which way the body will face, whether it lies on its back and for how long it has been still. Find a place with [`Physics3D.FindStanding`](physics.md#climb-hang-and-mantle), move the character's collider there, call `Rise` and start the clip for that side. On [terrain](terrain.md), add it to the world with `AddTerrain` and pass it to `FindStanding`, which skips slopes too steep to walk on. The pose blends into the clip over `RiseTime`. If no place is free, stay down and try again. Give up waiting after a few seconds, because a jammed limb can keep twitching.
- **Who touches the world.** The parts collide only while limp. Before and after, the game's own collider is the only authority: disable it on `Fall` and enable it on `Rise`. Blends, IK and drawing never move a body, and `Apply` may run any number of times. For a fall that is only for show, give the ragdoll a `RigidWorld` of its own with the static level in it.
- **Replays.** Bodies start from a pose rounded to about a millimetre, because animation can differ in its last bits between runtimes. A value on the edge between two steps can still round apart, so do not rely on equal falls across platforms for lockstep play. Runs on one runtime are identical. Save `Capture` together with `RigidWorld.Save`.

## Blend between ticks

An animator advances once per tick, but [every game draws between ticks](projects.md#smooth-motion-on-fast-displays). Keep the local transforms of the last two ticks and blend them into a pose used only for drawing. Solve IK once per tick into the kept transforms, not again while drawing.

```csharp
private Bone[] _before = new Bone[rig.Bones.Count], _bones = new Bone[rig.Bones.Count];

protected override void OnTick(GameInput input)
{
    animator.Update(1 / 60f);
    (_before, _bones) = (_bones, _before);
    animator.Evaluate(_bones);
    ik.Solve(_bones.AsSpan(), placement, goals);          // Optional, in place.
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    drawn.Blend(_before, _bones, blend);                  // Then add the pose at a blended placement.
    // ...
}
```

Copy `_bones` into `_before` after a reset or a restored checkpoint. A clip that only depends on time needs no copies: sample it at `TickAt(blend) / 60`.

For clips in a cutscene that fade in from the animator and out to it, see the [cinematic timeline](timeline.md#characters).

## Retarget clips

A `Retargeter` turns the clips of one skeleton into clips of another with different proportions, bone names, bind pose and local axes. It runs once, when the game loads. The result is ordinary clips that work with poses, blend spaces and layers.

```csharp
var map = new RetargetMap("hips",
    new RetargetLimb("thigh.L", "shin.L", "foot.L") { Plant = true },
    new RetargetLimb("thigh.R", "shin.R", "foot.R") { Plant = true },
    new RetargetLimb("arm.L", "forearm.L", "hand.L"),
    new RetargetLimb("arm.R", "forearm.R", "hand.R"))
{
    Root = "root",
    // Leave Bones out to pair bones with equal names.
    Bones = [new("root", "Root"), new("hips", "Pelvis"), new("thigh.L", "LeftUpLeg"), /* ... */]
};
var retargeter = new Retargeter(adult, child, map);
SkinnedModel rig = retargeter.Apply(out RetargetReport[] reports, "walk", "run");
```

`Apply` returns the target rig with the converted clips added to its own. Without names it converts every clip. Build the `AnimatorGraph` and the poses from the returned rig.

- **Pose.** Every paired bone turns as far from its bind pose as the source bone does. Limbs listed in the map also point the way the source's limbs do, so one rig can bind in a T-pose and the other in an A-pose. Unpaired bones keep their bind pose relative to their parent.
- **Distance.** `Scale` is the ratio of the planted limbs' lengths. Hip motion, root travel and strides scale by it, so multiply gameplay speeds and blend space positions by `retargeter.Scale`. A leg half as long then walks half as fast at the same cadence. Set `Scale` in the map to keep another distance.
- **Feet.** A limb with `Plant` is solved so that its end follows the source's path at the target's size. A foot that stands still in the source stands still on the target, at the height of the target's own bind pose. Stance width follows the target's hips. While the body turns, a planted foot can slide by the turn rate times the difference in stance width.
- **Report.** If the legs cannot reach, the hips drop by one distance for the whole clip, up to `MaxHipDrop`. `HipDrop` gives that distance and `FootError` the largest one still missing at a foot.

Both rigs must be Y up, face +Z and stand on the same ground height in their bind poses. Bones with children need a uniform bind scale. Scale tracks are not converted. Hands follow the arm's direction and do not hold on to a prop of a different size. A long or short foot keeps its ankle planted, so its toes can slide while the heel lifts.

## Root motion

For a moving ledge, use `root.Approach(from, to, remaining, maxCorrection)` on a travelling clip. Pass normalized times in one cycle and the displacement to the desired root position in the character's local XZ plane. Subtract the authored hand offset from the target. Use `motor.Follow` for the resulting step and recompute from the actual feet on the next tick. Collision and the per-step cap can prevent contact.

For distant agents, keep calling `Animator.Update` every tick. Store one [VisualPose](../src/Mantis.Rendering/VisualPose.cs) per animator and call `if (visual.Sample(tick, 4, id % 4)) visual.Apply(skin);` to stagger visual work for nonnegative IDs. Optional decay times per bone smooth state changes. Reset visual history on seek and use the full-rate animator for hit tests. See the [100-agent measurements](engine-systems.md#measurements).

`RootMotion.Extract` takes the horizontal travel and the turn of one bone out of a clip. The clip then plays in place, and the animator reports how far each update travels.

```csharp
MotionClip walk = RootMotion.Extract(rig, clip, "root");
// Build a rig and an AnimatorGraph from the extracted clips, then in OnTick:
_animator.Update(1 / 60f);
RootStep step = _animator.RootDelta;
RootContact contact = _motor.Follow(step, _yaw, solids);
_yaw += step.Turn;
```

- `RootDelta` blends the base layer's clips by their weights, including blend spaces and cross-fades. A clip without extracted travel contributes none. Upper layers never move the character.
- `Follow` walks a `CharacterMotor` by the step with the usual [collisions, platforms, ramps and stairs](physics.md). `Requested` and `Moved` show how much of the step a wall blocked. Use it on the ground. In the air, keep calling `Traverse` so a jump keeps its momentum.
- Height, pitch and roll stay in the pose. Use `RootCurve.Uniform` when the travel is on the hips. The root then moves at a steady rate and the pose keeps the sway.
- Update the animator in the tick, not while drawing. The movement is then the same in a headless run and a replay. `Capture` and `Restore` cover the animator. Save the motor's state and the heading yourself.
- `Share` returns how much of the clip's travel is done at a time. [Jumps on a route](navigation.md#jump-climb-and-drop) use it to fit a clip to any gap.
- Extract before or after a retarget. Extracted travel scales with the clip.

## Export limits

Use a binary glTF 2.0 file with a single embedded buffer. The [static GLB rules](assets.md#format-limits) for triangle geometry, material colors and external resources also apply. Export up to 64 mesh nodes and 64 skins under one armature, with at most one million vertices and three million indices in total. A mesh node without a skin becomes a rigid part that follows its parent node, such as a helmet. Parts are named after the node, then the mesh, and appear in node order. Export [textures](#keep-the-textures-of-a-rig) as embedded PNGs. [Morph targets](faces.md#import-shapes) import with their names, and their offsets may use sparse accessors. Remove other sparse accessors and compression. Bind transforms must be representable as translation, rotation and scale.

| Data | Contract |
| --- | --- |
| Skeleton | Up to 1,024 nodes, 64 levels and 256 unique joints with a common root. Every joint and animated node must be in the active scene. Omitted inverse binds default to identity. |
| Influences | One `JOINTS_0` and `WEIGHTS_0` vector per vertex. Use four valid palette indices, including unused slots. Use finite nonnegative weights totaling one within 0.01. The loader normalizes them. |
| Channels | Translation, quaternion rotation (XYZW) and scale. Rotation outputs accept floats or normalized signed or unsigned 8-bit and 16-bit integers. Other tracks use floats. Use increasing key times in seconds and `STEP`, `LINEAR` or `CUBICSPLINE` interpolation. Supply incoming tangent, value and outgoing tangent for each cubic key. |
| Clip limits | Up to 256 clips, 16,384 channels and one million output vectors including tangents. Give clips unique names and match case in C#. |

## Regression checks

Run `dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~AssetRigTests|FullyQualifiedName~SkinningTests|FullyQualifiedName~GpuSkinningTests'` for multi-mesh and textured imports, palette order, malformed imports, interpolation, weighted positions, normals, bounds and buffer reuse. [Host comparison](../tests/pelagic-smoke.cs) exercises actual uploads, seeking and images. See [test setup](testing.md#visual-checks-without-hardware-acceleration) before running it. Add `FullyQualifiedName~MorphTests|FullyQualifiedName~FaceTests` for [morph targets and faces](faces.md#check-a-face). Add `FullyQualifiedName~BodyIkTests` for limb solving, reach, planting, ladders and snapshots, `FullyQualifiedName~MotionMatchingTests` for steering, search and fades between takes, and `FullyQualifiedName~AnimatorTests` for blend weights, matched speeds, transitions, interrupted fades, masks, additive layers, snapshots and checkpointed seeks. Add `FullyQualifiedName~RagdollTests` for falls on every stair, interrupted recovery, standing places and the split between contacts and show, and run `dotnet run tests/tumble-smoke.cs` for the whole course. Add `FullyQualifiedName~RetargetTests` for retargeted distance, planted feet, bind poses, root motion against a wall and movement that does not depend on drawing. `dotnet run tests/skinning-smoke.cs` compares GPU and CPU deformation on Vulkan and in the browser at known poses, including silhouettes, motion vectors, culled skins and cached cascades, then measures a crowd. Pass `--crowd N` to change the default of 300 characters and `--out DIR` to keep the images.

CPU deformation costs CPU time and upload bandwidth for every vertex. On Lavapipe, 300 Pelagic mantas cost 77 ms of pose time and 149 MiB of uploads per frame on the CPU, against 3.2 ms and 263 KiB on the GPU, which keeps 149 MiB of deformed buffers resident instead. These are software numbers. Measure the target scene, actor count and hardware before setting a frame budget.
