**ANIM-07: ragdolls that get back up**

[ANIM-07](https://github.com/TorstenDittmann/mantis/issues/298)

A character can now go limp on an impact, fall down stairs as rigid bodies and get up again at a place where it fits. `Ragdoll` in Mantis.Rendering maps rigid parts to bones, starts them at the pose and speed that was shown, braces briefly and then goes limp. `Rise` blends back into a get-up clip. A new hit may interrupt that at any time. The parts are in the physics world only while limp, and the character's own collider only otherwise, so blends and IK never decide a contact.

Core gained what this needs: ball joints with a cone and a twist, joint drives, `SetEnabled`, `Ignore`, `CastStatic` and `Physics3D.FindStanding`. `Ragdoll.Push` limits how much one light limb speeds up and hands the rest of the impulse to the part above it. Before, a ball on the forearm tore the elbow 0.43 m apart.

The new [Tumble](../../samples/Tumble) sample falls down stairs, is knocked over sideways and is hit again while it gets up. The guides are [Ragdolls](../animation.md#ragdolls) and [Joints](../physics.md#joints).

Verification:

- `dotnet test tests/Mantis.Tests -c Release`: 1,306 passed, 1 skipped, after merging the breakable structures.
- `dotnet run tests/tumble-smoke.cs -- --web`: three falls and three recoveries. The largest movement of a joint is 0.17 m per tick and the largest joint gap 0.09 m. All 2101 tick digests match in Chromium WebAssembly.
- `dotnet run -c Release --project benchmarks/Mantis.PhysicsBench -- --check`, `dotnet run tests/rigid-stress-web-smoke.cs` and `dotnet run tests/physics-web-smoke.cs`: passed.
- Captures on Lavapipe show each fall and recovery.

Rigid-world saves are now version 3. Versions 1 and 2 still load.

Remaining gaps:

- In an earlier random run of 600 pairs of falls on stairs, two left a limb slightly inside a step for more than a second and one arm stayed jammed. Games should cap the wait for `Rest.Still`, as the sample does.
- A ragdoll starts from rounded animation, so a value on the edge between two steps can still make a fall differ between runtimes.
- Rigid bodies do not collide with [terrain](../terrain.md) yet, so ragdolls need boxes to land on.
- The parts do not collide with other characters' colliders in a special way, and there is no partial ragdoll, such as one limp arm on a walking body.

Next action: use the falls in a playable sample with hits from other characters.
