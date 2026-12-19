# Agent workflow and replay

[Roadmap](../roadmap.md) · [MCP tools](../agents.md) · [Command format](../commands.md) · [Checkpoints](../checkpoints.md)

**Goal.** A coding agent can change a game, reproduce a bad tick and produce evidence without a display or editor.

## Checklist

- [x] `DEV-01` Create a standalone game, edit its C# code and locate the first behavior change. [Project smoke test](../../tests/project-smoke.py)
- [x] `DEV-02` Bind MCP to the chosen project, isolate artifacts by run ID and preserve stdout framing after invalid input. [MCP regressions](../../tests/Mantis.Tests/AgentTests.cs)
- [x] `DEV-03` Preserve simultaneous inputs, precision and button edges through verification, seek and live takeover. [Command tests](../../tests/Mantis.Tests/CommandReplayTests.cs)
- [x] `DEV-04` Verify 216,000 ticks headlessly. Inspect the last change of a quiet object near the end of the archive. [One-hour soak](../../tests/trace-soak.py)
- [x] `DEV-05` Bound checkpoint memory, restore event order and keep live edits off the reference timeline. [Checkpoint tests](../../tests/Mantis.Tests/CheckpointTests.cs)
- [x] `DEV-06` Compare two runs, pin immutable evidence and replay a selected frame in a browser. [Review tests](../../tests/Mantis.Tests/ProjectReviewTests.cs) and [browser check](../../tests/project-web-smoke.py)
- [x] `DEV-07` Run a repeated edit, compile failure, repair and retry sequence over one MCP connection. Preserve the last successful trace and report the broken file and location. [Edit and retry](../../tests/agent-iteration-smoke.cs)
- [x] `DEV-08` On Linux, cancel an in-flight build and race two requests against the same project. Confirm no orphan child process, partial publication or mixed run IDs. [Two-agent test](../../tests/agent-cancel-smoke.py), [queue tests](../../tests/Mantis.Tests/ProjectInboxTests.cs) and [lock tests](../../tests/Mantis.Tests/ProjectLeaseTests.cs)
- [ ] `DEV-09` Measure cold build, warm edit, asset change and late seek on agreed fixtures. Store comparable baseline data and enforce budgets on a stable runner.
- [x] `DEV-10` Exercise the supported historical trace and project formats from checked-in fixtures. Document version negotiation, upgrade and unsupported-version diagnostics. [Compatibility guide](../compatibility.md) and [fixture replay](../../tests/compatibility-smoke.py)

## Next experiment

[The workflow benchmark](../iteration.md) measures first builds and warm edits in Duck Patrol, compares changed and cached asset preparation and inspects a quiet object at tick 215,999. The [budget tests](../../tests/iteration-budget.py) reject mismatched baselines and excessive noise. DEV-09 remains open until a stable runner produces a repeatable baseline and can enforce it. Keep shared CI timings informational.
