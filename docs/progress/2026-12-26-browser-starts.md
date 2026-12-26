**Games start sooner in a browser**

Part of [startup time](https://github.com/TorstenDittmann/mantis/issues/132). Follows [loading in the browser](2026-12-24-web-loading.md).

**The website.** Its server compresses each file again for each visitor and had 5% of a processor core. The program of Oathbreaker (27.8 MB, 9.8 MB compressed) took 21 to 69 s to arrive, in every encoding, while a 5 MB asset that is not compressed took 1.5 s. [orch.pkl](../../website/orch.pkl) now gives the server half a core.

**Every export.**

- The page names the runtime's module, and asks for it at once. Before, it learned of this largest file only after three scripts that name each other. The scripts are preloaded too. `mantis live` stays as it was.
- A game goes on preparing its opening while its tab is hidden. Browsers hold timers there back to one a second, and each step waited for one. Oathbreaker sat at "Building the castle" for two minutes in a hidden window on a fast Mac, with 28 s of work in all.
- `tools/stage-web.cs` takes `textures.js` along, which it forgot. Pressed textures stayed previews on staged sites.

Starfall, a small 2D game with 96 KB of assets, ahead of time, 50 Mbit/s, headless Chromium with software WebGPU on four cores, two runs of three visits each:

| Until the game can be played | Before | Now |
| --- | ---: | ---: |
| First visit, 60 ms latency | 2.5 s | 2.3 s |
| Later visit, 60 ms latency | 1.06 s | 0.88 s |
| First visit, 300 ms latency | 4.4 s | 3.7 s |
| Later visit, 300 ms latency | 2.6 s | 1.6 s |

**What remains.** 9.1 MB of the first visit are code, half of the compiled module generic methods of .NET for one type each. Interpreting the libraries for XML and HTTP saves 3.5% and slows down maps, and `wasm-opt -Os` saves 3%, so neither is in. Brotli makes the module 35% smaller than gzip (4.1 instead of 6.4 MB), which only the host can send. Large games also work for long on the page's thread before they start.

Not measured: the website after a deploy, a hidden tab's time, Firefox and Safari.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~WebExportTests
dotnet run tests/web-smoke.cs
```
