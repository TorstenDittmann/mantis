**PHYS-07, characters on any geometry, December 24, 2026.**

The engine half of [PHYS-07](https://github.com/TorstenDittmann/mantis/issues/549). The guides show how to [walk on anything](../physics.md#walk-on-anything) and how to [find routes there](../navigation.md#walk-on-any-geometry).

- `CharacterCapsule` walks through a `RigidWorld`. It slides along turned walls, scanned meshes, hulls and terrain, takes steps and stops at steep slopes.
- It rides lifts, turntables and tumbling bodies, puts its weight on what carries it, pushes light bodies and is thrown back by heavy ones.
- It takes hold of ledges on turned and moving bodies, hangs, moves sideways and pulls itself up.
- `NavMesh` can read a `RigidWorld`. It keeps a character's reach away from everything steep, so a route never leads along something that would catch the capsule.
- `CharacterMotor` and its results did not change.

Unit tests walk through random triangle soups, over mesh seams, on a tumbling slab and along random routes over rubble, and continue saves bit for bit. In a longer run, all 442 routes through rubble in twelve random levels arrived, both from corner to corner and led by a crowd.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~CharacterCapsuleTests|FullyQualifiedName~Nav'
dotnet run tests/physics-web-smoke.cs
```

Both pass on Linux x64, and the browser matches every tick of three characters on a rough mesh, a lift and a collapsing pile. Recordings of 22 samples with physics or navigation match those from main frame for frame. Oathbreaker needs prepared assets and was not compared. The browser check ran with an older Chromium through `CHROMIUM_PATH`, because the one that Playwright downloads lost its WebGPU device on this machine.

Known limits: a wall that moves farther than about a radius per tick can end up behind the character. The capsule holds ledges only, so climbing whole walls and swimming still need `CharacterMotor`. A mesh over a world has no jumps, climbs or drops.

Next: the climb through a collapsed tower, as a sample of its own.
