# Working with Mantis through MCP

Use a trusted checkout. The development client can build and run the desktop and browser projects. The game executables and exported site do not start the server.

## Start the server

Build from the repository root with `dotnet build src/Mantis.Cli -c Release`. Point a local MCP client at the resulting DLL. For Codex, a configuration entry looks like this. Replace the example directory with the absolute checkout path.

```toml
[mcp_servers.mantis]
command = "dotnet"
args = ["/path/to/mantis/src/Mantis.Cli/bin/Release/net10.0/mantis.dll", "mcp"]
cwd = "/path/to/mantis"
```

The transport is newline-delimited JSON-RPC over stdio. A client initializes the session and calls `tools/list` to obtain input schemas. The process listens on no network ports. Diagnostics go to stderr. Rebuild and restart the server after changing game code. The stored run IDs remain usable.

To install an optional project-local tool, run these commands once. This development package is built locally and the manifest is ignored by Git. Use the DLL while changing source frequently to avoid running a cached package.

```sh
dotnet pack src/Mantis.Cli -c Release -o artifacts/packages
dotnet tool install --local --source artifacts/packages Mantis.Cli.Local --prerelease
dotnet tool run mantis run --until 165 --json
```

## Example investigation

Give the agent this task.

> Record the locked-gate replay with delays of 15 and 30 ticks. Identify when the behavior first changes. Explain why the player is blocked on tick 165. Make a comparison at that tick and attach native captures and a playable build where available.

1. Call `run` with `{"verify":true,"expectComplete":true}`, then again with `{"delay":30,"verify":true}`. Save each returned `runId` as A and B.
2. Call `compare` with `{"before":"A","after":"B"}`. The schedule changes at tick 150. Call `inspect` with `{"runId":"B","tick":165,"objectId":"gate"}` to see the rejection and opening tick.
3. Call `review` with `{"before":"A","after":"B","tick":165}`. This already produces a review on a CPU-only machine with no graphics libraries.
4. For native evidence, call `capture` for each ID with `{"runId":"A","tick":165,"view":"3d","includeImage":true}`. Each result includes a `captureId`. Inline PNGs are optional.
5. Call `export_web` with `{}`. Add `webId`, `beforeCaptureId` and `afterCaptureId` to the previous `review` arguments. The review returns the directory, stable relative URL and pinned relative URL. Serve only that review directory over HTTP for interactive playback.
6. Use `benchmark` with `{"actors":100}` or `{"actors":1000}` for a quick headless measurement.

Substitute the actual IDs for A and B. The server stores traces, image receipts, standalone builds and review pages under `artifacts/agent/`. Run and capture identifiers are random. Review file names use hashes of their contents. Inputs may come from a workspace-relative JSON file. Path traversal and symlinked MCP paths are rejected.

## Replay rules

Each input has a positive integer tick and exactly one action. Use `north`, `east`, `south`, `west`, `use` or `none`. Entries must be strictly increasing. Missing ticks simulate idle time. Here is a minimal success case with the default 15-tick delay.

```json
[
  {"tick":1,"input":"south"},
  {"tick":2,"input":"north"},
  {"tick":3,"input":"use"},
  {"tick":18,"input":"east"},
  {"tick":19,"input":"east"},
  {"tick":20,"input":"east"}
]
```

- `--replay FILE` selects an input array. `--until N` stops at that tick or completion. It defaults to the last input. The CLI limits recordings to 36,000 ticks.
- `--stop gate-opened` stops after processing all events on the matching tick. A missing event fails the expectation. Use `--verify` to compare two executions, and `--expect-complete` to require reaching the exit.
- `--json` emits a summary including up to 16 recent events. `--trace` includes every tick from zero. `--save PATH` writes a complete trace to a new file, independently of terminal output.
- `inspect TRACE OBJECT --tick N` accepts `player`, `gate`, `key`, `wall` or `exit`. `compare A B` locates the first different input, state field, ordered event or trace length. Build and run IDs do not affect comparison.
- CLI exit codes are 0 for success, 1 for a difference or failed expectation and 2 for invalid input or a host error. The MCP comparison returns differences as ordinary results.

Keep the PNG and its `.png.json` receipt together. The reviewer checks tick, camera, state, build and run identity before including the capture. A different tick uses a state diagram. Never treat a diagram or a missing capture as evidence that the renderer passed.
