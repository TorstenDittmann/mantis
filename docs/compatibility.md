# Reading older Mantis games and recordings

A game project is C# source. The SDK builds it against the current API. A trace has its own input format. The MCP client and server negotiate a protocol when they connect. These three versions can change independently.

## Identify the format

Run `mantis check --project DIR` on a trusted project. Read its `format` before creating inputs. Inspect an existing trace with `mantis inspect TRACE OBJECT --tick N` without building the game. The CLI reads a file or an archive directory.

| Source | How to identify it | Input at one tick |
| --- | --- | --- |
| Puzzle inside Mantis 0.4 and earlier | `scenario` is `locked-gate` with no `format`. Early files also omit `runId`. Only those versions read it. The puzzle is now [a project](../samples/LockedGate), so record it again. | A string, such as `"east"` |
| Project deriving from `Game` with `OnTick` | `format` is `mantis.game/1` | `"none"`, `"north"`, `"east"`, `"south"`, `"west"` or `"use"` |
| Project deriving from `CommandGame` with `OnCommand` | `format` is `mantis.game/2` | A [command object](commands.md) with axes and button edges, or `{}` for idle |
| Project deriving from `PartyGame` with `OnCommands` | `format` is `mantis.game/3` | [Commands of several players](split-screen.md#record-and-replay) and their seats, or `{}` for idle |
| Segmented project run | `manifest.json` has `layout` equal to `mantis.segments/1` and `summary.format` set to a supported project format | The input for that project format |

Both project formats are current. The [reader](../src/Mantis.Game/TraceData.cs) requires the declared format and 60 ticks per second. [Archives](../src/Mantis.Game/TraceArchive.cs) store checksums over exact segment bytes. Keep the directory intact and pass its path to the CLI. Use a single-file recording for browser review.

A replay supplied to `--replay` is a JSON array of positive, strictly increasing `tick` values and their `input` values. It has no version header. The chosen game determines the input type. A full trace additionally stores tick zero, state and ordered events. Use a replay array to rerun inputs and a trace to inspect the result.

## Upgrade a project and check behavior

1. Keep a copy of the trusted project source, assets, original SDK, input array, seed and verified trace. Record a baseline before upgrading when possible. Preserve the original exports if you need to compare visuals.
2. Select the [new tool or source checkout](projects.md#install-a-packaged-build). Check `MANTIS_ROOT` because it overrides the bundled SDK. Restart MCP with the intended executable. Build a clean copy of the original source without copying `bin/`, `obj/` or machine-local SDK paths. Keep `Game.csproj`, game classes and assets. Run `check` and resolve any compiler or resource errors.
3. Rerun the original inputs with the same seed and tick range. Write a new trace. `--verify` checks repeatability in the current build. `compare` checks the two timelines for the first difference in inputs, state, completion or ordered events. It ignores build and run IDs. Compare seeds and game titles separately.
4. If moving to `CommandGame`, define an explicit mapping from actions to gameplay commands. For example, one eastward tile step may require several ticks of movement. Test the intended results and keep the original recording. Changing only a format label cannot convert the inputs. Apply [save migrations](saves.md) separately.

Try the upgrade on the historical rescue game from the repository root in a POSIX shell with the [CLI built](../AGENTS.md#first-run).

```sh
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
fixtures=tests/fixtures/compatibility
work=$(mktemp -d)
cp -R "$fixtures/Rescue" "$work/"
dotnet "$cli" check --project "$work/Rescue"
dotnet "$cli" run --project "$work/Rescue" --seed 17 --replay "$fixtures/rescue.inputs.json" \
  --verify --expect-complete --save "$work/after.json"
dotnet "$cli" compare "$fixtures/rescue.trace.json" "$work/after.json"
```

Expect all three ducklings rescued at tick 14 and `equal` true. This short input array runs faster than the original project's default 210-tick route. A comparison exits 0 for equal behavior, 1 for a difference and 2 for an invalid recording or invocation. Use `inspect` and `step` around the first changed tick before accepting a new baseline.

## Negotiate MCP

Send `initialize` with the newest `protocolVersion` the client supports. The [server](../src/Mantis.Cli/Agent/AgentServer.cs) accepts `2024-11-05`, `2025-03-26`, `2025-06-18` and `2025-11-25`. For another requested version it proposes `2025-11-25`. Check the returned version. Disconnect if the client cannot speak it. Otherwise send `notifications/initialized` and discover tools with `tools/list`. An omitted protocol version produces JSON-RPC error `-32602`.

For successful tool calls all four versions include JSON text in `content[0].text`. The two most recent versions also return `structuredContent`. Check `isError` first. An error can contain a plain-text diagnostic. See the [agent workflow](agents.md) for launch arguments and artifact storage.

## Diagnose unsupported recordings

| Diagnostic | Action |
| --- | --- |
| `Unsupported trace format 'mantis.game/99'. Expected mantis.game/1, mantis.game/2 or mantis.game/3.` | Use a reader that supports the writer's format. Recover the input schedule from the original project or its tooling. |
| `Unsupported archive layout 'mantis.segments/5'. Expected mantis.segments/1.` | Open the archive with a compatible tool and export a supported recording. Preserve the original directory and hashes. |
| `Unsupported trace tick rate 120. Expected 60.` | Use a compatible simulation. Relabeling the rate changes the meaning of each tick. |
| `Wrong input format` during playback | Check the target game's `format`. The player verifies the title and input type before replaying the frames. |

## Historical fixtures

Run `dotnet run tests/compatibility-smoke.cs` after a Release CLI build. The [test](../tests/compatibility-smoke.cs) compiles temporary copies, replays the same inputs, compares historical and current frames, and exercises old and current MCP responses. It checks unsupported versions with disposable malformed headers. It requires no Git history, graphics device or old SDK installation.

The [fixtures](../tests/fixtures/compatibility) were produced from Git archives of these Mantis commits using .NET SDK 10.0.405 on Linux. Each historical CLI was built with `dotnet build src/Mantis.Cli -c Release`. The short `*.inputs.json` arrays were authored for this regression. The traces and segment bytes came from those historical binaries. Build IDs can vary by build environment and each project run generates a fresh ID.

| Historical source | Project and capture provenance |
| --- | --- |
| [6545d44](https://github.com/TorstenDittmann/mantis/commit/6545d44c71d4278e113fb630fa18c02fb08567bc) | Built-in `run locked-gate --replay gate.inputs.json --delay 1 --verify --expect-complete --trace` with stdout saved as `gate.trace.json`. The test checks that the CLI refuses it and names the version that reads it. |
| [5cdafb7](https://github.com/TorstenDittmann/mantis/commit/5cdafb700de2c33f700d3a7c71d548bdc9af8326) | `new Rescue` generated the checked-in C# files, project and manifest. Captured with `run --project Rescue --replay rescue.inputs.json --seed 17 --verify --expect-complete --save rescue.trace.json` |
| [8596202](https://github.com/TorstenDittmann/mantis/commit/859620213398be63891d42d9552bb26033e3a5a0) | As in that revision's `tests/trace-soak.py`, copied `templates/game/Game.csproj`, `templates/game/Assets` and `tests/trace-soak-fixture.cs` as `Endurance/Game.cs`. Ran `run --project Endurance --replay commands.inputs.json --seed -7 --verify` twice, once with `--save commands.trace.json` and once with `--segments segments`. |

These checks cover source compatibility and recorded behavior at the named revisions. Device bindings, rendered pixel identity, third-party dependencies and arbitrary compiled game binaries require separate tests.
