**Shelter in surface functions, pinned terrain tiles and wider river meshes**

From the findings of the No Man's Village port to Mantis, after [less work per draw](2026-12-23-less-work-per-draw.md).

- The first frame of an area from `GpuHost.Stream` asks only for the area's own meshes and images. It used to collect everything on the GPU first, so its cost grew with the size of the world.
- `TerrainGeometry.Pin` keeps a tile at its full grid at any distance. An edge still follows a coarser neighbour, so pin both tiles where the edge matters. See [terrain](../terrain.md).
- `rainShelter` and `snowShelter` tell a surface function how open a point is to the rain or the snow. See [weather](../weather.md).
- `River.Margin` sets how far the river mesh goes on into the bank. The water that `River` answers for does not change. See [water](../water.md).

`lit.frag` changed, so the samples with surface functions were prepared again. Only names and metadata differ, their programs are the same. Other projects with surface functions need one `mantis prepare`.

With 20,000 meshes on the GPU, the first frame of an area of 256 more took 31 ms instead of 35 ms (median of 40 areas, two runs each). That is a Release build with Mesa's software driver on a shared cloud machine.

`rain-map-smoke` compares both functions with `Weather.Cover` pixel by pixel, on the desktop and in Chromium.

Not tested: a real GPU, Windows and macOS.
