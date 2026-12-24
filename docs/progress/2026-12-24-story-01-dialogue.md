**STORY-01 · Dialogue, subtitles and translations**

Issue: [#556](https://github.com/TorstenDittmann/mantis/issues/556). Guide: [Dialogue](../dialogue.md).

- `Dialogue` reads nodes of lines, choices, conditions, variables and events from JSON. `DialogueRunner` plays one on the fixed tick over a `StoryState` of whole numbers.
- `TextTable` and `TextCatalog` hold the words of each language with placeholders, CLDR plural forms and fallback languages. The rules are built in, because a browser may have no language data.
- `Captions` time subtitles against a recording, from WebVTT or SubRip. `SubtitleView` and `DialogueView` draw them, with the size, background and speaker names the player chose. Long texts shrink into their box.
- The manifest and `prepare` have `texts`, `dialogues` and `captions` sections. `prepare`, `check` and `export` report missing translations.

Texts by key are presentation. The simulation only sees keys and numbers, which is why a change of language cannot change a replay.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~DialogueTests
dotnet run tests/dialogue-web-smoke.cs
```

Next: a talk with an innkeeper in three languages, as a playable sample in its own pull request. Oathbreaker and Footlight keep their own text display.
