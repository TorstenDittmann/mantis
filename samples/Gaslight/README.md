# Gaslight

[Lighting guide](../../docs/local-lights.md#walk-a-route-past-hundreds-of-lamps) · [Route test](../../tests/light-route-smoke.cs)

[![Strings of colored lamps line a night market street under an iron gate](../../docs/gaslight.jpg)](../../docs/local-lights.md#walk-a-route-past-hundreds-of-lamps)

A 20-second stress route through a night market lit by 888 local lights. The camera walks the street at eye height, rises on a crane over the far end and finishes high above the whole street. Between 337 and 854 lamps are in view on each frame. The film needs no input.

| Lamps | Count | Range | Notes |
| --- | ---: | ---: | --- |
| Gate lanterns | 4 | 6.5 m | Swing every frame and request shadows: up to 24 shadow faces per frame |
| Stall lanterns | 302 | 1.8 m | Every 80 cm along both sides, 1.1 m above the street |
| Inner strings | 242 | 1.9 m | Every meter, 1.5 m above the street |
| Garlands | 340 | 2.6 m | 20 garlands across the street. One in ten is dark, and the gap moves every half second |

56 visitors stroll between the stalls. Each one runs a [behavior tree](../../docs/ai.md) that browses a stall for a few seconds and then picks another. A [navigation mesh and crowd](../../docs/navigation.md) keep them out of the stalls, out of each other and out of the camera's way. They draw as three instanced batches. The seed changes who goes where. [Crowd.cs](Crowd.cs) holds their decisions, and `crowd` in the state counts who is browsing.

The lamps and the camera path live in [Street.cs](Street.cs). The [route test](../../tests/light-route-smoke.cs) compiles the same file, so it checks the sample's real lamps.

## Run and measure

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Gaslight --verify --expect-complete
mantis sequence --project samples/Gaslight --tick 0 --until 1200 --stride 300 --out artifacts/gaslight-frames
mantis benchmark --project samples/Gaslight --quality review --tick 0 --frames 1199 --width 1920 --height 1080
mantis export web --project samples/Gaslight --out artifacts/gaslight
```

The benchmark walks the whole route. `measurements.localLights` gives the mean cluster build time, the most visible lamps, the most light-cluster pairs, the longest cluster list and the number of frames that overflowed. `measurements.lastFrame.localLights` describes the final frame. Neither host reports GPU pass time yet. To check the browser, serve the export, open `?tick=300&quality=review&profile=1` and read `localLights` in `window.mantisProfile`, which matches the native fields.

| Tick | Shot | Visible lamps on software Vulkan at 320 × 180 |
| ---: | --- | ---: |
| 0 | Start of the walk, looking down the street | 854 |
| 300 | Halfway along the street | 634 |
| 600 | End of the walk | 377 |
| 900 | Crane over the far end | 622 |
| 1200 | High view of the whole street | 837 |
