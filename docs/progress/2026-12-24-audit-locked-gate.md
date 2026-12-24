**Engine audit, the Locked Gate as a sample, December 24, 2026.**

- The Locked Gate and the Breach were built into the command line, with hosts, a trace format, a review page and tests of their own beside those for projects. They are projects now, [samples/LockedGate](../../samples/LockedGate) and [samples/Breach](../../samples/Breach), and run through the same code as every other game.
- `mantis run`, `play`, `capture`, `benchmark`, `export` and `mcp` need a game: `--project DIR`, or a `Game.csproj` in the current folder. Without one they say so and name both.
- The delay of the gate is the constant `OpeningTicks` in the sample's `Game.cs`. The [replay guide](../replay.md) edits it, as an agent or a person would.

What no longer works:

- Commands that name a built-in scene: `mantis play|capture|benchmark locked-gate`, `breach` and `tiles`, and their options `--delay`, `--scale` and `--breached`.
- `mantis mcp` in a folder without a game.
- `mantis benchmark --actors N`. The same measurement is `dotnet run -c Release --project benchmarks/Mantis.Benchmarks -- --actors N`. Drawing the tiles of that benchmark on a GPU is gone.
- Recordings of the built-in puzzle. The command line names the version that reads them.
- `src/Mantis.Desktop` and the program in `src/Mantis.Web`. Projects never used either.

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/examples-smoke.cs -- LockedGate Breach
dotnet run tests/compatibility-smoke.cs
dotnet run tests/native-smoke.cs
dotnet run tests/web-smoke.cs
```
