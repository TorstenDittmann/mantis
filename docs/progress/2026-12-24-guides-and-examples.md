# Guides, examples and better instructions for agents that build games

**Goal:** an agent that builds a game with the installed tool finds out what Mantis can do, copies working code and makes something that is worth playing.

## Changes

- `mantis docs` and the MCP tool `docs` list, search and print the guides of the installed version. Before, they were only in the repository.
- Eleven games in one file each in [examples](../../examples): walking and climbing, a figure that moves without an animation file, an enemy, physics, a heavy blow, materials from code, night light, a boat at sea, sound, menus and a 2D level. They need no assets. `mantis docs example-walk` prints one.
- [Make a good game](../making-games.md): the order of work, what makes a game fun, look finished and sound real, and rounds of "name the three worst things and fix them".
- The AGENTS.md of new projects is now about any game, not only about the starting one. It has a table from subject to guide. The MCP server introduces itself with the same advice.

## Checked

`dotnet run tests/example-games-smoke.cs` puts each printed example into a new project, plays it twice and draws it on the CPU. A unit test checks that the instructions name only guides that exist. The pictures of all examples were looked at in software Vulkan.

## Next

Add the review tool to the steps in the template's AGENTS.md when it is merged.
