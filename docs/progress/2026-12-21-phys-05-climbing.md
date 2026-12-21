**PHYS-05 · Climbing, ledges and mantling**

Issue: [`PHYS-05`](https://github.com/TorstenDittmann/mantis/issues/305)

`CharacterMotor.Move` extends the swept box character with climbing, ledge hangs, shimmying and mantles. Holds attach to static solids and moving platforms, and a held platform carries the character. A mantle starts only when its path and standing space are free. A box that enters the path later interrupts it, and `Drop` cancels it back to the hang. Every tick returns a `TraversalEvent` and the hand contacts for inverse kinematics. See [climb, hang and mantle](../physics.md#climb-hang-and-mantle).

Verification: `dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~ClimbingTests|FullyQualifiedName~TraversalTests'` passed. The [climbing tests](../../tests/Mantis.Tests/ClimbingTests.cs) run successful, blocked, cancelled and interrupted mantles on a static block and on one rising at 0.3 and sliding at 0.75 units/s, twice each, and require identical traces. Every tick checks that the body never overlaps a box. While the hands hold, a `TwoBonePose` arm from each shoulder reaches the grip within 0.0001 and the grip lies on a collider face. Hands release partway through each mantle from a hang.

Not covered: climbing ramps or rotated geometry, jumping from a hang and a sample that draws the climb. The browser physics probe does not yet include climbing. Next, give a showcase character a climbing route and pose its arms from `HandContacts`.
