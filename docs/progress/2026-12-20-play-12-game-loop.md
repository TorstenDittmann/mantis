**PLAY-12: game-owned main loop ([#133](https://github.com/TorstenDittmann/mantis/issues/133))**

A game with its own simulation, input model and netcode can now run on Mantis without `Game` or `CommandGame`. `Mantis.Native.LoopHost` returns raw platform events, a fixed-tick count and a blend, and presents a `Scene`. `Mantis.Game.ActionMap` and `ActionInput` give any number of remappable button and axis actions, with per-control payloads, saved as JSON. Captures, frame profiling and asset hot reload are opt-in through `LoopOptions`. The [Picket](../../samples/Picket) sample has 35 actions and its own binary command. See the [guide](../game-loop.md).

Verification on Linux with lavapipe under Xvfb:

- `dotnet test -c Release --no-build --filter "FullyQualifiedName~ActionMapTests|FullyQualifiedName~LoopReloadTests"`: 10 passed.
- `dotnet run tests/picket-smoke.cs`: headless and desktop runs of one event script produced the same command hash and state, every one of the 31 buttons was pressed, the capture and profile were written, and a saved remap moved forward from W to I.

Not tested: Windows, macOS and physical gamepads. The browser host doesn't offer a game-owned loop yet. `mantis run`, `capture` and MCP don't know a game-owned simulation, so such games record and replay their own commands.
