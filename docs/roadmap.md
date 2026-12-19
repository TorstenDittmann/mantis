# Mantis roadmap

**In development.** A developer or coding agent should be able to create, test and inspect a C# game on a CPU, then export the same game for desktop and browser review. This roadmap covers the [first stable release](#release-decision) and the longer-term [high-end 3D plan](#high-end-3d).

**Engine first.** No Man’s Village migration is deferred until Mantis is production-ready. Use original games, generated data and redistributable fixtures. Game-specific adapters, imported game maps and external game servers are outside this roadmap.

## Where to start

The [developer beta checklist](beta.md) focuses on the first session with an installed SDK and an agent. Its checklist is separate from the stable release and high-end 3D totals.

Read the [latest handoffs](progress/README.md), choose a checklist below and follow the [maintainer guide](maintainers.md). The first open item in each checklist is a suggested next step. Parallel work is possible across areas. The counts describe checks of different sizes, so they cannot estimate release dates or percent readiness.

The first six checklists (01–06) define the release criteria. The next five (07–11) track high-end 3D development independently. The table reports the two subtotals separately and includes both in the final total.

<!-- progress:start -->

| Area | Verified | Open | First open item |
| --- | ---: | ---: | --- |
| [Agent workflow and replay](roadmap/01-agent-workflow.md) | 9 | 1 | `DEV-09` |
| [Playable games and input](roadmap/02-gameplay.md) | 10 | 1 | `PLAY-10` |
| [Worlds and physics](roadmap/03-worlds.md) | 9 | 0 | — |
| [Assets, animation and rendering](roadmap/04-assets.md) | 7 | 1 | `ART-08` |
| [Multiplayer](roadmap/05-networking.md) | 7 | 0 | — |
| [Release qualification](roadmap/06-release.md) | 6 | 2 | `REL-06` |
| **Release criteria** | **48** | **5** | |
| [High-end 3D rendering](roadmap/07-rendering.md) | 14 | 11 | `LIT-02` |
| [3D asset production and agent tools](roadmap/08-production.md) | 11 | 2 | `IMPORT-04` |
| [Environments and visual effects](roadmap/09-environments.md) | 2 | 10 | `ENV-01` |
| [Characters, physics and gameplay systems](roadmap/10-characters.md) | 1 | 18 | `ANIM-02` |
| [Playable 3D showcases](roadmap/11-showcases.md) | 0 | 7 | `SHOW-01` |
| **High-end 3D** | **28** | **48** | |
| **Total** | **76** | **53** | |

<!-- progress:end -->

## High-end 3D

**Long-term objective.** Make it practical for a small team working through C#, the CLI and MCP to create games with AAA-quality 3D visuals. Start with [The Courtyard](roadmap/11-showcases.md#the-courtyard), a small playable European square. Make the same materials, lighting and animation tools work across all seven showcases.

| Priority | Work | First evidence |
| --- | --- | --- |
| Critical | [Rendering foundations](roadmap/07-rendering.md#first-playable-courtyard) and [production tools](roadmap/08-production.md) | Import a detailed door, inspect PBR materials, light the courtyard and profile the frame. |
| High | [Lighting and shadows](roadmap/07-rendering.md#materials-lighting-and-shadows), [post-processing](roadmap/07-rendering.md#image-quality-in-motion) and [dense worlds](roadmap/07-rendering.md#dense-worlds) | Capture stable shadows and reflections in motion. Stream a district without losing detail or exceeding memory budgets. |
| High | [Terrain, weather and VFX](roadmap/09-environments.md) and [characters, physics, AI, audio and cinematics](roadmap/10-characters.md) | Traverse changing terrain, animate a character and capture the response to destruction. |
| Medium | [Advanced water](roadmap/09-environments.md#water) | Cross the waterline and replay a boat in waves. |
| Research | [Virtualized geometry, ray tracing and temporal reconstruction](roadmap/07-rendering.md#long-term-experiments) | Compare each prototype against the established renderer on the same hardware. |

### Quality tiers

These are proposed profiles and performance targets. Measure both image quality and frame times on agreed reference devices before claiming support.

| Tier | Intended use | Visual budget | Target |
| --- | --- | --- | --- |
| Review | Browser exports and agent iteration | Simplified lighting, basic shadows, environment reflections, limited volumetrics and reduced geometry | Measure startup, transfer size and time to a usable preview. |
| Standard | Gaming PCs | Full PBR, baked and dynamic lights, cascaded shadows, probes, screen-space reflections, moderate volumetrics and full scene detail | Native 1080p at 120 FPS, p95 ≤ 8.33 ms |
| Cinematic | High-end hardware | Advanced materials, dynamic global illumination, detailed shadows, dense volumetrics, maximum geometry detail and optional ray tracing | 1440p output at 60 FPS, p95 ≤ 16.67 ms. Report internal resolution. |

Keep CPU-only simulation independent of all three profiles. A browser preview can use explicit visual fallbacks while native rendering evolves. Compare gameplay outcomes across hosts, and compare each tier’s images against its own references. Software rendering can validate visual behavior. Performance qualification needs physical GPUs.

## How to update a checklist

Keep the checklists as the source of truth. Give each area file a unique two-digit number followed by a hyphen. For example, the agent workflow file contains entries in this form.

```md
- [x] `DEV-07` Recover from a compiler error in one MCP session. [Regression](../tests/agent-iteration-smoke.cs)
- [ ] `DEV-09` Measure cold builds, warm edits, asset changes and late seeks.
```

1. Keep each item on one line with a stable ID. Use `- [ ]` for open work and `- [x]` for demonstrated behavior. When work is partially complete, check only the demonstrated part and leave the remainder open. Keep existing IDs stable so old handoffs remain useful.
2. Link each completed item to a regression test, reproducible benchmark or reviewable result. For open work, state what another agent should observe when it passes. Put blockers and the next experiment below the checklist.
3. Record significant work as a new handoff file in [progress/](progress/README.md). Use `dotnet run tools/roadmap.cs -- --write` from the root to refresh this table and `dotnet run tools/roadmap.cs -- --check` to catch stale totals, malformed items, missing evidence links and missing local files. The tool never changes a checkbox.
4. A regression reopens its item. Note the failing command and preserve the earlier evidence in the log. A green build alone cannot qualify untested devices.

## Release decision

Review the six release checklists (01–06) against a single candidate revision. Preserve the CI results, platform measurements, package checksums, known limitations and upgrade results in the release record. An open release blocker keeps the engine in development. The high-end 3D checklists (07–11) can progress across releases. Assess migration separately after readiness.
