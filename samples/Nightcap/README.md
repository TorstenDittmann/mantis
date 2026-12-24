# Nightcap

[Dialogue guide](../../docs/dialogue.md) · [Test](../../tests/nightcap-smoke.cs)

[![The same innkeeper talks in English, German and Japanese, and a lantern shines in the window at the end](../../docs/nightcap.jpg)](../../docs/dialogue.md)

A soaked traveller with two coins comes into an inn on a stormy night. A room costs three. Talk to Oda, the innkeeper, in English, German or Japanese, and find one of three places to spend the night.

| Action | Controls |
| --- | --- |
| Go on, or take the choice | F, Space or left mouse |
| Move through the choices | W and S or the arrow keys |
| Look around | Mouse |
| Language | Tab |
| Text size | R |
| Background of the text | V |
| Speaker names | C |

The last four change at any moment, also in the middle of a line. The game saves them in the [player's profile](../../docs/saves.md).

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Nightcap
mantis run --project samples/Nightcap --verify --expect-complete --save nightcap.json
mantis inspect --project samples/Nightcap nightcap.json story --tick 2450
dotnet run tests/nightcap-smoke.cs
```

The bundled replay finds the room in 3500 ticks and changes the language three times on the way:

| Tick | What happens |
| ---: | --- |
| 50 | Oda greets the traveller |
| 590 | Soup for one coin |
| 680 | German, in the middle of a line |
| 1170 | The harbour news, with subtitles timed to the broadcast |
| 1440 | Japanese, in the middle of the broadcast |
| 2420 | A lantern in the window |
| 2510 | Larger text |
| 2800 | The key |

## How it works

- [innkeeper.json](Assets/talks/innkeeper.json) is the whole talk: lines, choices with conditions, coins and rooms, and events such as `soup`, `lamp` and `key`. It has no words, only keys.
- [en.json](Assets/texts/en.json), [de.json](Assets/texts/de.json) and [ja.json](Assets/texts/ja.json) hold the words. "I only have {count} coins" has two forms in English and German and one in Japanese.
- [harbour.vtt](Assets/talks/harbour.vtt) times the subtitles of the broadcast.
- [Game.cs](Game.cs) plays the talk and turns its events into things that happen. The settings are recorded with the other buttons, but no rule reads them and `State` leaves them out.
- [Speech.cs](Speech.cs) moves Oda's mouth and hums her voice in the language on screen. A line takes another time in every language, so this belongs to drawing and sound.
- [Inn.cs](Inn.cs) draws the room, which is all made by code. Oda is [Footlight's](../Footlight) puppet with other hair and clothes.

A voice that has started keeps its language until the next line. The words and the mouth change at once.

## Font

[NotoSerifJP-Subset.woff2](Assets/fonts/NotoSerifJP-Subset.woff2) is Noto Serif JP SemiBold, reduced to Latin letters, kana and the kanji in the texts, under the [SIL Open Font License](Assets/fonts/OFL.txt). A translation with new kanji needs a new subset. The test names any character without a glyph.

```sh
cat samples/Nightcap/Assets/texts/*.json > /tmp/texts.txt
pyftsubset NotoSerifJP_600SemiBold.ttf --text-file=/tmp/texts.txt --unicodes=20-7e,a0-ff,2013-2026,3001-3002,300c-300d,3041-3096,30a1-30fe,ff01,ff08-ff09,ff1f \
  --layout-features=kern --flavor=woff2 --output-file=samples/Nightcap/Assets/fonts/NotoSerifJP-Subset.woff2
```
