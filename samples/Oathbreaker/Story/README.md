# The tale: facts, cutscenes and words

`Tale` turns the pieces into one game. It reads the player's command before the world advances and looks at the world afterwards.

## Facts

`World.Facts` is the memory of the castle. A brazier saves it, and after death the world is laid out again with the saved facts. So a place that a fact changes must ask `level.Facts` in `Lay` and follow new facts in `Tick`. Someone whose `<id>-fell` is known is not placed again.

The tale also keeps the way by itself: after a scene, where a place begins for the first time (`way-<stage>`) and after a brother has fallen. He comes back where he last stood on firm ground with nobody near, with full health and the flasks he had, but at least two. Only a brazier fills everything. Every death on the same stretch takes an eighth off the blows that he gets there, down to half (`Fighter.Mail`).

`Art/story/walk.cs` plays the whole game with a player's buttons and starts a second game at every place that is saved. The visual checks run it for both endings, so a change that leaves the way blocked or a saved game broken does not pass. The last page tells how long the night was, how often the knight fell, what he read, and which way and which ending are still to find. `Tale.Spent` and `Tale.Deaths` are saved with the place for that.

| Fact | Set by | Means |
| --- | --- | --- |
| `castle`, `gate`, `ilie`, `doors`, `throne` | Story | That cutscene has been seen |
| `portcullis-fell` | Story, in `gate` | The portcullis drops now and its solid closes the passage |
| `ilie-met`, `matei-met`, `toma-met` | Story | The brother has spoken and may fight. Before that he waits. |
| `ilie-fell`, `<id>-fell` | Story, when a foe's health is gone | |
| `chapel-open` | Inside | The bar of the south door is lifted, which opens the short way back |
| `hall-open` | Story, in `doors` | The doors to the great hall swing open |
| `shadow-stands` | Story, in `throne` | Radu's shadow stands up while he sits |
| `radu-stands`, `radu-risen` | Story, in `throne` | He gets up. After `radu-risen` his mind may fight. |
| `radu-smashes` | Foes | The second phase begins |
| `roof-open` | Inside | The last pillar took the roof with it |
| `dawn`, `radu-burns` | Story, in `dawn` | The sun reaches the floor, and the third phase begins |
| `radu-kneels` | Story, when Radu's health is gone | He kneels and waits for the choice. He must not fall over. |
| `radu-freed`, `freed` | Story, in `mercy` and `sun` | He turns to ash. The game is over. |

## Writings

`Script.Writings` holds what the knight can read, where he stands for it and where it gleams until he has. `Handwriting` puts it into the world: two papers on nails, and marks in ink, chalk and scratches that Night's shader lays over whatever stone is there. The tally on the west wall counts two hundred and fifteen days, and the roll has twelve lines with the last one struck out.

## Cutscenes

`World.Staged` names the cutscene on screen with its tick and length, or is null. Minds rest, and every fighter gets an ordinary `Intent` from `World.Directions`, with an optional `Acting` pose on top. Set `OATH_STAGE` to a name in `Cutscenes.All`, such as `throne`, to start in one: `look.sh out.png throne@600`.

## Pictures

"Take a picture" in the pause menu opens `Page.Photo`, a page without lines. While it is open, `Photo` flies a camera of its own around the scene. The world stands still under it, and nothing of it is part of a replay. It stays out of walls and near the knight.

## Two clocks

`World.Tick` starts over whenever the world is laid out again. `World.Time` goes on from the start of the game, in menus too, and is what a picture counts by. Use the first for rules and the second for whatever is drawn for a while, such as sparks. Starting at a place with `OATH_STAGE` makes both the same, so also try such things from the title.

## Cues of the tale

`gleam` (something unread is near), `voice` (`Who` is the line's id in `Script.Lines` and `Strength` its seconds), `rest`, `page`, `died`, `chisel`, `lightning` (it strikes where the cue is, see `Night/Storm.cs`), `menu-open`, `menu-close`, `menu-move`, `menu-turn`, `menu-choose`.
