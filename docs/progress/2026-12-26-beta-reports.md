**[Five reports from the beta](https://github.com/TorstenDittmann/mantis/issues/1108).** [#1108](https://github.com/TorstenDittmann/mantis/issues/1108), [#1109](https://github.com/TorstenDittmann/mantis/issues/1109), [#1110](https://github.com/TorstenDittmann/mantis/issues/1110), [#1111](https://github.com/TorstenDittmann/mantis/issues/1111) and [#1112](https://github.com/TorstenDittmann/mantis/issues/1112).

- An embedded PNG may end in up to three zero bytes, as three.js writes them. `prepare` accepts it too.
- `"materials": true` on a [rig](../animation.md#keep-the-textures-of-a-rig) keeps its glTF materials without textures. The default stays, because it changes how earlier games look. The error of an HDR scene names the asset and the setting.
- A web export with `--player` shows the game's `TouchButtons`, the stick and the pause button of the phone apps. A page of its own opts in with [two elements](../player-page.md#your-own-page).
- A failed load names every broken asset in every group, a line for each.
- Redirected output of the CLI and its hosts is UTF-8 without a byte order mark on every system.

Verified on Linux: the Release suite, `dotnet run tests/touch-buttons-smoke.cs` and `dotnet run tests/player-page-smoke.cs`. `HostConsoleTests` gives the CLI an ISO-8859-1 environment, which reproduces the wrong byte of the report. The fix has not run on Windows, and the touch controls ran in Chromium's emulated phone, not on a real one.
