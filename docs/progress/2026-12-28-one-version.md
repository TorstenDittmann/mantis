**A release changes two files.** REL-07, no other roadmap ID. Torsten asked to drop the beta label for 0.4.0 and to stop editing ten pages for each release.

- The version is in the [tool project](../../src/Mantis.Cli/Mantis.Cli.csproj) and at the top of the [changes](../changes.md), nowhere else. The website reads its version and its release list from the changes, and [the kit](../../tools/kit.cs) is not built when the two disagree.
- The install guide, feedback guide and upgrade guide replace the pages with "beta" in their name. Their old addresses on the website redirect. The records of the first betas are in this folder.
- Prepared assets keep only the first two numbers of the version. A patch release leaves the games and samples as they are, and `dotnet run tests/prepared-assets-smoke.cs -- --update` prepares the samples again for a larger one.

0.4.0-beta.14 was rehearsed and never published. 0.4.0 has all of its changes.

Verify with `dotnet run tests/release.cs`, `dotnet run tests/prepared-assets-smoke.cs` and `bun run build` in `website`.
