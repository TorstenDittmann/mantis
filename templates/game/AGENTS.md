# Working on this Mantis game

Use the same Mantis version as the project owner. Run `mantis --version` and `mantis doctor --json` from this folder first. If Mantis is installed in a sibling tools directory use `../tools/mantis` or `../tools/mantis.exe`. Only run trusted project code.

## Prove a gameplay change on a CPU

1. Read `Game.cs` for simulation, inputs and replay. Read `Harbor.cs` for visuals. Keep logic at 60 ticks per second, independent of rendering and elapsed wall time. For values that a tick keeps, use `PortableMath.Lerp` and `PortableMath.Transform` instead of `float.Lerp`, `Vector3.Lerp` and `Vector3.Transform` with a matrix, and avoid `MathF.Sin`, `Cos` and `Atan2`, because their last bits differ between the desktop and the browser.
2. Use the configured MCP server or launch `mantis mcp --project .` through the client's stdio configuration. Use `doctor` and `check` with empty arguments. Keep the server running while editing files with your workspace tools.
3. Call `run` with `{"seed":17,"verify":true,"expectComplete":true}`. Save the returned run ID. Call `inspect` with the run ID, an object ID and a tick. The unmodified starter finishes at tick 210.
4. Edit the source. Rebuild with `run` using the same inputs. Omit `noBuild` after edits. A compiler error leaves the earlier run available. Fix the reported line and retry.
5. Call `compare` with `before` and `after` run IDs. Inspect the first changed object at that tick in both runs. For a starter exercise, changing RescueRange from 1 to 2 moves the first successful rescue to tick 15.
   When the cause is a collider, a route or a sight check, call `capture` with `"draw":"all"` to see them over the frame. This needs a graphics device.
6. Use `export_web` for a browser review. Serve the returned directory over HTTP and open `?tick=15&view=2d`. Ask before sharing game content externally.
7. If the owner wants to watch, they can run `mantis live` on this computer. From a container, call `live` with a `note` after each change, then update their private page with the returned `changed` and `removed` files. With `update` set to true a code edit needs only the returned `update` file.

## Without MCP

Use fresh recording and export paths. Exit code 1 from compare means the recordings differ.

```sh
mantis check
mantis run --seed 17 --verify --expect-complete --save before.json
mantis inspect before.json duck-1 --tick 15
# Edit the game here.
mantis run --seed 17 --verify --expect-complete --save after.json
mantis compare before.json after.json
mantis export web --out artifacts/web
```

Keep game source, assets and editable recipes in version control. Leave generated SDK files under obj, Mantis.local.props and build outputs alone. Back up saves before changing their schema. Review traces for private game data before attaching them to bug reports.
