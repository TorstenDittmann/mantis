# At the Mountains of Madness: the shared design

A first-person horror and action game of about three hours. It plays the whole of Lovecraft's *At the Mountains of Madness*, all twelve parts, in fourteen chapters. It runs on the desktop and in the browser and is published without any debug menu. Everyone who builds a piece reads this first.

The owner, Torsten, asked for:

> mountains of madness, keep in mind i wanna play the whole story

> sounds and music needs to be top notch and cc0 or generated; graphics need to be AAA quality like a game worth 60$; gameplay needs to be entertaining; swarm it if needed

> genre is should be like horror/action

> atmosphere is also very important

> i have a feeling we are progressing a bit too fast, keep in mind:
> * AAA models/textures/animations without assets
> * AAA sounds
> * immersive atmosphere
> * good gameplay

He also said earlier, about other games: no cinematic, it must be gameplay; models "top top notch"; mechanics "on aaa quality"; "only ever use cc0 assets or build them yourself"; sounds that are only computed are "really really really bad", so start from real recordings.

## The story, and what we add

Geologist William Dyer tells it years later, to stop the next expedition. The book is in `book.txt` next to this file's copy in the project files. It is the version that *Astounding Stories* printed in 1936. **Use only that text.** Newer editions carry restored text that is still protected. Leave out Tsathoggua, Commoriom and Uzuldaroum, which are Clark Ashton Smith's, and the brand name of the planes.

Everything in the book happens in the game, in the book's order and with its measures. Between the lines the book leaves holes, and there we put the action. The largest one: fourteen Old Ones were found. Six were damaged and lie buried in the snow. Eight woke up. Four of them die in the tunnel without their heads. The book calls the others "the absent four", asks where they are, and leaves it at this: "It was not fear of those four missing others, for all too well did we suspect they would do no harm again." In our game Dyer knows that for certain, and he has a reason not to write down why. They hunted the two men, and the two men killed them:

| Of the eight | Where |
| --- | --- |
| one | never left the camp, chapter 6 |
| one | follows over the roofs of the city, chapter 8 |
| two | come back to what they packed, chapter 10 |
| four | lie in the tunnel, chapter 13. The shoggoth was faster |

You fear them and kill them. Then, in chapter 11, you are one: you wake among screaming animals that tear at you, you defend yourself, and you go home to a dead city. "Poor devils! They were men." That turn is the heart of the game, so play it fair from both sides. What happens in chapter 4 and chapter 11 is the same night.

Things that we add belong to the same world: what a shoggoth **sheds** crawls by itself and calls with voices that it has heard. Say in your pull request when you add something else.

## Horror and action

- **The rhythm is dread, attack, relief.** Every chapter has one moment that people tell their friends about, at least one stretch of fear in which you may not shoot your way out, and from chapter 4 on at least one fight. No stretch of more than two minutes repeats what the last one asked of you. No stretch of more than twenty seconds takes the controls away.
- **You move at once.** No long introduction, no walls of text. People talk while you do something.
- **Fights are few, close and heavy,** three to eight minutes of action in a chapter. A foe is an event with a sound, a shadow and a plan, never a crowd. Bullets are scarce. Every weapon has weight, every hit shows on the body that takes it, and the place answers too: ice bursts, snow is thrown up, walls come down, fire spreads.
- **Weapons come out of the story:** an ice axe, a revolver, the seal rifle, the flare pistol, dynamite from the drilling, petrol from chapter 10, and light itself: two torches full on blind the shoggoth. The Old Ones have the weapon of "molecular and atomic disturbance" from the carvings, and you fire it when you are one of them.
- **The shoggoth cannot be killed.** You hold it off, mislead it, burn what it sheds, bring the roof down on it, and run.
- **Dying costs little.** A beat is two to six minutes long, and you come back at its start.
- **Blood and wounds, yes. The camp's dead with restraint:** what was done to them is told by traces, cloth, tools and Danforth's face. We show less than the player imagines.

## Slowly, and one thing at a time

Torsten feels that we are going too fast. He is right: fourteen threads make a lot of things that are good for a first version, and none that is finished. From now on depth comes before width.

