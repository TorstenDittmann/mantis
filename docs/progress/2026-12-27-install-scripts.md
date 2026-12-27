**Install Mantis with one command.** No roadmap ID. A user no longer downloads a ZIP and runs `dotnet tool install` in the right folder.

- [install.sh](../../install.sh) and [install.ps1](../../install.ps1) find the newest release, check its SHA-256 and install the `mantis` command for the account. They hand `dotnet tool` a NuGet configuration with the unpacked kit as its only source, so nothing is looked up on NuGet. They work with the kits that are already published, and the release workflow is unchanged.
- "Newest" is the highest stable version with a kit, or the highest beta while there is no stable one. GitHub's `latest` link skips prereleases, and its release list is not in version order.
- [The guide](../beta-start.md#install-with-mise) has a mise configuration that uses the same kit, and a [prompt](../beta-start.md#let-an-agent-set-it-up) that lets a coding agent do the setup. The prompt is also on the website's Get started page.
- Verify with `dotnet run tests/install.cs -- --mise`. It installs beta.12, updates to the newest release, runs the starter game, and repeats that through mise, all in an empty home folder. It needs a network. CI runs it on Linux, macOS and Windows, there in PowerShell 5.1 and 7.

Next: the mise configuration is long because the kit holds a package, not a command. A kit with a ready `bin` folder would shorten it to `mise use 'github:TorstenDittmann/mantis[prerelease=true]'`.
