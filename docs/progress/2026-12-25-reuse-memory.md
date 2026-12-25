**Rendering · Render passes and the rain map reuse their memory**

No Man's Village measured collector pauses of 3 to 7 ms on the drawing thread. Two of the sources it named now keep their memory:

- **Render passes** go back to the device when they end. A frame with four sun cascades, bloom, ambient occlusion and temporal antialiasing allocates 6.5 KB instead of 31 KB.
- **The rain map** keeps the sets and lists of a redraw. With one changed caster among 400, a redraw allocates 5.4 KB instead of 22.7 KB. What is left is mostly the new list of casters.

```sh
dotnet test tests/Mantis.Tests --filter "FullyQualifiedName~RainMapTests"
dotnet run tests/rain-map-smoke.cs
```

Open:

- Terrain that moves between two grids still makes new vertices for each step, 52 KB for a full tile. They cannot be reused as they are, because the rain map reads the old ones on another thread.
- The pauses have not been measured again on hardware.
