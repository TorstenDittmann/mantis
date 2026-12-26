# Assets of Night Parade

Every shape that is not listed here is still a grey box, cylinder or ball.

## Models and textures

| What | Made by |
| --- | --- |
| The hunter's arms, the katana and its scabbard | [Art/blade/sculpt.cs](Art/blade/sculpt.cs), with the clay of [Oathbreaker](../Oathbreaker) and the bare hand of Madness |
| The shared surfaces: wood, loam, lime, thatch, paper, stone, cloth, metal | [Art/foundry](Art/foundry/README.md), from numbers alone |
| The people: heads, faces, hair, hands, clothes | [Art/folk](Art/folk), from numbers alone: clay for bone and flesh, cloth that was really draped, and one colour picture of skin for each |
| Hemp and skin | [Art/blade/skins.cs](Art/blade/skins.cs), from numbers alone |

## Sound

Every sound and every note is a recording of something real, cut, pitched and laid over others. Only the voices are made by a speech model, see below.

[Art/sound/forge.cs](Art/sound/forge.cs) makes `Art/sound/made` from the recordings of [Freesound](https://freesound.org), all marked [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) there. [sources.json](Art/sound/sources.json) names each with its author, licence and SHA-256. [tapes.py](Art/sound/tapes.py) fetches them from the data set [freesound-laion-640k](https://huggingface.co/datasets/benjamin-paine/freesound-laion-640k).

| Sounds | What was recorded |
| --- | --- |
| The great ape | Air: a horse at the microphone. Throat: chimpanzees, howler monkeys, a gorilla, a ram. Chest: lions and bears |
| The litter | Crates, planks and an axe on a door that break, creaking wood, falling debris, a rattling oil lamp |
| Cuts and the stab | Knives in cabbage, melon and celery, meat on a table, heavy things dropped on earth, a deep drum that is stopped |
| The blade | A katana drawn and put back, swords struck together |
| Steps | Leaves, earth, gravel, floor boards, water; the sandals behind you are knocks on hollow wood |
| The night | Night insects of Kashiwa, crickets at Kegon Falls, wind in trees, owls, an elk far away, two trees that rub |
| Crows, water, stone, fire, paper | A raven, a cloth for wings, splashes, small stone avalanches, cardboard that catches fire, a singing bowl |
| The kappa | A water bird, frogs, somebody who gurgles, wet cloth on stone, knuckles that crack, drops in a clay bowl, a crate dragged over boards |
| The wake | A full pub and a small hall in stretches over each other, men who laugh, cups, somebody who snores |
| Drums | A low tom and a bass drum, played by the forge |
| The red forest by day: `crow`, `bulbul`, `tit`, `woodpecker`, `kite`, `acorn`, `bed_leaves`, `bed_hoppers` | A crow in a park in Japan, birds in Kashiwa, tits, a woodpecker on a trunk, a buzzard for the kite, acorns and leaves that fall, grasshoppers |
| The island by region: `bed_cicadas`, `bed_frogs`, `bed_katydids`, `bed_birds`, `nightingale`, `bed_frost`, `bed_rain`, `bed_eaves`, `bed_shore`, `bed_bamboo` | Cicadas, frogs, insects at night, a forest at dawn, a nightingale, wind that howls round edges, rain, drops, waves, bamboo that knocks |
| The mill: `wheel_blade`, `wheel_axle`, `wheel_water`, `bed_wheel` | Knocks on wood and a low tom, slowed creaks of boards, a running watermill |
| The end of the wake: `bench`, `last_broom` | Chairs on boards, a broom |
| The den in the dark: `bough`, `blow`, `embers` | Branches that break, a fallen tree that one steps on, somebody who blows on a candle, embers |
| The room above the teahouse: `foot_small`, `stair`, `lap`, `parade_far` | Bare feet on boards, a wooden stair, a dog that drinks, a procession of floats at a festival in Japan, through a hall |
| Music: `tune_dawn`, `tune_town`, `tune_night`, `tune_page`, `tune_title` | Seventeen single strings of a kayageum, two long notes of a shakuhachi, a gong. `Art/sound/Music.cs` holds the scores and plays them |
| The town: `door`, `drawer`, `page`, `old_laugh`, `anvil`, `broom`, `chop`, `hen`, `cock`, `bed_children` | A blacksmith, a broom, a knife on a board, hens, a cock, children in a yard. A drawer that runs on wood, twice, once slow and heavy as a sliding door. Leaves of a book. Two laughs, slowed until they are old |

**Voices.** [record.py](Art/sound/voices/record.py) speaks the lines with [VoxCPM2](https://huggingface.co/openbmb/VoxCPM2), an open speech model whose code and weights are under the [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0). [cast.json](Art/sound/voices/cast.json) describes each voice in words, such as age, breath and mood. No recording of a person was given to the model and nobody is imitated.

[Art/sound/cut.cs](Art/sound/cut.cs) cuts `Art/sound/ogg`. These recordings come from the sound effects library of the USC School of Cinematic Arts, restored by Craig Smith and marked [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) on the pages of the Internet Archive, read on December 24, 2026.

| Takes | Recording | Collection |
| --- | --- | --- |
| `asleep` | Deep throated growls of a big cat slowed | [SSE Library, Creatures](https://archive.org/details/SSE_Library_CREATURES) |
| `bark`, `growl`, `snarl`, `whine`, `yelp`, `pant`, `sniff` | R29-51, R11-45, R01-63, R01-13, R24-17 | [Red Library, Dogs](https://archive.org/details/Red_Library_Animals_Dogs) |
| `whistle` | Wolf whistles | [SSE Library, Whistles](https://archive.org/details/SSE_Library_WHISTLES) |
| `bell` | Glass bell; medium size | [SSE Library, Bells](https://archive.org/details/SSE_Library_BELLS) |
| `stream` | Mountain stream gurgling and splashing | [SSE Library, Water](https://archive.org/details/SSE_Library_WATER) |

The cries and gasps of the hunter come from [Hush](../Hush/ASSETS.md) and the fire from [Storm](../Storm).

## Typefaces

Both under the SIL Open Font License 1.1, cut down with `pyftsubset` to Latin letters and the signs in [kanji.txt](Art/tale/kanji.txt), with their kerning:

- `mincho`: [Shippori Mincho](https://github.com/fontdasu/ShipporiMincho) SemiBold, for all words. [License](Art/tale/mincho-OFL.txt)
- `brush`: [Yuji Syuku](https://github.com/Kinutafontfactory/Yuji), for names written with the brush. [License](Art/tale/brush-OFL.txt)
- `board`: [Yuji Boku](https://github.com/Kinutafontfactory/Yuji), for the board at a grave, with only the signs that stand on it. [License](Art/tale/brush-OFL.txt)
