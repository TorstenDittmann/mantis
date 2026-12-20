# Release qualification

[Roadmap](../roadmap.md) · [Test instructions](../testing.md) · [Installed SDK](../projects.md#install-a-packaged-build) · [Upgrade procedure](../upgrades.md)

**Goal.** Another developer can reproduce a candidate, install and upgrade it, and verify its performance and compatibility on the supported platforms.

## Checklist

- [x] `REL-01` Build and run unit tests on Linux, Windows and macOS. Package native players on each platform. [Headless and packaging matrix](../../.github/workflows/headless.yml)
- [x] `REL-02` Install a local development tool outside the checkout, create and edit a game, restore a missing SDK and verify exports and license files. [Installed SDK test](../../tests/sdk-smoke.cs)
- [x] `REL-03` Exercise software Vulkan, browser WebGPU, pinned review links and browser takeover on CI. [Visual matrix](../../.github/workflows/visuals.yml)
- [x] `REL-04` Serve content-specific web assets from a subpath and load a pinned game. [Staging tool](../../tools/stage-web.cs) and [browser test](../../tests/command-web-smoke.cs)
- [x] `REL-05` Upgrade a project from a previous supported SDK in a clean directory. Verify the build, compatibility fixtures and recovery after an interrupted update. [Linux package upgrade](../../tests/sdk-upgrade.cs), [repair and hint tests](../../tests/Mantis.Tests/InstalledSdkTests.cs) and [historical fixtures](../../tests/compatibility-smoke.cs)
- [ ] `REL-06` Document supported OS, browser, controller and hardware versions. Collect results on real Vulkan and Metal devices and verify the agreed frame, memory, startup and download budgets.
- [x] `REL-07` Produce a versioned release candidate with dependency notices, checksums and migration notes. Rebuild from its tag and explain or eliminate binary differences. [Tagged beta.2 rebuild](../beta-2-record.md)
- [ ] `REL-08` Audit the six [release checklists](../roadmap.md#release-decision) (01–06) against the candidate, close remaining release blockers, record limitations and publish the approved stable version.
- [x] `REL-09` Export Windows, Linux and macOS desktop builds from one Linux machine, including a universal macOS app with icon, `Info.plist` and version, the game's native libraries per target and a signing hook, for `Game` projects and game-owned hosts. Check every archive's layout. [Cross-export test](../../tests/cross-export-smoke.cs) and [shipping guide](../shipping.md)
- [ ] `REL-10` Run the cross-exported Windows x64, Windows arm64, macOS arm64, macOS x64 and universal macOS builds on those systems, signed and notarised, and record the results in the [candidate record](#candidate-record).

The [release workflow](../../.github/workflows/release.yml) implements the build and publication path for REL-07. Follow the [dry run and tagging guide](../releases.md). Repeat the [candidate record](#candidate-record) for any stable release.

## Candidate record

First [rebuild the same revision twice](../reproducibility.md) to compare the original packages and verify notices. Use `--emit-release` to normalize the unsigned SDK, then verify the bytes of the distribution copy with `--verify`. For [fixed desktop captures](../hardware-references.md), keep the device and review records with each reference. For a candidate, add a Markdown record to the repository and link it from the [handoff](../progress.md). Include the commit, package versions and hashes, clean installation and upgrade commands, CI links and outstanding issues. Record each hardware test with OS, driver, adapter, resolution, quality, workload, sample count, median, p95, worst frame, memory, uploads, startup time and download bytes. Explicitly identify unavailable measurements. Software rendering does not establish a minimum device specification.