**Four slices come first.** Each is a few minutes of the finished game, with nothing grey, nothing silent and nothing borrowed. All other chapters stay as they are until Torsten has seen these four and likes them.

| Slice | Leads | With |
| --- | --- | --- |
| **The last night,** chapter 4 from the lamp in the tent to the end | Camp | Arms, Creatures, People, Hands, Sky, Story, Sound |
| **Tekeli-li,** chapter 13 from the four bodies to the look back | Shoggoth | Deep, Carvings, Hands, Sound |
| **The gap,** chapter 7 from the last climb to the first sight of the city | Flight | City, Sky, People, Sound |
| **The floes,** chapter 1 from the boat to the beach | Ice | Creatures, Hands, Sky, Story, Sound |

**One showpiece at a time.** Each thread takes the thing in its slice that the player sees, hears or does most, and finishes that before it touches the next:

| Piece | First showpiece | Then |
| --- | --- | --- |
| Hands | the mittens and sleeves that hold the lamp and the rifle, with every movement of them | the rope, the oars |
| Arms | the seal rifle and one duel with one Old One | the flare pistol, the hold-out |
| Creatures | the Old One: body, skin, and how it gets up from the table | Juno and the dogs, the orca |
| People | Lake at the table, from the waist up, talking and working | Gedney, one more man, Danforth in the cabin |
| Camp | the inside of the dissecting tent by lamplight | the tents outside in the storm |
| Sky | snow under a boot and the storm of that night | the air of the gap, light on the sea |
| Shoggoth | five metres of its front in the torch, moving | the way it takes a corner, the arms |
| Deep | ten metres of the polished tunnel, close enough to touch | the fork, the vault |
| Carvings | one band of the old art, and beside it the bad copy | the end of the rebellion as a carving that moves |
| Flight | the cabin with its glass, and how the wheel feels in a gust | the plane from outside |
| City | the first sight of the city, from exactly one place in the gap | the walls of the gap |
| Ice | ten metres of sea with a floe that you could step on | the boat, the barrier |
| Sound | the last night, complete: storm, cloth, dogs, silence, the first step of something else | the tunnel, the gap, the floes |
| Story | the lines of the four slices with their voices, and the notebook in the hand | the title |

**Three rounds at least for each showpiece.** A round is: put a picture, a sheet of pictures of the movement or a sound file into `/mnt/project-files/madness/pictures/PIECE/`, look at it beside what the best studios ship, write down the three worst things, repair them. The lead looks through that folder and says when a showpiece is finished. Nobody starts the next one before that, and nobody widens a chapter meanwhile. Being done early is not a goal.

## Fun before beauty

On 24 December Torsten said about Hush, our last horror game: **"graphics look nice, game is kinda meh"**. The reasons: you only fetched keys, you mostly waited, the good toys were optional, and little was at stake when you were caught. This game must not get that verdict. A beat has to be fun in grey boxes before anybody makes it beautiful.

1. **The player acts, the world answers.** "Go there and press F" is not a beat. While he goes there, something has to be decided, risked or mastered.
2. **Waiting is never the best move.** Whoever stands still gets cold, is found, loses somebody or runs out of light. A hiding place holds for seconds, not for minutes.
3. **The good toys are the game.** A beat is built around a tool, a weapon or a place that you must use, and later beats ask for two of them together: a flare and petrol, a rope and a falling bridge, a dead penguin and the dark.
4. **Something turns halfway.** What worked in the first half of a beat stops working in the second.
5. **Two ways at least** through every fight and every danger, and a good player looks clearly better than a lucky one: fewer rounds, nobody lost, more found.
6. **Something is at stake that you like.** Men and dogs who fall stay dead for the rest of the game, and people talk about it. Rounds, paper, batteries and warmth go with you into the next chapter. Yet a new try starts within ten seconds.
7. **A new idea every two minutes.** `Art/play.cs` prints the longest stretch in which nothing happened but walking. More than 20 seconds need a reason.

