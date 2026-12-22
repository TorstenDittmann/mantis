**A cloth asks only the colliders that a point can reach**

After [ANIM-08](2026-12-22-anim-08-cloth.md). Four cloaks in Oathbreaker, with 17 capsules each, cost more than a whole tick.

- [`Cloth.Step`](../../src/Mantis.Core/Cloth.cs) notes for each point which of the first 64 capsules it can reach in the tick, and looks again when the point strays. Boxes, spheres and planes are always asked. The result does not change.
- One cloak takes about a third less time. See [the cost of cloth](../cloth.md#cost).

Verified on Linux x64: `dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~Cloth"`, 9 passed. `LeavingOutFarCollidersNeverChangesTheResult` compares a sheet among twelve whirling limbs with one that asks them all, over 400 ticks.

Not done: simulation on the GPU.
