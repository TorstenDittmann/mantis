**Rendering · Temporal anti-aliasing no longer costs more while nothing moves**

Two findings from a first-person game with dense plants:

- **[Motion tiles](../temporal-antialiasing.md#how-it-is-drawn).** A still pixel whose history was clipped searched up to 105 motion vectors for something that had uncovered it, and in a still picture no search ended early. A step before the resolve now stores the fastest motion per tile of 32 × 32 pixels, and pixels skip the searches that cannot find anything. `taa.frag` draws both steps, so there is no new pipeline. `GpuHost.MotionTile` and `TILE` in the shader must agree.
- **[Resident pages](../visibility.md#resident-scenes) out of the camera's view** are neither culled on the GPU nor drawn. They keep their lists. Reflections and other cameras still draw what they see of them.

Whole frames on the software driver at 1280 × 720, median of 40, in a scene of cutout textures. All 44 pictures of each case are the same bit for bit before and after.

| | Before | After |
| --- | ---: | ---: |
| Nothing moves, HDR | 228 ms | 127 ms |
| Nothing moves, 8-bit | 188 ms | 97 ms |
| Nothing moves, 75% scale | 94 ms | 67 ms |
| A box moves across, HDR | 167 ms | 128 ms |
| The camera moves, HDR | 86 ms | 99 ms |
| The camera moves, 8-bit | 91 ms | 96 ms |
| The camera moves, 75% scale | 57 ms | 64 ms |

Not measured: a real graphics card, where the tile step also costs something while the camera moves.

```sh
dotnet run tests/temporal-smoke.cs
dotnet run tests/resident-smoke.cs
dotnet run tests/hierarchy-smoke.cs
```