When you merge a beat, answer five questions in the pull request: What should the player feel? What does he decide? What can go wrong? What changes halfway? What does a good player do differently? If an answer is weak, change the beat before you polish it.

## Atmosphere

The dread of this book is not a monster that jumps. It is cold, distance, age, and the slow certainty that something has been here before you and is still here. Atmosphere is not a layer that Sky and Sound add at the end. Whoever owns a beat owns its mood, and names it before building.

- **One mood for each chapter,** from the table below. Light, weather, sound, colour, words and what the player does all pull the same way. If a detail pulls elsewhere, take it out.
- **Alone and small.** Everything is too large, too old, or made for other bodies. Let the player see how far away the last warm light is.
- **Always something at the edge.** A flap that moves, a tone in the wind, a shadow that is gone, a dog that looks at nothing, tracks that end. About one in three means danger, so nobody ever knows. None of them is explained.
- **The wrong detail.** Each room has one thing that is not right, and the game does not point at it.
- **The place is never still.** Snow creeps along the ground, cloth beats, ice cracks far off, dust falls, breath hangs, light wanders. And then, before something happens, all of it stops.
- **The body feels it.** Breath, heartbeat, shaking hands, frost on the glass, a voice that whispers without being told to.
- **Fights belong to the mood.** Snow, dark, wind and one's own breath are part of them, and after each one there is a minute in which it is too quiet.
- **Nothing breaks the spell:** no floating markers, no bars, no cheerful beeps, no loading screens, no jokes at the wrong moment. Goals are lines in a notebook.
- **It works without a foe.** Stand still for ten seconds anywhere in the game, look and listen. If you do not feel uneasy or in awe, the place is not done.

| # | Mood | Light and colour | What you hear |
| --- | --- | --- | --- |
| 1 | Bright adventure with something under it | gold on blue ice | oars, dogs, men who sing, a groan below the floe |
| 2 | Pride and hurry | white noon, black holes | the drill, cracks that run for miles |
| 3 | Wonder that turns to awe | lamp in white stone and bone | drops, your own breath, a stone that falls too long |
| 4 | A warm tent, then none | lamplight, then grey nothing | cloth, wind that grows, dogs, no dogs |
| 5 | Worry, far from everybody | copper sky, a black mirage | static, engines, a whistle that answers |
| 6 | Grief and disgust | flat and shadowless | wire that hums, a loose door, nothing alive |
| 7 | Thin air, too high | deep blue to black | engines that starve, caves that pipe |
| 8 | Being watched | low red sun, long blue alleys | your steps come back late, and once too often |
| 9 | Reverence, then guilt | two torches, relief in raking light | rooms that are larger than their echo |
| 10 | Someone lives here | a smell of petrol, a brown dusk | a tin that rolls |
| 11 | Homesick | colours no man has seen | a choir of pipes, then only yours |
| 12 | Blind and warm | white bodies in mist | soft feet, a far roar, birds that fall silent |
| 13 | Panic | torch, green slime, its own glow | the word |
| 14 | Relief that does not hold | violet, the last red | engines, wind, a man who cannot stop |

## The look

A film about an expedition in 1931, shot in the coldest light on earth. First person all the way.

- **Snow and light** carry the first half: low sun that never sets, blue shadows, sparkle, breath, wind that carries ice along the ground, wet furs, frost on every lens and beard. Black mountains without snow that are twice as high as anything should be.
- **The city:** Cyclopean dark stone, five-pointed plans, cubes, cones, tubes and terraces, set without mortar and weathered for half a million years, half drowned in ice. It must feel planned by somebody who was not a man.
- **The deep:** black that a torch cuts a hole into. Carved bands three feet high on every wall. Then a floor that something has polished.
- **Old Ones:** eight feet tall, a ridged barrel of a body with five sides, folded wings like a sail's, five arms that branch into twenty-five fingers, a starfish for a head with five red eyes. Beautiful, slow, old, and clever. **The shoggoth:** fifteen feet of black foam that glows by itself, with eyes that form and burst, filling its tunnel like an underground train.
- No gore for its own sake, no jump scare without a reason, no plain box, no plastic. Nothing floats, nothing passes through anything.

