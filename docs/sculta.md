# Model game assets with Sculta

[Astrolabe sample](../samples/Astrolabe) · [Prepare assets](preparation.md) · [Operate Mantis through MCP](agents.md) · [Scene API](gltf.md) · [Mesh detail and ray queries](mesh-details.md)

Write a model as a short text program, then have a coding agent prepare it, inspect the part names and check the game at a specific tick. [Sculta](https://github.com/wrong-nebula/sculta) runs outside the engine. Mantis uses its named GLB parts, transforms, hierarchy and PBR factors. Preparation and replay work on a machine with no graphics device.

## Install the optional compiler

The integration uses Sculta 0.4.7. From the engine root, install the locked package with Bun (`mise install` provides it). Node.js 18 or newer also runs the launcher. Only the modeling machine needs this step.

```sh
bun install --cwd tools/sculta --frozen-lockfile --ignore-scripts
export MANTIS_SCULTA="$PWD/tools/sculta/node_modules/sculta-3d/bin/sculta.mjs"
dotnet build -c Release
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
dotnet "$cli" prepare --project samples/Astrolabe
dotnet "$cli" check --project samples/Astrolabe
dotnet "$cli" run --project samples/Astrolabe --verify --expect-complete
```

On Windows use `$env:MANTIS_SCULTA = (Resolve-Path tools/sculta/node_modules/sculta-3d/bin/sculta.mjs).Path`. A separately installed native Sculta 0.4.7 executable can also be used. Point the variable at an absolute, trusted path outside the game project. Set it in the environment of the MCP server when starting one. Mantis never downloads a compiler on behalf of a game. The [adapter](../src/Mantis.Cli/Projects/Sculta.cs) starts an external process without a shell. Use trusted models and tools. A temporary working directory and timeout provide no OS sandbox.

Sculta is licensed under [GPL-3.0-or-later](https://github.com/wrong-nebula/sculta/blob/main/LICENSE). The Mantis SDK and game exports do not bundle Sculta or its WASM. Keep source and asset credits in the project as appropriate for your artwork.

## Edit a sample model

Most visual samples ship original MIT-licensed Sculta programs in `Art/` with ready-to-use GLBs in `Assets/`. Play or run those samples with the standard SDK. For example, change the [keeper's scarf](../samples/Mantis.LockedGate.View/Art/keeper.sculta) or the [dragonfly's clockwork](../samples/Ornithopter/Art/automaton.sculta) and regenerate just that project with the .NET SDK and Node 24.

```sh
bun install --cwd tools/sculta --frozen-lockfile --ignore-scripts
dotnet run tools/sample_models.cs -- --project Mantis.LockedGate.View --write
dotnet run tools/sample_models.cs -- --project Ornithopter --write
dotnet run tools/sample_models.cs -- --check
```

The [sample tool](../tools/sample_models.cs) runs the locked compiler in strict scene mode. Each source must have a matching filename in the sample's mesh or scene manifest. It compiles into temporary storage first. Without `--write`, any missing or different GLB fails the check and leaves the project untouched. CI runs the same byte comparison. Commit the source, manifest and changed GLB together. For surface detail beyond vertex colors, give the model a seeded [4K finish](finishes.md).

[Astrolabe](../samples/Astrolabe) uses the separate `Art/prepare.json` recipe above. Mantis validates the generated scene and its named pivots. Keep that sample's generated artifacts out of Git. Use the original workflows for the [Pelagic skeleton](../samples/Pelagic) and [Threshold doorway](../samples/Threshold), which exercise skinning and textured scene import alongside Sculta meshes.

For visual review, use the [gallery](../README.md#showcase) and the commands in each sample. Check a nearby frame as well as the hero pose. Run a headless replay before comparing frame profiles on the same host and quality setting.

## Author a prop

Save `Art/dial.sculta` in a Mantis project. Use metres and Sculta's Z-up coordinates. The exported GLB uses Y up. A named group gives code an attachment or animation point.

```text
units("m")
dial = cyl(0.45,0.04) | mat("Bronze", metallic=0.8, roughness=0.45)
hand = box(0.04,0.4,0.02, at=(0,0.17,0.04)) | group("Works") | mat("Gold", metallic=0.95)
```

For a CPU preview of the isolated prop, use the [Sculta CLI](https://github.com/wrong-nebula/sculta/blob/main/docs/reference/cli.md) or its separate `sculta-mcp` server. With the Bun installation, run this from the game project.

```sh
bun "$MANTIS_SCULTA" eval --strict --scene --json --render dial.png --view iso Art/dial.sculta
```

In `Art/prepare.json`, use the form that matches the game. Here the same source supplies a visible assembly and an optional static ray target.

```json
{
  "scenes": { "instrument": "dial.sculta" },
  "meshes": { "pickShape": { "source": "dial.sculta", "collision": true } }
}
```

- **Named assembly.** `assets.Scene("instrument")` retains groups, pivots and material slots. Resolve `FindNode("Works")` once, cache a pose, and rotate relative to the authored matrix. See [the moving carrier](../samples/Astrolabe/Stage.cs). Use `WithMaterial("dial", "Bronze", paint)` for a game-side override.
- **Flat prop.** A string entry under `meshes` flattens the selected scene into a single colored mesh. Use an object under `meshes` to [generate detail levels and collision](mesh-details.md). A flat collision shape describes the authored pose. A moving part needs its own transformed query or gameplay collider.
- **Platform variants.** Replace a complete source or mesh recipe under `targets.web` or `targets.desktop`. Compile before exporting that target. A native build and a browser build can reuse the same universal output.

## Iterate from MCP

Start `mantis mcp --project DIR`. The game author or agent writes the text source in the workspace. Use the existing Mantis tools for the rest.

1. Call `prepare` with `{"check":true}`. A stale response is a tool error containing a preview of the changes. A syntax error includes the source path and compiler diagnostic. The check may run the compiler and always leaves the prepared files untouched.
2. Call `prepare` with `{}`. Read `scultaVersion`, `scultaCompiled`, `outputs` and `missingLicenses`. A shared input is compiled once per unique source digest in a build. Outputs are preflighted with the game loader before publication. A rejected edit leaves the prior prepared files available.
3. Call `check` with `{}`. For scenes, check `Nodes`, `NodeNames`, `MaterialNames`, `Diagnostics` and `Triangles`. Name lists show the first 128 entries. Metadata counts unique geometry. Use `audit` to count actual submissions, including reused meshes.
4. Call `run` with verification enabled. Compare the same recorded tick before and after the change. For Astrolabe, tick 480 places the carrier at 180 degrees. Finish with a pinned web review or a native capture.

Inputs must be self-contained UTF-8 Sculta-Pipe programs up to 1 MiB. External file loads are rejected. Model files are evaluated in strict scene mode with a 60-second timeout. Each generated GLB is limited to 64 MiB, and the build has a 128 MiB generated-model budget. A verified unchanged preparation needs no compiler. A new source, compiler key or Mantis SDK version can invalidate that cache. Pass the intact prepared assets to machines without a compiler. Keep source-only files outside `Assets/`.

The [CLI and MCP regression](../tests/sculta-smoke.cs) checks hierarchy, PBR factors, mesh reduction, incremental edits, invalid imports, target settings and reuse without Sculta. Run it after the Bun install and Release build with `dotnet run tests/sculta-smoke.cs`.
