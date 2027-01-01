**2026-12-29: Players who see the game for the first time, and a guide that starts with fun.** No roadmap issue yet. It continues [the playtest](2026-12-24-playtest.md). A replay knows the way, so a playtest could not notice a player who gets lost. Three players now try each game after the replay. They read [`CurrentGoal`](../../src/Mantis.Game/PlayerGoal.cs), see walls, steps and edges in a small picture made on the processor, and know nothing else about the level. The [player](../../src/Mantis.Headless/FirstTimer.cs) reports where it gets lost or stuck, where no goal is shown, where a failure costs a minute or more, and saves its inputs. See [the guide](../playtest.md#players-who-see-the-game-for-the-first-time).

A game that returns no goal is listed under `skipped`. The duck template, the menu of the other templates and the [arena](../../examples/arena.cs) show how to return one.

[Make a good game](../making-games.md) now asks for one minute in grey boxes before any look, and then for three looks of the same view that the owner chooses from. It also said that the character controllers in physics forgive a late or early jump. Only the 2D one does.

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FirstTimerTests|PlaytestTests"
dotnet run tests/playtest-smoke.cs
dotnet run tests/example-games-smoke.cs -- arena
```

These pass on Linux with Mesa's software Vulkan. In scratch copies of the templates with four flags behind a wall, up a ramp and on high steps, all three players finished in first and third person. With the places hidden they got lost, and with the goal removed after the first flag they said so. Two of three finished the platformer template. None won the arena, where they reach the last wave and die, so failing in fights is only a warning.

Next: return the goal from the showcase games, and compare what these players find with what a person finds.
