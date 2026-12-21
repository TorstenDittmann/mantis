# PHYS-02 · Hinges, springs, ropes and joint limits

[Issue #302](https://github.com/TorstenDittmann/mantis/issues/302). `RigidWorld` gains hinges with angle limits and friction, springs with length limits, and ropes. A joint breaks when its mean force or torque over a tick exceeds its strength, and `RepairJoint` pulls the bodies back into place at a bounded speed. Connected bodies share an island for sleep. `Save` and `Restore` keep the whole dynamic state, including joint definitions, impulses, breakage and contact impulses. See [joints](../physics.md#joints) for usage and measurements.

Two new `RigidStress` scenes run the checks of the issue. In `load`, a crate on a spring hook and a weight on a chain swing, a falling ball breaks the crate's rope, a chain link is cut and both are repaired. In `door`, two doors slam into their stops and take a heavy ball at 30 units/s. One hinge breaks and is repaired, the other holds. Holding joints stay within 0.047 units and 0.0072 rad, and within 0.0022 units at rest.

`dotnet test -c Release` passes with 1,165 tests. The save tests restore into a newly built world at 23 points across three scenes, including the ticks around a break and a repair, and compare every later digest. `dotnet run tests/rigid-stress-web-smoke.cs` matched all 7,621 tick digests and the save of every scene in Chromium WebAssembly with AOT. The digests of the six earlier scenes did not change.

Everything here ran headless on Linux x64. Physical Windows and macOS hardware and interpreted WebAssembly remain unmeasured. Hinges have no motors, there is no ball or slider joint, and a rope is a single length limit that does not wrap around obstacles. A longer rope that bends is a chain of bodies. Renderer and sample integration is left to later work.
