# Upgrade a packaged Mantis project

This procedure covers a game created by the [packaged .NET tool](projects.md#install-a-packaged-build). The regression starts with `Mantis.Cli.Local` versions `0.4.0-dev.1` and `0.4.0-dev.20` and upgrades to the developer beta. It uses Linux, .NET 10 and a headless game. Native player upgrades, browser caches and interrupted NuGet downloads are outside this check.

## Update and compare

Stop local MCP servers and players using the project. Save your edits in version control. These commands assume the [installed `mantis` command](beta-start.md#install) and the generated game in `./Tidepool`. Use new file names for each recording. On Windows, update with the PowerShell command from the same page. With mise, change the version in `mise.toml` and run `mise install`.

```sh
unset MANTIS_ROOT
mantis run --project Tidepool --seed 17 --verify --expect-complete --save before.json
curl -fsSL https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.sh | sh
# If Tidepool has Art/prepare.json, run mantis prepare --project Tidepool with the original target here.
mantis check --project Tidepool
mantis run --project Tidepool --seed 17 --verify --expect-complete --save after.json
mantis compare before.json after.json
```

The script installs the newest release. To go back, set `MANTIS_VERSION` to the version you had and run it again. A tool that you installed from the ZIP into a `./tools` folder stays as it is and can be deleted. See [changes since beta.13](beta-compatibility.md#from-beta13) and [rollback instructions](beta-compatibility.md#roll-back-without-overwriting-the-candidate).

The CLI uses the installed SDK unless `MANTIS_ROOT` selects a source checkout. Leave `--no-build` off on the first run after an update. A fresh host must compile against the selected SDK. Restart any MCP server with the updated executable.

For the generated game, expect both runs to finish at tick 210. The comparison checks every tick's input, state, completion and ordered events. It ignores build and run IDs. An exit code of 0 means all recorded behavior matched. Exit 1 identifies the first divergence. Inspect the same object and tick in both files before deciding whether a change is intended.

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

## Reproduce REL-05

The previous releases below target .NET 10 and Mantis now targets .NET 11, so this regression is out of CI until a .NET 11 release can serve as the baseline. Running it needs a .NET 10 SDK beside the pinned one, for example from `mise install dotnet@10`.

From the Mantis checkout on Linux, use the .NET 10 SDK. A shallow checkout needs the [previous source revision](https://github.com/TorstenDittmann/mantis/commit/dc6743cb51a855c8c7fc37b94e253d6f18d100b2).

```sh
git fetch --no-tags --depth=1 origin dc6743cb51a855c8c7fc37b94e253d6f18d100b2
dotnet pack src/Mantis.Cli -c Release -o artifacts/packages
dotnet run tests/sdk-upgrade.cs -- artifacts/packages
git fetch --no-tags --depth=1 origin 75004bda1d40828778046c709f7cbfa98d4a8638
dotnet run tests/sdk-upgrade.cs -- artifacts/packages --previous 0.4.0-dev.20
```

The [integration test](../tests/sdk-upgrade.cs) packs the old revision using `git archive` and removes the source snapshot before installing the tool. It creates and edits an independent game, verifies an old recording, updates the installed tool and interrupts the first build at an MSBuild target. It rejects reuse of the old host, damages a generated SDK file, retries, checks the project reference with a direct .NET build and compares all 211 frames. The original recording and game files must remain byte-identical.
