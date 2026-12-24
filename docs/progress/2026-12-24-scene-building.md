**Shorter pauses while a scene is built and when rain comes, 2026-12-24**

Follows [loading in the browser](2026-12-24-web-loading.md). Part of [startup time](https://github.com/TorstenDittmann/mantis/issues/132).

A web game builds its scene on the page's only thread. A profile of the ahead-of-time builds of Spanbreaker and the Wilderness showed four costs that had nothing to do with the scene:

- **Photos.** `ReadJpeg` used 256-bit vectors, which a browser emulates. It now uses pairs of 128-bit ones. The 53 JPEG files of the samples decode to the same pixels. In the browser the Wilderness spends 785 ms on them instead of 1,282 ms. On a desktop processor with 256-bit vectors, decoding takes about a third longer, 73 instead of 56 ms per file here.
- **Triangle order.** Meshes over a certain size are sorted so that triangles share vertices. Buildings are separate quads and have nothing to share. One pass now finds that out and skips the sort.
- **Lookups with tuples as keys.** An ahead-of-time build has no compiled equality for a tuple such as `(int, int)`, so each lookup ran in the interpreter. Terrain paths, rivers and the models of The Bridge Wakes now use one number as the key. `MONO_LOG_MASK=aot` with `MONO_LOG_LEVEL=debug` in the page's environment prints every method without compiled code.
- **Rain.** `SkyTables` built new tables in the frame where the haze reached a new level, at 80 ms each on this machine. It now works ahead for the haze as it did for the sun's height. A front of 20 seconds waits for none.
- **Days that jump.** In Ridgeway the clock stands still for about seven frames and then jumps a day. The tables were prepared only while the clock moved, and the moon lands up to ten degrees further each day, so the year built tables within a frame 232 times. The preparation now goes on while the clock stands still, and the moon's glow fades out while the sun climbs from 4 to 10 degrees, where it adds less than about 1%. Its disc stays. The year now waits for no table after the first frame. The longest time to prepare a frame fell from 62 to 27 ms in autumn and from 96 to 57 ms in winter, on this machine with a software renderer.
- **First frame.** A page compiled the shader that copies the picture to its canvas when it showed the first frame, with the blocking call on the thread that draws every tab. It now does that while the game loads.
- **Shaders built twice.** Spanbreaker prepares its title before its race. The title has no screen-space reflections, so each surface got a program without them and then another one with them: 48 large lit programs, most of them in pairs. A richer program already stood in for a plainer one, but only if it came first. `Prepare` now also drops the planned programs that a later one covers. The page builds 27 large programs in place of about 50.
- **More shaders at once.** A page compiled at most four shaders at a time. On a processor with 16 threads it now compiles eight.

| Longest block of the page, Chromium with software WebGPU | Before | Now |
| --- | ---: | ---: |
| Spanbreaker | 2.2 to 2.5 s | 1.7 to 1.8 s |
| The Wilderness | 5.1 to 5.2 s | 4.4 to 4.6 s |

Spanbreaker in Edge 159 on the Windows laptop, integrated Intel graphics, 16 threads, about 50 Mbit/s, two first visits and four later ones of each:

| Time to start | First visit | Later visits |
| --- | ---: | ---: |
| [Loading in the browser](2026-12-24-web-loading.md) alone | 43.2 and 43.4 s | 20.9 s on average |
| Each shader once | 29.4 and 28.7 s | 10.7 s |
| Also eight at a time | 25.8 and 25.4 s | 10.6 s |

**Verification**

```sh
dotnet run tests/lighting-transitions.cs
dotnet run tests/shader-stalls.cs
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/bridge-wakes.cs
dotnet run tests/daynight-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

The [stalls on the Windows laptop](../hardware/windows-webgpu-2026-12-24.md) of 1,465 ms in Ridgeway and 511 ms in Undercroft fall where these games build new shaders, at ticks 1370 and 420. [Loading in the browser](2026-12-24-web-loading.md) prepares them behind the loading bar. `mantis benchmark` skips that preparation, so it still shows them.

**Remaining, in order of effect for the Wilderness.** Terrain noise takes 1.1 s, PNG images inside glTF files 1.0 s and JPEG 0.8 s. Preparing the images like other textures, with `mantis prepare`, would remove the last two. A scene could also be built in pieces, so that the loading bar keeps moving. Spanbreaker also holds one frame for 0.36 to 0.41 s shortly after it starts, in the browser's graphics process, for an unknown reason.
