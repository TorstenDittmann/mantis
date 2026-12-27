# Upgrade a game

Update Mantis, build the game again and compare a recording from before with one from after. Look at the [changes](changes.md) of the new release first. They name anything else that a game needs.

## Update and compare

Stop local MCP servers and players using the project. Save your edits in version control. These commands assume the [installed `mantis` command](install.md#install) and the generated game in `./Tidepool`. Use new file names for each recording. On Windows, update with the PowerShell command from the same page. With mise, change the version in `mise.toml` and run `mise install`.

```sh
unset MANTIS_ROOT
mantis run --project Tidepool --seed 17 --verify --expect-complete --save before.json
curl -fsSL https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.sh | sh
# If Tidepool has Art/prepare.json, run mantis prepare --project Tidepool with the original target here.
mantis check --project Tidepool
mantis run --project Tidepool --seed 17 --verify --expect-complete --save after.json
mantis compare before.json after.json
```

The script installs the newest release. To go back, set `MANTIS_VERSION` to the version you had and run it again. A tool that you installed from the ZIP into a `./tools` folder stays as it is and can be deleted. Keep a copy of the game and its saves from before the update for that, because an older version can reject newer saves.

The CLI uses the installed SDK unless `MANTIS_ROOT` selects a source checkout. Leave `--no-build` off on the first run after an update. A fresh host must compile against the selected SDK. Restart any MCP server with the updated executable.

For the generated game, expect both runs to finish at tick 210. The comparison checks every tick's input, state, completion and ordered events. It ignores build and run IDs. An exit code of 0 means all recorded behavior matched. Exit 1 identifies the first divergence. Inspect the same object and tick in both files before deciding whether a change is intended.

## What stays compatible

- **C# and projects.** Engine APIs and generated host files may change between 0.x releases. Keep source, original artwork, recipes and global.json, and rebuild after an update. Existing games keep their own code and templates.
- **MCP.** Initialize the session and discover tool schemas at startup. Supported protocol dates are 2024-11-05, 2025-03-26, 2025-06-18 and 2025-11-25. Read isError before using results. Older clients receive JSON text. More recent clients also get structuredContent for successful calls.
- **Assets.** Run `mantis prepare` again when a recipe or target changes, and when the first two numbers of the version do. Keep hand-authored files and their licenses. Prepared-only games should keep a copy of the matching SDK.
- **Recordings.** Mantis reads mantis.game/1, mantis.game/2, mantis.game/3 and mantis.segments/1 at 60 ticks per second. See [older recordings](compatibility.md). Replay verification within one build cannot guarantee identical pixels or physics across releases.
- **Saves.** Keep an independent backup before opening existing saves. The mantis.save/1 envelope and game-specific schema versions are separate. A game must provide its own migrations.

## Check the installation

```sh
dotnet tool list --global
dotnet msbuild Tidepool/Game.csproj -getProperty:MantisRoot
```

The tool list shows the package version. The second command shows the project reference used by the IDE. After a successful packaged build, an unmodified generated `Mantis.local.props` points to `Tidepool/obj/mantis/sdk-<digest>`. Custom or missing hints are left alone. The CLI can still build with its packaged source. If you maintain your own props, check that it targets the intended SDK.

The digest covers runtime and template file names and contents. Packages with identical SDK files can reuse the same generated copy. Installed hosts use sibling directories such as `obj/mantis/headless-sdk-<digest>`. A source checkout still uses `obj/mantis/headless`. This separation prevents a request for `--no-build` from running a host built against a different installed SDK.

## Recover an interrupted first build

If the update stopped after the new tool was installed, run `mantis check --project Tidepool` again. The previous recordings remain usable through `inspect`, `step` and `compare`, even while compilation is broken. The next build checks the packaged files in the project's generated SDK. Missing or changed files cause a fresh copy to be staged. A damaged directory is retained under `obj/mantis/.damaged-<id>` for inspection. The generated IDE hint changes only after compilation succeeds.

Earlier SDK directories, abandoned staging directories and build outputs are disposable. Clean the project's `obj` and `bin` folders only while builds and players are stopped. Rebuild with the installed tool before using the project directly from an IDE. Keep source, assets and recordings outside those generated folders.

## Test the recovery

The [integration test](../tests/sdk-upgrade.cs) installs an older package, interrupts the first build after an update, damages a generated SDK file and compares every tick after the recovery. Its header says how to run it. The older packages target .NET 10, so it needs that SDK as well and does not run in CI.
