# The breach

This sample tests a local geometry edit in a growing 3D world. It uses original scenery made from one instanced cube. No external game assets are required.

Construct a `BreachScene(scale)` with an integer from 1 through 8. Each step adds one ring of 18 m square forest chunks around the same central gatehouse. The camera keeps a 66 m far plane. At larger scales more chunks fall outside the view and require no draw calls.

| Scale | Grid | Total chunks |
| ---: | ---: | ---: |
| 1 | 3 × 3 | 9 |
| 2 | 5 × 5 | 25 |
| 4 | 9 × 9 | 81 |

`Draw(aspect, yaw)` returns a reusable scene with one batch per visible chunk. Yaw is a camera offset in radians. Submit the scene before the next draw, or copy the batch list to keep a record. `VisibleChunks` and `VisibleInstances` describe the last draw. `TotalChunks` and `TotalInstances` include the culled forest.

`Breach()` opens the wall and replaces the central chunk's instance array. Every other chunk retains its array and all batches share the same mesh. Both the stone layout and the collision queries use the same occupancy rule. `IsBlocked(x, y)` samples the central wall in metres from its bottom center. `CanCross` checks the clearance for a 0.8 m wide, 1.8 m tall player. This sample models collision at the wall only.

`RebuiltChunks` and `LastUploadBytes` describe the last edit. A second breach is a no-op and sets both counters to zero. The byte count covers the new instance payload. To measure actual GPU transfers, render once before the breach, apply the edit, then draw again without moving the camera. The native benchmark reports the transferred bytes separately.
