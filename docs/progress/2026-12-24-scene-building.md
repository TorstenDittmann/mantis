**Shorter pauses while a scene is built and when rain comes, 2026-12-24**

Follows [loading in the browser](2026-12-24-web-loading.md). Part of [startup time](https://github.com/TorstenDittmann/mantis/issues/132).

A web game builds its scene on the page's only thread. A profile of the ahead-of-time builds of Spanbreaker and the Wilderness showed four costs that had nothing to do with the scene:

- **Photos.** `ReadJpeg` used 256-bit vectors, which a browser emulates. It now uses pairs of 128-bit ones. The 53 JPEG files of the samples decode to the same pixels. In the browser the Wilderness spends 785 ms on them instead of 1,282 ms. On a desktop processor with 256-bit vectors, decoding takes about a third longer, 73 instead of 56 ms per file here.
- **Triangle order.** Meshes over a certain size are sorted so that triangles share vertices. Buildings are separate quads and have nothing to share. One pass now finds that out and skips the sort.
- **Lookups with tuples as keys.** An ahead-of-time build has no compiled equality for a tuple such as `(int, int)`, so each lookup ran in the interpreter. Terrain paths, rivers and the models of The Bridge Wakes now use one number as the key. `MONO_LOG_MASK=aot` with `MONO_LOG_LEVEL=debug` in the page's environment prints every method without compiled code.
- **Rain.** `SkyTables` built new tables in the frame where the haze reached a new level, at 80 ms each on this machine. It now works ahead for the haze as it did for the sun's height. A front of 20 seconds waits for none.

| Longest block of the page, Chromium with software WebGPU | Before | Now |
| --- | ---: | ---: |
| Spanbreaker | 2.2 to 2.5 s | 1.7 to 1.8 s |
| The Wilderness | 5.1 to 5.2 s | 4.4 to 4.6 s |

**Verification**

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/bridge-wakes.cs
dotnet run tools/roadmap.cs -- --check
```

**Remaining, in order of effect for the Wilderness.** Terrain noise takes 1.1 s, PNG images inside glTF files 1.0 s and JPEG 0.8 s. Preparing the images like other textures, with `mantis prepare`, would remove the last two. A scene could also be built in pieces, so that the loading bar keeps moving. Nothing was timed on a real machine yet.
