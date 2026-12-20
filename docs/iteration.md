# Measuring the headless edit loop

Use this benchmark for the time an agent waits between a source change and a verified result. The [simulation benchmark](testing.md#simulation) measures the cost of the game loop separately.

## Collect a report

From the repository root, use .NET 11 and a populated package cache. The tool creates temporary projects outside the checkout. It removes them when finished. No window, editor, browser, GPU or online service is required after restore.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run benchmarks/iteration.cs -- --trials 5 --out artifacts/timing.json
```

Each operation starts the real Release CLI. Timings include process startup, host compilation where applicable, game execution, verification and file writes by that command. The script's setup, source edits and assertions are outside the timers. The first complete trial warms the engine and package caches and is discarded. Each subsequent trial uses a new game directory. Shared compilation and MSBuild node reuse are disabled to match cancellable builds. The repository's `global.json` controls SDK selection.

| Metric | Timed work | Result checked |
| --- | --- | --- |
| `create` | Generate Duck Patrol | Project title and editable source |
| `coldBuild` | First build and verified replay of the fresh project | Seed 17, 210 ticks, first duck still waiting at tick 15 |
| `noChange` | Repeat with no edits | Same build identity and behavior |
| `edit` | Rebuild after changing `RescueRange` from 1 to 2 | New build identity and first duck rescued at tick 15 |
| `assetChange` | Prepare after replacing a 256×256 PNG | Dependency hash and atlas bytes changed |
| `assetCached` | Repeat preparation with identical inputs | Cache hit and same fingerprint |
| `inspectLate` | Inspect a quiet marker at tick 215,999 in a 216,000-tick archive | Last change was at tick 240 |

The first build is cold for game and host output only. The engine, SDK, package and OS caches are warm. Asset preparation does not include recompiling embedded resources. The late lookup reads an existing recording, so it measures historical inspection without resimulating an hour.

## Enforce a comparison

Choose a stable machine and give it a consistent local label. Reserve the same CPUs for the two runs. Use a fixed power setting, the same .NET SDK, and no concurrent builds or downloads. On Linux, for example, choose CPUs available on that machine. Run the first command after building the reference revision and the second after rebuilding the candidate.

```sh
taskset -c 2,3 dotnet run benchmarks/iteration.cs -- --runner lab-linux --trials 10 --out /tmp/ref.json
taskset -c 2,3 dotnet run benchmarks/iteration.cs -- --runner lab-linux --trials 10 --baseline /tmp/ref.json --out /tmp/candidate.json
```

Use new paths. The report includes raw milliseconds, median, nearest-rank p95 and median absolute deviation (MAD), plus environment details, CLI hash, fixture digest and Git revision when available. Review the raw trials, particularly with fewer than 20 observations. CPU affinity alone cannot prove exclusive machine access.

- **Exit 0** means the measurement and behavior checks passed. With a baseline it also means every median met its budget.
- **Exit 1** identifies regressions in the report. The provisional per-operation ceiling is the reference median × 1.20 plus 25 ms for process scheduling. Confirm a regression on the same machine before attributing it to a code change.
- **Exit 2** means a failed workload, incompatible baseline, invalid samples or unstable run. Comparison requires matching environment and fixtures, at least five measured trials, an explicit runner label and MAD at most 15% of the median for each metric in both reports.

The [CI job](../.github/workflows/headless.yml) checks [budget decisions](../tests/iteration-budget.cs) using known inputs. It does not run the benchmark, because one-trial timings on a shared runner are informational only. A release record needs repeatable measurements and approved budgets on a stable runner.
