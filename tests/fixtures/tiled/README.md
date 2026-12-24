# Tiled fixtures

Original maps and pictures for the [import tests](../../Mantis.Tests/FlatImportTests.cs), [canvas-smoke.cs](../../canvas-smoke.cs) and [flat-web-smoke.cs](../../flat-web-smoke.cs), released with the repository under its MIT license. Tiled 1.8.2 saved every map and tile set with `--export-map` and `--export-tileset`, except the template `crate.tx`, which is written by hand.

- `cave` is a map of 16 × 10 tiles. The `.tmx` file names its tile sets, and the `.tmj` file holds them inside.
- `endless` is the same map without borders, in chunks packed with zlib.
- `cave.png` and `endless.png` are Tiled's own pictures of them, drawn with `tmxrasterizer --no-smoothing --hide-layer things`.
