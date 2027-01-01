# Publishing the Mantis SDK

[Release workflow](../.github/workflows/release.yml) · [GitHub Releases](https://github.com/TorstenDittmann/mantis/releases) · [Qualification area](#release-criteria)

**Pushing a new version tag publishes a public release after all checks pass.** A manual dry run tests the same candidate without creating a GitHub Release. Workflow logs and artifacts have the repository's usual visibility. The workflow never pushes to NuGet.

## Prepare a version

1. Review the commit to ship. Use a commit that includes the release workflow. Restrict tag creation and changes to trusted maintainers using a GitHub ruleset for `v*`.
2. Change two files. Set `<Version>` in the [tool project](../src/Mantis.Cli/Mantis.Cli.csproj), and add a section for it at the top of the [changes](changes.md): the date, a few lines on what is new, a picture for the website and whatever an existing game has to do. The website takes its version and its list of releases from there. No other page names the current version, and building the kit fails if the two files disagree.
   When the first or second number of the version changes, prepared assets have to be made again. Run `dotnet run tests/prepared-assets-smoke.cs -- --update` for the samples.
3. Run `dotnet run tools/release_tag.cs` from the checkout to print the expected tag. Pass a candidate tag as the argument to validate it. A tag must exactly match the tool version with a leading lowercase v. Numeric fields use no leading zeros.

| Tag form | Example | GitHub result |
| --- | --- | --- |
| `vX.Y.Z-beta.N` | `v1.0.0-beta.1` | Prerelease, excluded from Latest |
| `vX.Y.Z-rc.N` | `v1.0.0-rc.1` | Prerelease, excluded from Latest |
| `vX.Y.Z` | `v1.0.0` | Published release with GitHub's default Latest selection |

The [beta.2 record](progress/2026-12-17-beta-2-record.md) shows the first complete tag, publishing and independent rebuild cycle.

## Rehearse without publishing

Once the workflow is on the default branch, select **Actions → Release → Run workflow**. Choose the branch and supply the expected tag. This tests the selected revision and needs no existing tag. A pull request changing release.yml also rehearses it against the test merge. Both paths skip the write job.

- The [headless workflow](../.github/workflows/headless.yml) checks Linux, Windows, macOS, upgrade recovery and historical compatibility. It [rebuilds the SDK twice](reproducibility.md), verifies notices, assembles the ZIP and runs a clean MCP session and browser takeover from the extracted kit.
- The [visual workflow](../.github/workflows/visuals.yml) runs the same rendering, native and browser checks used for development.
- Open the Release run and download the `mantis-sdk-<attempt>` artifact. Extract the outer Actions archive. The inner ZIP and its SHA-256 file are the release assets. Check the digest against the job summary. The source identity is part of the package, so a merge commit or another SDK patch can produce different hashes.

For a local check, use the .NET 11 SDK and Bash on Linux. Run `dotnet run tests/release.cs` and `dotnet run tests/reproducibility.cs`. The release tests run the actual verification and publishing shell steps against a simulated GitHub CLI. Follow the [kit build instructions](maintainers.md#build-the-kit) for a complete local rebuild.

## Publish

Only run these commands for an approved release from a clean checkout of the intended commit. The final command triggers publication. Check the [release criteria](#release-criteria) before selecting a stable version.

```sh
tag=$(dotnet run tools/release_tag.cs) &&
git tag -a "$tag" -m "Mantis $tag" HEAD &&
git push origin "refs/tags/$tag"
```

After both workflows succeed, the release job downloads the tested artifact by ID and checks its SHA-256 again. It verifies the remote tag still resolves to the tested commit and refuses to overwrite an existing release. GitHub generates notes and attaches `Mantis-<version>.zip` and `Mantis-<version>.zip.sha256`. The ZIP includes the normalized .NET tool, installation and upgrade guides, license, notice inventory, source commit and internal checksums. The kits are unsigned.

## Recover from a failure

A failed check prevents publication. For transient infrastructure failures, rerun the workflow for the original tag. For a code fix, prepare a new version and tag. Inspect GitHub Releases for a draft if an upload was interrupted. Check its tag, commit and both assets before deciding how to recover. A moved tag, deleted tag, branch push or manual rehearsal cannot replace a published version. Record the release URL, exact commit, SDK version and digest in the [candidate record](#candidate-record).

## Release criteria

Review the six release areas (01–06) against a single candidate revision. Preserve the CI results, platform measurements, package checksums, known limitations and upgrade results in the release record. An open release blocker keeps the engine in development. The high-end 3D areas (07–11) can progress across releases. Assess migration separately after readiness. The items are GitHub issues labelled `track: release`.

**Goal.** Another developer can reproduce a candidate, install and upgrade it, and verify its performance and compatibility on the supported platforms.

The [release workflow](../.github/workflows/release.yml) implements the build and publication path for REL-07. Follow the [dry run and tagging guide](releases.md). Repeat the [candidate record](#candidate-record) for any stable release.

## Candidate record


First [rebuild the same revision twice](reproducibility.md) to compare the original packages and verify notices. Use `--emit-release` to normalize the unsigned SDK, then verify the bytes of the distribution copy with `--verify`. For [fixed desktop captures](hardware-references.md), keep the device and review records with each reference. For a candidate, add a Markdown record to the repository and link it from the [handoff](progress.md). Include the commit, package versions and hashes, clean installation and upgrade commands, CI links and outstanding issues. Record each hardware test with OS, driver, adapter, resolution, quality, workload, sample count, median, p95, worst frame, memory, uploads, startup time and download bytes. Explicitly identify unavailable measurements. Software rendering does not establish a minimum device specification.
