**ANIM-03 · Retargeting and root motion**

Issue: [`ANIM-03`](https://github.com/TorstenDittmann/mantis/issues/294)

[`Retargeter`](../../src/Mantis.Rendering/Retargeter.cs) converts clips between skeletons with different proportions, names, bind poses, local axes and units. It scales hip motion and travel by leg length, solves planted legs onto the scaled foot paths and bakes ordinary clips. Its report lists the hip drop and the remaining foot error. [`RootMotion`](../../src/Mantis.Rendering/RootMotion.cs) moves ground travel and turns out of a clip. `Animator.RootDelta` blends that travel, and `CharacterMotor.Follow` applies it with collisions. See [the guide](../animation.md#retarget-clips).

Verification on Linux without a display:

- `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~RetargetTests`: 18 passed. An original 16-bone biped walks straight and on an arc, and its clips move to a child with 0.55 times the leg length and a giant with 1.9 times, twisted local axes and a centimetre armature. Straight stance feet slide at under 1% of walking speed and stay within 0.1% of the hip height of their own ground height. On the arc, the limit adds the turn rate times the difference in stance width.
- The same tests walk both builds by root motion alone, stop one at a wall and compare 300-tick traces with and without drawing.
- All 19 Drillyard clips were converted to builds with 0.55 and 1.45 times the leg length in a scratch project. The largest hip drop was 0.0003 units and the largest foot error was below 0.000001. A capture on Mesa Lavapipe looked right at one tick.

Not covered: a licensed humanoid rig, the browser, toe contacts on feet of another length and hands that hold a prop of another size. Hand and terrain contacts belong to [`ANIM-05`](https://github.com/TorstenDittmann/mantis/issues/296).
