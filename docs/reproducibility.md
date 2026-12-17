# Rebuild the development SDK

Use this check for the package portion of [REL-07](roadmap/06-release.md). It runs MSBuild from the specified local Git revision, so choose a trusted commit or tag. On Linux use Git, Python 3.12 or newer and a .NET 10 SDK compatible with the revision's `global.json`. Choose a new output directory.

```sh
python3 -B tests/reproducibility.py
python3 tools/reproduce_sdk.py 981c81a artifacts/rebuild
(cd artifacts/rebuild && sha256sum -c SHA256SUMS)
```

The [checker](../tools/reproduce_sdk.py) resolves the revision once and extracts two Git archives into different paths outside the checkout. Each Release pack gets its own home and empty package cache, with external NuGet sources and compiler servers disabled. It sets `SourceRevisionId` to the full commit, maps absolute source paths to `/_` in compiler output, and enables deterministic builds and NuGet timestamps. Neither package is rewritten.

## Read the result

The checker accepts byte-identical packages or proven ZIP timestamp differences only. Both package names must match and the package must declare MIT and contain the exact source license. Keep both packages under `a/` and `b/`, plus `SHA256SUMS` and `report.json`. The checksums verify each file against the recorded digest. The report compares the builds to each other.

- `builds` records each package's SHA-256 and every uncompressed member's SHA-256. The payload digest hashes the compact UTF-8 JSON map of sorted member names to hashes.
- `payloadChanges` lists differing members with before and after hashes. A missing member has a null hash. All files count, including DLLs, PDBs, templates and NuGet metadata.
- `identical` compares package names and raw hashes. `timestampOnly` requires identical member contents and identical `timestampMaskedSha256` values. The checker verifies that the local and central ZIP headers agree, then masks only the four DOS time and date bytes in each header in memory. Changes to order, comments, permissions, compression or any other bytes fail the check. Inspect `zipChanges` to diagnose differences.
- `notices` records the packaged MIT license, declared .NET framework, tool dependencies and SDL package versions. It lists the notice paths declared by the desktop and web export projects. These are export rules. Use the [installed SDK test](../tests/sdk-smoke.py) with `--desktop --web` to verify the actual exported files.

## Development trial

Two Linux x64 builds of `981c81a8a9befdd28fc8d1e8923c9539eda58eea` with .NET SDK 10.0.405 produced `Mantis.Cli.Local.0.4.0-dev.4.nupkg`. All 112 members matched. NuGet stamped each package with its pack time despite `DeterministicTimestamp=true`. The 224 differing bytes were confined to paired ZIP timestamps.

| SHA-256 input | Digest |
| --- | --- |
| Original A | `9f5534e800afea79f17e7b5af4f358a12c0f095a5e73a816ecc71b33583c7419` |
| Original B | `b29e77cfcee6d78aa10f2f96878d75367e3705f5d479b417f71a951b7703318e` |
| Both with dates masked | `8b394316039f8952f3e0813b25ba64bcaaf9586b13d88766b51250c97e834e46` |
| Both payloads | `6212f512147a30b3ae0c71bd5204293f60b10ebfdc2911c9dc6fcb9f4e4706ac` |

That revision includes a platform-specific .NET apphost for the benchmark executable. For a release candidate, repeat with the approved tag and the same SDK patch, OS and architecture. Include the report alongside [installation](projects.md#install-a-packaged-build) and [upgrade](upgrades.md) results, notices and migration notes in the candidate record. This check neither creates a tag nor publishes a package.
