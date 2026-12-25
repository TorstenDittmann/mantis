# Footlight

An old seafarer in a knitted cap tells an 18-second story to the front row. It speaks five lines while its face goes from a welcome through worry and surprise to a private smile. The skin, hair, wool, voice and stage are generated in code. [ASSETS.md](ASSETS.md) lists where the head comes from.

[Faces and morph targets](../../docs/faces.md) · [Skeletal animation](../../docs/animation.md)

## Watch the story

Build the local CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Footlight --verify --expect-complete --save story.json
mantis inspect story.json storyteller --tick 560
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

[sitter.cs](Art/sitter/sitter.cs) turns a neutral head into an old one. It pushes folds, bags and jowls into the points, and paints color, pores, wrinkles and roughness by the place of each texel on the face. A second relief map holds the lines of a raised brow, a frown and a smile, which [skin.glsl](Art/skin.glsl) blends in with the expression. The shapes have ARKit names, so `FaceRig` finds them without a table.

[Groom.cs](Groom.cs) grows beard, brows, lashes, temples and down as strands. Each strand is bound to a triangle of the skin and gets the same shapes, so the moustache moves with the lip. [Storyteller.cs](Storyteller.cs) models the eyes, the cap and the jumper. The iris in [eye.glsl](Art/eye.glsl) lies behind a cornea that bends the view.

[Game.cs](Game.cs) estimates mouth cues from the text of each line. The same cues drive the mouth and the voice. A `Face` lays expressions, speech and blinks over a body clip in the fixed tick, and its snapshot is the game's checkpoint, so a seek resumes in the middle of a word.

[Voice.cs](Voice.cs) hums through three resonances per mouth shape. It makes the rhythm of the words audible without words. [Stage.cs](Stage.cs) lights him with a warm lamp and a cold window and draws the subtitles.

Rebuild the head and its pictures, which needs ffmpeg, and then the surfaces:

```sh
dotnet run samples/Footlight/Art/sitter/sitter.cs
mantis prepare --project samples/Footlight
```

The subtitles use [Space Grotesk](https://github.com/floriankarsten/space-grotesk) under the [SIL Open Font License](Assets/space-grotesk-LICENSE.txt).