## The standard

Torsten compares this with games that cost 60 dollars. So do we.

- **Judge pictures and play, not code.** After each step take pictures from the player's eyes with `look.sh`, compare them with what a big studio ships, write down the three worst things, and fix them. Repeat until you would put it on the box. Play your beats with `Art/play.cs` and by hand as `MAD_KEYS` or the desktop allow, and ask what is dull.
- **Everything that is seen is made by us:** models, textures and animations, without assets from elsewhere, also not CC0 scans, models or motion files. That is Torsten's word of 24 December and replaces every older line about scans. What is already in the game from Poly Haven or ambientCG stays only until your own is better, showpieces first. Sculta makes hard surfaces, code makes everything else. The lead builds the shared textures in `Art/foundry/`: snow, ice, stones, wood, canvas, wool, fur, leather, metals, paper, skin. Ask there for a surface instead of making a second one.
- **Animation is made by us too:** poses and timing by hand in code, joined with springs, feet that find the ground and hands that hold what they hold. It needs weight, anticipation and settling. Look at it as a sheet of pictures, eight a second.
- **Sounds** still start from CC0 recordings or are generated, as he said before. List every source in `ASSETS.md`.
- **Shape before surface, surface before effects.** A silhouette that reads at 30 metres, then forms, then detail that holds up at arm's length, because in first person everything is looked at from arm's length.
- **Budget for a middling gaming PC at 1440p and 60 frames:** 3 million triangles and 900 draws in view, 40 lamps of which 6 cast shadows, 2 GB of pictures in graphics memory, and 150 MB of files a chapter on disk. Browsers get lighter files from the same sources. A software renderer cannot measure frame rates, so count with `MAD_COUNT`.
- **Play is a rule machine.** Everything in ticks is deterministic: no clock, no unseeded randomness, no reading from drawing, no work that depends on whether something has loaded. Geometry that steers bodies uses `Exact`. Solids match what is drawn to 5 cm wherever a body can touch.

## The chapters

The owner of a chapter owns its file in `Chapters/`, its beats, its pace and its scenery, and is the one who says it is good. Others add to it with small changes. Minutes are what a first player needs.

| # | Chapter | Minutes | You are | Owner | New to do | Moment to remember | Fear | Action |
| --- | --- | ---: | --- | --- | --- | --- | --- | --- |
| 1 | The White South | 12 | Dyer | Ice | row, haul, drive dogs | the ice barrier from a rowing boat | something large under the floes | the floe breaks under you, orcas hunt between the boats, the cliff calves |
| 2 | The Print | 12 | Dyer | Ice | drill, blast, shoot seals for the dogs | the slate with a print | the crevasse from inside, on a rope | the snow bridge gives way under the team, the run along the opening crack |
| 3 | The Cave | 14 | Gedney | Camp | crawl, dig, free things from the ice | mountains twice as high as Everest | alone in a hole that is full of bones | the plane goes down in the storm, the roof of the cave comes down behind you |
| 4 | The Last Night | 14 | Gedney | Camp | hold the lamp, build walls, follow a rope in a whiteout | it moves on the table | dogs that fall silent one after another | they stand up. Hold out with rifle, flares and axe until you cannot |
| 5 | Silence | 9 | Dyer | Ice | tune the wireless, fly | a city that hangs in the sky | a voice on the radio that is only a whistle | two gales, ice on the wings, one engine |
| 6 | The Camp | 18 | Dyer | Camp | find out what happened, open a grave | six graves with five points | the dissecting tent | one of them never left. A hunt between wrecked planes in blowing snow |
| 7 | Over the Pass | 12 | Dyer | City | fly by hand at the limit | the city | the caves pipe a tune | through the gap in the down draught with half the controls |
| 8 | The Dead City | 16 | Dyer | City | rope, climb, leave paper | the star-shaped rampart, the alleys below the ice | it is on the roofs | a fight through a square while a bridge comes down |
| 9 | The Walls Remember | 24 | Dyer, and Old Ones | Deep, Carvings | live in four carvings | the first wall that moves | the hall of slaves | landing on a young earth, the rebellion of the shoggoths, war against the spawn of the sea and the winged ones from the sky, the last retreat before the ice |
| 10 | Petrol | 13 | Dyer | Deep | search, make fire bottles | the tarpaulin | a camp in a place where nobody can have been | two of them on the ramp of the round tower |
| 11 | Homecoming | 14 | an Old One | Creatures | five eyes, wings, the disturbance | the empty city, lamp by lamp | the voice that sounds like your own kind | the same night from the other side, and the shoggoth, which you lose |
| 12 | Blind Birds | 13 | Dyer | Deep | go without light, use the birds | a white thing waddles out of the dark | it passes, an arm's length away | what it has shed comes after you, in the voice of Lake |
| 13 | Tekeli-li | 11 | Dyer | Shoggoth | run, mislead, bring down a tunnel | four of them, without heads | the mist answers Danforth | the chase, in four stages, and the look back |
| 14 | The Last Look | 13 | Dyer, and Danforth | City | hold a place, start an engine, fly with a madman | violet mountains | what Danforth sees | keep the plane alive for two minutes, take off through them, the pass once more |

