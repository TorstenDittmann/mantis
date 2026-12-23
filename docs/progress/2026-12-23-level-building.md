**Plants from a map, rivers that change width and dry patches in the rain**

Five gaps that the No Man's Village port to Mantis worked around in its own code.

- **Rain on open ground.** `RainMap` draws the terrain's shadow grids, which can lie above the ground by `ShadowError`. With 0.3 units, 1% of open rolling ground stayed dry, and with 0.5 units 6%. The map now lowers each grid by its error, and none does. `RainMap.Land` returns where a drop lands. See [weather](../weather.md).
- **Plants from a map.** `PlacedPlants` takes the places of trees, crops or stones and works wherever a `TerrainScatter` does. Each plant can have a `Stretch`, a `Tint` and a free `Value` that vertex functions read as `i.transform[3].w`. `TerrainScatter.Adjust` sets the same for random plants. See [terrain](../terrain.md#place-plants-from-a-map).
- **Plants without a terrain.** `TerrainFoliage` takes a height function and a tile size. `Invalidate` places a rectangle again.
- **Widths along a path.** `TerrainPath` takes a width per point, and `River` follows it. See [water](../water.md#add-a-river).
- **Many heights at once.** `Terrain.Set` takes a list of samples and reports one edit. A crater of 305 samples took 0.1 ms instead of 2.2 ms.

`FoliageLayer.Scatter` and `Collect` moved to the base class `ScatterSource`. Source that uses `TerrainScatter` compiles as before. Paths of one width and existing scatters give the same bits as before. No engine shader changed, so nothing has to be prepared again.

`vertex-smoke` draws placed plants on a height function, bent by their `Value`, and compares them with plain instances pixel by pixel. `water-smoke` checks that water fills a bed that widens from 3 to 12 units. Both run on the desktop and in Chromium.

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/vertex-smoke.cs
dotnet run tests/water-smoke.cs
```

Not tested: a real GPU, Windows and macOS, and the port's own map with these tools.
