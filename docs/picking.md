# Pick objects and compare materials

Use `pick` to find what a pixel shows at a verified tick. It reports the object ID, source asset, material and visibility decision, plus the surfaces behind it. Picking runs the same C# simulation and camera as the visual hosts and intersects a ray with every triangle on the CPU. It needs no window, GPU or browser. A whole-frame pick map adds a click-to-pick inspector to [review pages](replay.md#review-a-change).

## Pick a pixel

Run from the checkout with the installed tool or use `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll` in its place.

```sh
mantis run --project samples/Threshold --verify --save threshold.json
mantis pick --project samples/Threshold --from threshold.json --tick 0 --width 640 --height 360 --x 319 --y 226 --no-build
```

Pixels count from the top left of a frame of the given size. Defaults are tick 0, view `3d`, yaw 0, width 1280 and height 720. A recording supplies the seed and inputs and is verified before seeking, as for [audit](geometry-audit.md). The [MCP server](agents.md) offers the same request.

```json
{"runId":"<ID from run>","tick":0,"width":640,"height":360,"x":319,"y":226,"noBuild":true}
```

The result for the Threshold door begins like this.

```json
{"hit":{"draw":26,"instance":0,"objectId":"door","stage":"world",
  "source":{"asset":"courtyard","file":"Assets/courtyard.glb","part":"Timber","material":"Peacock blue oak"},
  "material":{"kind":"mapped","name":"Peacock blue oak","surface":"standard","baseColor":[1,1,1,1],
    "metallic":0,"roughness":1,"emissive":[0,0,0],"tint":[1,1,1,1],"shader":null,"parameters":null,
    "alphaMode":"opaque","doubleSided":false},
  "decision":"visible"},
 "layers":["<door visible>","<door occluded>","<draw-20 occluded>"],
 "truncated":false,"point":{"triangle":54,"depth":0.991488,"position":[0.01488,1.12451,0.117]}}
```

The full result also repeats the scenario, build, run ID, seed, tick, camera and pixel. Each entry of `layers` has the same fields as `hit`. The occluded door layer is another primitive of the same leaf. `draw-20` is geometry generated in the sample code without a label.

## Interpret the result

| Field | Meaning |
| --- | --- |
| `hit` | The front-most surface that reaches the image. It is `visible`, or `blended` for a transparent surface in front of the visible one. Null means the clear color. |
| `layers` | Surfaces along the ray, front to back, with up to two hidden surfaces behind the visible one. `truncated` means more surfaces crossed the pixel than were kept. |
| `objectId` | `Batch.Id`, then the mesh's source asset, then `draw-N`. Imported scene draws default to their node name. |
| `draw`, `instance` | Index into `Scene.Batches` and the instance array, as in an [audit](geometry-audit.md). |
| `stage` | `world`, `sky` or `overlay`. Overlays use the identity camera and draw over the world. |
| `source` | Manifest ID, embedded file, glTF mesh name (`part`) and material slot. Null for geometry generated in code. |
| `material` | `kind` is `surface`, `mapped`, `pbr` or `basic`. Factors are linear. `tint` is `Instance.Color`. Surface shader instances list their parameters. |
| `point` | The visible surface's triangle, depth (clip Z over W) and world position. Only single picks include it. |

Each layer has one `decision`.

| Decision | Reason |
| --- | --- |
| `visible` | The nearest surface that writes depth. Equal depths go to the later draw, matching the less-or-equal depth test. |
| `blended` | A transparent pass in front of the visible surface. |
| `occluded` | Behind the visible surface. |
| `covered` | A world surface under an overlay. |
| `backFace` | A single-sided textured glTF surface seen from behind, or the side that a [surface shader](surface-shaders.md) leaves out. Mirrored instances flip the front face as the shader does. |
| `alphaMask` | A masked texel below the material cutoff. |
| `alphaDiscard` | A basic-shader texel below 1% alpha. |
| `shadowOnly` | Geometry drawn only into shadow maps. |

Rejected and shadow-only surfaces are listed only in front of the visible one.

