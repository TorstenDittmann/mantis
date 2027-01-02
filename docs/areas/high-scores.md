# High scores that a server checks

**Guide:** [High scores that a server checks](../high-scores.md).

**Read first:** [Runs and how hosts hand them over](../../src/Mantis.Game/ScoredRun.cs), [checker](../../src/Mantis.Game/RunChecker.cs), [command and exported program](../../src/Mantis.Headless/ScoreCommand.cs). Everything in a run comes from a stranger. Bound it before it takes memory or time, and never let an exception out of `RunChecker.Check`.

**Checks:** Run `RunCheckerTests`, `RewindTests` and `dotnet run tests/high-scores-smoke.cs` with Chromium.
