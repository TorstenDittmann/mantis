**Rendering · A changed page redraws the sun's shadow maps once**

Two findings from a first-person game with many panes to break:

- **[Static shadows](../sun-shadows.md#reuse-unchanged-tiles).** When a page of a resident scene replaced another, up to three frames redrew the maps: one because the old page left, one because the new one joined on its second sighting, and one because two full changes in a row skip the cache. A caster with `StaticTransforms` now joins in the frame in which it replaces one that left, if it touches only tiles that are redrawn anyway. In a row of changes only the first one joins at once, the others wait in the moving pass.
- **[Constant tables](../surface-shaders.md#limits).** A constant array read with a changing index is copied whole in the compiled shader. `mantis prepare` now names those above 64 bytes in `shaderWarnings`.

Frames in which the static maps were redrawn or skipped, two cascades:

| | Before | After |
| --- | ---: | ---: |
| One page changes, still camera | 3 | 1 |
| One page changes, walking, with tile reuse | 2 | 1 |
| One page changes, walking, without | 3 | 1 |
| A page changes in six frames in a row | 2 | 3 |

```sh
dotnet run tests/resident-smoke.cs
dotnet run tests/cascades-smoke.cs
dotnet run tests/surface-smoke.cs
```

Not measured: the time on hardware. The engine's own occlusion and fog shaders also copy small tables, of 192 and 20 bytes.
