**Starting points for new games.** `mantis new --template` makes a plain base for a first-person, third-person, platformer, top-down or driving game. Each has a title, a pause menu, settings, sound, saving and controller support, and nothing to win. There are no asset files. The duck rescue stays the default. There is no roadmap item for it. Torsten asked for it in the project.

Four of them share `Ground.cs` and all share `Menu.cs`, which are copied from `templates/shared` into each project as source. [The area notes](../areas/cli-and-scaffolding.md) say how to add another.

Verify with `dotnet run tests/templates-smoke.cs`. For each template it creates a project, checks the recorded run with `--verify --expect-complete`, pauses, and continues from a saved profile. It passed on Linux. `dotnet run tests/sdk-smoke.cs` also creates one with the packaged tool.

Pictures were checked with software rendering. A real controller and real graphics hardware have not been tried.
