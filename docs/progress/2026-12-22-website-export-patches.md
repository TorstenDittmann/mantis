**The website export matches the new web player again**

The browser freeze fix changed two lines of the web player that the website scripts patch, so `website/export.cs` stopped with an error for the streaming BridgeWakes player, and would have for the other films. Both scripts now match the player. See [the freeze fix](2026-12-22-browser-load-freeze.md).

Verification: `dotnet run website/bridge-package.cs` on a fresh BridgeWakes export builds the streaming player, and the built site plays from its poster in Chromium with SwiftShader. `dotnet run website/export.cs -- --reuse` patches the current player for the other films, and the result parses. Full exports of those four films were not run.
