**Render checks with room under the 20 minute limit, 2026-12-22**

Follows [PR 407](https://github.com/TorstenDittmann/mantis/pull/407) and [PR 410](https://github.com/TorstenDittmann/mantis/pull/410).

The `post` shard was cancelled at 20 minutes in runs 51023887039 and 51021989173, both times during the After the Rain check, with no check failed. The same shard took 13.6 minutes on a faster runner. In run 51033078839 it took 18.4 minutes, `geometry` 18.0, `web` 17.9 and `lighting` 16.3. The Courtyard and After the Rain checks were about half of `post`.

- Two new shards: `motion` takes the WebAssembly physics checks from `web` and the impact, effect and animation checks from `geometry`. `scenes` takes the Courtyard, After the Rain, Gaslight, forest, debug pass and audit checks. The sun shadow, baked light and shader stall checks moved from `lighting` to `weather`, the shortest shard. No check was removed.
- The Courtyard and After the Rain checks open two browser pages at a time. Each page draws its first frame, which the checks never read, on a canvas 16 pixels high (`Browser.SmallFirstFrame`).
- Both checks export with `--no-aot`. CI has no wasm-tools workload and already interpreted.

Verification: on a 4 core machine with llvmpipe and SwiftShader the Courtyard check fell from 475 to 256 s and After the Rain from 485 to 243 s. About 150 s of each is the ahead-of-time compile that CI never had. Four After the Rain pages alone fell from 192 to 122 s, with the same mean color in every picture. Both checks print the same differences as before.

Expected from the step times of run 51033078839: no shard above about 13 minutes on that runner.

Remaining: the pipeline cache check is 10 of the `lighting` shard's minutes, 8.5 of them in the browser.

Next action: rebalance when a shard grows past about 12 minutes.
