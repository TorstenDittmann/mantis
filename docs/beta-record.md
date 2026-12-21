# Mantis 0.4.0-beta.1 test record

[Beta checklist](beta.md) · [Install](beta-start.md) · [Upgrade and roll back](beta-compatibility.md#upgrade-from-dev20) · [Feedback](beta-feedback.md)

The tested download is an unsigned developer kit for Linux x64, .NET 10, project MCP and WebGL 2 review. The kit predates this record. Rebuild the exact source commit to reproduce the hashes. A new merge commit changes the source identity even if the engine code stays the same.

| Item | Value |
| --- | --- |
| Source | [fd495ae](https://github.com/TorstenDittmann/mantis/commit/fd495ae393557817cc401737b13c940d79aabc3d) |
| SDK and build OS | .NET SDK 10.0.405 on Debian 13 x64 |
| Kit | `Mantis-0.4.0-beta.1.zip`, 783,821 bytes |
| ZIP SHA-256 | `bb61d8707d80cfb7a83032389f7acb07fcccf87e52982b5839ce5e17b5ee0c09` |
| Mantis.Cli.Local 0.4.0-beta.1 SHA-256 | `641d77b378daf0a6219490dac6052171960747dfb39fd468993ea0fc29504b4d` |

Start from a checkout containing the source commit. Use a fresh destination and the SDK above.

```sh
python3 tools/reproduce_sdk.py fd495ae393557817cc401737b13c940d79aabc3d artifacts/beta-rebuild --emit-release
python3 tools/beta_kit.py artifacts/beta-rebuild artifacts/kits
(cd artifacts/kits && sha256sum -c *.zip.sha256)
```

The two isolated builds differed only in ZIP dates. Normalizing those fields produced identical packages. The [maintainer guide](maintainers.md#developer-beta) lists installation, review and recovery tests. The six commands in the [kit guide](beta-start.md#install-the-local-tool) ran from a clean extraction with an empty package cache. The tool and both doctor reports returned the expected version.

## Independent first session

A fresh coding agent received the ZIP and checksum in a separate directory on the same Linux machine. It had no engine checkout context. The environment supplied .NET 10, cached WebAssembly dependencies, Python and Chromium. The agent used a local stdio client, the packaged guide and the game's generated AGENTS.md. No human onboarding test was performed.

Both doctor checks passed. The agent negotiated MCP 2025-11-25 and kept a single server running. From checksum verification to the first verified result took about 171 seconds, including 123.78 seconds for a cold check. Editing RescueRange and verifying again took 22.37 seconds. Both seed 17 runs ended at tick 210. At tick 15 the boat was two cells from duck-1. Raising the range from one to two turned the same rescue input into a success, moving the first rescue from tick 45 to tick 15.

Web export took 65.4 seconds and produced 5,153,967 bytes in 28 files. The agent served the result on loopback, opened tick 15 in Chromium 156, took control, switched to 3D and finished the game. All 16 WebAssembly responses had the expected media type. No browser errors or undocumented workarounds were reported. The main friction was a silent wait during the cold check. See the [MCP setup notes](agents.md#first-session-with-the-beta).

## Automated checks

- Linux passed 639 Release tests with Pillow. The [agent test](../tests/agent-iteration-smoke.cs) deliberately failed with CS0103 at Game.cs(32,37) and preserved the original recording byte for byte. It matched tick 15 in Chromium 156 with SwiftShader, then took control offline.
- The [upgrade test](../tests/sdk-upgrade.cs) stopped a build, damaged a generated SDK file and recovered. All 211 states matched after upgrade and again after rollback to dev.20. The two CI runs also checked dev.1. Both web and desktop packaging preserved license notices.
- [Source headless](https://github.com/TorstenDittmann/mantis/actions/runs/50158200687) · [Source visuals](https://github.com/TorstenDittmann/mantis/actions/runs/50158200642) · [Test merge headless](https://github.com/TorstenDittmann/mantis/actions/runs/50158275565) · [Test merge visuals](https://github.com/TorstenDittmann/mantis/actions/runs/50158275600)

## Performance and limitations

The [iteration benchmark](iteration.md) started a new CLI for each operation. Each environment ran one warmup and one measured trial. The source and test merge jobs used separate GitHub runners. The local worker was also compiling games in parallel.

| Environment | First build and verification | Unchanged run | Edited run | Inspect tick 215999 |
| --- | ---: | ---: | ---: | ---: |
| [Source CI](https://github.com/TorstenDittmann/mantis/actions/runs/50158200687/job/154673699638) | 7.19 s | 2.86 s | 4.80 s | 104 ms |
| [Test merge CI](https://github.com/TorstenDittmann/mantis/actions/runs/50158275565/job/154673965463) | 6.50 s | 2.74 s | 4.72 s | 93 ms |
| Local shared worker | 36.52 s | 16.61 s | 83.11 s | 1,087 ms |

These are single observations. No performance threshold was evaluated. Long builds can be silent during an MCP request. Allow for a cold compile when setting timeouts. Progress reporting for long builds and measurement on a fixed runner remain useful follow-ups. Desktop hardware, GPU frame times, device memory, audio and physical controller support still need [release qualification](releases.md#release-criteria).
