# Split screen, several local players or sharing between renderers

**Guide:** [Split screen, several local players or sharing between renderers](../split-screen.md).

**Checks:** [Seats](../../src/Mantis.Game/PartyGame.cs), [devices](../../src/Mantis.Game/PartyControls.cs) and [panes](../../src/Mantis.Graphics/Panes.cs). Run `PartyTests`, `dotnet run tests/panes-smoke.cs` for every pane against the same view alone, and `dotnet run tests/party-smoke.cs` for controllers in a real window and browser. `dotnet run tests/kerfuffle-smoke.cs` runs a whole race.
