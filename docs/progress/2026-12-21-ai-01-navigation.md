# AI-01 · Navigation meshes, local updates and crowds

[Issue #306](https://github.com/TorstenDittmann/mantis/issues/306). `Mantis.Core` now has [`NavMesh` and `NavCrowd`](../navigation.md). The mesh grows the motor's boxes by the body size and splits the floor into rectangles, so its edges match the collision sweep. Changes rebuild only the tiles they touch. Paths come from an any-angle search (Polyanya), and agents avoid each other with ORCA.

[Shortcut](../../samples/Shortcut) covers the requested outcome. Its 1,487-tick replay opens a shortcut at tick 300 and closes the original gate at tick 660. The porters use the gate first and only the breach after it closes.

Verified on Linux x64 with `dotnet test --filter FullyQualifiedName~NavMeshTests` and `dotnet run tests/examples-smoke.cs`. A longer run compared up to 30,000 point pairs in 5,000 random levels with an exhaustive search and found no difference. Another walked a `CharacterMotor` along 6,846 random routes. Three got stuck where the edges of several steps lay within a few centimetres of each other. The captures used software Vulkan (llvmpipe).

Not measured: WebAssembly cost, a browser export and physical hardware. Watchpost still steers straight to its goals. Jump links, larger drops and rigid bodies as obstacles are left to later work.
