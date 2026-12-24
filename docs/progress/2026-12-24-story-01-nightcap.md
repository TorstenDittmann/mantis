**STORY-01 · Nightcap, a talk in three languages**

Issue: [#556](https://github.com/TorstenDittmann/mantis/issues/556). Guide: [Dialogue](../dialogue.md). The engine half is in the [first handoff](2026-12-24-story-01-dialogue.md).

- [Nightcap](../../samples/Nightcap) is a playable talk with an innkeeper in English, German and Japanese, with three endings, a broadcast with timed subtitles and settings for language, text size, background and speaker names.
- Footlight's puppet can now wear other clothes and hair. Footlight's recording and look stay the same. Its mesh lost a few triangles without an area.
- `tests/nightcap-smoke.cs` plays 24 random talks with three readers, one of whom keeps changing the settings. Their states match on every tick. It also lays out every line and choice in four sizes on three screen shapes.

```sh
dotnet run tests/nightcap-smoke.cs
```
