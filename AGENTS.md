# Working on Mantis

Mantis is an open-source C# game engine for developers and coding agents. The same gameplay code runs headlessly at a fixed 60 ticks per second, in a native desktop window and in a browser with WebGPU. Rendering follows the display's refresh rate, and every game [draws between ticks](docs/projects.md#smooth-motion-on-fast-displays). Changes should preserve the CPU-only workflow. The engine has no required editor.

## Start here

1. Read the current request and inspect `git status --short --branch` and `git log -5 --oneline`. Preserve changes from the user and other agents. Check the diff before touching a shared file.
2. Read the newest files in [docs/progress/](docs/progress/README.md) for the last handoffs (`ls docs/progress | tail`). Older ones are in the [progress log](docs/progress.md). Roadmap items are GitHub issues labelled `roadmap`, collected in the [Mantis roadmap project](https://github.com/users/TorstenDittmann/projects/2). The [maintainer guide](docs/maintainers.md#track-roadmap-work) explains the areas and labels. When continuing independently, pick one open issue with a testable outcome. Mention its ID in the branch and handoff.
3. Use the [maintainer guide](docs/maintainers.md) to find the implementation, relevant tests and reproduction steps. [MCP usage](docs/agents.md) is for agents operating games through the engine.
4. **Keep development in Mantis.** No Man’s Village migration waits until Mantis is production-ready. Use original examples and synthetic fixtures. Do not use another game's maps, server or repository as a test dependency.

## First run

Use the repository root and a .NET 11 SDK compatible with [global.json](global.json). [mise](https://mise.jdx.dev) installs every pinned tool from [mise.toml](mise.toml): the .NET SDK, Python, Bun and the naga shader translator. `mise run setup` adds the wasm-tools workload and Pillow in `.venv`, which the CLI uses to convert JPEG and palette PNG textures. A .NET SDK installed another way works too. The CPU path needs no display, GPU or browser. The first restore needs NuGet access or a populated package cache.

```sh
mise install
mise run setup
dotnet --version
dotnet build -c Release
dotnet test -c Release --no-build
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Outpost --verify --expect-complete
dotnet run tools/roadmap.cs -- --check
```

Outpost should finish at tick 270 with `verified`, `completed` and `succeeded` true. If working on a machine without Python, the .NET commands still work. To iterate on simulation only, build `src/Mantis.Cli` in Release and run a project. Use the full solution for the unit suite.

## Agent-authored 3D models

Prefer [Sculta-Pipe](docs/sculta.md) for new procedural hard-surface props. Keep the text source and recipe under `Art/`. Export a GLB with the agent's modeling tools or opt into the pinned source adapter through `prepare`. Use `check` for part names and `audit` for camera geometry. [Astrolabe](samples/Astrolabe) demonstrates a named hierarchy, pivot animation, a repeatable CPU run and a browser review. Existing GLB, OBJ, VOX and rig workflows remain available. Ordinary engine builds and games with prepared assets need no modeler. For samples shipping paired Sculta sources and GLBs, follow the [sample regeneration guide](docs/sculta.md#edit-a-sample-model). Run `dotnet run tools/sample_models.cs -- --project Outpost --write` with the edited directory name, then `dotnet run tools/sample_models.cs -- --check` before committing.

## Engineering rules

- Change the source in `src/` or `templates/`. Generated projects under `obj/mantis/`, packages, local SDK copies and review outputs get replaced. Keep generated builds out of Git.
- Gameplay belongs in reset and tick methods. Use seeded state, explicit inputs and ordered events. Draw, audio, wall clocks, network arrival times and local profiles must not silently change a replay. Keep legacy inputs and traces readable.
- A CLI or MCP change usually touches argument parsing, the project dispatcher, MCP schema, a test and the [agent guide](docs/agents.md). Keep machine-readable stdout clean. Only build and run trusted game projects.
- The desktop and browser hosts share one C# WebGPU renderer in `src/Mantis.Graphics`. A rendering change still needs coverage on the desktop and in the browser. Test the actual browser export. A normal solution build skips WebAssembly and independent game projects. A software renderer can establish correctness but cannot qualify hardware performance.
- Write new test and tool scripts as single-file C# apps run with `dotnet run`, not Python. Browser and pixel tests use the [test support library](tests/Support). Only code that runs inside Blender stays Python. See the [migration handoff](docs/progress/2026-12-19-csharp-scripts.md).
- Do not add a feature, sample or check to a list that other branches edit too. A check names its CI job at the top of its own file, a sample has its own file in `tests/Examples`, and an area of the engine has its own file in [docs/areas](docs/areas). See [select tests](docs/maintainers.md#select-tests-by-change) and [add a sample](docs/maintainers.md#add-a-sample). In the lists of `README.md` and `docs/README.md`, keep the empty line between entries and put a new entry beside a related one, not at the end.
- Keep the installed SDK usable. Check [the package file list](src/Mantis.Cli/Mantis.Cli.csproj) when adding a module, nested directory, shader or host file. Preserve license notices and record the source and license of redistributed assets.

## Finish the change

- Run the focused regression, the Release suite and the relevant [integration checks](docs/maintainers.md#select-tests-by-change). Record failures and untested platforms explicitly.
- Update the matching roadmap issue, not a Markdown checklist: comment with partial progress and evidence, or close it only after its stated behavior passes, linking the evidence (a PR can say `Closes #N`). See [tracking roadmap work](docs/maintainers.md#track-roadmap-work). For a material milestone, add a concise handoff as a new file in [docs/progress/](docs/progress/README.md) named `YYYY-MM-DD-topic.md`. Never edit [progress.md](docs/progress.md) for this, because parallel branches conflict there. Run `dotnet run tools/roadmap.cs -- --check` to validate links and handoff names.
- Review `git diff --check`, `git diff --cached --check` and `git status --short`. Keep local paths, credentials, generated exports and unrelated changes out of commits. Follow the current task's authorization for commits, pushes and publication.
