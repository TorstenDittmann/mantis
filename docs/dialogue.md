# Dialogue, subtitles and translations

[Cinematic timeline](timeline.md) · [Fonts and text](fonts.md) · [Faces](faces.md) · [Player profiles](saves.md) · [Nightcap sample](../samples/Nightcap) · [Tests](../tests/Mantis.Tests/DialogueTests.cs)

A conversation is a file of lines, choices, conditions and events. It names its texts by key, and each language has a table with the words. The game plays the conversation on the fixed tick, so a replay makes the same choices and ends in the same state, whatever language the player reads.

[![The same innkeeper talks in English, German and Japanese, and a lantern shines in the window at the end](nightcap.jpg)](../samples/Nightcap)

[Nightcap](../samples/Nightcap) is a talk with an innkeeper in three languages, with everything on this page.

## Talk to someone

List the files in `Assets/manifest.json`, or in `Art/prepare.json` for [asset preparation](preparation.md):

```json
{
  "fonts": { "body": "fonts/NotoSans-Regular.ttf" },
  "texts": { "en": "texts/en.json", "de": "texts/de.json", "ru": "texts/ru.json" },
  "dialogues": { "innkeeper": "talks/innkeeper.json" },
  "captions": { "radio": "talks/radio.vtt" }
}
```

```csharp
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
static readonly Dialogue Innkeeper = Files.Dialogue("innkeeper");

DialogueRunner talk = null!;                                        // Game state.
readonly DialogueView box = new(new TextStyle(face, 9));            // Drawing only.
string language = "en";                                             // The player's setting. Drawing only.

protected override void OnReset() => talk = new(new StoryState { ["coins"] = 5 });

protected override void OnCommand(PlayerCommand input)
{
    bool use = (input.Pressed & PlayerButtons.Use) != 0;
    if (use && !talk.Talking && nearInnkeeper) talk.Start(Innkeeper);
    else if (use) talk.Confirm();                                   // Goes on, or takes the highlighted choice.
    if (down) talk.Move(1);

    talk.Advance();                                                 // Once per tick, always.
    foreach (var e in talk.Events)
        if (e.Name == "key") hasKey = true;
    if (talk.LineBegan && talk.Line!.Voice is { } voice) Emit(new("voice", voice));
    if (!talk.Talking) MovePlayer(input);
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    // ...
    hud.Begin(aspect);
    box.Draw(hud, talk, Files.Texts.In(language), blend);
    hud.AppendTo(scene);
}
```

`Start`, `Next`, `Choose` and `Confirm` are requests that take effect in the next `Advance`. `Ended` is true for the one tick that ends the talk. `Line.Speaker` is the speaker's ID, to turn a camera or move a [mouth](faces.md#dialogue).

## Write a dialogue

```json
{
  "start": "door",
  "variables": ["met", "coins", "rooms"],
  "speakers": { "innkeeper": "name.innkeeper" },
  "nodes": {
    "door": [
      { "if": "met", "goto": "ask" },
      { "say": "inn.welcome", "by": "innkeeper", "voice": "welcome" },
      { "set": { "met": 1 } },
      { "goto": "ask" }
    ],
    "ask": [
      { "say": "inn.rooms", "by": "innkeeper", "with": { "count": "3 - rooms" } },
      { "choose": [
        { "text": "ask.room", "if": "coins >= 3 && rooms < 3", "locked": true, "goto": "room" },
        { "text": "ask.leave" }
      ] },
      { "say": "inn.bye", "by": "innkeeper" }
    ],
    "room": [
      { "set": { "coins": "coins - 3", "rooms": "rooms + 1" } },
      { "event": "key", "target": "room-1" },
      { "say": "inn.key", "by": "innkeeper", "with": { "item": { "text": "item.key" } } }
    ]
  }
}
```

A node is a list of steps that run in order. A talk ends at the end of a node. It begins at `start`, or at the first node, or at the one you pass to `Start(dialogue, node)`.

| Step | What it does |
| --- | --- |
| `say` | Shows a text and waits for the player. `by` is a speaker, `voice` a sound ID. With `ticks` it goes on by itself after that many ticks. |
| `choose` | Waits for a choice. Each has a `text`, and may have `if`, `set` and `goto`. Without `goto` the talk goes on behind the list. |
| `set` | Changes variables, in order |
| `event` | Tells the game something through `talk.Events`, with an optional `target` |
| `goto` | Goes to a node |
| `end` | Ends the talk: `{ "end": true }` |

- Any step can have an `if`. It is passed over when the condition fails.
- A choice whose condition fails is left out. With `"locked": true` it shows but cannot be taken. A list with nothing to take is passed over.
- Choices right behind a line show together with it.
- `with` fills the placeholders of a text with a number, an expression or `{ "text": key }`, another text such as the name of an item. The numbers are those from when the line began.
- Expressions work on whole numbers with `|| && == != < <= > >= + - * !` and parentheses. A variable that was never set is 0, and any other number than 0 counts as true.

Loading checks the whole file. A typo in a node, variable, speaker or text key stops the build with the step's place.

`StoryState` holds the variables. Share one between all dialogues of a story, and read or set its variables from the game: `talk.Story["coins"] += 2`. Time a line by `ticks` and never by the length of a recording or a text, because those depend on the language.

