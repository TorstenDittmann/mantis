# Reimport a Blender model safely

[Scene API](gltf.md) · [Rig API](animation.md) · [Prepare assets](preparation.md) · [Agent workflow](agents.md)

Use the [Blender script](../tools/mantis_blender.py) when a game depends on a named socket, material assignment, armature or animation. It exports in the background and compares those references before replacing a GLB. Once prepared, the game runs without Blender. This workflow was tested with Blender 4.3.2 and its glTF add-on. Pin the exporter version on build machines for repeatable bytes.

## Set up the artwork

1. Use separate active scenes for static geometry and a rig. For the static scene, use named empties for attachment points and [supported glTF material channels](gltf.md). Put Image Texture nodes at the top level of the material. Bake custom shader graphs first. For a rig, use one armature and up to 64 skinned or rigid meshes with base colors, vertex colors or [PNG textures](animation.md#keep-the-textures-of-a-rig) and at most four influences per vertex. Use named actions and bones. Include attachment bones in the exported armature.
2. Give objects and bones unique, nonempty names across the scene. Use unique names for materials and for clips within their respective tables. The exporter reads an optional string custom property `mantis_id` on each object, **data bone**, material and action. Assign a distinct ID that survives renames. Without one, the name is the identity and a rename appears as a removal and addition.
3. Keep the original `.blend` files outside `Assets/`. Commit the pair `Art/name.glb` and `Art/name.refs.json`. Only the GLB goes into the preparation recipe. The [reference checker](../tools/mantis_reimport.py) strips Blender extras from the exported game file after reading the IDs.

## Export and check

The example uses `Signal/` as the game directory and `Sources/` for two Blender files. Run from the engine checkout. With the installed SDK, set `exporter` to `tools/mantis_blender.py` under the `MantisRoot` in the project's `Mantis.local.props`. Its sibling `mantis_reimport.py` must be present. Use trusted artwork. Keep the command options in order so Blender loads the file with automatic scripts disabled and returns a failing exit code on a Python error.

```sh
exporter="$PWD/tools/mantis_blender.py"
export_blender_asset() {
    blender -b -t 2 --factory-startup --disable-autoexec "$1" \
        --python-exit-code 1 -P "$exporter" -- --kind "$2" --out "$3" "${@:4}"
}
export_blender_asset Sources/signal.blend scene Signal/Art/signal.glb --init
export_blender_asset Sources/paddle.blend rig Signal/Art/paddle.glb --init
```

Use Bash for the helper. Set up `Signal/Art/prepare.json` with the applicable asset credits.

```json
{
  "scenes": { "signal": "signal.glb" },
  "rigs": { "paddle": "paddle.glb" }
}
```

After a geometry edit, run the same commands without `--init`. Use `--check` for a dry run. Blender prints progress plus a one-line JSON result. Check the exit status as well as the result.

```sh
export_blender_asset Sources/signal.blend scene Signal/Art/signal.glb
export_blender_asset Sources/paddle.blend rig Signal/Art/paddle.glb
mantis prepare --project Signal
mantis check --project Signal
mantis run --project Signal --verify --expect-complete
```

| Status | What to do |
| --- | --- |
| `exported` | The GLB was created or replaced. Run preparation and rebuild. |
| `current` | References and bytes agree. Check the preparation receipt separately. |
| `stale` | A dry run found different bytes or a missing GLB. Export without `--check`. |
| `blocked` | Read `changes` for the reference group, ID and difference. The old GLB and reference file are untouched. |
| `error` | Correct the export setup or invalid source. Initialization requires both output names to be unused. |

For an accidental rename, restore the original name and export again. For a deliberate change, initialize **fresh paths** in a staging directory. Review the new reference file against the old one, update game bindings and tests, then replace the pair together. Check source control for unrelated edits. A missing GLB with an intact reference file can be regenerated in normal mode.

The comparison tracks active node names, parent relationships, mesh and joint roles, material assignments by node, the armature name, clip names and channel targets. Table order, joint palette order, vertex data, key values and transform values can change. Use gameplay tests for attachment positions, animation timing and motion. `prepare` validates the result against the runtime formats and preserves the last prepared assets on failure. The Blender script handles one source file at a time. It does not execute a game or call `prepare`.

## Keep game bindings in C#

Resolve names again after loading the new asset. Cache the resulting scene and pose. A material replacement is local to a named node and material slot. The returned scene shares the source buffers, UVs, texture samplers and alpha mode. Other instances of the original material retain their factors.

```csharp
var assets = Assets.Load(typeof(ProjectGame).Assembly);
var paint = new PbrMaterial(new(.98f, .59f, .08f, 1), 0, .5f);
var signal = assets.Scene("signal").WithMaterial("Foot", "Enamel", paint);
var socket = signal.CreatePose().GetWorld(signal.FindNode("PivotSocket"));

var rig = assets.Rig("paddle");
int lamp = rig.FindBone("LampSocket");
var pose = rig.CreatePose();
pose.Sample("Raise", .5f, loop: false);
var world = pose.BoneWorld(lamp) * socket;
```

Missing names throw `KeyNotFoundException`. Duplicate names that make a binding ambiguous throw `ArgumentException`. The lookup returns a pose index. Never persist numeric node or joint indices across exports.

## Run the regression

```sh
dotnet build -c Release
python3 -B tests/reimport-smoke.py
dotnet run tests/blender-reimport-smoke.cs
dotnet run tests/blender-reimport-smoke.cs -- --native --web --out artifacts/semaphore
```

The first Python test needs only the standard library. The next generates [original Blender files](../tests/semaphore-blender.py), exports them twice, edits the base and paddle, then blocks incompatible renames and removals. The [game probe](../tests/reimport-game.cs) checks that only the foot receives new paint and that the lamp follows the animated paddle at every replay tick. The optional final command also checks three captured poses using the [visual test dependencies](testing.md).
