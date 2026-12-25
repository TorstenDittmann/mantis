# Story

Everything that is said or read, and everything that lies over the picture.

## How to say something

- Every line is a constant in `Lines/`, one file a chapter. `w.Speak(Lines06.Mounds)` says the whole exchange: the first line and all its answers.
- **Lines that no beat says yet** are written for moments that the chapters still get, such as `Lines01.Orcas`, `Lines04.Lake` or `Lines13.Torches`. Each has a comment or explains itself. Say them when you build the moment, and ask Story when a moment has no words.
- `Script.Passing` says some of them by itself when a beat gives the men time to talk. If a chapter says one of these itself, it is not said twice. `w.Hush()` waits for the story's lines and never for these.
- A line with `Loud` cuts off what is being said. After a fall, what was already said in the beat is skipped.
- `Or` swaps an exchange when a fact is known, such as what Dyer told the world.
- `Script.Shouts` are what a friend shouts at a cue such as `wound` or `empty`.
- `dotnet run samples/Madness/Art/story/script.cs -- OUT.md OUT.json` writes the whole script for whoever records it, and checks it.

## Four notes

Something runs through the whole game that is never explained: a call of four notes, up and down, in the rhythm of *te-ke-li-li*.

1. Chapter 1: Gedney whistles it for his dog Juno. He has it "off the wind". Dyer heard it too and denies it.
2. Chapter 3: Gedney whistles, and the caves in the mountains answer a little too late.
3. Chapter 4: the last thing he does is whistle it. It is answered close by.
4. Chapter 5: it is all that the wireless picks up from the camp.
5. Chapter 7: the caves of the pass pipe it.
6. Chapter 11: it is a word of the Old Ones. "It has our word. Where did it hear our word?"
7. Chapters 11 to 13: the shoggoth calls with it, because it had it from them. In chapter 14 Danforth screams it.

## Counting

Danforth counts the Old Ones that they kill, and Dyer asks him not to: one in chapter 6, two in 8, four in 10. "Eight got up. Where are the other four?" Chapter 13 answers.

## The book and the game

The text is that of *Astounding Stories*, 1936. These are its events and where they are played or read.

| In the book | In the game |
| --- | --- |
| Dyer warns the Starkweather-Moore Expedition | Page 1, chapter 14 |
| Boston, Panama, Samoa, Hobart, the first mirage, Cape Adare | Notebook, photographs |
| Erebus smokes, Danforth quotes Poe, the landing on 9 November | Chapter 1, deck to beach |
| Up the barrier, the camp, the wireless | Chapter 1, barrier and camp |
| The flight to the southern base, Mount Nansen, the flight over the pole | Notebook |
| Drill, dynamite, ferns and trilobites in stone | Chapter 2, drill |
| Two dogs lost at a pressure ridge | Chapter 2, dogs. In the book Dyer is not on that journey |
| The print in slate, and the quarrel over it | Chapter 2, slab |
| Lake flies northwest, 22 January, with four planes | Page 3, notebook |
| Mountains higher than the Himalayas, cubes on the slopes, Moulton's forced landing | Chapter 3, west |
| The drill breaks into a cave of bones. Cut bones, a soapstone star, fourteen Old Ones | Chapter 3 |
| Lake's messages, word for word | Notebook |
| Fourteen specimens on three sledges without dogs, the dissection, the walls of snow | Chapter 4 |
| Lake signs off after four in the morning on 24 January | Page 5, chapter 4 |
| A day of silence at the southern base. Sherman brings the fifth plane. The flight on 25 January, two gales, the mirage | Chapter 5 |
| Eleven dead, Gedney and a dog missing. Tins, matches, furs, salt, the dissecting tent, six graves with five points | Chapter 6 |
| The guarded message to the world | Chapter 6, report. The player decides |
| Over the pass at 23,570 feet, the city, the dry river | Chapter 7 |
| Landing at half past twelve, the star-shaped rampart, a print, a piping from below, the archway | Chapter 8 |
| The carvings: the coming, life made for food, shoggoths and their rebellion, the wars, the shunned mountains, the ice, the sea below | Chapter 9 |
| Petrol, a camp of others, drawings on our paper, the round tower, three sledges, Gedney and the dog | Chapter 10 |
| "They were men" | Chapters 11 and 13 |
| A penguin calls. Blind birds, the vault, the polished cave, the crude carvings | Chapter 12 |
| Four without heads, fresh slime, the mist, the voice, the flight, one look back, the stations of the Boston underground | Chapter 13 |
| The ramp, the violet mountains, the pass, what Danforth saw | Chapter 14 |

What we add: Juno, the four notes as a dog's call, Gedney's diary, the four Old Ones that the two men kill, and the choice in chapter 6.

## The notebook

Outside of play everything happens on a real notebook on a table. `Notebook` holds what lies open, what is chosen and where the pencil points, in ticks. `Desk` draws the book, its leaves that turn, and the things beside it. `Pages` and `Menus` say what stands on each page, and `Sheet` writes it: pencil, print and red pencil, each mark with the moment at which the hand sets it. The shader `Art/story/paper.glsl` shows the marks up to that moment.

