# PHYS-01 · Rigid bodies and stress scenes

`RigidWorld` adds dynamic spheres, convex hulls and compound bodies beside the existing box sweeps. It uses SAT contacts with face clipping, a soft-step solver with four sub-steps, speculative contacts, a continuous sweep for fast bodies and island sleeping. See [rigid bodies](../physics.md#rigid-bodies) for usage and measurements.

Six `RigidStress` scenes cover a 16-box column, a 78-box pyramid, a pile of 64 random hulls, 40 compound bodies, projectiles up to 1,800 units/s against a 2.5 cm wall and a heavy impact into a tower. No body tunnels in any scene. Every scene settles, except the projectiles, which never come to rest. The column and the pyramid never overlap by more than 0.01. Transient penetration peaks at 0.105 in the hull pile and 0.28 for planks spinning at over 180 rad/s.

`dotnet test` bounds each scene and compares its final digest with the Linux x64 recording. CI repeats that on Windows and macOS, and `benchmarks/Mantis.PhysicsBench` records cost per runtime. `tests/rigid-stress-web-smoke.cs` matched all 4,321 tick digests in Chromium WebAssembly with AOT. Measured CPU cost is in the table in the physics guide. The desktop host shares the .NET runtime with the headless host, so it was not measured separately. Interpreted WebAssembly, physical Windows and macOS hardware and timings on a dedicated machine remain unmeasured.

Two fast bodies crossing each other within one tick are not swept against each other. Joints, rewinding a `RigidWorld` and integration with the renderer and game samples are left to later work.