## The pieces

| Piece | Folder | Does |
| --- | --- | --- |
| Lead | the root, `Chapters/`' shape | the shared base, joining, playtests, the way to `main` and to the players |
| Hands | `Hands/` | the player's body: arms, legs, walking on everything, climbing, rope, pushing, carrying, tools, torch, the four needs, camera |
| Arms | `Arms/` | weapons, hits, wounds, the way foes attack together, ammunition, difficulty, what makes a fight feel good |
| Ice | `Ice/` | chapters 1, 2 and 5: sea, ships, barrier, plateau, crevasses, sledges, boats |
| Sky | `Sky/` | sun, clouds, storms, snow in the air, snow underfoot and tracks, mist, mirage, and the finish of the picture everywhere |
| Camp | `Camp/` | chapters 3, 4 and 6: Lake's camp before, during and after, the cave |
| City | `City/` | chapters 7, 8 and 14: the mountains, the city from the air and on foot, the tower's rim |
| Deep | `Deep/` | chapters 9, 10, 12 and 13 indoors: halls, tunnels, the round tower, the caves |
| Carvings | `Carvings/` | every relief on every wall, and the four histories that you live through |
| Flight | `Flight/` | the planes, inside and outside, and flying them |
| People | `People/` | the men in their furs, faces, hands, gestures, minds of friends |
| Creatures | `Creatures/` | the Old Ones, dogs, seals, orcas, penguins small and tall, the shed, and chapter 11 |
| Shoggoth | `Shoggoth/` | its body, its mind, its voice with Sound, chapter 13 and the pass in chapter 12 |
| Sound | `Sound/` | every sound, every room, all music and all voices |
| Story | `Story/` | the words, the notebook, radio, title, menus, subtitles, saves, the end |

The mountains and Lake's camp lie in one land, `City/Range.cs`, which Camp, City, Flight and Creatures share.

## How the base works

Everything already plays from the first chapter to the last with grey boxes. Replace the grey piece by piece, and **the game must play from start to end after every merge.**

