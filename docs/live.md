# Watch a game while agents change it

[Hot reload](hot-reload.md) · [MCP](agents.md) · [Projects](projects.md) · [Asset packs](assets.md#ship-assets-in-packs)

`mantis live` keeps a browser page open on the running game. An edit to code appears in the open page after about two seconds. The scene keeps running and continues at the same tick with the new code. A small panel names the build and the changed files. The page is for watching. It has the normal player controls, but no tools to inspect or edit the scene.

## On your computer

```sh
mantis live --project MyGame
mantis live --project MyGame --port 8000
```

Open `http://localhost:5170/`. Other devices cannot reach it. The command first exports the web player, then watches the project's files. With `MANTIS_ROOT` or a source checkout it also watches the engine's `src` and host templates. Press Ctrl+C to stop.

| Edit | What the page does |
| --- | --- |
| C# files of the game | Swaps in the new `Game.dll`. The GPU device, renderer and assets stay. |
| `Assets/`, or `Art/` with prepared assets | The same, after it loads the new asset packs |
| `Game.csproj`, other project files, the engine | Loads again at the same tick after a full build of 10 to 20 seconds |

The new game follows the replay to the current tick while the old one still runs, and draws a frame before it takes over. The first swap of a long replay can take longer for that reason. The page loads again when a change turns a game into a film, or changes its kind of controls.

If a change does not build, or the new game cannot start or draw, the last good one keeps running and the panel shows the error. The command also runs `check` after each swap. The project is locked only while a build runs, so agents can use `run`, `capture` and MCP between builds.

Standard output has one JSON line per event:

```json
{"event":"serving","url":"http://localhost:5170/"}
{"event":"built","revision":1,"changed":[],"elapsedMs":20950}
{"event":"swapped","revision":2,"changed":["Game.cs"],"elapsedMs":1110}
{"event":"failed","error":"Host failed (1).  Game.cs(32,39): error CS0103: ...","elapsedMs":2310}
```

## From a cloud container

A browser cannot connect to an agent's container. The agent writes the page to a folder and uploads it to a private static host once. Later code edits need only a small document that the open page swaps in.

```sh
mantis live --project MyGame --out artifacts/live --update artifacts/live-update.json --note "Taller lighthouse"
```

When only game code changed since the page's last full build, the command writes the update and leaves the page's files alone. The starter's update has 12 KB:

```json
{"directory":"/work/artifacts/live","revision":2,"update":"/work/artifacts/live-update.json","base":1,
 "changed":[],"removed":[],"elapsedMs":4310}
```

Other edits, and an update above 250 KB, give a full build. So does every call without `--update`. Its `update` is null:

```json
{"directory":"/work/artifacts/live","entry":"index.html","revision":3,"update":null,
 "changed":["framework/Game.7dutu26iak.wasm","framework/dotnet.js","index.html"],
 "removed":["framework/Game.6adopk964x.wasm"],"changedBytes":67669,"files":61,"elapsedMs":14020}
```

1. Upload every file for revision 1. Ask the project's owner before you share game content outside their own account.
2. After each later call, send the `update` file when there is one. Otherwise upload the `changed` files and delete the `removed` ones in one step. Run the command again with the same folder, which it replaces.
3. Give the person the same address each time.

The page receives updates through the database of a Claude artifact. Declare the `db` capability for the artifact with write access for editors only, because the page runs the code it receives. Write the update file as the whole document `live/current`. The page swaps it in, and a page opened later starts with it. An update names the full build it belongs to in `base`, so it never reaches another one. On a host without such a store, leave out `--update`.

Through MCP, call `live` with `{"note":"Taller lighthouse","update":true}`. It writes to `artifacts/agent/live` and `artifacts/agent/live-update.json` and returns the same fields.

Files above 24 MiB are cut into parts that the page joins while loading, because hosts limit the size of one file. No file or folder name starts with an underscore. The host must serve `.wasm`, `.mpak` and `.bin` files to the page. The page does not check for new builds itself in this mode. On a Claude artifact a new version replaces the open page, and `live.js` hands over the tick. On another host, reload the page.

## What carries over

| State | After a swap or reload |
| --- | --- |
| Tick, paused or playing, 2D or 3D view, orbit yaw | Kept. A replay that became shorter continues from its last tick. |
| Your own input after **Take control** | Lost. The page returns to the replay at that tick. |
| A film's camera that you turned or zoomed | Kept by a swap. A reload returns to the film's camera. |

The page follows the project's built-in replay and starts it again at the end.

## Limits

- Builds interpret the game instead of compiling it ahead of time, so they finish in seconds but run slower than `export web`. Use a normal export or the desktop player to judge frame rate.
- Each swap keeps the earlier version of the game's code in memory until the page loads again.
- On a hosted page, new assets need a full build. Use [`play --watch`](hot-reload.md) for quick asset edits on a desktop.
- A project whose Game.csproj always embeds `Assets/` works, but every change sends all its assets again. Add the [asset pack condition](assets.md#ship-assets-in-packs) to avoid that.
- Assets prepared only for desktop must be [prepared for web](preparation.md#select-assets-for-an-export) or universal use first.

## Verify

```sh
dotnet run tests/live-smoke.cs
```

The [test](../tests/live-smoke.cs) opens the page before the first build, edits code and assets and checks that the page swaps them in at the paused tick without loading again. It changes the project file to force a reload, then breaks the code and the game's start, and checks the reported errors while the last good game keeps drawing. A second project is written with `--out`, with a pack that needs two parts, loaded from a static server and given an update through a stand-in store.
