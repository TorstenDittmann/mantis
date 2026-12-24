**WORLD-11 · Dungeons, towns and tile layouts from a seed**

Engine half of [WORLD-11](https://github.com/TorstenDittmann/mantis/issues/561). Guide: [Levels from a seed](../levels.md).

- `DungeonDesign` makes rooms, corridors, stairs, locks and keys. `TownDesign` makes streets, squares and lots. `PieceDesign` fills a grid with tiles that fit, takes choices back when it is stuck, and keeps named paths connected.
- Games add rules for one place, for neighbors or for the whole level. A `LevelReport` names every rule that failed and says when no seed can help.
- Every level is checked for reachability before it is returned. `Shell` turns it into boxes and ramps, and `Unreachable` checks it on a navigation mesh with the body of the game.
- `NavMesh.Reaches` answers for many goals at once.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~LevelTests
dotnet run tests/levels-smoke.cs
```

The unit tests check 10,000 seeds of each of five designs, with a navigation mesh for every level. The smoke test makes 720 levels in Chromium with the same bits as in .NET. A digest in `SeedsKeepTheirLevels` guards the levels of saved seeds from now on.

Not measured: times in WebAssembly.

Next: the demo, a new castle for every seed, in a pull request of its own.
