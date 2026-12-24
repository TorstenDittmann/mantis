**Loading in the browser, 2026-12-24**

Part of [startup time](https://github.com/TorstenDittmann/mantis/issues/132) and [SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262).

An audit of what a visitor waits for and what still loads once play has begun. All times come from Chromium with software WebGPU on four cores and a simulated 50 Mbit/s line. They show what takes part and in which order, not what a player's machine needs.

**Changed**

- **The machine code of a game stays between visits.** Spanbreaker and Oathbreaker unpacked the compiled game in the page, and a browser only keeps the code of a module it received straight from the network. Every visit compiled all of it again and began to play with the slow first version. The page now hands the network's response to the runtime and counts a copy. Hosts without compression still get the packed file.
- **The graphics device opens during the download.** Shaders of earlier visits compile meanwhile. Both used to start after the runtime, the assets and the game.
- **The loading bar counts the whole download.** The SDK gives no size for a relinked runtime, the largest file of an ahead-of-time export. `mantis export web` adds it.
- **Every game prepares its opening.** One drawn frame does not cover the frames after it, which have a history. `GameSession.Opening` puts the current picture before `Looks`, on the desktop too.
- **A new shader writes only itself.** The browser's pipeline cache wrote all shader text again for each new pipeline: 33 to 37 ms on the page's thread, also in play. The first visit after an update starts with an empty cache.
- **Five samples prepare what they show later.** The page holds the picture and the simulation while a shader builds. [late-shaders.cs](../../tests/late-shaders.cs) plays each recorded run and lists the ticks that need a new pipeline:

| Sample | Built during play before | Now |
| --- | ---: | ---: |
| The Bridge Wakes | 53 | 0 |
| Ridgeway | 32 | 0 |
| The Crossing | 10 | 0 |
| Portcullis | 7 | 0 |
| Undercroft | 6 | 0 |

**Not changed yet, in order of effect**

1. The game builds its scene in one piece on the page's only thread: 2.2 s for Spanbreaker, 5 s for the Wilderness, a third of it decoding JPEG and PNG images from inside glTF files in C#. Preparing those images like other textures and building in slices would remove most of it.
2. Tumbledown builds seven shaders when a later level opens. First Light, Tidewater, Tinderbox and six other samples build one to three.
3. The compute pipelines for culling, lights and skinning compile with the blocking call and are not cached.
4. Detail textures and plant tiles load on the page's thread, one per frame. A new large mesh is also ordered for the vertex cache in the frame that shows it, about 0.3 ms per 1,000 triangles.
5. The website's player for The Bridge Wakes unpacks its modules in the page too, so it probably compiles everything on each visit. This was not measured.

6. On a return visit the scene is built only after all recorded shaders have compiled. Both could run at once with the deferred warm-up of the [pipeline cache](../pipeline-cache.md#measure-startup), which needs a comparison on real graphics cards first.

**Measured**

Spanbreaker's release page, second visit in the same browser profile:

| | Before | Now |
| --- | ---: | ---: |
| Functions compiled when first called | 8,342 | 37 |
| Functions compiled again with optimizations | 443 | 159 |
| Machine code loaded from the browser's cache | no | yes |

On the first visit the device was ready 0.3 s after the page opened, 4 s before the download ended.

**Verification**

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/late-shaders.cs -c Release
dotnet run tests/pipeline-cache-smoke.cs
dotnet run tests/bridge-wakes.cs
dotnet run tests/portcullis-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

All pass on Linux with Lavapipe and headless Chromium.

Two window tests counted the drawing that the host now makes while it loads as play. They start with the first frame of play instead: `dotnet run tests/command-native-smoke.cs` and `dotnet run tests/playability-smoke.cs`.

`dotnet run benchmarks/web-loading.cs -- BROWSER VISITS SITE [SITE...]` times exported pages in Chrome or Edge on a real graphics card.

**Remaining.** Seconds before and after on a real graphics card, and a look at Firefox and Safari, which keep machine code by their own rules.
