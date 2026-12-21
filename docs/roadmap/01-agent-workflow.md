# Agent workflow and replay

[Roadmap](../roadmap.md) · [MCP tools](../agents.md) · [Command format](../commands.md) · [Checkpoints](../checkpoints.md)

**Goal.** A coding agent can change a game, reproduce a bad tick and produce evidence without a display or editor.

## Issues

[`DEV-01`](https://github.com/TorstenDittmann/mantis/issues/182) · [`DEV-02`](https://github.com/TorstenDittmann/mantis/issues/183) · [`DEV-03`](https://github.com/TorstenDittmann/mantis/issues/184) · [`DEV-04`](https://github.com/TorstenDittmann/mantis/issues/185) · [`DEV-05`](https://github.com/TorstenDittmann/mantis/issues/187) · [`DEV-06`](https://github.com/TorstenDittmann/mantis/issues/188) · [`DEV-07`](https://github.com/TorstenDittmann/mantis/issues/189) · [`DEV-08`](https://github.com/TorstenDittmann/mantis/issues/190) · [`DEV-09`](https://github.com/TorstenDittmann/mantis/issues/191) · [`DEV-10`](https://github.com/TorstenDittmann/mantis/issues/192)

## Next experiment

[The workflow benchmark](../iteration.md) measures first builds and warm edits in Duck Patrol, compares changed and cached asset preparation and inspects a quiet object at tick 215,999. The [budget tests](../../tests/iteration-budget.cs) reject mismatched baselines and excessive noise. DEV-09 remains open until a stable runner produces a repeatable baseline and can enforce it. Keep shared CI timings informational.
