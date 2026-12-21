# Threshold

[Watch the film](https://knowledgeable-bird-1d88.yeet.page/threshold-73ba5aa9/index.html) · [Doorway](https://knowledgeable-bird-1d88.yeet.page/threshold-73ba5aa9/index.html?tick=0) · [Fountain](https://knowledgeable-bird-1d88.yeet.page/threshold-73ba5aa9/index.html?tick=480) · [Brass handle](https://knowledgeable-bird-1d88.yeet.page/threshold-73ba5aa9/index.html?tick=800) · [Import guide](../../docs/gltf.md)

[![Painted oak door under a limestone arch and flowering vines](../../docs/threshold.jpg)](https://knowledgeable-bird-1d88.yeet.page/threshold-73ba5aa9/index.html)

The camera follows a 16-second path from the street into a fountain garden and back. The oak door swings around the hinge authored in Blender. The leaf, brass handle, straps and new Sculta inlay move together. A bronze kingfisher crowns the fountain at tick 480. The arch and glass remain fixed. The film loops automatically without controls.

## Reproduce the film

Build once with `dotnet build -c Release`. From the repository root use the packaged `mantis` command or substitute `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis check --project samples/Threshold
mantis run --project samples/Threshold --verify --expect-complete --save threshold.json
mantis inspect threshold.json door --tick 219
mantis inspect threshold.json camera --tick 480
mantis play --project samples/Threshold
mantis export web --project samples/Threshold --out artifacts/threshold
dotnet run tests/threshold-smoke.cs -- artifacts/threshold
```

The first four commands work on a CPU without a GPU or a window. The last check needs the [browser test dependencies](../../docs/testing.md). The door opens fully at tick 219, closes at 888 and the camera returns at 960.

## Inspect the scene

- [Game.cs](Game.cs) drives the camera and the imported hinge. `LeafPivot` rotates by −π/2 around local Y. Preserve the translation so that the pivot stays on the jamb.
- [Daylight.cs](Daylight.cs) creates the light field. [Stonework.cs](Stonework.cs), [Planting.cs](Planting.cs) and [Fountain.cs](Fountain.cs) build the surroundings. The spray and water are procedural visual effects.
- The still parts of the garden read [baked bounced light](../../docs/baked-light.md) from [threshold.mlight](Assets/Baked/threshold.mlight). The door is left out because it moves. Run `mantis bake --project samples/Threshold` after changing the set or the sun. It takes about six minutes on four cores.
- [courtyard.glb](Assets/courtyard.glb) contains ten nodes, six meshes, 13 unique primitives and eight materials. Three straps reference one mesh. The 17 submissions draw 19,623 triangles. The five 256 × 256 images include repeating wood on UV0 and a clamped linear roughness texture on UV1. The fanlight is double-sided blended glass. [Game.cs](Game.cs) adds [refraction](../../docs/surface-maps.md#refract-through-glass), so the garden bends behind it.
- The asset uses metres with +Y up and the front facing +Z. Closed bounds are (−1.750, 0, −0.318) to (1.750, 3.680, 0.252). The root sits on the floor at the wall center. The leaf clears the stone by 6 mm.

## Rebuild the Sculta models

The eight [Sculta-Pipe sources](Art/) export to individual GLBs in [Assets](Assets/). The player uses the checked-in meshes directly. To change them, install the [pinned compiler](../../docs/sculta.md) and run the following from the repository root.

```sh
dotnet run tools/sample_models.cs -- --project Threshold --write
mantis check --project samples/Threshold
mantis audit --project samples/Threshold --tick 480
```

- [Filigree](Art/filigree.sculta) uses closed-door coordinates. Each frame multiplies the inverse rest transform by the current hinge transform to place the inlay. The [hood mould and fanlight](Art/archivolt.sculta) stay fixed.
- The [amphora](Art/amphora.sculta), [window trough](Art/flowerbox.sculta), [lantern](Art/lantern.sculta) and [colonnette](Art/colonnette.sculta) share geometry between repeated placements.
- The [basin](Art/basin.sculta) has eight spouts spaced 45 degrees apart. Keep their angle, radius and height aligned with `Jet` in [Fountain.cs](Fountain.cs). The [kingfisher](Art/kingfisher.sculta) sits on the top cap at 1.55 m.

## Measure an animation loop

The [pose API](../../docs/gltf.md#reuse-a-pose-for-animation) updates only the world matrices affected by a local change. The ten moving material slots of the Blender doorway use five instance buffers. A sixth buffer carries the inlay. The fountain retains its particle arrays, precomputes static wave coefficients and skips updates when drawing the same simulation tick twice.

```sh
dotnet run -c Release --project benchmarks/Mantis.ThresholdBench -- --check
```

The [benchmark](../../benchmarks/Mantis.ThresholdBench/Program.cs) warms two loops, then measures 960 steps, draws and render graph validations on the CPU. The check requires zero managed bytes allocated on that thread during the measured loop. Asset loading, debug snapshots, serialization, GPU upload and presentation fall outside this interval. Timing values are informational on shared runners.

For a visual comparison run the following in each checkout with the same GPU driver and quality settings. Select a fresh directory each time. Compare corresponding PNGs by hash. The sidecar also records the build and destination so it differs across runs.

```sh
mantis sequence --project samples/Threshold --tick 0 --until 960 --stride 80 --width 1280 --height 720 --out artifacts/threshold-frames
```

## Rebuild and check the doorway

The [Blender generator](Art/create_door.py) constructs the geometry and textures from scratch. It uses Blender's bundled Python and NumPy. Use Blender 4.3.2 with glTF I/O 4.3.47 for the byte comparison.

```sh
python3 -B tests/reimport-blender.py
```

This writes to a temporary directory. It rebuilds a binary GLB and an external glTF with one BIN and five PNGs. Blender independently reimports both versions. Mantis compares each against the [reviewed JSON](../../tests/courtyard-reference.json), including decoded RGBA hashes, UV bounds, material slots, transforms and the open door's bounds. The normal .NET suite uses the checked-in fixture and reference without launching Blender.

To inspect or edit the source exports, copy the generator into a new working directory. It replaces its output files beside the script.

```sh
mkdir -p artifacts/door
cp samples/Threshold/Art/create_door.py artifacts/door/
OPENBLAS_NUM_THREADS=1 blender -b -t 2 --factory-startup --python-exit-code 1 -P artifacts/door/create_door.py
OPENBLAS_NUM_THREADS=1 blender -b -t 2 --factory-startup --python-exit-code 1 -P tests/courtyard-reference.py -- artifacts/door
```

The optional CPU preview uses studio lights and a floor added after export. The images in this README come from Mantis. Inspect the new model before replacing a fixture or changing reference values.

**Provenance.** The Mantis project created the geometry, textures, animation and generator for this demonstration. They ship under the repository's [MIT license](../../LICENSE). The sample has no external model, font or image dependencies.
