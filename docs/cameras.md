# Camera rigs

`CameraDirector` runs a game's main camera on the fixed tick. It follows a subject, aims at it or at a locked target, keeps the eye out of walls, blends between rigs and cuts to new shots. Everything it does derives from ticks and their inputs, so a replay produces the same camera on the desktop, in the browser and headless.

To shake the picture, pass a [`CameraShake`](game-feel.md#shake-the-camera) to `Apply`. For cutscenes with several shots, use a [cinematic timeline](timeline.md) on top of the director. For extra cameras drawn into textures, such as a CCTV monitor, see [camera views](camera-views.md).

## Follow a character

```csharp
using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

CameraDirector camera = null!;
List<PhysicsBox> solids = [];                        // The level's collision boxes.

protected override void OnReset()
{
    camera = new CameraDirector(CameraRig.Orbit(4), new CameraFocus(player.Position),
        yaw: 0, pitch: .3f, obstacles: CameraProbes.Boxes(solids));
}

protected override void OnTick(GameInput input)
{
    // ... move the player ...
    camera.Turn(lookX * .05f, lookY * .05f);          // Radians from this tick's input.
    camera.Tick(new CameraFocus(player.Position, lockedOn?.Position));
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    var scene = new Scene { Lighting = lighting };
    camera.Apply(scene, aspect, blend);               // ViewProjection, CameraShot and the lighting eye.
    // ... add batches ...
    return scene;
}
```

`Apply` sets `Scene.ViewProjection`, copies `Shot` into `Scene.CameraShot` and moves `Lighting.EyeTime` to the eye. `PoseAt(blend)` returns the pose between the previous tick and the last one, for [smooth motion](projects.md#smooth-motion-on-fast-displays). Read `Pose` for anything that needs the camera during a tick, such as aiming along the view.

## Rigs

A `CameraRig` is an immutable set of settings that any number of directors can share. Start from a preset and change fields with `with`:

| Preset | Follow | Aim |
| --- | --- | --- |
| `CameraRig.Orbit(distance, height)` | Orbits a pivot at head height | The pivot, or the locked target |
| `CameraRig.OverShoulder(distance, side, height)` | An orbit shifted sideways by `Shoulder` | The point beside the head, or the locked target |
| `CameraRig.FirstPerson(height)` | The eye sits at the pivot | Input, or the locked target |
| `CameraRig.Fixed(eye, fieldOfView)` | The eye stays at `Eye` | The pivot, or `CameraFocus.AimAt` |

| Field | Default | Effect |
| --- | --- | --- |
| `PivotOffset` | (0, 1.5, 0) | Added to the focus position to get the pivot |
| `Distance` | 4 | Orbit radius. Zero is first-person. |
| `Shoulder` | (0, 0) | Camera-space right and up offset of the orbit |
| `Eye` | null | A fixed eye position |
| `FieldOfView`, `Roll` | 1, 0 | Lens, in radians |
| `MinPitch`, `MaxPitch` | -1.2, 1.35 | Orbit elevation limits. Positive pitch raises the eye. |
| `FollowHalfLife` | 0.06 s | Time for the pivot to close half the gap to a moving focus. Zero follows rigidly. |
| `AimHalfLife` | 0.1 s | Time to turn halfway toward a locked target, or for a fixed eye to track its subject |
| `Radius` | 0.2 | Clear sphere around the eye |
| `RecoverHalfLife` | 0.2 s | Time for an eye pulled in by a wall to move halfway back out |
| `Near`, `Far` | 0.05, 500 | Clip planes used by `Apply` |

Yaw zero puts an orbiting eye on the pivot's +Z side, looking toward -Z. `Turn` adds to the orbit and `Look` sets it, for example behind the player on respawn. Pitch stays within the rig's limits.

## Pick the near and far planes

`Near` and `Far` of a rig, and the two arguments of `CameraPose.ViewProjection`, bound what the camera sees. The renderer stores depth so that it stays fine at every distance: two surfaces half a kilometre away stay apart when five millimetres lie between them. So the near plane costs no precision. Put it at half a centimetre to hold a weapon or a hand in front of a first-person camera in the same scene as mountains, without a layer or a camera of its own for it.

A projection stays an ordinary one with 0 at the near plane and 1 at the far one, whether it comes from `CameraPose` or from `Matrix4x4`. The renderer reverses it on its own, so project what you like with `scene.ViewProjection`. Culling, picking and shadows keep reading it as before.

## Aim at a target

Pass `CameraFocus.AimAt` to lock on. An orbit swings around the pivot until the view runs from the pivot through the target, so the subject stays in the foreground and the target in the center. Input does not fight the lock. A fixed eye turns toward `AimAt` instead of the pivot. Clear `AimAt` to give control back to input from the current direction.

## Avoid walls

Set `Obstacles` to a `CameraProbe`, a sphere sweep that returns how far the camera may travel. The director sweeps from the pivot to the shoulder point and then out to the eye. The eye moves in at once when a wall blocks it, so it never enters the wall, and eases back out with `RecoverHalfLife`, so a camera that passes posts or grazes an edge does not pump.

The sphere is never smaller than the near plane at a 21:9 aspect ratio (`NearClearance`), so the near plane cannot cut into a wall even with `Radius` at zero. `Reach` is the distance from the pivot to the eye after avoidance and `Obstructed` says whether a wall shortened it. Fade the character out when `Reach` gets small.

| Probe | Use it for |
| --- | --- |
| `CameraProbes.Boxes(list)` | The same `PhysicsBox` solids a game passes to [`Physics3D`](physics.md). Exact against each box grown by the radius, so it stops a little early at corners and never late. The list is read on each probe. |
| `CameraProbes.Rigid(world, filter)` | A [sphere cast](physics.md#ask-the-world) against current rigid bodies, meshes and ground. The filter is optional. [Holdfast](../samples/Holdfast/Game.cs) uses `new() { Dynamic = false }` so falling debris can pass between the eye and the climber. |
| `CameraProbes.Mesh(collider)` | A world-space [`MeshCollider`](mesh-details.md#query-the-shape-without-rendering), such as the level's collision mesh |
| `CameraProbes.Voxels(world)` | The solid cells of a [voxel world](voxels.md) |
| `CameraProbes.Rays(ray)` | Any raycast that reports a distance and a normal |
| `CameraProbes.Combine(a, b)` | The nearest result of several probes |

Mesh, voxel and custom ray probes approximate the sphere with nine parallel rays. A sliver thinner than about three quarters of the radius can pass between them. The pivot itself must be in open space: a character pressed into a wall leaves the camera no room.

## Blend and cut

```csharp
camera.Blend(CameraRig.OverShoulder(), .4f);           // Aim down sights.
camera.Blend(CameraRig.Orbit(4), .6f, CameraEase.Out); // And back.
camera.Cut(CameraRig.Fixed(balconyEye), focus);        // A new shot in a cutscene.
camera.Cut(null, new CameraFocus(spawnPoint));         // Respawn: same rig, new place.
```

A blend moves the eye in a straight line and turns the view between the two rigs over the given seconds, with `Smooth` easing or another [curve](game-feel.md#curves-and-springs). Both rigs keep following the focus during the blend, so a running subject stays in frame. A blend keeps the shot. Cut instead when a wall lies between the two cameras, since the straight path would cross it.

A cut snaps every smoothed value to the new rig, so the first frame of the shot is the settled camera, not a swoop from the old one. It increments `Shot`. `PreviousPose` equals `Pose` after a cut, so an interpolated draw does not blend across it, and `Apply` writes the new shot to `Scene.CameraShot`. [Temporal anti-aliasing](temporal-antialiasing.md#reset-the-history) and motion blur then start a new history instead of smearing the last shot into the first frame. Cut on any jump the history should not follow, such as a teleport.

## Show a scripted pose

`Show(pose)` after `Tick` replaces the picture of that tick, for a camera that no rig describes. The rig keeps following its focus underneath and shows again on the next `Tick`. Pass `cut: true` on the first and last tick of such a shot. The [timeline](timeline.md#shots) does this for you.

## Test

`CameraRigTests` orbits a camera three times around a subject standing in a 0.9 m doorway, with the pitch swinging above and below the lintel. On every tick it checks that the eye keeps the near-plane clearance from each wall, that the four near-plane corners at 16:9 stay outside every box, and that the collision distance never swings back and forth within two ticks. It runs with box and mesh obstacles, for an orbit and an over-the-shoulder rig. Other tests check that a cut resets `TemporalHistory` with reason `cut` while a blend does not, lock-on aim, follow damping, blends between live rigs and each probe.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~CameraRigTests
```
