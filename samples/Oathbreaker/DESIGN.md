# Oathbreaker: the shared design

A third-person sword fighting game of 15 to 20 minutes, made to show everything Mantis can do. It runs on the desktop and in the browser. You can win, lose and replay it. Everyone who builds a piece reads this first. The game's owner asked for "comobat, scenery, cinematics, gameplay, story, aaa graphics, sounds and everything", models that are "top top notch", mechanics of AAA quality, and "a vampire setting, and a castle like Dracula from the movie".

## The story

Transylvania, 1476. A knight swore to Voivode Radu Corvane: FIDEM SERVABO VSQVE AD MORTEM, *I will keep faith until death*. In the winter of the siege Radu found a way to hold his castle forever. He drank, and made his knights drink. He took death away, so the oath can never end. One knight refused and walked out into the snow. Now that knight comes back with the first word chiselled off the helmet, to give the old brothers their end and to finish the oath in the only way it can be finished.

- The knight never takes the helmet off and speaks little. Radu speaks often, from everywhere, courteous and tired. The fallen brothers remember.
- **The signature:** Radu's shadow does not follow him. It moves first. On the walls it reaches, points and draws its sword before he does. In the fight the shadow is the honest telegraph.
- **The end:** in the great hall Radu smashes the pillars you hide behind. Every pillar he breaks takes part of the vault with it. The last one opens the roof to the dawn. He burns, asks to be released from *his* oath, and you decide whether to finish it or let the sun do it.

## The look

Gothic romance and dread, like the 1992 Dracula film: painted skies, theatrical light, blood red against blue black. Take the mood, never a design, a shot, a costume, a name or music from the film. Everything here is our own.

- **Colour.** The night is blue black to cold slate. Red belongs to the lord: his banners, his cloak, roses, blood, the horizon behind the castle. Candle gold marks safety and the way forward. Blue flames stand in the snow of the pass and burn without heat. Dawn, at the very end, is the first warm wide light in the game.
- **The castle** stands on a needle of rock above a gorge. From the pass its towers read as a huge figure seated on a throne, black against the moon. Closer it is a wreck of too many centuries: blind arcades, ribs like a rib cage, buttresses like claws, roofs burst by the siege, frost, dead roses.
- **Inside** everything is too tall. Few lamps, long shadows, dust in shafts of moonlight, wax, tarnished gold, worm-eaten oak, velvet turned to web.
- **Weather.** Light snow in the pass, ground mist, gusts on the walls, still air below.

## The standard

The knight's helmet (`OATH_STAGE=armoury`) sets the bar: every edge is turned, every plate has a thickness, wear follows use, dirt follows shape. Hold everything to it.

- **Models** are ours, written as text for Sculta or generated in C#. No downloaded models. Photo-scanned ground, rock and plant *materials* under CC0 are allowed with a note of source and license, generated ones are preferred. No bare realistic faces: helmets, hoods, masks, bandages, shadow.
- **Shape before surface.** First a silhouette that reads at 30 metres, then forms, then detail. Nothing is a plain box: stones are chipped, joints are uneven, timber sags. Nothing floats and nothing passes through anything.
- **Judge pictures, not code.** After each step take pictures from the player's height with `look.sh`, look at them critically next to what a big studio ships, write down the three worst things and fix them. Repeat until you would put it on the box.
- **Play is a rule machine.** Everything in ticks is deterministic: no clock, no unseeded randomness, no reading from drawing. Solids match what is drawn to 5 cm wherever a body can touch.
- **Budget for a middling gaming PC at 1440p and 60 frames:** 3 million triangles and 900 draws in view, the knight 250,000 triangles, a foe 100,000, 40 lamps in view of which 6 cast shadows. Use `LodGroup`, `ResidentScene` and instances. A software renderer cannot measure frame rates, so count.

## The way through

`Layout.cs` holds every measure. The player walks north (-Z).

