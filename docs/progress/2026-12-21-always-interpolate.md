**Every game draws between ticks**

Related work: smooth motion on fast displays, CAM-01 camera rigs. The simulation stays at a fixed 60 ticks per second. Interpolation used to be opt-in, and only three samples used it, so most games showed each tick more than once on a display faster than 60 Hz. It is now always on.

- `Game.Draw(is3D, aspect, yaw, blend)` is the one method a game implements. `Draw(is3D, aspect, yaw)` calls it with a blend of 1 for captures and tools. `Interpolates` is removed. This breaks the source of existing games. The [upgrade notes](../beta-compatibility.md#from-beta7) list the two changes.
- The browser player and film player draw on every `requestAnimationFrame` while ticks arrive. Desktop play already did. Paused, finished and pinned views draw the exact current tick.
- New helpers: `Game.TickAt(blend)`, `Bone.Lerp`, `SkinPose.Blend(from, to, amount)`, `JointPose.Lerp` and decals at a fractional tick.
- The project template, 25 samples, the Locked Gate hosts and Rookery use the blend. Resets, camera cuts, new waves and restored checkpoints do not blend.

| Check | Result |
| --- | --- |
| `dotnet test -c Release` | 1,277 passed, 1 skipped |
| `dotnet run tests/smooth-motion-smoke.cs` (new, in the headless workflow) | 24 samples move at a half tick, continue the previous tick at blend 0 and match a capture at blend 1 |
| Scene hashes at about 40 ticks per sample, before and after | Identical for 24 samples at blend 1 |
| `examples-smoke`, `project-smoke`, `compatibility-smoke`, `drillyard-smoke`, `scramble-smoke`, `audit-agent-smoke`, `bake-agent-smoke`, `trace-soak` | Passed. No replay changed |
| `project-web-smoke` in Chromium with SwiftShader | Passed |
| `Mantis.ThresholdBench -- --check` | Zero bytes allocated |

Astrolabe compiles but was not drawn here, because its models need Sculta to prepare. The scene hashes cover transforms, palettes, colors, lights and cameras, not pixels. Nothing was watched on a physical 120 Hz or faster display, and the extra cost of drawing Outpost, Starfall and the other formerly tick-bound samples at such a rate was not measured. Next: measure frame time on such a display, and decide whether slow devices need a cap.
