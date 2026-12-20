# Rookery

A dense market town at dusk, drawn from a game-owned host so it can be measured. 144 blocks of terraced houses, a market square and a church, 4,760 props, 211 trees and 915 local lights: lamps every 14 m along the streets and a lit window in a third of the houses. At full detail the town has 2.3 million triangles. Everything is generated from a seed in [Town.cs](Town.cs) and [Houses.cs](Houses.cs), so no asset files are needed.

Like [Picket](../Picket), Rookery owns its loop on `LoopHost`. It submits the town the way a game would: one `LodGroup` per mesh type per block, houses switching to a shell with flat windows at 60 m, small props skipped beyond 90 m, a `MeshOccluders` box inside every house, cascaded sun shadows, ambient occlusion and bloom. A fixed 1,500-frame [route](Route.cs) walks a street, turns in the square, flies over the roofs and ends on a high view. Each section is reported separately.

```sh
dotnet build samples/Rookery -c Release
dotnet samples/Rookery/bin/Release/net11.0/Rookery.dll --offscreen --width 1920 --height 1080 --quality standard
dotnet samples/Rookery/bin/Release/net11.0/Rookery.dll --width 1920 --height 1080 --start 300 --frames 3 --capture street.png
```

Offscreen, Rookery runs in lockstep, one route frame per presented frame, and stops at the end of the route. In a window it plays the route at 60 frames a second, repeats it until the window is closed and turns on temporal antialiasing. It prints one JSON object: the size of the town, the settings, then for each shot the mean and 95th percentile of the game's visibility time, the renderer's submission and wait, draws and triangles per pass, cached shadow work, visible lights and the GPU time of each stage on devices with timestamp queries. The first ten frames of a run are left out.

| Option | Effect |
| --- | --- |
| `--start N` | First route frame. `--frames` defaults to the rest of the route |
| `--blocks N` | Blocks along each side, 12 by default |
| `--occlusion off` | No mesh occluders |
| `--lod off` | Full meshes at every distance, every prop drawn |
| `--proxies on` | Blocks beyond 160 m draw one merged mesh of plain houses |
| `--lights N` | Use only the first N local lights. 0 turns them off |
| `--effects off` | No HDR, bloom or ambient occlusion |
| `--taa on` | Temporal antialiasing, on by default only in a window |
| `--cull off` | The renderer draws every instance of a batch in every pass |
| `--casters all` | Submit every static caster every frame and let the renderer cull it per cascade |
| `--shadow-lod on` | Houses and trees cast their shell in the two far sun cascades |

The [dense-town profile](../../docs/progress/2026-12-20-dense-town-profile.md) has measurements on an Apple M3 Pro and what they mean for the open rendering items.
