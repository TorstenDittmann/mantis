**Input after menus, deferred commands and particle uploads**

Follow-up to [the 19 engine changes](https://github.com/TorstenDittmann/mantis/pull/1401). The [measurements](../engine-systems.md#follow-up-measurements) compare this pass with [84be76c10](https://github.com/TorstenDittmann/mantis/commit/84be76c10).

* [PLAY-12](https://github.com/TorstenDittmann/mantis/issues/133) keeps a fresh tap or hold when the user releases a consumed action and presses again between samples. Track which payloads belong to the old hold, even with two bindings, a wheel and stacked menus.
* [AI-03](https://github.com/TorstenDittmann/mantis/issues/539) can defer agent mutations with `TickCommands<T>`. Swap buffers for ordered batches. For shuffled batches, sort indices with emission order as the final key. Tests compare alternating batches with a stable reference sort and enqueue during consumption.
* [VFX-01](https://github.com/TorstenDittmann/mantis/issues/289) uses pools as small as 75 slots at quarter detail. Tracking 64 edits on pools of 64–255 slots reduced total desktop uploads across the nine samples from 1,884,760 to 1,512,440 bytes. Full detail stayed at 3,659,640 bytes. Five disjoint edits on a small pool still use one full upload.

```sh
dotnet build -c Release
MANTIS_TEST_PILLOW=1 dotnet test -c Release --no-build
dotnet run -c Release tests/picket-smoke.cs
dotnet run -c Release tests/command-native-smoke.cs
dotnet run -c Release tests/game-loop-smoke.cs
dotnet run -c Release tests/geometry-smoke.cs
dotnet run -c Release tests/particles-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

The Release build and all 2,823 tests passed with none skipped. Picket passed headless and desktop commands, remapping, Linux export and shader reloads. The native controller and game loop checks passed, including replay after a binding change.

Linux software Vulkan and Chromium WebGPU passed all 18 geometry pixel checks on each backend. Two changed slots in a 75-slot buffer transferred 160 bytes after the initial 6,000. Rendered particle images matched the CPU reference within two channel levels and the browser matched desktop counts at every sample. Measure GPU time on target hardware before increasing the four-copy limit on small buffers.
