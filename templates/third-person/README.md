# Third person starting point

This is a base to build a game on, not a game: a character that runs and jumps, with a camera that orbits it. It has a title, a pause menu, settings, sound, saving and controller support. There are no asset files. Everything is a plain shape until you replace it.

```sh
mantis play
mantis run --verify --expect-complete
mantis export web --out artifacts/web
```

## Try it

The recorded run chooses Play, moves for a few seconds and quits at tick 229. The object to look at is `hero`.

Save a run with `--save before.json`, double `WalkSpeed` in `Game.cs`, and save a second one as `after.json`. `mantis compare before.json after.json` shows the first tick at which they differ.

## Files

| File | What it holds |
| --- | --- |
| `Game.cs` | The rules, the controls, the sounds and the picture. Start here. |
| `Ground.cs` | A floor, some boxes and a ramp to try things on, and the light. Replace it with your own level. |
| `Menu.cs` | Title, pause, settings and saving. `Begin`, `Play` and `Keep` in `Game.cs` fill it in. |

`Assets/manifest.json` is an empty list for your own files. When the game gets a goal, show that the player has won first and let `IsComplete` say so a few seconds later, because the window closes when it is true, and change `CommandReplay` so that the recorded run gets there.
