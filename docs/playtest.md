# Find faults with a playtest

`mantis playtest` plays your game from start to end and tells you what is probably wrong with it. It needs no test code. An agent can call it after each larger change and look at one picture of the whole run instead of asking for many single captures.

```sh
mantis playtest --project MyGame
mantis playtest --project MyGame --web
```

It plays the replay that is built into the game, and then lets [three players](#players-who-see-the-game-for-the-first-time) try the game who have never seen it. In a game that plays online, [a cheating player](#a-player-who-cheats) also looks for holes in the rules. `--from run.json` plays a [saved run](replay.md) instead, and `--seed N` changes the seed. Most faults can only be found where the replay goes, so record one that visits every place.

The report goes to standard output as JSON. The folder `artifacts/playtest/001`, or the new one named with `--out`, gets `report.json`, the inputs of the first-time players and `sheet.png`: pictures spread over the run, each with its number, time and tick. A red frame marks an area that flickers. The exit code is 0 without a fault, 1 with at least one, and 2 when the game cannot be played at all.

| Option | Effect |
| --- | --- |
| `--from FILE`, `--seed N` | Play a saved run, or the built-in replay with another seed. |
| `--until N` | Stop at this tick, the first-time players too. |
| `--players N` | How many players try the game for the first time, 0 to 8. The default is 3. |
| `--cheater auto` | `auto` sends the cheating player into games that play online, `on` into every command game and `off` into none. |
| `--pictures N` | Pictures on the sheet, 2 to 48. The default is 12. More pictures also find more flicker. |
| `--width`, `--height`, `--quality` | Size and [preset](projects.md) of the pictures. The default is 640 by 360 and `auto`. |
| `--budget SECONDS` | Time to look for flicker, 240 by default. After it, the sheet is still completed with single pictures. |
| `--web` | Also export the page and load it in a browser. |
| `--page DIR` | Load a page that is already exported. |
| `--no-build` | Reuse the last build. |

## Read the report

```json
{"found":{"faults":1,"warnings":0,"notes":0},
 "faults":[{"code":"soundRestarts","severity":"fault","tick":0,"time":"0:00.0","until":1680,
   "message":"The loop \"street\" started 1681 times between ticks 0 and 1680, so only its beginning is ever heard, as a buzz.",
   "fix":"Return the same SoundClip object from Loops on every tick. Load it once and keep it in a field. A new clip under the same key restarts the voice.",
   "evidence":{"sound":"street","loop":true,"starts":1681,"clipSeconds":60,"times":1}}],
 "skipped":[{"part":"browser","reason":"Not asked for. ..."}]}
```

A `fault` is something a player will notice. A `warning` is likely wrong but may be meant. A `note` is worth a look. Use the `tick` with [capture](replay.md), [pick](picking.md), [audit](geometry-audit.md) or `inspect` to look closer. `skipped` names each part that did not run and why, so an empty list of faults is never mistaken for a full check.

| Code | What it means |
| --- | --- |
| `crash`, `loadingCrash` | The game threw an error, with its tick and stack. `loadingCrash` is an error in `Loading`, `Looks` or the first scene, which captures never run. |
| `notCompleted` | The replay does not reach the end. |
| `replayDiffers`, `drawChangesState` | The same inputs gave two results, or drawing changed the game. |
| `playerStuck` | The player stays in one place for four seconds or more while the inputs keep moving it. |
| `nothingHappens` | No event for 20 seconds or more. |
| `firstTimeLost`, `firstTimeCannotLeave` | A first-time player came no closer to the goal for 90 seconds, or could not get out of one place. |
| `firstTimeNoGoalShown` | The game showed no goal for 30 seconds after it had shown one. |
| `firstTimeThrownBack` | One failure cost a minute of play or more. |
| `firstTimeKeepsFailing`, `firstTimeFellOut` | Eight failures at one goal, or a fall out of the level that does not end. |
| `cheaterCrash`, `cheaterBreaksState` | Made-up commands stop the game, or lead to a state with broken numbers or one that a server cannot send. |
| `cheaterTooFast`, `cheaterReachesFar` | A button pressed on every tick brings far more than a fast finger gets, or a button works on something far away. |
| `soundRestarts` | A sound starts again on every tick or two, so it buzzes. |
| `soundClips`, `soundFails` | The mix is too loud and gets cut off, or a sound cannot be played. |
| `silence`, `noSound` | Nothing sounds for 20 seconds, or at all. |
| `facesInward`, `normalsInward` | A surface shows its undrawn back to the camera, or is lit from the wrong side. The evidence has its place in the picture as a share of width and height. |
| `geometry` | An error that an [audit](geometry-audit.md) also reports. |
| `overlappingFaces` | Two objects have [faces in the same plane](geometry-audit.md#overlapping-faces), which flicker as the camera moves. It names both, the place and how far to move one. Pairs that fill little of the picture share one `note`. |
| `flicker` | Pixels jump between light and dark from frame to frame. The evidence has the area and the surface in it. |
| `blackPicture`, `blackFlash`, `emptyPicture`, `frozenPicture` | Pictures are black, black for one frame, one plain color, or do not change while the game does. |
| `slowTicks`, `slowScenes`, `slowSoundCalls` | Processor time of a tick, of `Draw` and of the sound methods. |
| `slowFrames`, `lateShaders` | Pictures that take too long, and shaders that are first built during play. |
| `pageCrash`, `pageStuck`, `pageFrozen`, `pageBlack`, `pageErrors` | The exported page fails, never finishes loading, stops drawing, is black, or reports errors in its console. |

Some findings can be meant. Lightning flickers, a story can be quiet, and a camera can be inside a building with one-sided walls. Read `message` and look at the picture before you change anything.

## Players who see the game for the first time

The replay knows the way, so it never gets lost. You know the way too. So a playtest also sends players through the game who know only what the picture shows. They notice a new goal a moment late, walk there, bump into things, look for a way around, try the buttons when nobody names one and fail in fights. If they get lost, a person probably does as well.

They need two things from the game. `State` has the player as an object with a position, and `CurrentGoal` returns what the picture tells the player to do:

```csharp
public override PlayerGoal? CurrentGoal => _lit < 5
    ? new($"Light the lamps: {_lit} of 5", _lamps[_lit].At, PlayerButtons.Interact)
    : new("Go home before the tide", Home);
```

Be honest in it. Give the place only if a marker, a light or something else that nobody misses shows it, and the button only if the picture names it. A place that only the code knows makes the test pass and leaves your players lost. Draw the line and the marker from the same property, as the [recipe](recipes.md#say-what-to-do-now) does. A game that returns nothing is not tested, and `skipped` says so.

The ticks in `evidence` belong to that player and not to the replay, so these faults have no `tick`. `evidence.file` has the player's inputs. Play them and look at the moment where it went wrong:

```sh
mantis play --steps artifacts/playtest/001/first-time-player-2.json --save lost.json
mantis capture --from lost.json --tick 3100 --out lost.png
```

A finding of all three players is a `fault`, and of one or two a `warning`. `measurements.firstTime` says how each run ended: `finished`, `defeated`, `lost`, `stuck`, `fell`, `gave up`, `crash`, `time` after ten minutes of play, or `slow` when a run took 40 seconds of real time. The last two are no fault, but the rest of the game is untested.

These players are simple. They see walls, steps and edges in the picture, and after a while they notice that a boat or a car goes where its bow points. But they know no enemy's plan, no puzzle and no hint in a drawing. They fight badly, and in a flat game they learn of a gap by falling into it. So `firstTimeKeepsFailing` is only a warning. When they finish, the way is clear. That does not make the game fun: for that, let a person play.

## A player who cheats

In an [online game](online.md), a changed client can send commands that no hand can make. The server refuses malformed ones, but only your rules know how often a gun may fire. So a playtest also lets a cheating player into every game that derives from `OnlineGame<T>`. It starts at several moments of the replay and tries three kinds of tricks:

- **Every tick.** It presses each button 60 times per second. The same moment is also played with the button held, and tapped up to ten times per second. `cheaterTooFast` reports an event, a new object in `State` or a distance that the cheater gets at least 1.6 times as often or as far.
- **From far away.** It presses `Interact` and `Use` where the player in the replay was still far from the object. `cheaterReachesFar` needs the player and the object in `State` with a position, and an event with the ID of the object.
- **Extreme numbers.** It sends full turns, all buttons at once, random commands and movement so small that its square is zero. An error in the rules ends the room for everybody, and so does a state that the codec cannot write and read again.

```json
{"code":"cheaterTooFast","severity":"warning","tick":0,
 "message":"Who presses Fire on every tick gets 120 times \"fired\" in two seconds, and a fast finger 24.",
 "evidence":{"buttons":["fire"],"effects":{"fired":{"cheater":120,"person":24}},"file":"artifacts/playtest/001/cheater-1.json"}}
```

`tick` is where the cheating begins. `file` has all inputs from the start, for `mantis play --steps`. A crash and a broken state are faults. An advantage is a warning, because a button may be meant to work that often. To close a hole, keep the tick of the last use in the state and check distances in the rules. A pause in the picture or the sound stops nobody.

A game without a server does not need this. If you check its high scores on a server, ask for it with `--cheater on`. Events named `rejected`, `refused`, `denied` or `blocked` count as the rule at work.

The cheater only does what the replay gives it a chance to do, so let the replay use every weapon and every door. It takes up to 30 seconds. With slow ticks it covers only the beginning, and `skipped` says so. It doesn't find inhuman aim, several players who work together, or a player who sees what the picture hides. No finding means that these tricks failed, not that the game is safe.

## What each part needs

The first part needs only the .NET SDK. It runs `Loading` as the hosts do, plays the replay twice, listens to it through the game's own mixer and looks at the surfaces on the processor.

The pictures need a graphics device. In a container without a graphics card, Mesa's software Vulkan driver works. Times from a software renderer say nothing about a real graphics card. The report says so in `measurements.pictures.frameMs.renderer`, and it then only compares the moments of the game with each other.

`--web` needs Chrome, Edge or Chromium. Playtest looks in the usual places. Set `MANTIS_BROWSER` to the program file for any other place. It opens the page headless with a new profile, waits through the loading step as a player does, lets the game run for five seconds and then reads two pictures. `measurements.browser` has the loading time and the size of the files. The files come from this computer, so add the time to download them.

## Use it from an agent

The [MCP server](agents.md) has the tool `playtest`. Its arguments are `runId`, `seed`, `until`, `pictures`, `players`, `cheater`, `quality`, `web` and `noBuild`, all optional. The result holds the same report, and the sheet comes back as an image that the agent sees directly. A playtest that finds faults is a successful call. Only a game that cannot be built or played is an error.
