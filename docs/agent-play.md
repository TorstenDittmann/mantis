# Play the game as an agent

`play` with steps plays a game without a window. A step says where to go or what to press. The answer says how each step ended, what happened and what the state is now, and the MCP tool also returns a picture. It needs 0.4.0-beta.15 or later. Use it to try something as a player would, to get to a moment that you want to see, and to make the replay of the game.

## Play some steps

```sh
mantis play --steps '[{"walkTo":"door"},{"press":["interact"]},{"move":[0,1],"hold":["sprint"],"ticks":60}]' --save a.json
```

The MCP tool takes `{"steps":[{"walkTo":"door"},{"press":["interact"]}]}`. It captures the last tick unless `picture` is false.

The steps are made for the controls of a [command game](commands.md), so they turn into the same buttons and sticks that a player uses. Nothing is moved by hand, and a wall stops the player as always.

| Field | What it does |
| --- | --- |
| `walkTo` | Go to an object of `State` by its ID, or to a place: `[x, z]` or `[x, y, z]`, and `[x, y]` in a flat game. The step ends when the player is there |
| `within` | How close is close enough for `walkTo` |
| `lookAt` | Turn the view to an object or a place |
| `move` | Hold the stick `[right, forward]`, each from -1 to 1 |
| `turn` | Turn the view by `[right, up]` in degrees |
| `press` | Press buttons in the first tick of the step, such as `jump`, `fire` or `interact` |
| `hold` | Hold buttons for the whole step |
| `type` | Type text, in a game that asks for it |
| `input` | The named input of a simple game without a stick, such as `use` |
| `inputs` | Raw inputs as a replay file has them |
| `ticks` | How long the step lasts, or the most that `walkTo` may take. 60 are one second |
| `until` | End the step when this event happens |

A game that opens with a menu needs a press first: `{"press":["jump"]}` chooses Play in the templates.

## Read the answer

Each step has the ticks it took and how it ended: `arrived`, `time`, `event`, `completed` when the game is over, or `blocked` with a reason. After a blocked step the others are not played. `walkTo` goes in a straight line and does not look for a way around a wall. `events` has up to 40 events of these steps. With more, the most frequent kinds are left out first, and `eventCounts` has the number of each kind. Look at the picture, or call `capture` with `"draw":"all"`, and add a place in between.

`State` has to say where things are. Give each object that matters `x`, `y` and `z`, and the player the ID `hero` or `player`. If it has another one, name it with `object`.

## Go on, or go back

Give the `runId` of the last answer, or `--from a.json` on the command line, to go on where it ended. Add `tick` to go on from an earlier moment and try something else. The game plays the recorded inputs again up to there, so this also works after an edit of the game, as long as they still fit.

## Save the way as the replay of the game

With `"saveAs":"Assets/replay.json"`, or `--route Assets/replay.json`, the inputs of the whole run become a file. The game reads it with one line, and then `run`, `playtest` and the exports use it.

```csharp
public override Replay<PlayerCommand> CommandReplay => RecordedPlay.Commands(this);
```

A game with simple inputs uses `Replay => RecordedPlay.Inputs(this)`. The steps are in the file too. When walls or speeds have changed and the old inputs no longer reach the end, play them again:

```json
{"stepsFrom":"Assets/replay.json","saveAs":"Assets/replay.json"}
```

On the command line, `--steps` takes the saved file too: `mantis play --steps Assets/replay.json --route Assets/replay.json`.

If a step is blocked now, the file stays as it was, and the answer says which step it is. `run` with `"replay":"Assets/way.json"` plays such a file without making it the game's own, for example to test how a player loses.

## Play against someone who reacts

An enemy does something else after every change of the way, so a list of inputs that was written by hand never lasts. Go in short steps and let events end them: `{"walkTo":"guard","until":"hurt"}` runs into the guard, and `{"ticks":300,"until":"lost"}` waits until he gives up. When a step goes wrong, go on with `tick` from the moment before it and choose another way. The saved file keeps the inputs that worked, and `stepsFrom` plays the same plan again in the changed game.

## Limits

- Games for several players at once are not supported.
- Steps know nothing about enemies. In a fight use short steps and look at the state after each one.
- Steps that aim need a game that turns its view with the look stick. In other games `move` toward the target first.
