# Watch a game while agents change it

[Hot reload](hot-reload.md) · [MCP](agents.md) · [Projects](projects.md) · [Asset packs](assets.md#ship-assets-in-packs)

`mantis live` keeps a browser page open on the running game. After each change it builds the game again and the page reloads at the tick it had. A small panel names the build and the changed files. The page is for watching. It has the normal player controls, but no tools to inspect or edit the scene.

## On your computer

```sh
mantis live --project MyGame
mantis live --project MyGame --port 8000
```

Open `http://localhost:5170/`. Other devices cannot reach it. The command checks the project's files four times a second, waits until they stop changing, then prepares assets, runs `check` and exports the web player. With `MANTIS_ROOT` or a source checkout it also watches the engine's `src` and host templates. Press Ctrl+C to stop.

If a change does not build or fails its check, the last good build keeps running and the panel shows the error. The project is locked only while a build runs, so agents can use `run`, `capture` and MCP between builds.

Standard output has one JSON line per event:

```json
{"event":"serving","url":"http://localhost:5170/"}
{"event":"built","revision":2,"changed":["Game.cs"],"elapsedMs":11240}
{"event":"failed","error":"Host failed (1).  Game.cs(32,39): error CS0103: ...","elapsedMs":2310}
```

## From a cloud container

A browser cannot connect to an agent's container. The agent writes the page to a folder and uploads it to a private static host after each change.

```sh
mantis live --project MyGame --out artifacts/live --note "Taller lighthouse"
```

```json
{"directory":"/work/artifacts/live","entry":"index.html","revision":2,
 "changed":["framework/Game.7dutu26iak.wasm","framework/dotnet.js","index.html"],
 "removed":["framework/Game.6adopk964x.wasm"],"changedBytes":67669,"files":40,"elapsedMs":12170}
```

1. Upload every file for revision 1. Ask the project's owner before you share game content outside their own account.
2. After each later build, upload the `changed` files and delete the `removed` ones in one step. Run the command again with the same folder, which it replaces.
3. Give the person the same address each time.

Through MCP, call `live` with `{"note":"Taller lighthouse"}`. It writes to `artifacts/agent/live` and returns the same fields.

Files above 24 MiB are cut into parts that the page joins while loading, because hosts limit the size of one file. No file or folder name starts with an underscore. The host must serve `.wasm`, `.mpak` and `.bin` files to the page. The page does not check for new builds itself in this mode. On a Claude artifact a new version replaces the open page, and `live.js` hands over the tick. On another host, reload the page.

## What carries over

| State | After a reload |
| --- | --- |
| Tick, paused or playing, 2D or 3D view, orbit yaw | Kept. A replay that became shorter continues from its last tick. |
| Your own input after **Take control** | Lost. The page returns to the replay at that tick. |
| A film's camera that you turned or zoomed | Returns to the film's camera |

The page follows the project's built-in replay and starts it again at the end.

## Limits

- Builds interpret the game instead of compiling it ahead of time, so they finish in seconds but run slower than `export web`. Use a normal export or the desktop player to judge frame rate.
- Expect 10 to 15 seconds from an edit to the new picture. Use [`play --watch`](hot-reload.md) for quick texture, model, material and shader edits on a desktop.
- A project whose Game.csproj always embeds `Assets/` works, but every change sends all its assets again. Add the [asset pack condition](assets.md#ship-assets-in-packs) to avoid that.
- Assets prepared only for desktop must be [prepared for web](preparation.md#select-assets-for-an-export) or universal use first.

## Verify

```sh
dotnet run tests/live-smoke.cs
```

The [test](../tests/live-smoke.cs) opens the page before the first build, edits `Game.cs` and checks that the page reloads by itself at the paused tick. It then breaks the code, checks the reported error while the last build keeps drawing, and repairs it. A second project is written with `--out`, with a pack that needs two parts, and loaded from a static server.
