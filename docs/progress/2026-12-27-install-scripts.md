**Install Mantis with one command.** No roadmap ID. A user no longer downloads a ZIP and runs `dotnet tool install` in the right folder.

- [install.sh](../../install.sh) and [install.ps1](../../install.ps1) find the newest release, check its SHA-256 and install the `mantis` command for the account. They hand `dotnet tool` a NuGet configuration with the unpacked kit as its only source, so nothing is looked up on NuGet. They work with the kits that are already published.
- "Newest" is the highest stable version with a kit, or the highest beta while there is no stable one. GitHub's `latest` link skips prereleases, and its release list is not in version order.
- From 0.4.0-beta.15 on, the kit also holds the unpacked tool in `lib` and a command in `bin`, so [mise needs one line](../beta-start.md#install-with-mise): `mise use dotnet@11 'github:TorstenDittmann/mantis[prerelease=true]'`. The ZIP grows from about 7.5 MB to 15 MB. Older kits need [a longer configuration](../beta-start.md#install-an-older-version-with-mise).
- A [prompt](../beta-start.md#let-an-agent-set-it-up) lets a coding agent do the setup. It is also on the website's Get started page.
- Verify with `dotnet run tests/install.cs -- --mise`. It installs beta.12, updates to the newest release and runs the starter game, then does so with the kit's `bin` command and through mise, all in an empty home folder. It needs a network. CI runs it on Linux, macOS and Windows, there in PowerShell 5.1 and 7.

The one-line mise install ran on Linux against a local copy of GitHub's release API with a kit made from the beta.13 package. Next: once beta.15 is out, run it against the real release, make `tests/install.cs` use it, and remove the longer configuration from the guide.
