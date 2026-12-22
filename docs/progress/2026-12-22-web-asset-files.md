**Web exports ship assets as separate files**

Roadmap: [#262](https://github.com/TorstenDittmann/mantis/issues/262) (texture mip streaming), which stays open. This streams each texture once after the start, without a memory budget or mesh detail.

**Cause.** The export embedded every asset in the game's one `.wasm` file, so five sample scenes were 43 to 64 MB and a browser needed all of it before the first frame. Most of that was textures, each in two GPU encodings of which a browser uses one.

**Change.** `mantis export web` now writes one compressed file per asset, named by its content. The scene starts with 256-texel previews and the page loads the sharper levels in the background, in the encoding the GPU samples. See [web exports](../assets.md#web-exports) for the rules and the sizes per scene. `--assets embedded` keeps the old layout and `--assets packs` writes packs. `mantis live` still uses packs. The website's BridgeWakes player keeps its own streaming.

Finishes, First Light's cliff data and The Courtyard's scenes were read from the assembly's resources, so an export with packs lost them. All now go through `Assets.Open`, which works for every kind of export.

Threshold, ahead-of-time build, a new visit at 50 Mbit/s with 30 ms latency in headless Chromium, one run each:

| | Embedded | Separate files |
| --- | ---: | ---: |
| Everything needed to start has arrived | 11.9 s | 2.5 s |
| First frame shown, with software shader compilation | 20.3 s | 13.3 s |
| Bytes for the complete picture, no host compression | 66.7 MB | 33.6 MB |

Verification: `dotnet run tests/packs-web-smoke.cs` covers groups on demand, a second visit without asset downloads, a damaged file and an exact match between Threshold's streamed and embedded pictures. First Light at tick 300 also matched exactly. A site from `tools/stage-web.cs` drew the same picture. The [unit tests](../../tests/Mantis.Tests/AssetFileTests.cs) restore every encoding byte for byte.

Not verified: Firefox, Safari, a phone that uses ASTC, a hardware GPU, and the published sample scenes, which still have the old layout. Next: prepare The Crossing's character textures, whose 13.6 MB still load before the start.
