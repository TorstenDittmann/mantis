# Mantis Arcade

[Play all three games](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/index.html)

The arcade bundles Breakwater, Starfall and The Locked Gate as independent browser games. It uses the screenshots in `docs/` and the same web exports as the CLI.

From the repository root, use the .NET 11 SDK.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run tools/showcase/build.cs -- --out artifacts/showcase
python3 -m http.server 8000 --bind 127.0.0.1 --directory artifacts/showcase
```

Open [Mantis Arcade](http://127.0.0.1:8000/) in a browser with WebGPU. Use the arrow keys or the numbered game cards to choose a game. Browser Back returns to your selection.

Choose a new output directory for each build. Add `--without-gate` to include only Breakwater and Starfall. Use `--cli PATH` to point to another build of `mantis.dll`.

The generated directory is self-contained. Serve it over HTTP with the `.wasm` media type set to `application/wasm`. Relative links work under a subpath. For example, `index.html#starfall` selects Starfall and `starfall/index.html?replay=1` starts its replay.

## Check the gallery

Install the [browser test dependencies](../../docs/testing.md#visual-checks-without-hardware-acceleration), then run `dotnet run tests/arcade-smoke.cs -- artifacts/showcase`. This plays all three replays through their winning tick, returns to the selected game in the gallery and checks interactive 2D and 3D playback. The test expects a full build with all three games.
