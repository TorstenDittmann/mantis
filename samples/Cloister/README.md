# Cloister

[Spatial audio guide](../../docs/audio.md#rooms-portals-and-reverb) · [Walk test](../../tests/cloister-smoke.cs)

An 18-second listening walk. It starts in a windy courtyard beside a fountain, with an organ playing somewhere inside. The listener walks through an archway into a stone hall, turns to a side door and waits while it swings open, then steps into the vestry where a voice is speaking. Put on headphones and play it.

| Ticks | Where | What to listen for |
| --- | --- | --- |
| 0–290 | Courtyard | Wind and the fountain, close and dry. The organ arrives through the arch, from the arch's direction, at the length of the path around the walls |
| 290–330 | Under the arch | The hall's long reverb grows in over two and a half metres instead of switching at the wall. The wind starts to come through the arch behind |
| 330–600 | Hall | The organ is clear and wet. Behind the shut door the voice is half as loud and muffled below 600 Hz |
| 600–660 | Door | A latch and a creak. The voice's occlusion falls with the door's swing |
| 660–1080 | Vestry | A small, dry room. The voice is close and clear, the organ comes back through the door and the wind through two portals |

The organ and the voice are Ogg Vorbis recordings marked `stream` in the [manifest](Assets/manifest.json). Each voice decodes them in small buffers as it plays. The wind, the fountain, the footsteps and the door are generated clips. [Game.cs](Game.cs) builds an [`AudioEnvironment`](../../src/Mantis.Game/AudioEnvironment.cs) with the hall, the vestry, the arch and the door, updates it from the listener each tick and passes every positioned sound through `Place`. The game's state shows the listener's room, the blended reverb, the door and the path, distance and occlusion of the organ, the voice and the wind on every tick.

The light that bounces between the walls is [baked](../../docs/baked-light.md) from the sun and the two lamps. Run `mantis bake --project samples/Cloister` after moving a wall or a light.

## Run and listen

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Cloister --verify --expect-complete --save cloister.json
mantis inspect cloister.json reverb --tick 310
mantis inspect cloister.json voice --tick 630
mantis play --project samples/Cloister
mantis export web --project samples/Cloister --out artifacts/cloister
dotnet run tests/cloister-smoke.cs
```

The first three commands need no GPU, window or sound device, and decode no audio. In a browser, click once to enable sound and press play. Add `audiotrace=1` to the address to record every voice command. `mantisAudio()` in the console reports underruns and the current mix-ahead.

## Sounds

The organ and voice were synthesised for this sample by [Art/sounds.cs](Art/sounds.cs) and are covered by the repository's license. The organ is four chords whose partials complete whole cycles in 24 seconds, so it loops without a seam. The voice is a pulse train through three moving formants, shaped into syllables: it has the rhythm and timbre of speech without words. Regenerate and encode them with:

```sh
dotnet run samples/Cloister/Art/sounds.cs -- /tmp/cloister
ffmpeg -i /tmp/cloister/organ.wav -c:a libvorbis -q:a 2 samples/Cloister/Assets/Sounds/organ.ogg
ffmpeg -i /tmp/cloister/voice.wav -c:a libvorbis -q:a 3 samples/Cloister/Assets/Sounds/voice.ogg
```
