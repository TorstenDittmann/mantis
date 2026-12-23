# Pahad

![Lamps, dancers and fountains around the old tree on the evening of Tihar](../../docs/pahad.jpg)

A cosy village builder of about ten minutes, on a terraced hillside in Nepal. Pick one of three pieces and find it a good place. A place that suits it earns marigolds, and marigolds lift the mist from more of the hill. The year ends with Tihar, the evening of lights, and a procession through the village you built. After that the whole hill and every piece are yours.

- **Three cards at a time.** The two you leave move on. Gold cards are gifts for a growing village and wait until you use them.
- **Neighbors change each other.** Put a house beside a tree and somebody hangs a swing. There are 16 finds, and the book keeps them.
- **Water runs downhill.** A field near the stream gets a ditch, floods, and grows its rice.
- **People live here.** They walk the paths between the doors, rest, and carry the lamps at the festival.
- **Your village has a name for something.** After the second mist you choose what it is known for: harvest, market or temples.

| Mouse and keyboard | Touch | Action |
| --- | --- | --- |
| Click a card, click the hill | Drag a card onto the hill | Build |
| R | The round arrow | Turn the piece |
| Right click | Tap the card again | Put the piece back |
| Drag | Drag with empty hands | Move the view |
| Right drag, wheel | Two fingers | Turn and zoom |
| Z | The bent arrow | Take the last piece back |

The village is kept on your own device. It sleeps well unless somebody types `fps`.

From the repository root, play in a native window.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Pahad
```

To play in a browser with WebGPU, build the release page and serve the folder. It needs the `wasm-tools` workload.

```sh
dotnet run samples/Pahad/Web/release.cs -- artifacts/pahad
```

## How it is made

There is no model, picture or recording in the project. The only files from elsewhere are the fonts.

| File | What it holds |
| --- | --- |
| [Hill.cs](Hill.cs), [Village.cs](Village.cs), [Finds.cs](Finds.cs) | The hill, the rules, the footpaths and the people, without any drawing |
| [Game.cs](Game.cs), [Camera.cs](Camera.cs) | One tick of play, from a [free pointer](../../docs/playability.md#play-by-pointing) |
| [Craft.cs](Craft.cs), [Models.cs](Models.cs) | Every model, built from boxes, posts and leaves |
| [Brook.cs](Brook.cs) | The stream: a [river](../../docs/water.md#add-a-river) that rests in a pool on every terrace, the falls between them, foam and spray |
| [View.cs](View.cs), [Interface.cs](Interface.cs), [Icons.cs](Icons.cs) | The picture, the cards and their little turning models |
| [Dream.cs](Dream.cs), [Raid.cs](Raid.cs), [Rubble.cs](Rubble.cs), [DreamView.cs](DreamView.cs) | What happens after that word. Every model comes apart along the stones, beams and tiles it was built from, and the loose ones are [rigid bodies](../../docs/physics.md#rigid-bodies). |
| [Sounds.cs](Sounds.cs) | The flute, the drums, the bells, the brook and the birds |
| [Route.cs](Route.cs) | A whole year, played by steering a pointer. `mantis run --project samples/Pahad --verify --expect-complete` checks it without a screen. |

## Credits

Pahad is a tribute to [Gaun](https://gaun.dlohani.com.np) by [lohanidamodar](https://github.com/lohanidamodar), which had the idea first and does far more with it. Its way of playing and its lively cards and houses are the model for this sample. The code, models, sounds and words here are new. Gaun has many more pieces, finds and festivals, ponds, an album and a village you can name.

The [Laila](https://github.com/itfoundry/laila) fonts are by the Indian Type Foundry, under the [SIL Open Font License](Art/Fonts/OFL.txt). Everything else is under the engine's license.
