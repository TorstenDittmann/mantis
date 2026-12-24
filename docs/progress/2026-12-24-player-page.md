**A web export that shows only the game**

`mantis export web --player` publishes the game without the replay bar, the debug controls and the changing address. Guide: [A page for players](../player-page.md).

- A `Web/` folder in the project becomes the page. The Expedition uses one, and its `Web/release.cs`, which edited the engine's scripts as text, is gone.
- The MCP tool `export_web` takes `player`.
- The runtime is no longer packed again, because the hosts in use compress WebAssembly themselves.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~WebExportTests
dotnet run tests/player-page-smoke.cs
```

The browser test plays the starter game to its end on the engine's page and on one of its own.

Spanbreaker and Oathbreaker use it too. Their `Web/release.cs` still makes the textures and models smaller, and no longer edits the engine's scripts.
