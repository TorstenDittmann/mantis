# Portcullis

[Cinematic timeline](../../docs/timeline.md) · [Camera rigs](../../docs/cameras.md) · [Check](../../tests/portcullis-smoke.cs)

[![The four moments of the cutscene](../../docs/portcullis.jpg)](../../docs/timeline.md)

Walk up to the gate with W. An 11-second cutscene takes over, lights two braziers and raises the portcullis. Then you walk through. Press Space, F or X to skip to the gate, and again to skip to the end. The bundled replay watches all of it:

| Tick | Change | Result |
| --- | --- | --- |
| 109 | You come within 10 m of the wall | The camera cuts away and the traveller walks to a mark |
| 259 | The first brazier lights | A close shot. The traveller looks up at a horn |
| 439 | The gate unlatches | It rises for four seconds behind a low shot |
| 669 | The gate is open | The way is free for the game too |
| 709 | The camera leaves its last shot | It moves back behind the traveller for a second |
| 769 | You are in control again | |
| 1327 | You are through the gate | The run completes |

[Cutscene.cs](Cutscene.cs) holds the whole cutscene as data: cues, shots, the walk, the head turn, the horn and the rumble, and the dust. [Game.cs](Game.cs) plays it with a `TimelinePlayer` and keeps what lasts, such as the open gate. The traveller is the mannequin of [Drillyard](../Drillyard).

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Portcullis --verify --expect-complete --save portcullis.json
mantis inspect --project samples/Portcullis portcullis.json cutscene --tick 500
mantis play --project samples/Portcullis
```
