# Install Mantis

Build a C# game with a coding agent on a CPU. The game you create can run a verified, deterministic replay, switch between 2D and 3D and export to a browser with WebGPU. See [what changed](changes.md) in each release and [how to upgrade](upgrades.md) a game.

## Install

Install a stable [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) first. Then run one command, from any folder. On macOS and Linux:

```sh
curl -fsSL https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.sh | sh
```

On Windows, in PowerShell:

```powershell
irm https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.ps1 | iex
```

The script downloads the newest release from GitHub, compares it with its SHA-256, and installs the `mantis` command for your account in `~/.dotnet/tools`. If that folder is not on your PATH, the script adds it and says so. Run the same command again to update. You need no NuGet account or package folder. Read [install.sh](../install.sh) or [install.ps1](../install.ps1) before you run it if you like.

| Set this before the command | Effect |
| --- | --- |
| `MANTIS_VERSION` | Installs that version instead of the newest one. |
| `MANTIS_NO_PATH` | Any value leaves your PATH and shell profile alone. |

For example, `curl -fsSL .../install.sh | MANTIS_VERSION=X.Y.Z sh`, or `$env:MANTIS_VERSION = 'X.Y.Z'` on a line of its own in PowerShell.

Check the installation and make a first game.

```sh
mantis --version
mantis doctor --json
mantis new Tidepool
mantis doctor --project Tidepool --json
```

Expect `ready: true`, `engine: package` and a detected project on the second check. Unset `MANTIS_ROOT` to use the bundled SDK. If the CLI cannot start, check the .NET installation and PATH first. The first export of a game needs NuGet access or a populated cache, because .NET fetches its runtime packs there.

To remove Mantis, run `dotnet tool uninstall --global Mantis.Cli.Local`.

### Install with mise

[mise](https://mise.jdx.dev) can install Mantis and .NET together, for one game or for your account. Run this in the game's folder. Add `-g` after `use` to get `mantis` in every folder.

```sh
mise use dotnet@11 github:TorstenDittmann/mantis
```

Name a [version](https://github.com/TorstenDittmann/mantis/releases), as in `github:TorstenDittmann/mantis@X.Y.Z`, to keep a game on the Mantis that it was made with. On the first day of a release, mise takes the one before it or says that it found no version. A named version skips that wait.

### Let an agent set it up

Paste this into a coding agent that can run commands on your computer.

```text
Set up Mantis, a C# game engine, on this computer and make a first game with it.

1. Run `dotnet --list-sdks`. If no 11.x SDK is listed, install the .NET 11 SDK: with `mise use -g dotnet@11` if I use mise, otherwise from https://dotnet.microsoft.com/download/dotnet/11.0. Ask me before anything that needs administrator rights.
2. Install the `mantis` command. On macOS and Linux run `curl -fsSL https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.sh | sh`. In PowerShell on Windows run `irm https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.ps1 | iex`. If it says that it changed the PATH, use the new PATH for your next commands too.
3. Run `mantis doctor --json`. Go on when `ready` is true, otherwise fix what it reports.
4. Ask me for a name and whether I want the small duck rescue game or a plain base: first-person, third-person, platformer, top-down or driving. Create it with `mantis new NAME`, plus `--template BASE` for a plain base.
5. Read NAME/AGENTS.md, then run `mantis check --project NAME`.
6. Add a local MCP server called mantis to your own settings, unless the project already has one. Its command is `mantis` and its arguments are `mcp`, `--project` and the absolute path of the game. Tell me if I have to restart you to load it.
7. Tell me that `mantis play --project NAME --watch` starts the game, and ask what we should build. Look things up with `mantis docs`.
```

### Install from the ZIP

Use the ZIP for a computer without a network, or to keep two versions side by side. Download it from the [release page](https://github.com/TorstenDittmann/mantis/releases/latest) and check it against the supplied SHA-256 before extracting it. On Linux, keep the ZIP and checksum together and run `sha256sum -c Mantis-*.zip.sha256`. On macOS use `shasum -a 256 -c Mantis-*.zip.sha256`. On Windows compare `(Get-FileHash .\Mantis-*.zip).Hash` with the checksum.

The archive includes the Mantis package, the same tool unpacked with a command in `bin` for mise, SDK selection file and license. Keep the package for rollbacks. Run this in the extracted folder, because `./packages` is a folder in it.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages
```

The command is then `./tools/mantis`, or `./tools/mantis.exe` on Windows.

## Connect an agent

`mantis new` writes the settings that connect an agent. Open Claude Code or Codex in the `Tidepool` folder and allow the `mantis` server when it asks. Claude Code reads `.mcp.json` and Codex reads `.codex/config.toml`, once you trust the project. Both start the `mantis` command, so it has to be on your `PATH`.

For another agent, add a local stdio server with the command `mantis` and the arguments `mcp --project .`, started in the folder of the game. A game made with a beta may not have these files. Copy them from a new one, or add the server by hand:

```json
{
  "mcpServers": {
    "mantis": { "command": "mantis", "args": ["mcp", "--project", "."] }
  }
}
```

Only open trusted games. Builds and game logic can execute code. The project directory is fixed for one server. The agent edits source in the workspace. MCP builds, runs, inspects and exports that project.

Try this prompt with a fresh agent.

> Read AGENTS.md in Tidepool. Check the project through MCP. Run with seed 17 and verification enabled. Inspect duck-1 at tick 15. Change RescueRange from 1 to 2 and run again on the same server. Compare the two runs and explain the first difference. Export a browser review for tick 15 without publishing it.

The game should finish at tick 210. The first difference is one additional rescue at tick 15. Keep the original run ID for comparison. A compile error leaves earlier recordings available.

## Run without an agent

These steps assume a newly created, unedited game. Keep recording and export paths fresh.

```sh
mantis check --project Tidepool
mantis run --project Tidepool --seed 17 --verify --expect-complete --save before.json
mantis inspect before.json duck-1 --tick 15
# Edit Tidepool/Game.cs and change RescueRange from 1 to 2.
mantis run --project Tidepool --seed 17 --verify --expect-complete --save after.json
mantis compare before.json after.json
```

A difference returns exit 1. Expect `goal.rescued` to change from 0 to 1 at tick 15. To review the updated game, export it and serve the directory over HTTP. Python is one option for local serving.

```sh
mantis export web --project Tidepool --out web
python3 -m http.server 8080 --bind 127.0.0.1 --directory web
```

[Open tick 15](http://127.0.0.1:8080/?tick=15&view=2d&seed=17), then take control and use the arrow keys and Space. Press V to switch views. You can move the web directory to another device. Preserve its notices and serve .wasm files as application/wasm.

## If something goes wrong

Run `mantis doctor --project Tidepool --json` and follow the issue actions. Share a minimal example using the [feedback guide](feedback.md). Include the CLI version, seed and first failing tick. Inspect recordings before sharing. The generated project includes everything needed to keep developing independently of the engine checkout.
