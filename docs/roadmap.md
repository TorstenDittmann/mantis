# Mantis roadmap

**In development.** A developer or coding agent should be able to create, test and inspect a C# game on a CPU, then export the same game for desktop and browser review. This page tracks the work required for a stable release.

**Engine first.** No Man’s Village migration is deferred until Mantis is production-ready. Use original games, generated data and redistributable fixtures. Game-specific adapters, imported game maps and external game servers are outside this roadmap.

## Where to start

Read the [latest handoff](progress.md), choose a checklist below and follow the [maintainer guide](maintainers.md). The first open item in each checklist is a suggested next step. Parallel work is possible across areas. The counts describe checks of different sizes, so they cannot estimate release dates or percent readiness.

<!-- progress:start -->

| Area | Verified | Open | First open item |
| --- | ---: | ---: | --- |
| [Agent workflow and replay](roadmap/01-agent-workflow.md) | 7 | 3 | `DEV-08` |
| [Playable games and input](roadmap/02-gameplay.md) | 6 | 4 | `PLAY-07` |
| [Worlds and physics](roadmap/03-worlds.md) | 5 | 4 | `WORLD-06` |
| [Assets, animation and rendering](roadmap/04-assets.md) | 6 | 2 | `ART-07` |
| [Multiplayer](roadmap/05-networking.md) | 4 | 3 | `NET-05` |
| [Release qualification](roadmap/06-release.md) | 4 | 4 | `REL-05` |
| **Total** | **32** | **20** | |

<!-- progress:end -->

## How to update a checklist

Keep the checklists as the source of truth. For example, the agent workflow file contains entries in this form.

```md
- [x] `DEV-07` Recover from a compiler error in one MCP session. [Regression](../../tests/agent-iteration-smoke.py)
- [ ] `DEV-08` Cancel a build without leaving child processes or partial traces.
```

1. Keep each item on one line with a stable ID. Use `- [ ]` for open work and `- [x]` for demonstrated behavior. When work is partially complete, check only the demonstrated part and leave the remainder open. Keep existing IDs stable so old handoffs remain useful.
2. Link each completed item to a regression test, reproducible benchmark or reviewable result. For open work, state what another agent should observe when it passes. Put blockers and the next experiment below the checklist.
3. Record significant work in [progress.md](progress.md). Use `python3 tools/roadmap.py --write` from the root to refresh this table and `python3 tools/roadmap.py --check` to catch stale totals, malformed items, missing evidence links and missing local files. The tool never changes a checkbox.
4. A regression reopens its item. Note the failing command and preserve the earlier evidence in the log. A green build alone cannot qualify untested devices.

## Release decision

Review all six checklists against a single candidate revision. Preserve the CI results, platform measurements, package checksums, known limitations and upgrade results in the release record. An open release blocker keeps the engine in development. Assess migration separately after readiness.
