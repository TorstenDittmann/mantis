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
| `noChange` | Repeat with no edits, which skips the build | Same build identity and behavior |
| `edit` | Rebuild after changing `RescueRange` from 1 to 2 | New build identity and first duck rescued at tick 15 |
| `assetChange` | Prepare after replacing a 256×256 PNG | Dependency hash and atlas bytes changed |
| `assetCached` | Repeat preparation with identical inputs | Cache hit and same fingerprint |
| `inspectLate` | Inspect a quiet marker at tick 215,999 in a 216,000-tick archive | Last change was at tick 240 |

The first build is cold for game and host output only. The engine, SDK, package and OS caches are warm. Asset preparation does not include recompiling embedded resources. The late lookup reads an existing recording, so it measures historical inspection without resimulating an hour.

## Enforce a comparison

A comparison is only meaningful between timings taken on the same machine under the same conditions. There are two ways to get them.

### Against a reference CLI in the same session

Build the reference revision's CLI in a second checkout, then measure both in one session. Trials alternate in ABBA order, so drift in machine load affects both alike, and the two reports share one environment by construction. Both checkouts must have identical benchmark fixtures.

```sh
git worktree add ../reference main
dotnet build ../reference/src/Mantis.Cli -c Release
dotnet build src/Mantis.Cli -c Release
dotnet run benchmarks/iteration.cs -- --runner lab-linux --trials 7 --reference ../reference/src/Mantis.Cli/bin/Release/net11.0/mantis.dll --out /tmp/pair.json
```

The report is the candidate's, with the reference report under `reference`. This is what CI runs on every pull request.

### Against a saved baseline

Choose a stable machine and give it a consistent local label. Reserve the same CPUs for the two runs. Use a fixed power setting, the same .NET SDK, and no concurrent builds or downloads. On Linux, for example, choose CPUs available on that machine. Run the first command after building the reference revision and the second after rebuilding the candidate.

```sh
taskset -c 2,3 dotnet run benchmarks/iteration.cs -- --runner lab-linux --trials 10 --out /tmp/ref.json
taskset -c 2,3 dotnet run benchmarks/iteration.cs -- --runner lab-linux --trials 10 --baseline /tmp/ref.json --out /tmp/candidate.json
```

Use new paths. The report includes raw milliseconds, median, nearest-rank p95 and median absolute deviation (MAD), plus environment details, CLI hash, fixture digest and Git revision when available. Review the raw trials, particularly with fewer than 20 observations. CPU affinity alone cannot prove exclusive machine access.

### Budgets

Two budgets apply, and each run reports which one failed.

- **Relative.** Each candidate median must stay within the reference median × 1.20 plus 25 ms for process scheduling. Comparison requires matching environment and fixtures, at least five measured trials, an explicit runner label and MAD at most 15% of the median for each metric in both reports.
- **Ceilings.** `--budgets benchmarks/iteration-budgets.json` checks each median against the agreed absolute ceiling for the runner label. [The budget file](../benchmarks/iteration-budgets.json) lists ceilings per runner class and links the [stored baseline](../benchmarks/baselines/github-ubuntu.json) they were set from. Ceilings are about twice the recorded medians, so they catch large regressions even on a shared machine. A runner without agreed ceilings fails closed. To change a ceiling, measure again on that runner class, commit the new report next to the old one and explain the change in the pull request.

`--summary FILE` appends a Markdown table of medians, and the change against the reference, to a file such as a CI job summary.

- **Exit 0** means the measurement and behavior checks passed and every requested budget was met.
- **Exit 1** identifies regressions in the report, with `rule: ceiling` on absolute failures. Confirm a regression on the same machine before attributing it to a code change.
- **Exit 2** means a failed workload, incompatible baseline, mismatched fixtures or invalid samples.
- **Exit 3** means the timings were valid but too noisy for a relative comparison. The report keeps the raw samples and the reason under `inconclusive`. Ceilings still applied.

## In CI

The `iteration` job in the [headless workflow](../.github/workflows/headless.yml) runs on `ubuntu-latest` with the `github-ubuntu` label and seven trials.

- On a pull request it builds the CLI of the base commit on the same runner and compares the two in one session, then checks the ceilings. When the pull request changes the benchmark fixtures, only the ceilings apply.
- On `main` it measures the merged revision against the ceilings. Its report is the comparable record for that revision.
- A budget failure is measured once more on the same runner, and the job fails only if the second run fails too. An inconclusive comparison is a warning.
- Each report is kept as the `iteration-timings` artifact for 90 days, and the medians appear in the job summary.

The [budget tests](../tests/iteration-budget.cs) check these decisions using known inputs, and that the committed budget file names every metric. A hosted runner varies from job to job, which is why relative budgets in CI compare two builds measured together rather than against a stored report. A release record still needs repeatable measurements on dedicated hardware.
