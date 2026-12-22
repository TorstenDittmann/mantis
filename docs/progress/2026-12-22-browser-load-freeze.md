**Loading a scene no longer freezes the whole browser**

Roadmap: [#132](https://github.com/TorstenDittmann/mantis/issues/132) (cold and warm startup), which stays open for hardware runs.

**Cause.** The first frame of a scene created all of its pipelines with the blocking `createRenderPipeline`. Chrome compiles those on the main thread of its GPU process, which also draws every other tab and the browser's interface. The page's own thread then waited for that process while it uploaded.

**Change.** Pages compile with `createRenderPipelineAsync`, a few at a time, hold back a frame until its pipelines are ready and draw it again. See [compiling in the browser](../pipeline-cache.md#compiling-in-the-browser). Capturing pages and the desktop are unchanged.

BridgeWakes at tick 1, 480 by 270, first visit, Chromium with SwiftShader on 4 cores, one run each. Software compiles far slower than a GPU, so read these as proportions:

| | Before | After |
| --- | ---: | ---: |
| Longest task on the GPU process's main thread | 18.5 s | 75 ms |
| Time a second tab could not draw | 34.0 s | 0 s |
| Time in long tasks on the page itself | 37.4 s | 3.2 s |
| Page ready | 38.1 s | 30.2 s |

It asks for 81 pipelines from 6.1 MB of WGSL. Outpost asks for 12 and had the same cause.

Verification: `dotnet run tests/pipeline-cache-smoke.cs` draws 13 effects with background and with blocking compilation, checks that no background compile blocks and that the frames match within one level per channel.

Not measured: a hardware GPU. The remaining 2 s task on the BridgeWakes page blocks only its own tab. Desktop profiling attributes most of the first draw to the game building its stage.
