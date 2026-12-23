# Onsen

[Hair, fur and skin guide](../../docs/hair-fur-skin.md) · [Surface shader guide](../../docs/surface-shaders.md) · [Temporal anti-aliasing](../../docs/temporal-antialiasing.md)

[![A snow monkey in a hot spring with the light behind it](../../docs/onsen.jpg)](Bath.cs)

A snow monkey bathes in a hot spring for 25 seconds. The light starts in front of its bare face, walks around until it shines through the ears and the fur from behind, and then the camera draws back to the rest of the troop. Everything is made in code. There are no models or textures to download.

| Seconds | Light | Camera | Look at |
| --- | --- | --- | --- |
| 0–7.5 | In front | Close | Soft edges of the shadows on the face, pores, two highlights on the hair |
| 7.5–12 | Walks behind | Close | The rim of the fur lights up and the ears turn red |
| 12–18.5 | Behind | Close | The monkey dozes off |
| 18.5–25 | Behind | Draws back | Levels of detail 1 and 2 |

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis check --project samples/Onsen
mantis run --project samples/Onsen --verify --expect-complete
mantis capture --project samples/Onsen --tick 780 --quality cinematic --out artifacts/onsen.png
```

`check` lists the skin and hair settings under `shaderMaterials["3d"]`.

Four environment variables set up a comparison. They change only the picture, not the replay:

| Variable | Effect |
| --- | --- |
| `ONSEN_LIGHT=0` to `1` | Holds the light in front (0) or behind (1) |
| `ONSEN_EYE=x,y,z` | Holds the camera at a place in metres |
| `ONSEN_DETAIL=0`, `1` or `2` | Draws all monkeys at one level of detail |
| `ONSEN_HARD=1` | Draws the same meshes as hard surfaces, without skin or hair light |

[Monkey.cs](Monkey.cs) shapes the head from a distance field and grows the fur. [Bath.cs](Bath.cs) sets the scene, picks the level of detail and draws. [Game.cs](Game.cs) holds the motion, so a replay and a seek agree. The shaders in [Art](Art) add pores to the skin and sway to the hair. After editing them, run `mantis prepare --project samples/Onsen`.

The close view is a stress test with millions of small triangles. For characters in a game, start from level 1.
