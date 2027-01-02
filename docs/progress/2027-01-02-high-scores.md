**High scores that a server checks**

A game can now send the seed and inputs of a finished run, and a server accepts only the score that they give. There is no roadmap item for it. Torsten asked for it as protection against cheats.

- `IScoredGame` marks a game with a score. The desktop, phone and browser hosts hand each finished run to `RunEnded`. See [ScoredRun](../../src/Mantis.Game/ScoredRun.cs).
- [RunChecker](../../src/Mantis.Game/RunChecker.cs) plays a run again in a new game, with limits on its size, length, seed and time.
- `mantis score` and the MCP tool `score` check a run or the game's own replay. `mantis export checker` writes the same as one program for a server. It ends after its time limit, even inside a tick that never does.

`dotnet run tests/high-scores-smoke.cs` played rigid bodies in Chromium and the exported Linux program came to the same score. It refused a forged score, a wrong seed, an endless tick, a zip bomb and a stopped upload.

Only the Linux program and Chromium have been run. The phone host calls the same code but no run from a phone has been checked. A bot that plays by the rules still passes. None of the samples sends its scores.
