# Guides and examples in the tool

**Covers:** `mantis docs`, the MCP tool `docs`, the one-file games in [examples](../../examples), [Make a good game](../making-games.md) and the instructions of new projects.

**Read first:** [Guides.cs](../../src/Mantis.Cli/Guides.cs) embeds, splits and searches the guides. `Same` there maps words that people use to the words of the guides. [Mantis.Cli.csproj](../../src/Mantis.Cli/Mantis.Cli.csproj) lists the guides that stay out because they are about building the engine. [AGENTS.md](../../templates/game/AGENTS.md) of the template goes into every new project.

[ApiSource.cs](../../src/Mantis.Cli/ApiSource.cs) reads the public types out of the engine source that is beside the tool, and [Api.cs](../../src/Mantis.Cli/Api.cs) prints them. The code in [recipes](../recipes.md) comes from [arena.cs](../../examples/arena.cs), and a test compares the two.

An example is one file with a `ProjectGame`, a replay that ends and no assets. The first sentence of its comment becomes its line in the list. Add a row to the table in the guide.

**Checks:** `dotnet run tests/example-games-smoke.cs` and `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~Guides`. Look at a changed example with `mantis capture`.
