# Mantis 0.4.0-beta.14

Build a C# game with a coding agent on a CPU. The game you create can run a verified, deterministic replay, switch between 2D and 3D and export to a browser with WebGPU. The [compatibility notes](beta-compatibility.md) cover upgrade, rollback and known issues.

## Install the local tool

Check the ZIP against the supplied SHA-256 before extracting it. On Linux, keep the ZIP and checksum together and run `sha256sum -c Mantis-0.4.0-beta.14.zip.sha256`. On macOS use `shasum -a 256 -c Mantis-0.4.0-beta.14.zip.sha256`. On Windows compare `(Get-FileHash .\Mantis-0.4.0-beta.14.zip).Hash` with the checksum.

Extract the beta ZIP into a new directory. Use a stable .NET 11 SDK. The archive includes the Mantis package, SDK selection file and license. Keep the package for rollbacks. Use a local feed for this unsigned build. Run these commands from the extracted directory.

```sh
dotnet --version
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.14
./tools/mantis --version
./tools/mantis doctor --json
./tools/mantis new Tidepool
./tools/mantis doctor --project Tidepool --json
```

On Windows use `./tools/mantis.exe`. Expect `0.4.0-beta.14`, then `ready: true`, `engine: package` and a detected project on the second check. Unset `MANTIS_ROOT` to use the bundled SDK. If the CLI cannot start, check the .NET installation and PATH first. Initial package restore for exports needs NuGet access or a populated cache.

## Connect an agent

`mantis new` writes the settings that connect an agent. Open Claude Code or Codex in the `Tidepool` folder and allow the `mantis` server when it asks. Claude Code reads `.mcp.json` and Codex reads `.codex/config.toml`, once you trust the project. Both start the `mantis` command, so it has to be on your `PATH`.

For another agent, add a local stdio server with the command `mantis` and the arguments `mcp --project .`, started in the folder of the game. A game from an earlier version has no such files. Copy them from a new one, or add the server by hand:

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
./tools/mantis check --project Tidepool
./tools/mantis run --project Tidepool --seed 17 --verify --expect-complete --save before.json
./tools/mantis inspect before.json duck-1 --tick 15
# Edit Tidepool/Game.cs and change RescueRange from 1 to 2.
./tools/mantis run --project Tidepool --seed 17 --verify --expect-complete --save after.json
./tools/mantis compare before.json after.json
```

A difference returns exit 1. Expect `goal.rescued` to change from 0 to 1 at tick 15. To review the updated game, export it and serve the directory over HTTP. Python is one option for local serving.

```sh
./tools/mantis export web --project Tidepool --out web
python3 -m http.server 8080 --bind 127.0.0.1 --directory web
```

[Open tick 15](http://127.0.0.1:8080/?tick=15&view=2d&seed=17), then take control and use the arrow keys and Space. Press V to switch views. You can move the web directory to another device. Preserve its notices and serve .wasm files as application/wasm.

## If something goes wrong

Run `./tools/mantis doctor --project Tidepool --json` and follow the issue actions. Share a minimal example using the [feedback guide](beta-feedback.md). Include the CLI version, seed and first failing tick. Inspect recordings before sharing. The generated project includes everything needed to keep developing independently of the engine checkout.