- A new page is a method that fills a `Sheet`, or `pages.Set("name", sheet => ...)` for one that depends on the moment.
- A new drawing is an entry in `Art/story/sketch.cs`: a small world of distance functions, a camera and a light. `dotnet run samples/Madness/Art/story/sketch.cs -- --look DIR NAME` draws it and writes a picture to look at. Commit the `.sketch` file.
- `MAD_PAGE=draw:4,text:4` shows two pages, and `MAD_PRESS=down@60,interact@80` presses buttons in the menus.
- `Hints` decides when the goal and the rounds are worth showing in play, `Overlay` draws them, the subtitles, the frost and the wounds. Nothing stays on the picture.

## The notebook in the hand

In play the book is not on the table. `Desk.Hold` holds it up in the scene itself, so the place lights it, its wind pulls at the leaves and its cold makes the hands shake. The world stands still meanwhile and only the weather goes on (`World.Idle`). With a burning torch, the torch hangs from a buttonhole and lights the page.

What is written there comes from `Lines/Jottings.cs`: one short entry for each beat, `"chapter:beat"`, in the hand of whoever holds the book. A new one is written while the player looks.

## Papers to find

`Papers.cs` holds loose sheets that somebody left lying: Lake's list, the dog book, Atwood's page. A chapter lays them out with `new Papers(new(Paper.List, where, turn, "night.hauled"))` among its places. Each lies on whatever is below its spot. Whoever takes it holds it before the eyes in the light, wind and snow of the place, says one line, and the fact `read.list` is known. Keep a sheet shorter than what one reads in half a minute, and let its last line be the one that hurts. `MAD_READ=list@60` opens one.

### What is Gedney's

Three small things that only he has. They come back later, and nobody says what they mean. Please do not add a line to them.

- **The red scarf** (`Knitted.cs`). His mother has knitted it, and Juno wears it: `Knitted.On` hangs it on the bone of her neck wherever a dog with the id `juno` is drawn. In chapter 10 it lies around his own neck (`Knitted.Laid`): it falls once, as cloth, onto the coat that he really wears, while the chapter loads. A chapter in which she runs needs `Knitted.Pack`.
- **The biscuit** (`Biscuit.cs`). In chapter 4 one breaks it in two for her, and she does not take it. One half lies at the wall of the dogs in chapter 6, the other before her nose in chapter 10.
- **The pencil** (`Desk.Pencil(bitten: true)`). It is chewed and has a thread of the scarf around it. It lies beside the book as long as the book is his, then in his pockets, and from then on beside Dyer's.

Danforth has one poem, "Ulalume". He loses it piece by piece: the `Poem` of `Lines05`, `Lines07` and `Lines14`.

### What lies in the city

`Finds.cs` sets the five-sided stones of the Old Ones, and on them what they carried from the camp: `new Finds(new Finds.Left(Laid.Tin, foot, turn))` among the places. `Laid.Stone` is a stone alone, for something else to lie on. Chapter 9 has the tin, chapter 10 what Gedney had in his pockets, and chapter 12 Lake's list (`Paper.Names`), on which the numbers are crossed out and names stand in their place. A name is a row of signs, and each sign one to five dots.

### The end

`Journey` ends in the phase `Over`: the last page is written, and after nine seconds Dyer closes the book with his own old hand, which lost two fingertips to the frost. It rests on the cover, then the lamp goes out (`Desk.End`). Nothing stands over it. `MAD_STAGE=end` starts there, with `MAD_FACTS=graves.honest` for the other wording and `plate.0.7,plate.2.4` for the photographs.

`Album.cs` keeps the photographs. When the shutter falls in chapter 7, the world is drawn once more through that camera with a `CameraView`, and its picture stays for as long as the game runs. The fact `plate.N.Q` says in a save that plate N came out with quality Q from 0 to 9. After a restart the prints of `Art/story/prints` take their place, which `Art/story/print.cs` makes from pictures of the game. The six pictures that Dyer takes in the camp in chapter 6 are kept the same way. They have two pages of their own, which open from the pause menu with "The photographs". After a restart the prints in `Art/story/prints` take their place.

### The names

`Crew.cs` is the page with the men who went with Lake. After McTighe has counted the dead in chapter 6, the book opens, and the player crosses out each name himself. Gedney cannot be crossed out, and gets a question mark. In chapter 10 the book opens once more for him. A chapter asks for it with `world.Say("names", eye)`, or with `what: "gedney"`, and waits for the fact `Crew.Counted` or `Crew.Found`. Between the two the page stands in the pause menu as "With Lake".

### The map

`Survey.cs` draws the page "The way so far" in chapters 8, 9, 10 and 12. While the player walks it keeps a point every three metres, looks from there at the walls around, three looks in each tick, and draws them when somebody opens the page. The save holds only the points, as a fact such as `way.9:0/0/0;-12/0/30` in half metres. What Dyer writes beside a place stands in `Names`, one line for a beat, and appears when the player has been where that beat begins.

### The torn page

Chapter 4 ends in the dark. Out of it comes the notebook with a page from Lake's own between its leaves (`Paper.Torn`, `torn:5`): Lake breaks off in the middle of a word, and somebody else goes on with his pencil. It has eleven seconds for itself before Dyer writes beside it.
