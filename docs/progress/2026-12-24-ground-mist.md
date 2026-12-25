**Mist on the ground, for Night Parade**

Guide: [Lay mist on the ground](../atmosphere.md#lay-mist-on-the-ground).

- `GroundMist` holds the surface and amount of mist on a grid. `GroundMist.Over` fills the hollows of a land.
- `MistLayer` on `Atmosphere.Mist` shades it with sun, moon and lamps, tears it into billows and parts it around up to six bodies.
- `HalfResolution` fog without volumes blends 4 x 4 rays, which removes most of the visible grain of long steps.

```sh
dotnet test tests/Mantis.Tests --filter "FullyQualifiedName~GroundMist|FullyQualifiedName~AtmosphereTests"
dotnet run tests/ground-mist-smoke.cs
```

At 24 steps the mist is within 1/255 of the CPU reference in every 4 x 4 block, on lavapipe and in Chromium.

Not measured: its cost on a GPU.
