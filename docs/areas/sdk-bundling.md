# SDK bundling or host templates

**Checks:** `dotnet pack src/Mantis.Cli -c Release --no-build -o artifacts/packages` then `dotnet run tests/sdk-smoke.cs -- artifacts/packages --desktop --web`. For a version bump pass the matching `--version` and update the test default. [Package comparison](../reproducibility.md) checks clean rebuilds from Git. [Upgrade coverage](../upgrades.md) uses `dotnet run tests/sdk-upgrade.cs -- artifacts/packages` with Git history available.
