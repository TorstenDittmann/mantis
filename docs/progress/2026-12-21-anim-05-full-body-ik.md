**ANIM-05 · [Full-body IK and foot placement](https://github.com/TorstenDittmann/mantis/issues/296)**

[`BodyIk`](../../src/Mantis.Rendering/BodyIk.cs) solves up to one goal per limb on top of an animated pose. The hips move so the feet reach, the spine bends toward the hands, and each limb is solved analytically. Targets beyond reach ease the limb toward full extension. Every goal reports its distance, angle error and reachability from the solved skeleton. [`FootPlanter`](../../src/Mantis.Rendering/FootPlanter.cs) locks planted feet, lifts swinging feet over steps, tilts soles to slopes, rides platforms and smooths the controller's steps. [`LimbReach` and `Ladder`](../../src/Mantis.Rendering/LimbReach.cs) ease limbs onto holds, two-handed objects and rungs. `Physics3D.FindGround` probes boxes, platforms and ramps. See [the animation guide](../animation.md#full-body-ik).

The new [Scramble](../../samples/Scramble) sample crosses stairs, a ramp and rubble, climbs a ladder, mantles and turns a wheel that slides out of reach, with only an idle and a flat walk clip.

Verification on Linux:

- `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~BodyIkTests`: 15 passed. They cover 600 random four-limb solves on three rig and placement scales, weights, a target that leaves reach, uneven ground, platforms, turning in place, landing, snapshots, holds and rungs.
- `dotnet run tests/scramble-smoke.cs` passed. Planted feet did not slip at the state's 0.1 mm resolution. They stood within 12 mm of the ground, or 41 mm on rubble while easing onto a new height. A sole sank at most 7 mm into the ground. Reachable goals had no measurable error. The largest joint movement was 0.115 m per tick, on the stairs. The wheel was out of reach for 109 ticks with a largest miss of 0.41 m, and the hands took hold again when it returned.
- Captures of the course rendered on Mesa Lavapipe. The renderer is unchanged. The browser export was not tested.

Remaining: fingers are not posed, limbs do not avoid colliders, and platforms that rotate do not turn a planted foot. The course should be repeated with a licensed humanoid rig.