| Stage | What happens | About |
| --- | --- | --- |
| `pass` | A road up the gorge in snow. Blue flames, a broken coach, wolves far off, the first thrall. The castle comes into view. | 2 min |
| `bridge` | A broken bridge. You cross the gap on one beam in the wind. The portcullis falls behind you. | 1 min |
| `ward` | The courtyard. The duel that teaches the game, against a fallen brother. The chapel is barred from inside, so there are two ways on. | 3 min |
| `walls`, `tower` | **Up:** climb the west wall, fight on the walkway in the wind, ring or silence the bell, cross the roof bridge into the chapel's gallery. | 4 min |
| `crypt` | **Down:** sneak past sleeping vampires by candlelight, or wake them and pay for it. Comes up in the chapel. | 4 min |
| `chapel` | Both ways meet. A fight between pews, then the doors open. A brazier to rest at. | 2 min |
| `hall` | Radu, in three phases, and the dawn. | 5 min |

A brazier is a checkpoint: it fills your health and flasks. Death brings you back to the last one.

## The pieces

| Piece | Folder | Does |
| --- | --- | --- |
| Lead and knight | `Body/`, `Knight/`, `Art/knight/`, `Game.cs`, `World.cs`, `Layout.cs`, `Studio.cs` | Shared contracts, skeleton, the knight, joining and playtests |
| Fight | `Fight/` | `Fighter`, moves and their animation, hits, parries, player control, camera, climbing |
| Foes | `Foes/`, `Art/foes/` | Thralls, strigoi, fallen brothers and Radu: models, moves, minds, where they wait |
| Outside | `Outside/`, `Art/outside/` | Pass, bridge, gatehouse, ward, walls, tower, the castle's mass, rock and masonry surfaces |
| Inside | `Inside/`, `Art/inside/` | Crypt, chapel, stairs, great hall, pillars that break, furniture, glass, wood, cloth and metal surfaces |
| Night | `Night/`, `Art/night/` | Sky, moon, dawn, fog, snow, fire, sparks, blood, post effects, the shadow that moves first |
| Sound | `Sound/`, `Art/sound/` | Effects, beds, rooms, music, voices |
| Story | `Story/`, `Art/story/` | Opening, cutscenes, ending, dialogue text, objectives, checkpoints, HUD, menus, pause |

Rules that keep eight people out of each other's way:

- Change only your own folder. Need something from a shared file or another folder? A small additive change is fine: say so in the pull request. Anything larger, message the lead's thread.
- Your recipe is `Art/recipes/<piece>.json` with paths relative to `Art/`. Prefix your names with your piece, such as `inside_velvet`. `Art/prepare.json` and `Assets/` are generated and stay out of Git for now.
- Everything is namespace `MantisProject`, `internal`, and follows the engine's style: short doc comments in plain English, single-file C# tools instead of Python, no new packages.
- Something happened? Call `world.Say("clash", at, direction, strength, who)`. Sound, effects, rumble and camera listen. The names so far: `swing`, `hit`, `clash`, `parry`, `break`, `step`, `land`, `fall`, `roar`, `bell`, `gate`, `door`, `rubble`, `flame`, `drink`, `howl`, `bat`. Add your own.
- Branch from `torsten/project-thread-rx315s` and open your pull request **against that branch**, not `main`. Push early: the first useful version within the first hour, then small pull requests often.
- **Merge your own pull requests** into that branch, nobody has to approve them. Before each merge: merge that branch into yours and resolve conflicts, run `Art/recipes.cs` and `mantis prepare`, then `mantis run --project samples/Oathbreaker --verify` must pass and `look.sh` must show your stage and one other without errors. If the shared branch is broken, whoever sees it first fixes it. Only the lead merges that branch into `main`.
- Tools for a fresh container: `/mnt/project-files/oathbreaker/setup.sh` and `look.sh`. `OATH_STAGE`, `OATH_EYE` and `OATH_GREY` are explained in `Studio.cs`.
