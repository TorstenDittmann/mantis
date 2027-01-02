# Working on this Mantis game

Mantis is a C# engine for 3D and 2D games. It most likely has the system that you are about to write, and it is newer than what you know about it. Look it up first.

## Look it up

- `mantis docs` lists the guides and examples of the installed version. `mantis docs search climb a ledge` finds one, `mantis docs physics#joints` prints a section and `mantis docs example-walk` a whole small game. `mantis docs CharacterCapsule` prints a class of the engine with its members and comments. The MCP tool `docs` does the same.
- The engine's source is under `obj/mantis/sdk-*/src` after the first build. Read it when the comments are not enough. Do not edit it.
- Read `mantis docs making-games` before you start on a game or its look. It says how to get from an idea to something worth playing: prove one minute with grey boxes, then show the owner three looks to choose from, and only then make it beautiful.

| For | Guides and examples |
| --- | --- |
| Shots, health, the goal of the moment, items, keys, waves, a new try after death | `recipes`, `example-arena` |
| Moving and climbing, bodies, doors, ropes | `physics`, `example-walk`, `example-physics`, `soft-bodies`, `cutting`, `structures` |
| Enemies, paths, crowds, traffic | `ai`, `navigation`, `traffic`, `example-enemy` |
| People and animals | `example-figure`, `animation`, `motion-matching`, `faces`, `hair-fur-skin`, `cloth` |
| Hits, shake, slow motion, explosions | `game-feel`, `impacts`, `fire-and-smoke`, `particles`, `example-impact` |
| Models and surfaces from code | `shapes`, `materials`, `surface-shaders`, `sculta`, `example-materials` |
| Light and air | `local-lights`, `day-night`, `atmosphere`, `live-light`, `hdr`, `post-effects`, `example-night` |
| Land, weather, water | `terrain`, `caves`, `voxels`, `weather`, `seasons`, `wind`, `water`, `example-sea` |
| Sound and music | `audio`, `example-sound` |
| Camera, cutscenes, dialogue | `cameras`, `timeline`, `dialogue` |
| Menus, text, controls, saves | `ui`, `bindings`, `saves`, `example-menu` |
| 2D | `2d`, `example-platformer` |
| Levels from a seed, several players | `levels`, `split-screen`, `online` |

## Rules of the game code

- The game runs at 60 ticks per second. Rules and movement belong in the tick. `Draw` only shows the state and never changes it, because it runs at another rate and not at all in a headless run.
- The same inputs give the same result everywhere. In a tick use the seed and the tick number, never the clock or `Random`. Use `PortableMath.Lerp` and `PortableMath.Transform` instead of `float.Lerp`, `Vector3.Lerp` and `Vector3.Transform` with a matrix, and avoid `MathF.Sin`, `Cos` and `Atan2`, because their last bits differ between the desktop and the browser.
- `State` holds what you want to check later: positions, health, doors, whether the game is won. `Emit` an event for everything that makes a sound or an effect.
- `CurrentGoal` returns what the picture tells the player to do now, with its place only if a marker shows it. Draw the line and the marker from it. In a game with the menu of a template, override `Goal`.
- The replay plays the game from start to end. Change it when the game changes. It is how you test and how you get to the moment that you want to see. Do not write its inputs by hand: play the way with `play` and save it, see `mantis docs agent-play`.
- Never put two visible faces in the same plane, because they flicker. Let one thing sink a few centimeters into the other or stand out by at least one, and use a decal for signs, dirt and markings. Give every batch an `Id`, so that reports can name it.
- Build meshes and textures once, keep them and draw them many times. For a color, start dark: a linear value of .05 to .25 is a normal surface.

## Each change

1. Run `mantis doctor --json` from this folder once at the start. Only run trusted project code.
2. Edit the source. The server or terminal can stay open.
3. `run` with `{"verify":true,"expectComplete":true}` builds, plays the replay twice and compares. A compiler error leaves the last run available. Fix the reported line and try again.
4. **Play it.** `play` with `{"steps":[{"walkTo":"door"},{"press":["interact"]}]}` walks to an object of `State`, presses the button and returns the state, the events and a picture. Go on from there with its `runId`. When the way reaches the end of the game, add `"saveAs":"Assets/replay.json"`, and let the game return `RecordedPlay.Commands(this)` from `CommandReplay`.
5. When something is wrong, `inspect` an object of `State` at a tick and `compare` two runs to find the first difference. `capture` with `"draw":"all"` shows colliders, routes and sight over the frame.
6. **Look at it.** `capture` with `"includeImage":true` returns the picture of a tick, `sequence` a row of them. For another way to play, such as losing, save it with `run --replay` and `--save`, and give the file to `sequence --from`. Numbers do not tell you that a wall is ugly or that an arm bends backward. Captures need a graphics device. On Linux without one, install a software driver, for example `apt-get install mesa-vulkan-drivers xvfb`, and start the command with `xvfb-run -a`.
7. After each larger change call `playtest`. It plays the whole replay, looks for flicker, overlapping faces, black pictures, buzzing or missing sound, a player who is stuck, slow ticks and crashes, and returns one sheet of pictures over time. Three players who know only `CurrentGoal` also try the game and say where they get lost, stuck or thrown back too far. If `skipped` names `firstTime`, the game does not say its goal yet. In an online game a cheating player also reports what the rules let through. Look at the sheet, fix what it lists, and only then ask the owner to play.
8. Name the three worst things in the pictures, fix them and look again. Do several rounds before you call it done.

The tools are the commands `check`, `run`, `play`, `inspect`, `compare`, `capture`, `playtest` and more. `.mcp.json` and `.codex/config.toml` connect Claude Code and Codex to them. Other clients start `mantis mcp --project .` in this folder. You can also type them:

```sh
mantis run --verify --expect-complete --save before.json
# Edit the game here.
mantis run --verify --expect-complete --save after.json
mantis compare before.json after.json
mantis capture --tick 120 --out look.png
```

Leave out `--no-build` after an edit. `run` and `capture` have hosts of their own, and a build of one does not update the other.

Exit code 1 from compare means that the recordings differ. Use a new file name for each recording and picture.

## Show it to the owner

`mantis play` opens the game on their computer and `mantis live` keeps an open page up to date while you work. From a container, call `live` with a `note` after each change, then update their private page with the returned `changed` and `removed` files. With `update` set to true a code edit needs only the returned `update` file. `export_web` makes a site to serve over HTTP. Ask before you share the game with anyone else.

Keep source, assets and recipes in version control. Leave `obj`, `Mantis.local.props` and build outputs alone. Back up saves before you change their format. Look for private data in recordings before you attach them to a bug report. What the starting files do, and a first edit to try, is in `README.md`.
