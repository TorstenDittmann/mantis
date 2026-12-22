**The Wilderness and Spanbreaker start sooner in a browser, 2026-12-22**

Part of [LAND-02](https://github.com/TorstenDittmann/mantis/issues/282) and [SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262). Follows [separate web asset files](2026-12-22-web-asset-files.md) and [impostors](2026-12-22-tree-impostors.md).

**Impostors.** An interpreted build of the Wilderness drew the pictures of its far trees before the first frame. `mantis bake` now draws them ahead of time, like baked light, and the game loads the result. See [bake ahead of time](../impostors.md#bake-ahead-of-time). It is `bake` and not `prepare` because the meshes and `Shade` are the game's own code, and `prepare` never runs a game. The Wilderness and Ridgeway use it. The stored textures are byte for byte those of a bake at the start.

**Spanbreaker.** Its project had no `MantisAssetPacks` condition, so the export embedded every texture in one `.wasm` file. It now ships separate files. A project may embed files from other folders below `Assets/`, as Spanbreaker does with the film's, and the export now finds those too. The release page also compresses the runtime itself.

One fresh visit each, in headless Chromium at 50 Mbit/s and 30 ms, with WebGPU in software on four cores:

| | Before | After |
| --- | ---: | ---: |
| Spanbreaker release page, sent before the race can start | 73.5 MB | 20 MB |
| Spanbreaker, until that has arrived | 13.3 s | 3.6 s |
| Spanbreaker, first frame | 53.6 s | 42.5 s |
| The Wilderness with `--no-aot`, sent before the start | 26.8 MB | 40.5 MB |
| The Wilderness, first frame | 101.5 s | 57.6 s |

Compiling shaders in software takes 36 s of Spanbreaker's and 21 s of the Wilderness' time, which a GPU does not need. The Wilderness downloads 13.7 MB more. On a slow connection with an ahead-of-time build, that can cost more than the bake saves.

```sh
dotnet test -c Release --filter 'FullyQualifiedName~ImpostorTests'
dotnet run tests/bake-agent-smoke.cs
dotnet run tests/wilderness-smoke.cs
dotnet run tests/spanbreaker-smoke.cs
```

Not verified: a hardware GPU, Firefox, Safari and a phone. The rest of the Wilderness' interpreted start is spread over decoding its photos, the first ground and plants, and placing the traveller. Next: ship the impostors' sharper levels after the start, as for prepared textures.
