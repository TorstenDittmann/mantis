# Mantis roadmap

**In development.** A developer or coding agent should be able to create, test and inspect a C# game on a CPU, then export the same game for desktop and browser review. This roadmap covers the [first stable release](#release-decision) and the longer-term [high-end 3D plan](#high-end-3d).

**Engine first.** No Man’s Village migration is deferred until Mantis is production-ready. Use original games, generated data and redistributable fixtures. Game-specific adapters, imported game maps and external game servers are outside this roadmap.

## Where to start

The [developer beta checklist](beta.md) focuses on the first session with an installed SDK and an agent. It is a completed record, separate from the release and high-end 3D issues.

Roadmap items are GitHub issues labelled [`roadmap`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3Aroadmap) and collected in the [Mantis roadmap project](https://github.com/users/TorstenDittmann/projects/2), which shows them by status (todo, in progress, done) and area. Each issue title starts with the item's stable ID, such as `DEV-09` or `LIT-03`, so search by ID. The documents in [roadmap/](roadmap/) keep each area's goal, guidance and evidence requirements, and list their items' issues. Read the [latest handoffs](progress/README.md), pick an open issue and follow the [maintainer guide](maintainers.md). Parallel work is possible across areas. Issue counts describe checks of different sizes, so they cannot estimate release dates or percent readiness.

The first six areas (01–06, label `track: release`) define the release criteria. The next five (07–11, label `track: high-end 3d`) track high-end 3D development independently.

| Area | Label |
| --- | --- |
| [Agent workflow and replay](roadmap/01-agent-workflow.md) | [`area: agent workflow`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20agent%20workflow%22) |
| [Playable games and input](roadmap/02-gameplay.md) | [`area: gameplay`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20gameplay%22) |
| [Worlds and physics](roadmap/03-worlds.md) | [`area: worlds`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20worlds%22) |
| [Assets, animation and rendering](roadmap/04-assets.md) | [`area: assets`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20assets%22) |
| [Multiplayer](roadmap/05-networking.md) | [`area: networking`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20networking%22) |
| [Release qualification](roadmap/06-release.md) | [`area: release`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20release%22) |
| [High-end 3D rendering](roadmap/07-rendering.md) | [`area: rendering`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20rendering%22) |
| [3D asset production and agent tools](roadmap/08-production.md) | [`area: production`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20production%22) |
| [Environments and visual effects](roadmap/09-environments.md) | [`area: environments`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20environments%22) |
| [Characters, physics and gameplay systems](roadmap/10-characters.md) | [`area: characters`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20characters%22) |
| [Playable 3D showcases](roadmap/11-showcases.md) | [`area: showcases`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20showcases%22) |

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

## Track roadmap work

GitHub is the source of truth for status, so parallel branches never edit the same checklist lines. The documents here change only when an area's goal or guidance changes.

1. **Start.** Add the `in progress` label to the issue, or link a pull request to it. Mention the ID in the branch, commits and handoff.
2. **Partial progress.** Comment on the issue with what was demonstrated, the evidence links and what remains open. Keep the issue open.
3. **Done.** Close the issue only after its stated behavior passes, with a comment linking the regression test, reproducible benchmark or reviewable result. A pull request that fully satisfies it can say `Closes #N`. When work covers only part of an item, keep it open.
4. **New work.** Open an issue with the next free ID for the area in the title (`ID · Summary`), and the `roadmap`, area and track labels. Keep existing IDs stable so old handoffs remain useful.
5. **Regression.** Reopen the issue, note the failing command and keep the earlier evidence in the thread. A green build alone cannot qualify untested devices.

Record significant work as a new handoff file in [progress/](progress/README.md). `dotnet run tools/roadmap.cs -- --check` validates links and handoff names and rejects checkboxes in the roadmap documents.

## Release decision

Review the six release areas (01–06) against a single candidate revision. Preserve the CI results, platform measurements, package checksums, known limitations and upgrade results in the release record. An open release blocker keeps the engine in development. The high-end 3D areas (07–11) can progress across releases. Assess migration separately after readiness.
