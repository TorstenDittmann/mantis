# Mantis

Mantis is a C# game engine for developers and coding agents. The first prototype is a headless simulation with a small game, a replay runner and a command that finds the first difference between two runs. It runs on a CPU with no display, graphics driver, SDL or audio device.

## Run the locked gate

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the repository root, run

```sh
dotnet run --project src/Mantis.Cli -- run locked-gate --verify --expect-complete
```

The player (`P`) needs to collect the key (`K`), open the gate (`G`) and reach the exit (`E`). The game starts at tick zero.

```text
#######
#..#..#
#.PG.E#
#.K#..#
#######
```

The [reference inputs](samples/Mantis.LockedGate/locked-gate.json) finish at tick **225**. The terminal shows the final room and a short event history. Use `--until 164` to inspect the moment before the gate clears. Use `--json` to get the state and up to 16 recent events, or `--trace` for every tick including the initial state. The runner advances at 60 simulation ticks per game second without waiting for wall time.

## Reproduce a gameplay change

Build once before redirecting output so the files contain only JSON.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run --no-build -c Release --project src/Mantis.Cli -- run --trace > before.json
dotnet run --no-build -c Release --project src/Mantis.Cli -- run --trace --delay 30 > after.json
dotnet run --no-build -c Release --project src/Mantis.Cli -- compare before.json after.json
```

The comparison intentionally exits with code 1. It locates the first change in the simulation.

```json
{"equal":false,"difference":{"tick":150,"objectId":"gate","field":"opensAt","expected":165,"actual":180}}
```

| Tick | 15-tick delay | 30-tick delay |
| --- | --- | --- |
| 150 | Consume key, schedule opening at 165 | Consume key, schedule opening at 180 |
| 164 | Block movement | Block movement |
| 165 | Open, then enter gate | Block movement |
| 180 | No action | Open on an idle tick |
| 195 | Move beyond gate | Enter gate |
| 225 | Reach exit | One step short |

To finish the slower run, copy the input file, append `{"tick":255,"input":"east"}` to the array and pass the copy via `--replay FILE --delay 30 --expect-complete`. For a change made directly in [GateGame.cs](samples/Mantis.LockedGate/GateGame.cs), save the first trace before rebuilding and run the same inputs with the new build. The comparison uses inputs, state and ordered events, so changes to build IDs alone have no effect.

### Runner conventions

- A replay is a JSON array of strictly increasing, positive ticks. Each tick takes one of `north`, `east`, `south`, `west`, `use` or `none`. Missing ticks advance with no input. Movement is one tile. Coordinates start at the top left.
- `--until N` stops after tick N or completion, whichever comes first. It defaults to the last input. The prototype limits replays to 36,000 ticks. `--delay N` sets a positive gate delay in ticks.
- `--verify` runs the inputs twice and compares every tick, including event order. `--expect-complete` independently requires reaching the exit. An unfinished run is useful for inspecting a particular tick.
- Exit 0 means success, 1 means a difference or unmet expectation, and 2 means invalid arguments, files or replay data. Use `--help` for the full syntax.

## Develop and test

```sh
dotnet test -c Release
dotnet run -c Release --project benchmarks/Mantis.Benchmarks -- --actors 100
```

The benchmark checks a fixed 3,600-tick run against expected collision counts, ordered event hash and final actor hash before timing. It moves 100 or 1,000 point actors across 10,000 solid tiles in 16 × 16 chunks. Actors test the grid and ignore each other. The quick mode warms up for 0.2 seconds and measures three 0.2-second runs. Use `--full` for a 10-second warm-up and five 60-second trials. The JSON includes the median, allocation counts and tick-time percentiles. The histogram uses 10 ns bins capped at 1 ms. On Linux, prefix the command with `taskset -c 0` to pin to an available core.

The CLI can also be installed as a project-local .NET tool. The package is built locally. While editing, use the source commands above to pick up changes immediately.

```sh
dotnet pack src/Mantis.Cli -c Release -o artifacts/packages
dotnet tool install --local --source artifacts/packages Mantis.Cli.Local --prerelease
dotnet tool run mantis run --until 165 --json
```

## Layout

- [Mantis.Core](src/Mantis.Core) owns the fixed tick, reusable event buffer and sparse replay timeline. The simulation has no dependency on the CLI or sample.
- [Locked Gate](samples/Mantis.LockedGate) owns the room, movement, collision, key, gate timer and completion rules.
- [Mantis.Cli](src/Mantis.Cli) hosts this sample, presents terminal and JSON output, and compares traces. The sample and CLI use only .NET runtime libraries.
- [Tests](tests/Mantis.Tests) cover the reference timeline, delayed opening, alternative inputs, reset, completion, invalid data and trace comparison.

Native 2D and 3D rendering, browser export and MCP integration are planned for later milestones.