## Write the texts

```json
{
  "name": "Deutsch",
  "fallback": "en",
  "texts": {
    "name.innkeeper": "Marta",
    "inn.welcome": "Willkommen!",
    "inn.rooms": { "=0": "Wir sind voll.", "one": "Ein Zimmer ist frei.", "other": "{count} Zimmer sind frei." },
    "inn.key": "Hier ist {item}.",
    "item.key": "der Schlüssel"
  }
}
```

- **Fallback.** One language has no `fallback`: the one the game was written in. A missing text comes from the fallback. `de-AT` can fall back to `de` and hold only the texts that differ.
- **Placeholders.** `{name}` is filled by the dialogue or by the game: `texts.Get("inn.key", ("item", "a key"))`. Write `{{` for a brace.
- **Plurals.** An object holds the forms `zero`, `one`, `two`, `few`, `many` and `other`. Which ones a language uses follows [Unicode CLDR](https://cldr.unicode.org/index/cldr-spec/plural-rules). `other` is always needed. `=0` and the like are for one exact number. The number is the placeholder `count` unless `by` names another. For a language without built-in rules, name one that counts the same in `plurals`.

`Files.Texts.Tables` lists the languages for a menu, each with its own `Name`. `Files.Texts.In("de-CH")` finds the closest one.

Keep keys and numbers in game state and look words up in `Draw`. Words in the state, in events or in a comparison would make a recording depend on the language.

## Find missing translations

`mantis prepare`, `mantis check` and `mantis export` report what a translator should look at. `check` and `export` also print a warning per language:

```text
Texts in 'ru': 5 missing, shown in the fallback language: ask.leave, ask.night, ask.week, inn.again, inn.bye.
```

The `texts` field of the JSON result of `prepare` and `check` has the languages, the number `missing` in each and the first 200 problems. Their kinds are `missing`, `unused`, `placeholders` and `plural`. None of them fails the build, because the fallback fills in. To enforce complete translations, let your own CI read `missing`.

## Subtitles

Captions say what is said in a recording and when. Write them in WebVTT, or in SubRip, with text keys as the words. `<v key>` names the speaker.

```text
WEBVTT

00:00.500 --> 00:02.000
<v name.innkeeper>radio.storm

00:02.200 --> 00:04.000
<v name.innkeeper>radio.stay
```

Words that are not a key show as they are. So a recording in another language can have a caption file of its own, with its own times and words.

```csharp
static readonly TimelineTrack<Captions> Spoken = new(
    new TimelineClip<Captions>(Files.Captions("radio"), Start: 200, Length: 260));      // Like its sound in TimelineSounds.

readonly SubtitleView subtitles = new(new TextStyle(face, 9));

subtitles.Clear();                                                                      // In Draw.
subtitles.Add(cutscene, Spoken, texts, blend);                                          // In step with a timeline.
subtitles.Add(Files.Captions("radio"), (float)(TickAt(blend) - radioTick) / 60, texts); // In step with a sound.
subtitles.Draw(hud);
```

The time comes from the timeline or the tick in every frame, so subtitles are right after a pause, a seek or a skip. Give a clip the same start, length, `Offset` and `Speed` as its recording. `radioTick` is the tick that started the sound. `subtitles.Add(text, speaker)` shows any other words.

## Let the player choose how to read

`SubtitleSettings` belongs to the player. Give the same value to both views and save it in the [profile](saves.md).

| Setting | Default | Effect |
| --- | --- | --- |
| `Show` | on | Draw subtitles. The dialogue box always shows. |
| `Size` | 1 | Text size, from .5 to 3 |
| `Background` | .75 | How solid the box behind the text is, from 0 to 1 |
| `Speakers` | on | Show who speaks |
| `Reveal` | 45 | Characters per second in the dialogue box, or 0 for the whole line at once |

Text wraps and the box grows with it, up to `MaxHeight` of the screen. A translation that is longer still gets smaller until it fits, so it never leaves its box. `TextLayout.Fit` does the same for a box of your own.

The colors, margins and panels of `DialogueView` and `SubtitleView` are properties. For another look, draw it yourself from `talk.Line`, `talk.Options` and `talk.Selected`. For a mouse or touch, `box.OptionAt(point)` gives the choice under a point. Send it to the game as a command and pass it to `talk.Choose`.

## Checkpoints

If the game implements `ICheckpointableGame`, save `talk.Capture()` and `talk.Story.Values`, and pass them to `Restore` with the same dialogue. For the state of a replay, `talk.Place` names the node and step.

## Limits

- Placeholders take whole numbers and words. Format a price or a date before you pass it.
- Texts cannot pick a form by gender. Use two keys.
- [Fonts](fonts.md#lay-out-text) do not join Arabic letters and lay out text from left to right.
- The reveal is drawing only. A press goes on even while the words still appear, because the time they need depends on the language.

## Test

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~DialogueTests
dotnet run tests/dialogue-web-smoke.cs
```

The unit tests press buttons at random and compare the state of every tick in two languages, with the language changing on the way and from a checkpoint in every tick. They also lay out very long texts at every size and follow a sound through a pause, a seek and a skip. The smoke test repeats a talk in WebAssembly and compares the choices, the words and the places of the text.
