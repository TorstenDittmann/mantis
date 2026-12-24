**Rendering · The sun's shadow maps hold while a first-person view moves or zooms**

[Cascades](../sun-shadows.md#how-the-cascades-stay-stable) are meant to keep their maps, and the static casters in them, until a slice leaves its margin. With a near plane at 3.5 cm and a far one at 1 km they were fitted again almost every frame: the corners came from a float inverse of the camera, whose error changed the radius by more than its step. Any change of the field of view did the same.

- The corners now come from the same matrix in double precision.
- A map holds a slice that grows, as when the view widens, until its margin is used up. When the view narrows, it stays until a fresh map would be 15% smaller. Texels are then at most 18% wider than a fresh fit's.

Fits again of the four maps, near to far, in the new unit tests:

| | Before | After |
| --- | ---: | ---: |
| Turning on the spot for 240 frames | 3, 111, 147, 211 | 3, 4, 5, 4 |
| Zooming in and out in 60 frames | 55 to 59 | 5 |

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~SunShadowTests
dotnet run tests/cascades-smoke.cs
```

Not measured: the frame time on hardware.
