**SHOW-03 · The Wilderness draws its forest once less**

Part of [#313](https://github.com/TorstenDittmann/mantis/issues/313). Timed in a window on an M3 Pro, the [Wilderness](../../samples/Wilderness) took 44 ms per frame in the forest and 22 ms on the ridge at 1920 × 1080. Nearly a third of the forest's GPU time was the motion pass, which drew all geometry again.

- `TemporalAntialiasing.ShareDepth` writes motion together with the camera's depth. The host could already do this with `GpuHost.FuseMotion`, but a game has no access to its host. See [Share camera depth](../temporal-antialiasing.md#share-camera-depth).
- The dome of `DaySky` no longer writes depth. It lies on the cleared far plane, and as geometry with depth it kept every scene under it from sharing the pass.
- The Wilderness uses the shared pass and `LodPixelError = 1.5`, so simpler trees begin at two thirds of their former distance.
- A cut to another camera mixed the ground materials of every tile that came into view in one frame. The scene now prepares one more tile per frame ahead of time. On a 4-core Linux container the scene code took 72 and 79 ms at the cuts of ticks 4644 and 2657 and now takes 6 to 12 ms.

At tick 1712 on Lavapipe the separate motion pass submitted 827 draws and now submits none.

**Verified** on Linux: the unit tests, `dotnet run tests/vertex-smoke.cs` (its shared mode now uses the scene's setting), `tests/daynight-smoke.cs`, `tests/smooth-motion-smoke.cs -- Wilderness` and `tools/roadmap.cs -- --check`.

**Open:** the effect on real hardware is not measured. 60 FPS in the forest probably needs more, first of all wider tree spacing (`Valley.TreeSpacing`), which changes the recorded walk, or cheaper blending between tree levels, which cost 8 ms there.
