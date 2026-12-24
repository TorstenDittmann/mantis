**Pull requests run only the checks they can affect**

A full run is 17 jobs and about 190 machine minutes, and about half of the last 88 merges changed no engine code. With many branches open, most of the time went into waiting for a machine.

`tests/ci.cs --plan` now reads the changed files and chooses the jobs and shards of a pull request. The [maintainer guide](../maintainers.md#what-a-pull-request-runs) lists the rules. Slow checks of a single sample carry its name in brackets and run when that sample changes. Main and releases still run everything, main one commit at a time. A few checks moved between the visual shards to even out their times.

`tests/prepared-assets-smoke.cs` checks in the headless job that the prepared assets of all samples in Git are current. It found stale surfaces in Castellan, Kerfuffle, The Metropolis and Touchdown, which are prepared again here.

Verify with `dotnet run tests/ci.cs -- --plan --since origin/main` on a branch and `dotnet run tests/prepared-assets-smoke.cs`. The cost is that an engine change which only breaks the picture of one sample shows up on main, not on its pull request. Next, compare the times in the job summaries after a day and rebalance the shards.
