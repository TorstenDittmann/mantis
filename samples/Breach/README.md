# The breach

Break through Sunward Keep and follow one geometry edit from the collision grid to the GPU. Two towers, arched posterns and a sun medallion frame a wall of individually removable stones. Press Space to open it, then `R` to restore it.

Run it from the engine checkout.

```sh
dotnet build src/Mantis.Cli -c Release
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
dotnet "$cli" play --project samples/Breach
dotnet "$cli" run --project samples/Breach --save breach.json
dotnet "$cli" capture --project samples/Breach --from breach.json --tick 0 --out intact.png
dotnet "$cli" capture --project samples/Breach --from breach.json --tick 60 --out open.png
dotnet "$cli" benchmark --project samples/Breach --frames 120
```

![Sunward Keep after breaking the wall](../../docs/breach.png)

## Inspect a breach

Set `Scale` in [Game.cs](Game.cs) to an integer from 1 through 8. Each step adds one ring of 18 m square forest chunks around the same gatehouse. The camera keeps a 66 m far plane. At larger scales more chunks fall outside the view and require no draw calls.

| Scale | Grid | Total chunks |
| ---: | ---: | ---: |
| 1 | 3 × 3 | 9 |
| 2 | 5 × 5 | 25 |
| 4 | 9 × 9 | 81 |

`Draw(aspect, yaw)` returns a reusable scene. Each visible chunk gets a batch of blocks. The center chunk also draws the permanent architecture in one static batch. Yaw is a camera offset in radians. Submit the scene before the next draw, or copy the batch list to keep a record. `VisibleChunks` and `VisibleInstances` describe the last draw. `TotalChunks` and `TotalInstances` include the culled forest.

`Breach()` replaces only the central chunk's block array. Both the stone layout and collision use the [same occupancy rule](Wall.cs). `IsBlocked(x, y)` samples the central wall in metres from its bottom center. `CanCross` checks clearance for a 0.8 m wide, 1.8 m tall player. The sample models collision at the wall only.

`RebuiltChunks` and `LastUploadBytes` describe the last edit. A second breach sets both counters to zero. The byte count covers the new instance payload. To measure GPU transfers, render once before the breach, apply the edit, then draw again without moving the camera. The native benchmark reports the transferred bytes separately.

## Change the scenery

The original [gatehouse](Art/gatehouse.sculta) and [beveled stone](Art/ashlar.sculta) use [Sculta-Pipe](../../docs/sculta.md). Their checked-in GLBs are embedded at build time. Replace the turrets, ivy or standards in the gatehouse model and keep its central opening clear. Edit [Ruins.cs](Ruins.cs) to change the block layout, embedded hardware and fallen stones. Both meshes remain resident across a breach.
