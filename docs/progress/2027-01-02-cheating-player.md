**2027-01-02: A playtest sends a cheating player into online games.** No roadmap issue yet. It continues [the first-time players](2026-12-29-first-time-players.md). The [cheating player](../../src/Mantis.Headless/Cheater.cs) branches off the replay at several ticks and sends commands that pass the network checks but that no hand can make: a button on every tick, `Interact` and `Use` from far away, and extreme numbers. It compares each result with holding and tapping the button from the same tick, and reports only the advantage. See [the guide](../playtest.md#a-player-who-cheats).

It runs for every `IOnlineGame`, and with `--cheater on` for any command game. `IOnlineGame.Unsendable` is new and has a default. `OnlineGame<T>` uses it to say that its codec cannot write a state and read it back.

```sh
dotnet test tests/Mantis.Tests -c Release --filter "CheaterTests|PlaytestTests|FirstTimerTests"
dotnet run tests/playtest-smoke.cs
```

Boules, the only online sample that is a game, has no finding. With `--cheater on`, the top-down, platformer and first-person templates have none either. Outpost fires on every press without a pause. In Gauntlet a movement of 1e-30 stops the game in `RigidWorld.MoveMotor`, because the direction made from it has no length. Both play offline, so they stay as they are. `Reload`, which starts some samples over, is also reported as too fast there.

Games with slow ticks are only tried near the start. An `OnlineGame<T>` could return to a saved state instead of playing the replay again, which would remove that limit.
