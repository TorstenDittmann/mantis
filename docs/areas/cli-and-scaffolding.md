# CLI, project scaffolding, output formats

**Checks:** `dotnet run tests/project-smoke.cs`, `dotnet run tests/templates-smoke.cs` and `dotnet run tests/examples-smoke.cs`.

## Templates

`mantis new --template NAME` copies `Game.csproj`, `AGENTS.md` and the empty `Assets/manifest.json` from `templates/game`, then the files of `templates/shared` that `templates/NAME/kit.txt` lists, then the rest of `templates/NAME`. `__TITLE__` and `__ID__` in `Game.cs` become the title and an ID for the saved profile.

`Connect` in `GameProject.cs` writes the settings for coding agents, `.mcp.json` and `.codex/config.toml`. They name the command `mantis` and never a path of this computer.

To add one, write the folder, add its name to `Templates` in `GameProject.cs`, to the help in `Command.cs`, to the packed files in `Mantis.Cli.csproj`, to the table in [projects.md](../projects.md) and to the list in `tests/templates-smoke.cs`. Its README needs a "Try it" part that names the tick at which the recorded run ends. Keep it plain and generic, without asset files.
