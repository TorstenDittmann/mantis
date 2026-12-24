# Page for players

**Guide:** [A page for players](../player-page.md).

**Read first:** [`GameProject.Export.cs`](../../src/Mantis.Cli/Projects/GameProject.Export.cs), [`page.js`](../../src/Mantis.Web/wwwroot/page.js) and [`player.html`](../../src/Mantis.Web/wwwroot/player.html). Look elements up with `$` from `page.js` in `main.js` and `commands.js`, because a player's page may lack any of them.

**Checks:** Run `WebExportTests`, then `dotnet run tests/player-page-smoke.cs`.