Picks test rest geometry. Foliage sway and other shader displacement are ignored. Masks sample the nearest texel of the base image, so a cutout edge can differ by a pixel from filtered GPU coverage. Ray depth is exact, whereas the GPU compares quantized depth, so coplanar surfaces can resolve differently. At 640 × 360, the Threshold pick map at tick 0 matched the object silhouettes of a Lavapipe capture.

## Name objects for picking

Prefer IDs that match keys of `Game.State`, so a pick leads to the state, events and checks that use the same name. Set `Id` on a batch you create, or label a posed glTF node and its children.

```csharp
_entrance.Label(entrance.FindNode("LeafPivot"), "door");
_scene.Batches.Add(_leaf.Bind(_inlay, RenderPass.Both) with { Id = "door" });
```

Meshes from `Assets` record their source. A material variant that wraps the same vertices, or a copy that keeps the index array, inherits it. Call `mesh.Describe(new MeshSource("crate"))` for geometry loaded another way. From C#, use `ScenePicker.Pick(scene, width, height, x, y)` or `ScenePicker.Map(scene, width, height)` outside the frame loop.

## Bookmark a camera

A game camera follows the simulation, so a bookmark stores the tick, view, yaw and optionally the frame size. Bookmarks live in `cameras.json` at the project root. Commit it with the game.

```sh
mantis bookmark --project samples/Threshold entrance --tick 0 --width 640 --height 360
mantis bookmark --project samples/Threshold
mantis pick --project samples/Threshold --bookmark entrance --x 319 --y 226
mantis bookmark --project samples/Threshold entrance --delete
```

`pick`, `audit` and `capture` accept `--bookmark NAME` in place of the camera options. The MCP `bookmark` tool lists bookmarks when called with `{}`, saves one with `{"name":"entrance","tick":0,"width":640,"height":360}` and deletes one with `{"name":"entrance","delete":true}`. `pick` and `audit` accept `"bookmark"`.

## Compare before and after in a review

1. Record the earlier build and write its pick map at the review tick. `--map` accepts up to 1280 × 720 pixels. 640 × 360 keeps the review small.

   ```sh
   mantis run --project samples/Threshold --verify --save before.json
   mantis pick --project samples/Threshold --from before.json --bookmark entrance --map before.pick.json --no-build
   ```

2. Edit the material, then repeat with `after.json` and `after.pick.json`.
3. Write the review from the project. It embeds the bookmarks from `cameras.json`.

   ```sh
   mantis review before.json after.json --out review --project samples/Threshold \
     --before-pick before.pick.json --after-pick after.pick.json
   ```

Over MCP, call `pick` with `"map":true` for each build and pass the returned IDs to `review` as `beforePickId` and `afterPickId`.

Each pick map must come from the same build, run and tick as its trace. The review checks the build, run ID, seed and recorded state, and both maps must share the review camera and size. Native captures given with `--before-png` and `--after-png` are drawn under the cursor. Without them the inspector shows an object ID view.

Click either view to pick the same pixel in both runs. Each side lists the object, source, material factors and the surfaces along the ray. Values that differ from the other run are highlighted. The pixel is stored in the page address, so the pinned link reopens the same comparison. A bookmark button moves the timeline, and the panel can copy a `mantis bookmark` command for the current camera.

The material preview shades a sphere and a swatch from the factors. It does not sample texture maps or run a project surface function. Use a [capture](replay.md) for the actual pixels.

## Test

```sh
dotnet run tests/pick-smoke.cs
dotnet run tests/pick-smoke.cs -- --out artifacts/pick
```

The [regression](../tests/pick-smoke.cs) copies Threshold, picks the door and the archivolt through MCP, the CLI and the review page, and requires identical layers from all three. It then roughens the archivolt and checks that the review highlights only that change. The browser part needs Chromium. [Unit tests](../tests/Mantis.Tests/ScenePickerTests.cs) cover each decision, mirrored instances, ties, source inheritance and pick map parity at every pixel.
