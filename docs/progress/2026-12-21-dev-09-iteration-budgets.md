**DEV-09: iteration budgets enforced in CI**

Roadmap: [DEV-09](https://github.com/TorstenDittmann/mantis/issues/191).

The [iteration benchmark](../iteration.md) now enforces budgets. With `--reference` it measures the base commit's CLI and the candidate in one session, alternating trials in ABBA order, so both reports share one machine and the relative rule (median × 1.20 + 25 ms) is meaningful on a hosted runner. With `--budgets` it checks the absolute ceilings in [iteration-budgets.json](../../benchmarks/iteration-budgets.json), which were set at about twice the medians of the [stored baseline](../../benchmarks/baselines/github-ubuntu.json). Noisy timings are now inconclusive (exit 3) rather than failed.

The `iteration` job in the [headless workflow](../../.github/workflows/headless.yml) runs this on every pull request and on `main`, repeats a failure once before failing, and keeps each report as the `iteration-timings` artifact.

Verification: `dotnet run tests/iteration-budget.cs` passes. The first CI run (ubuntu-latest, AMD EPYC 9V74, 7 trials, [job log](https://github.com/TorstenDittmann/mantis/actions/runs/50871175836/job/157018108172)) measured create 54 ms, cold build 5.7 s, no-op rebuild 2.6 s, warm edit 4.5 s, asset change 170 ms, cached preparation 125 ms and the late seek 82 ms. Candidate and reference medians agreed within 1%, and every MAD was under 3% of its median.

Next: record a baseline on dedicated hardware for release records, and revisit the ceilings if the hosted runner class changes.
