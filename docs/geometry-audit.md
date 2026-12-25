# Find costly or broken geometry without a GPU

Use `audit` to inspect one draw list from a trusted game. It runs the same C# simulation and camera code as the visual hosts. It needs no window, GPU or browser. An audit can identify a mesh worth simplifying. Use a [frame profile](render-profiling.md) to measure actual rendering cost.

## Reproduce a frame

Run from the checkout with the installed tool or use `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll` in its place.

```sh
mantis run --project samples/Threshold --verify --save threshold.json
mantis audit --project samples/Threshold --from threshold.json --tick 60 --width 1280 --height 720 --no-build
```

Use the [MCP server](agents.md) bound to the same project. Call `run` with `{"verify":true}` and pass its returned ID to `audit`.

```json
{"runId":"<ID from run>","tick":60,"width":1280,"height":720,"view":"3d","noBuild":true}
```

- Omit `--no-build` or `noBuild` after any change. For prepared assets run [prepare](preparation.md) first and use `check` to confirm embedded materials and bindings.
- A saved trace or segmented directory supplies the seed and inputs. Mantis verifies the entire recording before seeking, including ticks after the requested frame. Without a recording it follows the authored inputs using `--seed` or zero.
- Defaults are tick 0, view `3d`, yaw 0, width 1280 and height 720. `--yaw` sets an orbit camera in radians. `--bookmark NAME` reads all four camera values from a [project bookmark](picking.md#bookmark-a-camera). Use `--view 2d` for a flat camera. Cinematics use 3D. The CLI accepts widths from 320 to 4096 and heights from 180 to 4096.
- To inspect a draw list from C#, call [GeometryAudit.Inspect(scene, width, height)](../src/Mantis.Rendering/GeometryAudit.cs) on demand. Build the scene at the matching aspect ratio. Keep the scan outside the normal frame loop.

## Interpret the result

Read the reported build, run ID, seed, tick, view and dimensions before comparing two results. The `audit` object contains the following fields.

| Field | What to look for |
| --- | --- |
| `issues` | One finding per code per batch. `draw` indexes `scene.Batches` from zero. −1 indicates the scene. `index` points to the first affected element, such as a vertex for `invalidNormal`, an index-buffer position for `invalidIndex`, a triangle for `degenerateTriangle` or a material slot for `invalidTexture`. |
| `draws` | World and overlay submissions with instance counts and per-draw geometry sizes. A batch used by both stages has two rows with the same draw index and different `overlay` flags. Shadow passes are excluded from triangle counts. |
| `triangles`, `bytes` | Triangle count includes instances. Total bytes count each referenced vertex, secondary UV, index and instance buffer once, including shared geometry. Adding per-draw bytes can overcount. Texture levels and driver allocations are outside this figure. |
| `projectedPixels` | Sum of clipped triangle areas before depth testing, occlusion, face culling, masks or shader displacement. Overlapping triangles contribute separately. |
| `fullyVisibleTriangles`, `subpixelTriangles` | Positive-area triangles entirely inside the clip volume, and the subset smaller than one pixel in area. A thin triangle may span many pixels along its long edge. |
| `candidates` | World draws with at least 32 subpixel triangles making up at least one quarter of the fully in-frame triangles. Sorted by subpixel count, then total triangles, bytes and draw order. HUD and sky draws are excluded. Inspect the silhouette at several distances before editing. |
| `truncated`, `incomplete` | Output is capped at 32 findings, 64 draws and 16 candidates. Truncation preserves aggregate counts. An incomplete scan stopped before the next batch, so even its totals are partial. Inspect smaller groups if there are over 16,384 batches or the combined counts of vertices, indices, instances and projected triangles exceed 12 million. |

For [GPU particle emitters](particles.md), the audit checks that the packed motion data is finite and counts all allocated quad slots and their buffers. The vertex shader constructs the billboards, so these draws contribute zero to projected area and subpixel counts.

Exit 0 allows warnings and optimization suggestions. Exit 1 returns a report with errors or an incomplete scan. Exit 2 indicates an invalid request, failed build, missing embedded resource, invalid recording or game failure. Inspect stderr or the MCP error text. A missing source image can fail [preparation](preparation.md) before a scene exists. A missing in-memory atlas or texture binding with invalid storage produces a scene diagnostic.

## Check a proposed fix

For `degenerateTriangle`, first inspect the generator. A sphere needs only one triangle per slice along each pole. For static geometry, [Geometry.RemoveDegenerateTriangles(mesh)](../src/Mantis.Rendering/Geometry.cs) preserves vertex order, UVs and material bindings while dropping zero-area faces. Store the returned mesh. Do not filter posed or shader-deformed geometry where a collapsed triangle may open later. The audit does not report the triangles that `LooseGeometry` folds flat where a square of ruts meets the coarser terrain.

For high subpixel counts, choose a lower level of detail or simplify a flat patch without changing its boundary or UV mapping. Keep the original recording. Verify it against the edited build, repeat the audit and compare the same camera on both visual hosts. Also inspect close-ups and shadows.

The [Signal Box fixture](../tests/audit-game.cs) deliberately subdivides a flat enamel tile into 32,768 triangles. Replacing the grid with two triangles preserves its 160 × 128 pixel area. The [regression](../tests/audit-smoke.cs) verifies all 121 simulation snapshots, reads geometry measurements from both renderers and compares pixels before and after within each renderer.

```sh
dotnet run tests/audit-agent-smoke.cs
dotnet run tests/audit-smoke.cs
dotnet run tests/audit-smoke.cs -- --native --web --out artifacts/signal-box
```

The first two commands are CPU-only. The last uses the [visual test dependencies](testing.md#visual-checks-without-hardware-acceleration). At 640 × 360 and tick 60, the whole frame drops from 33,796 triangles and 1,336,944 geometry bytes to 1,030 triangles and 12,080 bytes. Both builds use nine draws and the same 5,120 bytes of material textures.
