# Oathbreaker

![Radu throws his cloak open under the rose window of the great hall.](../../docs/oathbreaker.jpg)

A third-person sword fighting game of 10 to 20 minutes. Transylvania, 1476: a knight swore to keep faith until death, and his lord found a way to never die. Walk up the pass in the snow, get into the castle over the walls or through the cellars, and end the oath in the great hall. Radu breaks the pillars you hide behind, and the vault comes down with them.

| Keyboard and mouse | Gamepad | Action |
| --- | --- | --- |
| W A S D, mouse | Left and right stick | Walk and look |
| Left button | RB | Strike |
| Hold the left button | RT | Heavy blow, which breaks a guard |
| Right button | LB | Guard. Raise it as the blow lands to parry. |
| V | LB and RB | Strike with the shield |
| Space | A | Step aside, climb |
| Shift | L3 | Run |
| C or Ctrl | B | Walk softly. A strike from behind, or on a sleeper, kills. |
| Q | R3 | Face a foe |
| R | X | Drink from a flask |
| F | Y | Use, rest, read |
| Esc or Tab | Start | Pause |

A brazier fills your health and flasks. After a death you go on from the last fire, the last new place or the last fight you won, and the blows on that stretch lose an eighth of their force each time. The settings change the sound, the subtitles, the detail of the picture, how its edges are smoothed, and whether an HDR screen gets brighter highlights. "Take a picture" in the pause menu lets you fly around the scene while it stands still. Take the picture with your computer's own key for it: the list of buttons goes by itself.

From the repository root, play in a native window.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run samples/Oathbreaker/Art/recipes.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll prepare --project samples/Oathbreaker
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Oathbreaker
```

To play in a browser, build the release page and serve the folder. It is [the page for players](../../docs/player-page.md) with the game's own curtain and lighter models. It needs the `wasm-tools` workload and a browser with WebGPU on a computer with a graphics card. Serve `.wasm` as `application/wasm` and compressed.

```sh
dotnet run samples/Oathbreaker/Web/release.cs -- artifacts/oathbreaker
```

A browser starts the game's types in another order than a PC. `dotnet run samples/Oathbreaker/Art/starts.cs` finds the ones that depend on it, without a browser.

## Inspect the run

[Walkthrough.cs](Story/Walkthrough.cs) plays the game with a player's buttons. It has to look, walk, climb, fight and read its way through, and it can take either way:

```sh
dotnet run samples/Oathbreaker/Art/story/walk.cs -- down-brisk
dotnet run samples/Oathbreaker/Art/story/looks.cs -- up-brisk
```

`looks.cs` draws the walk as well, and fails when a moment needs a shader that [`Looks` in Game.cs](../../docs/pipeline-cache.md#prepare-what-a-game-will-need) did not prepare behind the loading screen.

`dotnet run -c Release samples/Oathbreaker/Art/fight/arms.cs` samples the whole cast, including the three phases of Radu. It estimates arm clearance from the outline of each trunk. Loose clothes and ornaments can make this estimate conservative. Add `-- --check` to check the joints, footing, paired grips and weapon clearance against armour and shields. It also follows wrist linen and the close-up cloak mesh during fast moves, knockdowns and deaths, and checks boots and knee plates against a flat floor. The checks allow contact at the collar and where a fallen body pins cloth to the floor.

## How it works

The [shared design](DESIGN.md) has the story, the look, the level and the folders. All models are ours and made from text: the armour from [Sculta](../../docs/sculta.md) plates in `Art/knight` and `Art/foes`, the castle from generated masonry in `Outside` and `Inside`, the cloaks from [simulated cloth](../../docs/cloth.md).

- [Kind.cs](Fight/Kind.cs) describes a fighter: every move tick by tick, what cancels into what, and where a blade reaches. The player and the foes follow the same rules.
- [Clash.cs](Fight/Clash.cs) finds what a blade meets on its way between two ticks: a body, and which bone of it, or a wall.
- [Chambers.cs](Chambers.cs) lists the rooms and openings of the castle. The player and the vampires hear by the same list, so an open door or a stair carries a fight on, and a shut door muffles it. `dotnet run samples/Oathbreaker/Art/foes/ears.cs` prints how much.
- [Night/Prints.cs](Night/Prints.cs) presses boots, dragged feet and fallen bodies into the snow with the engine's [tracks](../../docs/weather.md#tracks-in-snow). `Art/outside/snow.glsl` draws them in the castle's own snow, and what falls all night fills them again.
- [Ruin.cs](Inside/Ruin.cs) breaks the pillars and brings the vault down. Every piece of rubble is solid afterwards.
- [Tale.cs](Story/Tale.cs) carries the story from stage to stage, with cutscenes, checkpoints and the save.
- [Mood.cs](Night/Mood.cs) lights each room, and [Shade.cs](Night/Shade.cs) draws the shadow of the lord, which moves before he does.
- [Soundscape.cs](Sound/Soundscape.cs) mixes the rooms, the score and the voices.
