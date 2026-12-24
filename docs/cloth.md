# Cloth

[Wind](wind.md) · [Animation](animation.md) · [Checkpoints](checkpoints.md) · [Vertex functions](surface-shaders.md#move-vertices) · [Test](../tests/cloth-smoke.cs)

Flags, coats and nets hang from points that you attach, blow in the scene's [wind](wind.md) and slide over simple colliders. `Cloth` simulates in the tick, so a replay or a seek shows the same folds. `ClothMesh` draws it.

[![A flag, a coat and a net in a gust, with a row of far flags](cloth.jpg)](../tests/cloth-fixture.cs)

## Hang a flag

```csharp
readonly ClothMesh _mesh = ClothMesh.Sheet(1.8f, 1.1f, columns: 24, rows: 14, look);
readonly Vector3[] _targets;
readonly Cloth _flag;

// Constructor. The sheet hangs from its pole at X = 0. All other points are free.
_flag = new(_mesh.Design, p => p.X == 0 ? 0 : float.PositiveInfinity, new() { Weight = .15f });
_targets = new Vector3[_mesh.Design.Points.Length];

// OnTick
_mesh.Design.Place(Matrix4x4.CreateTranslation(top), _targets);
_flag.Step(_targets, weather.Wind(Tick));

// OnReset
_mesh.Design.Place(Matrix4x4.CreateTranslation(top), _targets);
_flag.Reset(_targets);

// Draw, between the last two ticks
scene.Batches.Add(_mesh.Draw(_flag, blend));
```

The second argument of `Cloth` is the **slack**: how far a point may stray from its target. 0 attaches it, and infinity leaves it free. A sheet runs from X = 0 to the right and from Y = 0 down, so a banner on a rod attaches `p.Y == 0`, and a tarp its corners.

## Dress a character

A coat is a part of the [rig](animation.md) like any other mesh. The animation gives each point its target, and the slack decides how much of the motion is cloth. Let it grow from zero at the shoulders to a hand's width at the hem.

```csharp
_coat = new ClothMesh(rig.Parts[1].Mesh);
_cloth = new Cloth(_coat.Design, p => MathF.Max(0, 1.3f - p.Y) * .4f, new() { Weight = .4f, Stiffness = .3f });

// OnTick, after sampling the pose of this tick
_coat.Targets(pose.Meshes[1], placement, _targets);
_cloth.Step(_targets, wind, [ClothCollider.Capsule(hip, knee, .09f), ClothCollider.Capsule(hips, chest, .16f)]);
```

Vertices that share a place share a point, so seams hold. A coat of one layer needs a back side: pass a `thickness`. Do not draw the rig's own part while the cloth is active.

## Colliders

`ClothCollider` has `Sphere`, `Capsule`, which can get thinner to one end, `Box` and `Plane`. Pass the same ones in the same order each tick. The cloth then meets them along the way, and friction drags it with them. A net falls over crates when all its points are free.

## Settings

| `ClothSettings` | Default | Meaning |
| --- | ---: | --- |
| `Weight` | 0.3 | Kilograms per square meter. A flag weighs about 0.12, a wool coat 0.5. Light cloth follows the wind more. |
| `Stiffness` | 0.1 | From 0 for silk to 1 for leather |
| `Drag` | 1 | How much wind it catches. A camouflage net catches about 0.3. |
| `Damping` | 0.4 | Share of its speed that it loses in a second |
| `Settling` | 0 | How fast it stops swinging against what holds it, in shares per second. About 4 hangs like thick wool, and it still follows a running body. |
| `Sinking` | 0 | How fast it stops rising against what holds it, on top of `Settling`. About 20 keeps a heavy cloak down when its wearer drops or a leap ends. |
| `Friction` | 0.4 | Grip on colliders |
| `Room` | 0.02 | Distance it keeps from colliders. Raise it when a body shows between the points. |
| `LayerRoom` | 0 | Distance that [layers of the cloth](#keep-layers-apart) keep from each other. 0 lets them pass through. |
| `Gravity` | 9.81 | Downward acceleration |
| `Steps` | 6 | Solver steps per tick. Fine cloth in a strong wind stretches less with more. |
| `FadeTicks` | 30 | Time to change to and from the [far form](#far-away) |
| `JumpDistance` | 1 | Farther moves in one tick count as a teleport |

## Keep layers apart

Folds pass through each other unless you set `LayerRoom`. Then a cape that swings around its wearer stays in one piece, and a net that falls in a heap lies on itself.

```csharp
_cloth = new Cloth(_coat.Design, slack, new() { Weight = .4f, LayerRoom = .01f });
```

- Use the drawn `thickness` or a little more, and less than the distance between two points. Points closer together along the cloth than twice this distance ignore each other.
- All parts of one design count, including those that do not hang together. Two `Cloth` objects do not feel each other.
- Layers grip each other with `Friction`.
- Where the targets themselves cross, or something squeezes the cloth through itself, the layers let go of each other there and slide apart. That takes from a few ticks to a few seconds.
- It is state like everything else: `Save`, `Load`, a seek and a teleport work as before, and the result is the same to the last bit on the desktop and in the browser.

## Teleport, pause and seek

- **Teleport.** When the targets jump farther than `JumpDistance` in a tick, the cloth moves along as it is. It does not know about a turn. Call `Carry(inverse(old) * new)` with the placements before `Step`, and the folds turn with the body.
- **Pause.** Without a `Step` nothing changes.
- **Seek and checkpoint.** Call `Reset` in `OnReset`, and include `Save` and `Load` in a [checkpoint](checkpoints.md). A seek that replays the ticks ends in the same folds.

The solver uses only basic arithmetic. The same targets, wind and colliders give the same cloth to the last bit on the desktop and in the browser. Animated targets contain sines that round differently there, so a coat's folds can drift a little between platforms. Do not let gameplay depend on them.

## Far away

Set `Simulate` to false for cloth that is too far away to see its folds. It fades to its targets over `FadeTicks`. When `Active` turns false it lies exactly on them, so draw something cheaper and stop calling `Step`:

- **A coat** ends in the animated pose. Draw the rig's own part, skinned on the GPU.
- **A flag** needs targets that wave. `ClothMesh.FlagTargets` gives the shape that `windFlag` draws in a vertex function: it streams in a gust and sinks in a lull. One batch then draws all far flags without work on the CPU.

```glsl
void vertex(inout Vertex v, VertexInput i) { windFlag(v, i, rate.x); }
```

```csharp
_flag.Simulate = Vector3.Distance(player, top) < 40;
if (_flag.Active)
{
    _mesh.FlagTargets(top, wind, rate: 1.1f, Tick / 60f, _targets);
    _flag.Step(_targets, wind);
}
// Draw
scene.Batches.Add(_flag.Active ? _mesh.Draw(_flag, blend) : new(farFlag, [new(Matrix4x4.CreateTranslation(top), Vector4.One)]));
```

`farFlag` wraps the arrays of `_mesh.Rest` with the material of that function. Choose the distance in the tick from the state of the game, not from the camera. A camera that takes another way to the same tick would show other folds.

When it comes back, the cloth starts from its targets and fades in the same way.

## Limits

- Layers can still cross when the wearer spins several times a second, and stay crossed until the cloth calms down.
- A fading cloth moves toward its targets in a straight line, so its layers can cross on the way.
- Two pieces of cloth do not collide with each other.
- Colliders push points, not the triangles between them. Keep the points closer together than the thinnest collider.
- Cloth does not push back. A cape does not slow its wearer.
- The wind does not know about walls. Pass no wind for a flag indoors.
- A cut has at most 4,096 points.

## Cost

One tick on one core of the Linux container used for development, a flag in a strong wind with two colliders:

| Points | 4 steps | 6 steps | 10 steps |
| ---: | ---: | ---: | ---: |
| 176 | 0.46 ms | 0.39 ms | 0.54 ms |
| 651 | 1.10 ms | 1.20 ms | 1.65 ms |

Short runs vary, as the first row shows. 200 points are enough for a flag or a coat that is not in close-up. Drawing uploads the changed vertices each frame.

A body with many limbs costs less than their number suggests: each point only asks the capsules that it can reach in the tick, which never changes the result. The cloaks in [Oathbreaker](../samples/Oathbreaker), with 17 limbs under them, take a third less time that way. The solver has become faster since the table was measured: a cloak of 1,073 points with 18 limbs now takes 1.2 ms instead of 1.9, with the same folds to the last bit.

`LayerRoom` costs more than the rest of the solver. It depends on how much of the cloth is close to itself. Measured the same way, with 6 steps:

| Cloth | Points | Without | With `LayerRoom` |
| --- | ---: | ---: | ---: |
| A flag in the wind | 651 | 0.75 ms | 1.8 ms |
| A sheet that falls over a ball | 625 | 0.43 ms | 2.2 ms |
| A sheet in a heap on the ground | 625 | 0.44 ms | 8.7 ms |
| A dense round cape that keeps turning | 1,425 | 1.5 ms | 12.7 ms |

Give it to the cloth in close-up, and use a coarser cut for the rest. [Five capes of 495 points](hair-fur-skin.md#let-hair-move) take 20 ms together, which is more than a tick, so not every character in a crowd can have one.

## Verify

`ClothTests` cover hanging and streaming, stretch, resting on a ball, a box and the ground, friction, teleports, pauses, saved states, the fade to the far form, a coat on a running rig in both skinning modes, storms and validation. [The cloth test](../tests/cloth-smoke.cs) draws a flag, a coat and a net. A seek must draw the same image, the browser must simulate the same flag to the last bit, `windFlag` must match its C# formula, and motion vectors must follow without a streak at a teleport.

```sh
dotnet run tests/cloth-smoke.cs -- --out artifacts/cloth
```
