**PLAY-15 · Shake, hit stop, slow motion, easing, random numbers and noise**

Issue: [#551](https://github.com/TorstenDittmann/mantis/issues/551). Guide: [Game feel](../game-feel.md).

- `GameClock` covers part of a tick in slow motion and none in a hit stop. Parts get clocks of their own with a parent. Time is counted in 1/65536 of a tick, so it never drifts.
- `CameraShake` goes on top of any camera, with a strength for the player's settings that never touches the simulation.
- `AudioMixer.Speed` slows effects, ambience and dialogue. Music and interface sounds keep their pitch.
- `TimelinePlayer.Advance(clock)` plays a cutscene in slow motion. Its camera moves between whole ticks and its voices stay in step.
- `Easing`, `Spring`, `SeededRandom` and `SeededNoise` use plain arithmetic, so a browser gets the same bits. `CameraEase` has the new curves too.

`SeededNoise` is not called `Noise`, because `Mantis.Core.Noise` is already what a perception sense hears.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~GameFeelTests
dotnet run tests/game-feel-web-smoke.cs
```

Next: the sword hit demo, and moving the samples' own shake and texture noise to the shared code. Both change pictures, so they come in a second pull request for review. The hash helpers in `TerrainNoise`, `TerrainScatter`, `Fracture` and the effects stay, because replacing them would change existing worlds.
