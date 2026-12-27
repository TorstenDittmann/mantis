# Easier for agents

Torsten asked how a coding agent that builds a game with Mantis could have it easier. A look at a fresh install found five gaps, and this change closes them.

- **Play:** `mantis play --steps` and the MCP tool `play` walk to an object, look, and press buttons, and return the state, the events and a picture. The way is saved as the replay of the game and can be played again after a change. See [play the game as an agent](../agent-play.md).
- **Look up a class:** `mantis docs CharacterCapsule` prints members and comments out of the engine source that the build uses. A test compares the list of types with reflection.
- **Search:** a result has a `note` when a word is in no guide or when no section has most of the words. Reviews of other engines and the beta checklists are no longer in the tool. [Recipes](../recipes.md) and the [arena example](../../examples/arena.cs) cover shots, health, items, doors, waves and a new try after death.
- **Doctor:** `targets.android` and `targets.ios` are true only where an export can work, and `missing` says what to install.
- **Setup:** `mantis new` writes `.mcp.json` and `.codex/config.toml` with the plain command `mantis`. The installer of the other change has to put it on the `PATH`.

## What fresh agents tripped over

Four agents built the same small game, two with the tool from before this change and two with it. Their reports led to these fixes: a warning when `--no-build` shows an older game, `check` without a recording, events that are not pushed out by footsteps, lookup of inherited members, and notes on lamps, exposure, win screens and enemies that react.

## Left open

- `walkTo` goes straight and does not find a way around walls. It could ask a `NavMesh` when the game has one.
- Games for several players cannot be played with steps.
