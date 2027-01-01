# Mantis 0.4.0-beta.2 release record

[GitHub prerelease](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.2) · [Tagged workflow](https://github.com/TorstenDittmann/mantis/actions/runs/50167718063) · [Installation](../install.md) · [Upgrade and rollback](../upgrades.md) · [Release checklist](../releases.md#release-criteria)

The annotated tag `v0.4.0-beta.2` resolves to [9754819f90648acb2615de0fc0de20ffe123b12a](https://github.com/TorstenDittmann/mantis/commit/9754819f90648acb2615de0fc0de20ffe123b12a). This unsigned developer beta is the first published kit from the release workflow. The beta.1 tag remains unchanged. Its [onboarding trial](2026-12-17-beta-1-record.md) is a separate record.

## Distribution

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| Mantis-0.4.0-beta.2.zip | 783838 | `459da897495b4bfd67367523efe8d4bdcc4322a73de43f0b6549cf1de36e7ad8` |
| Mantis-0.4.0-beta.2.zip.sha256 | 90 | `355d9b6a8b53fcce57b418597ecf4b851b14d0aa082e202415d62f78417307ea` |
| Mantis.Cli.Local.0.4.0-beta.2.nupkg inside the kit | 767780 | `47ffefb7a9ee4e7a60ef3b7b357e2a200a51746baae4704a5e148958e6b25b0d` |

All 11 jobs passed. The tag build tested the extracted SDK with a fresh MCP session and WebGL takeover. The matrix also covered compatibility, upgrade recovery, native exports, software Vulkan, browser samples and Sculta preparation. GitHub's digests for both published assets matched those in the tested Actions artifact. The ZIP includes internal checksums, the MIT license and a `build.json` inventory of .NET and SDL3-CS 3.4.20 dependencies and export notices.

## Independent rebuild

On Debian 13 x86-64 with .NET SDK 10.0.405, Python 3.12.14 and Git history including the tag, run these commands from the repository root. Use fresh output directories and place the downloaded release ZIP in `downloads/`.

```sh
tag=v0.4.0-beta.2
git rev-parse "$tag^{commit}"
python3 tools/reproduce_sdk.py "$tag" artifacts/rebuild --emit-release
(cd artifacts/rebuild && sha256sum -c SHA256SUMS)
python3 tools/beta_kit.py artifacts/rebuild artifacts/kit --tag "$tag" --commit "$(git rev-parse "$tag^{commit}")"
cmp artifacts/kit/Mantis-0.4.0-beta.2.zip downloads/Mantis-0.4.0-beta.2.zip
```

The two raw packages differed only in ZIP timestamps. The [rebuild tool](../reproducibility.md) found no changed members, ordering or comments. After timestamp normalization, the two packages matched byte for byte. The locally assembled kit also matched the entire ZIP extracted from the tagged workflow artifact.

Follow the [clean installation commands](../install.md#install-from-the-zip) and the [dev.20 transition](../upgrades.md) for the pinned tool. Keep the previous feed when upgrading. Run `python3 -B tests/sdk-upgrade.py artifacts/rebuild/release --previous 0.4.0-dev.20` for the automated recovery exercise.

## Open qualification

Physical Vulkan and Metal measurements, supported controller and audio configurations, fixed-runner timings and stable release review remain open. No device frame times, peak memory, upload costs, startup times or download budgets were qualified in this run. The later sample gallery is separate from this tag.
