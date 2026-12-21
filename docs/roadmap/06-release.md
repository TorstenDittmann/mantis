# Release qualification

[Roadmap](../roadmap.md) · [Test instructions](../testing.md) · [Installed SDK](../projects.md#install-a-packaged-build) · [Upgrade procedure](../upgrades.md)

**Goal.** Another developer can reproduce a candidate, install and upgrade it, and verify its performance and compatibility on the supported platforms.

## Issues

[`REL-01`](https://github.com/TorstenDittmann/mantis/issues/232) · [`REL-02`](https://github.com/TorstenDittmann/mantis/issues/233) · [`REL-03`](https://github.com/TorstenDittmann/mantis/issues/234) · [`REL-04`](https://github.com/TorstenDittmann/mantis/issues/235) · [`REL-05`](https://github.com/TorstenDittmann/mantis/issues/236) · [`REL-06`](https://github.com/TorstenDittmann/mantis/issues/237) · [`REL-07`](https://github.com/TorstenDittmann/mantis/issues/238) · [`REL-08`](https://github.com/TorstenDittmann/mantis/issues/239) · [`REL-09`](https://github.com/TorstenDittmann/mantis/issues/240) · [`REL-10`](https://github.com/TorstenDittmann/mantis/issues/241)

The [release workflow](../../.github/workflows/release.yml) implements the build and publication path for REL-07. Follow the [dry run and tagging guide](../releases.md). Repeat the [candidate record](#candidate-record) for any stable release.

## Candidate record

First [rebuild the same revision twice](../reproducibility.md) to compare the original packages and verify notices. Use `--emit-release` to normalize the unsigned SDK, then verify the bytes of the distribution copy with `--verify`. For [fixed desktop captures](../hardware-references.md), keep the device and review records with each reference. For a candidate, add a Markdown record to the repository and link it from the [handoff](../progress.md). Include the commit, package versions and hashes, clean installation and upgrade commands, CI links and outstanding issues. Record each hardware test with OS, driver, adapter, resolution, quality, workload, sample count, median, p95, worst frame, memory, uploads, startup time and download bytes. Explicitly identify unavailable measurements. Software rendering does not establish a minimum device specification.
