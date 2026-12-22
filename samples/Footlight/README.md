# Footlight

A clay puppet in a knitted cap tells an 18-second story to the front row. It speaks five lines while its face goes from a welcome through worry and surprise to a private smile. The head, its shapes, the voice and the stage are generated in code and are original to this sample.

[Faces and morph targets](../../docs/faces.md) · [Skeletal animation](../../docs/animation.md)

## Watch the story

Build the local CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Footlight --verify --expect-complete --save story.json
mantis inspect story.json puppet --tick 560
mantis capture --project samples/Footlight --tick 560 --out surprised.png
mantis play --project samples/Footlight
dotnet run tests/footlight-smoke.cs
```

The state records the expression, the line and its time, and the weight of every shape in use. The story plays on a loop with no controls.

| Tick | Moment |
| ---: | --- |
| 60 | "Good evening. Come closer, the lamp is lit." |
| 276 | "A storm took my boat, the winter before last." |
| 504 | "And this morning... it was back at the pier!" |
| 708 | "Who brought it home? Nobody will say." |
| 876 | "But the seals looked very pleased." |

## How it works

[Puppet.cs](Puppet.cs) builds the head on a grid and gives it shapes with ARKit names, which are functions of the same surface. The lids, brows, teeth and tongue share those names, so `jawOpen` moves the skin and the lower teeth together. Six bones turn the head and the eyes.

[Game.cs](Game.cs) estimates mouth cues from the text of each line. The same cues drive the mouth and the voice. A `Face` lays expressions, speech and blinks over a body clip in the fixed tick, and its snapshot is the game's checkpoint, so a seek resumes in the middle of a word.

[Voice.cs](Voice.cs) hums through three resonances per mouth shape. It makes the rhythm of the words audible without words. [Stage.cs](Stage.cs) lights a curtain and draws the subtitles.

The subtitles use [Space Grotesk](https://github.com/floriankarsten/space-grotesk) under the [SIL Open Font License](Assets/space-grotesk-LICENSE.txt).
