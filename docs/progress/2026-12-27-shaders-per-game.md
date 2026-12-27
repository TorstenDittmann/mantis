**Compiled shaders per game in the browser**

Part of [startup time](https://github.com/TorstenDittmann/mantis/issues/132). Follows [games start sooner in a browser](2026-12-26-browser-starts.md).

The browser's [pipeline cache](../pipeline-cache.md) had one record per site. Each page compiled what every game of the site had recorded before it started. On a Mac with an Apple processor, Spanbreaker compiled 187 pipelines on mantis.torsten.work, of which 131 belonged to other games. With all files cached it started in 5.5 s, and in 2.4 s with its own record.

- Each game keeps a record of its own, by the folder of its page and the new `mantis-game` tag. The database format is 3, so the first visit after the update starts with an empty cache.
- A page that compiles in the background no longer waits for the recorded pipelines before the game sets itself up. Requests join a compile that already runs.
- Recorded pipelines nobody asked for wait until the first complete picture is out.
- The loading page asked for new pipelines for 8 ms and then paused for 50 ms. It now pauses only when there is nothing left to ask for.

Time until the game is ready, both games on one site, files cached, SwiftShader on four cores, one run each:

| Visit | Before | After |
| --- | ---: | ---: |
| Gloop, first | 5.2 s | 5.1 s |
| Starfall, first, after Gloop | 11.4 s | 1.4 s |
| Starfall, second | 10.7 s | 0.8 s |
| Gloop, second | 11.1 s | 4.3 s |

SwiftShader compiles slowly, so the difference on a graphics card is smaller. The new version has not run on one yet. Firefox and Safari are untested.

`dotnet run tests/pipeline-cache-smoke.cs` checks the separate records, the joined compiles and the first picture.