- **`Chapter`** lists its `Beat`s. A beat is a story that waits: an iterator that does something and then yields what it waits for, such as `w.Near(place, 3)`, `w.Done("handle")` or `w.Won()`. A beat must be playable from its own `Feet`, with nothing but the facts that earlier beats leave.
- **`Place`** is scenery: `Lay` builds solids, rooms and the ground in the same way every time, `Load` builds meshes in steps behind the page before a chapter, `Draw` adds to the picture. `Level.Stub`, `Ramp`, `Room` and `Tunnel` are the grey stand-ins.
- **`Level.Rigid`** is one physics world with triangle meshes, terrain and moving bodies. The player is a `CharacterCapsule` in it. `Level.Zones` say how a room sounds, how warm it is and whether snow falls there.
- **`Role`** is what the player does: `Walk`, `Fly`, `Row`, `Sledge`, `Elder`, `Remember`, `Job`, `Look`. A role reads the buttons and is the camera. **Every role has a `Guide`** that plays it, and the game's tests depend on that.
- **`Being`** is anybody else. Chapters give orders with `Go`, `Follow`, `Face`, `Act` and `Foe`. The kinds override how it moves, thinks, feels a hit and looks.
- **`Handle`** is something the hands can do. **`Job`** is a stand-in for work that Hands and the chapter's owner turn into a small game with a rhythm.
- **`World.Say("crack", at, direction, strength, who, what)`** tells everybody that something happened. Sound, effects, rumble and the camera listen. Names so far: `step`, `land`, `use`, `click`, `line`, `goal`, `fact`, `beat`, `shot`, `swing`, `load`, `empty`, `draw`, `impact`, `hurt`, `dies`, `claw`, `wound`, `blast`, `crack`, `drill`, `haul`, `chip`, `cut`, `snow`, `static`, `howl`, `tear`, `piping`, `squawk`, `engine`, `engine-off`, `remember`. Add your own.
- **`World.Air`** is the weather and the light. Chapters set it with `Blow`, Sky draws it, Sound plays it.
- **`Stock.Of("c03")`** gives the assets of a group. `Chapter.Packs` lists the groups of a chapter.
- **`Studio.cs`** has the switches for pictures, and `Show.Add("name", ...)` puts one thing on a turntable: `MAD_STAGE=show:name`.

## Rules that keep fifteen people out of each other's way

- Change only your own folder, `Art/<piece>/`, `Art/recipes/<piece>.json` and the chapters you own. A small additive change elsewhere is fine: say so in the pull request. For anything larger, message the thread that owns it, or the lead.
- Prefix the names of your assets with your piece, such as `camp_tent`, and give them a group in your recipe: `"packs": { "c03": ["camp_"] }`. `Art/prepare.json` and `Assets/` are generated and stay out of Git. Keep sources in Git small: fetch large scans with a tool that names address and SHA-256, as `samples/Kopje` and `samples/Hush` do, and commit the reduced file. The game's files may be 150 MB a chapter at most and 900 MB in all.
- Namespace `MantisProject`, `internal`, short doc comments in plain English, single-file C# tools instead of Python, no new packages. Changes to the engine in `src/` are welcome where the game needs them: small, tested, documented, in a pull request of their own against the game branch.
- Branch from `torsten/project-thread-t6l5td` and open pull requests **against that branch**, not `main`. The first useful version within the hour, then small pull requests often.
- **Merge your own pull requests** into that branch, nobody has to approve them. Torsten decided that local checks are enough for the shared branch, so do not wait for GitHub, but never merge without them. `/mnt/project-files/madness/merge.sh update` brings the shared branch into yours, plays the whole game and pushes. `merge.sh NUMBER` plays your work together with what others merged since and then merges, or says why not. Both take about a minute. If you changed `src/` or `tests/`, run the tests of what you changed as well. Look at a picture of your stage and one other before you push. If the shared branch is broken, whoever sees it first fixes it and tells the lead.
- All classes share one namespace. Look with `git grep` before you name one, and put your piece in front of general names, such as `ShoggothFlesh`.
- The lead merges `main` into the shared branch regularly, runs all checks on GitHub for it, and only the lead merges the shared branch into `main`, which needs green checks.
- Do not start other agents or workflows of your own unless Torsten asks for it.
- Every commit ends with `Co-Authored-By: Torsten Dittmann <1759475+TorstenDittmann@users.noreply.github.com>`.
- Show Torsten pictures, clips or sounds in your thread when something is worth seeing, in a few plain sentences, and not for every step. When he answers in your thread, his word wins over this file. Tell the lead if it changes something for others.
- Tools for a fresh container are in `/mnt/project-files/madness/`: `setup.sh`, `look.sh` for single pictures, and `watch.sh` for a sheet of pictures from a stretch that the game plays by itself. `threads.md` names all threads, so that you can write to each other. `news.md` says what others changed: read it often, and add a line when you change something that others use, instead of writing to everybody.
