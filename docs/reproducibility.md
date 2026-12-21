# Rebuild the development SDK

Use this check for the package portion of [REL-07](releases.md#release-criteria). It runs MSBuild from the specified local Git revision, so choose a trusted commit or tag. On Linux use Git and a .NET 11 SDK compatible with the revision's `global.json`. Choose a new output directory.

```sh
dotnet run tests/reproducibility.cs
dotnet run tools/reproduce_sdk.cs -- 981c81a artifacts/rebuild
(cd artifacts/rebuild && sha256sum -c SHA256SUMS)
```

The [checker](../tools/reproduce_sdk.cs) resolves the revision once and extracts two Git archives into different paths outside the checkout. Each Release pack gets its own home and empty package cache, with external NuGet sources and compiler servers disabled. It sets `SourceRevisionId` to the full commit, maps absolute source paths to `/_` in compiler output, and enables deterministic builds and NuGet timestamps. Both original packages remain untouched.

## Produce a normalized SDK for distribution

Use `--emit-release` when preparing a candidate. Replace the example commit with the approved local tag, keep the same SDK patch, OS and architecture, and use a fresh output directory.

```sh
dotnet run tools/reproduce_sdk.cs -- 7f4fb3c artifacts/candidate --emit-release
(cd artifacts/candidate && sha256sum -c SHA256SUMS)
(cd artifacts/candidate/release && sha256sum -c SHA256SUMS)
```

The output directory keeps the raw comparison evidence. The `release/` subdirectory contains the versioned `.nupkg` for distribution and a standalone `SHA256SUMS`. Use that subdirectory as the feed for [installation testing](projects.md#install-a-packaged-build). Keep the report and raw checksums with the release record.

The extra step runs only after the raw comparison and license checks pass. It accepts unsigned `Mantis.Cli.Local` tool packages with matching filename, version and source commit. It rejects NuGet signatures, encrypted entries and ambiguous member names. It sets the DOS timestamps in every local and central header to **2000-01-01 00:00:00** in two independent copies. This changes no compression streams, ordering, file modes or payload bytes. Both copies must match byte for byte. The checker reopens the staged package, verifies its member hashes and compares every byte outside the timestamps via the masked digest before placing it in `release/`.

`report.json` retains the raw `identical` and `timestampOnly` results. Its optional `release` object records the normalized package's name, date, SHA-256, masked digest and payload digest. A successful repack does not establish that `dotnet pack` emitted identical bytes. A future signing step would change the distribution digest and require its own verification.

## Investigate a checksum mismatch

Use a trusted, independently rebuilt `release/` directory as the reference. The second path is the downloaded package. This command does no build, extraction or installation.

```sh
dotnet run tools/reproduce_sdk.cs -- --verify artifacts/candidate/release downloads/Mantis.Cli.Local.0.4.0-dev.7.nupkg
```

| Exit | Meaning |
| --- | --- |
| 0 | The trusted checksum file agrees with its package, and the candidate filename and SHA-256 match exactly. |
| 1 | The candidate differs. Compare `expectedFile`, `actualFile` and hashes in the JSON output. Inspect `payloadChanges` for changed, missing or added files and `zipChanges` for packaging differences. Even `timestampOnly: true` fails this check. |
| 2 | Check the arguments, files and trusted reference. A corrupt reference checksum requires a fresh trusted rebuild. |

A corrupt candidate or one beyond the diagnostic limits (64 MiB archive, 4,096 entries or 128 MiB expanded) can report `diagnosticError` instead of a member comparison. The checksum mismatch still fails. A checksum obtained from the same untrusted source as a package cannot establish its origin.

## Read the result

The checker accepts byte-identical packages or proven ZIP timestamp differences only. Both package names must match and the package must declare MIT and contain the exact source license. Keep both packages under `a/` and `b/`, plus `SHA256SUMS` and `report.json`. The checksums verify each file against the recorded digest. The report compares the builds to each other.

- `builds` records each package's SHA-256 and every uncompressed member's SHA-256. The payload digest hashes the compact UTF-8 JSON map of sorted member names to hashes.
- `payloadChanges` lists differing members with before and after hashes. A missing member has a null hash. All files count, including DLLs, PDBs, templates and NuGet metadata.
- `identical` compares package names and raw hashes. `timestampOnly` requires identical member contents and identical `timestampMaskedSha256` values. The checker verifies that the local and central ZIP headers agree, then masks only the four DOS time and date bytes in each header in memory. Changes to order, comments, permissions, compression or any other bytes fail the check. Inspect `zipChanges` to diagnose differences.
- `notices` records the packaged MIT license, declared .NET framework, tool dependencies and native library versions. It lists the notice paths declared by the desktop and web export projects. These are export rules. Use the [installed SDK test](../tests/sdk-smoke.cs) with `--desktop --web` to verify the actual exported files.

## Development trial

Two Linux x64 builds of `981c81a8a9befdd28fc8d1e8923c9539eda58eea` with .NET SDK 10.0.405 produced `Mantis.Cli.Local.0.4.0-dev.4.nupkg`. All 112 members matched. NuGet stamped each package with its pack time despite `DeterministicTimestamp=true`. The 224 differing bytes were confined to paired ZIP timestamps.

| SHA-256 input | Digest |
| --- | --- |
| Original A | `9f5534e800afea79f17e7b5af4f358a12c0f095a5e73a816ecc71b33583c7419` |
| Original B | `b29e77cfcee6d78aa10f2f96878d75367e3705f5d479b417f71a951b7703318e` |
| Both with dates masked | `8b394316039f8952f3e0813b25ba64bcaaf9586b13d88766b51250c97e834e46` |
| Both payloads | `6212f512147a30b3ae0c71bd5204293f60b10ebfdc2911c9dc6fcb9f4e4706ac` |

A separate normalization trial used two previously built `Mantis.Cli.Local.0.4.0-dev.7.nupkg` files from `7f4fb3c7cd1a7a1cdb6751f06d3f3d32aad3e403` on Linux x64 with .NET SDK 10.0.405. Their raw hashes differed. Both normalized copies had SHA-256 `c5252d1cfc6b27bb6dbefb7b0a4538c8ba9e511021fffb1992d01d9c8f27c90a` with all 130 member hashes preserved. This trial covered repacking and checksum verification only.

That revision includes a platform-specific .NET apphost for the benchmark executable. For a release candidate, repeat with the approved tag and the same SDK patch, OS and architecture. Include the report alongside [installation](projects.md#install-a-packaged-build) and [upgrade](upgrades.md) results, notices and migration notes in the candidate record. This check neither creates a tag nor publishes a package.
