**LAND-05, Slipface, December 24, 2026.**

The game half of [LAND-05](https://github.com/TorstenDittmann/mantis/issues/558), after the [engine half](2026-12-24-land-05-loose-ground.md). [Slipface](../../samples/Slipface) drives a truck across dunes, a drying lake and a snowy pass to a camp. The player changes the pressure of the tires and digs the truck out.

- The recorded drive takes 6,824 ticks. It crosses all three materials, and the volume of the ground is the same at its end, over 342 touched squares of ground.
- The only engine change is in the geometry audit. It no longer reports the triangles that `LooseGeometry` folds flat on purpose where ruts meet the coarser terrain.
- Every sound is a CC0 recording. Most come from USC Cinema's film library on the Internet Archive.

```sh
dotnet run tests/examples-smoke.cs -- Slipface
dotnet run tests/slipface-smoke.cs
```

What it showed:

- `float.Lerp` in the function that places the boulders gave WebAssembly another last bit, and the drive ended with other bodies. `PortableMath.Lerp` fixed it. A sample needs a comparison of whole states with the browser, not only of pictures.
- `LooseGround.Added` and `Digest` unpack every rut. In the state of every tick they made a verified run take more than ten minutes. Once a second is enough.
- Drawing a rut in the distance unpacks it. `LiveBlocks` and `PackedBlocks` are about memory and do not belong into the state of a game, their sum does.
- Mud that flows slowly (`Flow` .05) never comes to rest behind a truck, and a tick cost 6 ms. With .2 it looks the same and costs 1.5 ms.
- A strip that is rebuilt from the whole trail reads the ground everywhere, and that unpacks every rut in every frame. The prints of the tires keep what they once read, and drawing went from 15 ms of processor time to about 4 ms.
- Ambient occlusion with a small radius draws stripes on flat ground that is seen almost edge-on. A radius of 1.2 m does not.

Next: play it on a real graphics card and measure the slowest ticks there.
