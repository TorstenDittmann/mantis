**Photo scans load in parts, with their credits in the exported game**

Roadmap: [#272](https://github.com/TorstenDittmann/mantis/issues/272) (IMPORT-04, photogrammetry) and the rest of [#262](https://github.com/TorstenDittmann/mantis/issues/262) (SCALE-03, streaming within budgets).

**Change.** A `scans` section in the recipe turns a dense glTF file into parts with up to four simplified levels. `assets.Scan(id)` places it, each part picks its level by its error on the screen, and the finer levels and sharper textures load through `DetailStream`. Neighboring parts meet without cracks at every mix of levels. A scan needs a credit with title, author, license and source. The game can list it, and every export writes it to `ASSETS.txt`. glTF scenes can stream their texture levels too, with `"stream": true`. The [guide](../scans.md) has the rules and the measurements. [Kopje](../../samples/Kopje) builds a hill from one CC0 boulder.

**Fixed.** With little memory, an image that needed sharper levels could wait forever: its smaller copy in processor memory could not leave, and the sharper one did not fit beside it.

Verification: `dotnet run tests/scan-smoke.cs` compares the scan with its untouched source on native and browser WebGPU, far away and close up, with room for everything and with a budget that is too small. It also compares the exported sample with the desktop. `ScanTests` cover closed surfaces at mixed levels, measured errors, equal results from every run, damaged files, recipes, credits, packs and streamed scenes. `--measure` and `--measure-cliff` print the memory, uploads and times in the guide. The cliff has 1.5 million triangles.

**Limits.** Frame times come from a software renderer, not a graphics card. The detail of removed triangles is not baked into normal maps. The coarsest level of every part stays in memory. There is no hierarchy of clusters yet.

Next: [#264](https://github.com/TorstenDittmann/mantis/issues/264) can use the cliff as its dense test surface.
