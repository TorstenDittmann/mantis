# Offline mesh detail

**Guide:** [Offline mesh detail](../mesh-details.md).

**Read first:** [Recipes](../../src/Mantis.Cli/Projects/AssetPrep.Meshes.cs), [reduction](../../src/Mantis.Rendering/MeshReducer.cs), [runtime](../../src/Mantis.Rendering/MeshDetailSet.cs).

**Checks:** Run `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~Mesh`, then `dotnet run tests/mesh-details-smoke.cs`. Add `--native --web --out artifacts/mesh-review` for silhouette comparisons.
