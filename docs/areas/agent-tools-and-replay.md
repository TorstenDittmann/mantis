# Agent tools, replay, checkpoints

**Play with steps:** [PlayCommand.cs](../../src/Mantis.Headless/PlayCommand.cs) turns steps into inputs in the headless host, [PlayView.cs](../../src/Mantis.Headless/PlayView.cs) reads the camera out of the drawn scene, and [RecordedPlay.cs](../../src/Mantis.Game/RecordedPlay.cs) is the file that a game reads as its replay. A new step field goes into all of `Take`, the MCP tool `play` and [agent-play.md](../agent-play.md). Check it with `dotnet run tests/agent-play-smoke.cs`.

**Checks:** `dotnet run tests/agent-cancel-smoke.cs` on Linux, `dotnet run tests/agent-iteration-smoke.cs`, `dotnet run tests/commands-smoke.cs` and `dotnet run tests/trace-soak.cs`. Run `dotnet run tests/sequence-smoke.cs` for native sequence changes.
