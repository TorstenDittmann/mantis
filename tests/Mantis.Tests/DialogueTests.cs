using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class DialogueTests
{
    private const string Inn = """
        {
          "start": "door",
          "variables": ["met", "coins", "nights", "room"],
          "speakers": { "innkeeper": "name.innkeeper" },
          "nodes": {
            "door": [
              { "if": "met", "goto": "again" },
              { "say": "inn.welcome", "by": "innkeeper", "voice": "welcome" },
              { "set": { "met": 1 } },
              { "goto": "ask" }
            ],
            "again": [{ "say": "inn.again", "by": "innkeeper", "ticks": 30 }, { "goto": "ask" }],
            "ask": [
              { "say": "inn.rooms", "by": "innkeeper", "with": { "count": "3 - room" } },
              { "choose": [
                { "text": "ask.night", "with": { "count": 1, "price": 3 }, "if": "coins >= 3", "locked": true, "set": { "nights": 1 }, "goto": "pay" },
                { "text": "ask.week", "with": { "count": 7, "price": "7 * 3 - 1" }, "if": "coins >= 20", "set": { "nights": 7 }, "goto": "pay" },
                { "text": "ask.leave" }
              ] },
              { "say": "inn.bye", "by": "innkeeper" }
            ],
            "pay": [
              { "set": { "coins": "coins - (nights == 7 && 1) * 20 - (nights != 7) * 3", "room": "room + 1" } },
              { "event": "key", "target": "room-1" },
              { "say": "inn.key", "with": { "item": { "text": "item.key" } } },
              { "end": true },
              { "say": "inn.bye" }
            ]
          }
        }
        """;

    private const string English = """
        {
          "name": "English",
          "texts": {
            "name.innkeeper": "Marta", "inn.welcome": "Welcome!", "inn.again": "Back so soon?",
            "inn.rooms": { "=0": "We are full.", "one": "One room is free.", "other": "{count} rooms are free." },
            "ask.night": { "one": "One night for {price}", "other": "{count} nights for {price}" },
            "ask.week": { "one": "{count} night for {price}", "other": "{count} nights for {price}" },
            "ask.leave": "Good night", "inn.bye": "Sleep well {{wherever}}.", "inn.key": "Here is {item}.", "item.key": "the key"
          }
        }
        """;

    private const string Russian = """
        {
          "name": "Русский", "fallback": "en",
          "texts": {
            "name.innkeeper": "Марта", "inn.welcome": "Добро пожаловать!",
            "inn.rooms": { "one": "Свободна {count} комната.", "few": "Свободны {count} комнаты.", "many": "Свободно {count} комнат.", "other": "Свободно {count} комнаты." },
            "inn.key": "Вот {item}.", "item.key": "ключ"
          }
        }
        """;

    private static Stream File(string text) => new MemoryStream(Encoding.UTF8.GetBytes(text));
    private static readonly Dialogue Innkeeper = Dialogue.Load(File(Inn));
    private static readonly TextCatalog Texts = new(TextTable.Load("en", File(English)), TextTable.Load("ru", File(Russian)));
    private static string Rejected(string json) => Assert.Throws<InvalidDataException>(() => Dialogue.Load(File(json))).Message;
    private static string RejectedText(string json, string language = "en") => Assert.Throws<InvalidDataException>(() => TextTable.Load(language, File(json))).Message;

    private static DialogueRunner Begin(long coins = 5, long met = 0)
    {
        var talk = new DialogueRunner(new());
        talk.Story["coins"] = coins;
        talk.Story["met"] = met;
        talk.Start(Innkeeper);
        talk.Advance();
        return talk;
    }

    private static void Step(DialogueRunner talk, bool confirm = true)
    {
        if (confirm) Assert.True(talk.Confirm());
        talk.Advance();
    }

    [Fact]
    public void ATalkSaysLinesOffersChoicesSetsVariablesAndRaisesEvents()
    {
        var talk = Begin();
        Assert.Equal(("inn.welcome", "innkeeper", "welcome", true, 0), (talk.Line!.Text, talk.Line.Speaker, talk.Line.Voice, talk.LineBegan, talk.Age));
        Assert.Equal("door:2", talk.Place);
        Assert.Empty(talk.Options);
        talk.Advance();
        Assert.Equal((false, 1), (talk.LineBegan, talk.Age));
        Assert.Equal(0, talk.Story["met"]);

        Step(talk);
        Assert.Equal(1, talk.Story["met"]);
        // The choices show with the line in front of them. The night is affordable and the week is not.
        Assert.Equal("inn.rooms", talk.Line.Text);
        Assert.Equal(["ask.night", "ask.leave"], talk.Options.Select(o => o.Text));
        Assert.Equal(0, talk.Selected);
        Assert.False(talk.Next());
        Assert.False(talk.Choose(2));
        talk.Move(1);
        Assert.Equal(1, talk.Selected);
        talk.Move(1);
        Assert.Equal(0, talk.Selected);
        talk.Move(-1);
        Assert.True(talk.Choose(0));
        Assert.Equal(0, talk.Events.Length);
        talk.Advance();
        Assert.Equal([new("key", "room-1")], talk.Events.ToArray());
        Assert.Equal((2, 1, 1), (talk.Story["coins"], talk.Story["nights"], talk.Story["room"]));
        Assert.Equal("Here is the key.", talk.Line.In(Texts.Source));
        Step(talk);
        Assert.Equal((false, true, "", null), (talk.Talking, talk.Ended, talk.Place, talk.Line));
        Assert.Equal(0, talk.Events.Length);
        talk.Advance();
        Assert.False(talk.Ended);
        Assert.False(talk.Confirm());
    }

    [Fact]
    public void LockedChoicesShowButCannotBeTakenAndTimedLinesGoOnAlone()
    {
        var talk = Begin(coins: 1, met: 1);
        Assert.Equal("inn.again", talk.Line!.Text);
        for (int i = 1; i < 30; i++) { talk.Advance(); Assert.Equal((i, "inn.again"), (talk.Age, talk.Line.Text)); }
        talk.Advance();
        Assert.Equal("inn.rooms", talk.Line.Text);
        Assert.Equal([false, true], talk.Options.Select(o => o.Enabled));
        Assert.Equal(1, talk.Selected);
        Assert.False(talk.Choose(0));
        Assert.False(talk.Select(0));
        talk.Move(-1);
        Assert.Equal(1, talk.Selected);
        // A choice without a goto goes on behind the list.
        Step(talk);
        Assert.Equal("inn.bye", talk.Line.Text);
        Step(talk);
        Assert.True(talk.Ended);
    }

    [Fact]
    public void AListWithoutATakeableChoiceIsPassedOverAndACircleIsReported()
    {
        var story = new StoryState();
        var talk = new DialogueRunner(story);
        talk.Start(Dialogue.Load(File("""
            { "variables": ["a"], "nodes": { "x": [{ "choose": [{ "text": "t", "if": "a", "locked": true }] }, { "event": "past" }] } }
            """)));
        talk.Advance();
        Assert.True(talk.Ended);
        Assert.Equal([new("past", null)], talk.Events.ToArray());
        talk.Start(Dialogue.Load(File("""{ "nodes": { "loop": [{ "goto": "loop" }] } }""")));
        Assert.Contains("'loop'", Assert.Throws<InvalidOperationException>(talk.Advance).Message);
        Assert.Throws<ArgumentException>(() => talk.Start(Innkeeper, "cellar"));
        talk.Start(Innkeeper, "pay");
        talk.Advance();
        Assert.Equal("pay:3", talk.Place);
    }

    // Presses drawn from a seed, as a player would make them.
    private static List<string> Play(int seed, Func<int, TextTable>? language = null, int restoreEvery = 0)
    {
        var random = new SeededRandom(seed);
        var view = new DialogueView(new TextStyle(new Typeface(new FontFamily(FontTests.Load("NotoSans-Regular.ttf"))), 9));
        var hud = new Hud();
        var story = new StoryState { ["coins"] = 30 };
        var talk = new DialogueRunner(story);
        var log = new List<string>();
        for (int tick = 0; tick < 900; tick++)
        {
            if (!talk.Talking && random.Chance(.1f)) talk.Start(Innkeeper);
            else if (random.Chance(.1f)) talk.Confirm();
            else if (random.Chance(.1f)) talk.Move(random.Next(0, 2) * 2 - 1);
            if (restoreEvery > 0 && tick % restoreEvery == 0)
            {
                var (saved, values) = (talk.Capture(), story.Values.ToArray());
                story = new();
                story.Restore(values);
                var next = new DialogueRunner(story);
                next.Restore(talk.Dialogue, saved);
                Assert.Equal(saved, next.Capture());
                talk = next;
            }
            talk.Advance();
            if (language != null)
            {
                hud.Begin(16f / 9);
                view.Draw(hud, talk, language(tick), .5f);
            }
            log.Add($"{talk.Place} {talk.Age} {talk.Selected} {talk.Ended} {talk.LineBegan} " + string.Join(",", story.Values)
                + string.Join(",", talk.Events.ToArray()) + string.Join(",", talk.Options.Select(o => o.In(Texts.Source))) + talk.Line?.In(Texts.Source));
        }
        return log;
    }

    [Fact]
    public void ChoicesReplayToTheSameStateInAnyLanguageAndFromAnyCheckpoint()
    {
        for (int seed = 0; seed < 4; seed++)
        {
            var log = Play(seed);
            Assert.Contains(log, l => l.Contains("key"));
            Assert.Equal(log, Play(seed));
            Assert.Equal(log, Play(seed, _ => Texts.In("ru")));
            Assert.Equal(log, Play(seed, tick => Texts.Tables[tick / 7 % 2]));
            Assert.Equal(log, Play(seed, restoreEvery: 1));
            Assert.Equal(log, Play(seed, restoreEvery: 13));
        }
    }

    [Fact]
    public void ADamagedCheckpointIsRejected()
    {
        var talk = Begin();
        Step(talk);
        var save = talk.Capture();
        var other = Dialogue.Load(File("""{ "nodes": { "a": [{ "end": true }] } }"""));
        Assert.Throws<InvalidDataException>(() => talk.Restore(other, save));
        Assert.False(talk.Talking);
        Assert.Throws<InvalidDataException>(() => talk.Restore(null, save));
        Assert.Throws<InvalidDataException>(() => talk.Restore(Innkeeper, []));
        for (int length = 0; length < save.Length; length++)
            Assert.Throws<InvalidDataException>(() => talk.Restore(Innkeeper, save.AsSpan(0, length)));
        for (int i = 2; i < save.Length; i++)
        {
            var damaged = (byte[])save.Clone();
            damaged[i] ^= 0x80;
            try { talk.Restore(Innkeeper, damaged); }
            catch (InvalidDataException) { }
        }
        talk.Restore(Innkeeper, save);
        Assert.Equal(save, talk.Capture());
    }

    [Theory]
    [InlineData("1 + 2 * 3", 7)]
    [InlineData("(1 + 2) * 3 - -1", 10)]
    [InlineData("a - b - 1", 2)]
    [InlineData("a > b && b >= 2 || 0", 1)]
    [InlineData("!a == 0 && !(b != 2)", 1)]
    [InlineData("a <= 4 || missing", 0)]
    [InlineData("9223372036854775807 + 1 < 0", 1)]
    public void ExpressionsUseWholeNumbers(string text, long expected)
    {
        var story = new StoryState { ["a"] = 5, ["b"] = 2 };
        Assert.Equal(expected, StoryExpression.Parse(text, new HashSet<string> { "a", "b", "missing" }, "a test").Value(story));
    }

    [Fact]
    public void AStoryForgetsWhatIsZero()
    {
        var story = new StoryState { ["b"] = 2, ["a"] = 1 };
        story["b"] = 0;
        Assert.Equal([new("a", 1)], story.Values);
        Assert.Equal(0, story["never.set"]);
        Assert.Throws<ArgumentException>(() => story["two words"]);
    }

    [Fact]
    public void MistakesInADialogueNameTheirPlace()
    {
        static string Node(string step) => $$"""{ "variables": ["a"], "speakers": { "m": "name" }, "nodes": { "x": [{ "say": "t" }, {{step}}] } }""";
        foreach (var (step, message) in new[]
        {
            ("""{ "goto": "nowhere" }""", "no node 'nowhere'"), ("""{ "say": "t", "by": "n" }""", "'n' is not in 'speakers'"),
            ("""{ "say": "t", "goto": "x" }""", "one of say"), ("""{ "say": "t", "color": 1 }""", "'color'"), ("""{ "if": "a" }""", "one of say"),
            ("""{ "set": { "b": 1 } }""", "'b' is not in 'variables'"), ("""{ "if": "a +", "end": true }""", "at the end"),
            ("""{ "if": "a = 1", "end": true }""", "Did not expect '='"), ("""{ "if": "b", "end": true }""", "'b' is not in 'variables'"),
            ("""{ "if": "(a", "end": true }""", "closing parenthesis"), ("""{ "if": "1.5", "end": true }""", "neither a whole number"),
            ("""{ "choose": [] }""", "1 to 32"), ("""{ "choose": [{ "goto": "x" }] }""", "needs a 'text'"), ("""{ "say": "t", "ticks": 0 }""", "'ticks'"),
            ("""{ "say": "t", "with": { "n": { "key": "k" } } }""", "'n'"), ("""{ "end": false }""", "\"end\": true"), ("3", "Expected an object")
        })
        {
            string error = Rejected(Node(step));
            Assert.Contains(message, error);
            Assert.Contains("step 2 of 'x'", error);
        }
        Assert.Contains("at least one node", Rejected("""{ "nodes": {} }"""));
        Assert.Contains("'nodes'", Rejected("{}"));
        Assert.Contains("Invalid JSON", Rejected("{"));
        Assert.Contains("'begin'", Rejected("""{ "begin": "x", "nodes": { "x": [] } }"""));
    }

    [Theory]
    [InlineData("en", "0:other 1:one 2:other 11:other -1:one")]
    [InlineData("fr", "0:one 1:one 2:other 1000000:many 1000001:other")]
    [InlineData("pt-BR", "0:one 1:one 2:other")]
    [InlineData("pt-PT", "0:other 1:one 2:other")]
    [InlineData("es", "0:other 1:one 1000000:many")]
    [InlineData("ja", "0:other 1:other 2:other")]
    [InlineData("ru", "0:many 1:one 2:few 4:few 5:many 11:many 12:many 21:one 22:few 111:many 112:many 121:one")]
    [InlineData("pl", "0:many 1:one 2:few 5:many 12:many 21:many 22:few")]
    [InlineData("cs", "0:other 1:one 4:few 5:other 22:other")]
    [InlineData("hr", "1:one 2:few 5:other 21:one 11:other")]
    [InlineData("sl", "1:one 2:two 3:few 4:few 5:other 101:one 102:two")]
    [InlineData("lt", "1:one 2:few 10:other 11:other 21:one 22:few")]
    [InlineData("lv", "0:zero 1:one 2:other 10:zero 11:zero 21:one")]
    [InlineData("ro", "0:few 1:one 19:few 20:other 101:few 120:other")]
    [InlineData("ar", "0:zero 1:one 2:two 3:few 10:few 11:many 99:many 100:other 103:few")]
    [InlineData("cy", "0:zero 1:one 2:two 3:few 4:other 6:many")]
    [InlineData("ga", "1:one 2:two 6:few 7:many 11:other")]
    [InlineData("gd", "1:one 11:one 12:two 13:few 19:few 20:other")]
    [InlineData("mt", "0:few 1:one 2:two 10:few 11:many 20:other")]
    [InlineData("he", "1:one 2:two 3:other")]
    [InlineData("is", "1:one 11:other 21:one")]
    public void PluralFormsFollowTheLanguage(string language, string expected)
    {
        var rules = PluralRules.For(language)!;
        Assert.Equal(expected, string.Join(" ", expected.Split(' ').Select(e => long.Parse(e.Split(':')[0])).Select(n => $"{n}:{rules.Of(n).ToString().ToLowerInvariant()}")));
        Assert.Null(PluralRules.For("tlh"));
        rules.Of(long.MinValue);
    }

    [Fact]
    public void TextsFillPlaceholdersPickPluralsAndFallBack()
    {
        TextTable en = Texts.Source, ru = Texts.In("ru-RU");
        Assert.Equal(["en", "ru"], Texts.Tables.Select(t => t.Language));
        Assert.Equal("Русский", ru.Name);
        Assert.Equal(["We are full.", "One room is free.", "2 rooms are free."], new[] { 0, 1, 2 }.Select(n => en.Get("inn.rooms", ("count", n))));
        Assert.Equal(["Свободно 0 комнат.", "Свободна 21 комната.", "Свободны 3 комнаты."], new[] { 0, 21, 3 }.Select(n => ru.Get("inn.rooms", ("count", n))));
        // A text of the fallback picks its form with the fallback's rules. In Russian 21 would be "one".
        Assert.Equal("21 nights for 60", ru.Get("ask.week", ("count", 21), ("price", 60)));
        Assert.Equal("Вот ключ.", ru.Get("inn.key", ("item", TextValue.Text("item.key"))));
        Assert.Equal("Here is Ada {1}.", en.Get("inn.key", ("item", "Ada {1}")));
        Assert.Equal("Here is {item}.", en.Get("inn.key"));
        Assert.Equal("{count} rooms are free.", en.Get("inn.rooms"));
        Assert.Equal("Sleep well {wherever}.", ru.Get("inn.bye"));
        Assert.Equal("no.such", ru.Get("no.such"));
        Assert.True(ru.Has("inn.bye") && !ru.Has("no.such"));
        Assert.Same(en, Texts.In("fr"));
        Assert.Same(en, Texts.In(null));
        Assert.Same(ru, Texts.In("RU"));

        var circle = TextTable.Load("en", File("""{ "texts": { "a": "<{x}>" } }"""));
        Assert.StartsWith("<", circle.Get("a", ("x", TextValue.Text("a"))));
    }

    [Fact]
    public void RegionalTablesFallBackThroughTheirLanguage()
    {
        TextTable Load(string language, string json) => TextTable.Load(language, File(json));
        var catalog = new TextCatalog(Load("de-AT", """{ "fallback": "de", "texts": { "a": "Jänner" } }"""),
            Load("de", """{ "fallback": "en", "texts": { "a": "Januar", "b": "Tomate" } }"""), Load("en", """{ "texts": { "a": "January", "b": "Tomato", "c": "Bread" } }"""));
        Assert.Equal(["Jänner", "Tomate", "Bread"], new[] { "a", "b", "c" }.Select(k => catalog.In("de_AT").Get(k)));
        Assert.Equal("Januar", catalog.In("de-CH").Get("a"));
        Assert.Equal([("de", "c")], catalog.Check().Select(p => (p.Language, p.Key)));

        string Bad(params (string, string)[] tables) =>
            Assert.Throws<InvalidDataException>(() => new TextCatalog(tables.Select(t => Load(t.Item1, t.Item2)))).Message;
        Assert.Contains("needs no 'fallback'", Bad());
        Assert.Contains("en, fr", Bad(("en", """{ "texts": {} }"""), ("fr", """{ "texts": {} }""")));
        Assert.Contains("'it', which has no texts", Bad(("en", """{ "texts": {} }"""), ("fr", """{ "fallback": "it", "texts": {} }""")));
        Assert.Contains("circle", Bad(("en", """{ "texts": {} }"""), ("fr", """{ "fallback": "it", "texts": {} }"""), ("it", """{ "fallback": "fr", "texts": {} }""")));
        Assert.Contains("twice", Bad(("en", """{ "texts": {} }"""), ("en", """{ "texts": {} }""")));
    }

    [Fact]
    public void TheCatalogReportsWhatATranslatorShouldLookAt()
    {
        var problems = Texts.Check();
        Assert.Equal(["ask.leave", "ask.night", "ask.week", "inn.again", "inn.bye"], problems.Select(p => p.Key));
        Assert.All(problems, p => Assert.Equal(("ru", TextProblemKind.Missing), (p.Language, p.Kind)));

        var catalog = new TextCatalog(TextTable.Load("en", File(English)), TextTable.Load("pl", File("""
            { "fallback": "en", "texts": { "inn.rooms": { "one": "{count} pokój", "few": "{count} pokoje", "other": "{n} pokoju" }, "inn.key": "Oto klucz.", "old": "?" } }
            """)));
        Assert.Equal(["Unused old '", "Placeholders inn.key Lacks item.", "Placeholders inn.rooms Has an unknown n.", "Plural inn.rooms Lacks many."],
            catalog.Check().Where(p => p.Kind != TextProblemKind.Missing).Select(p => $"{p.Kind} {p.Key} {(p.Key == "old" ? p.Detail[..1] : p.Detail)}"));

        Assert.Empty(Texts.Check(Innkeeper));
        var talk = Dialogue.Load(File("""{ "nodes": { "x": [{ "say": "inn.key" }] } }"""));
        Assert.Equal("step 1 of 'x' does not fill item.", Assert.Single(Texts.Check(talk)).Detail);
        talk = Dialogue.Load(File("""{ "nodes": { "x": [{ "say": "inn.kye" }] } }"""));
        Assert.Contains("step 1 of 'x' uses the text 'inn.kye'", Assert.Throws<InvalidDataException>(() => Texts.Check(talk)).Message);
    }

    [Fact]
    public void MistakesInATableNameTheirKey()
    {
        static string One(string text) => $$"""{ "texts": { "k": {{text}} } }""";
        foreach (var (text, message) in new[]
        {
            ("\"{a\"", "does not close"), ("\"a}\"", "never opened"), ("\"{a b}\"", "invalid placeholder"), ("\"{}\"", "invalid placeholder"),
            ("""{ "one": "x" }""", "needs the form 'other'"), ("""{ "some": "x", "other": "y" }""", "'some'"), ("3", "Expected text")
        })
        {
            string error = RejectedText(One(text));
            Assert.Contains(message, error);
            Assert.Contains("'k'", error);
        }
        Assert.Contains("Invalid JSON", RejectedText("""{ "texts": { "k": "1", "k": "2" } }"""));
        Assert.Contains("'plurals'", RejectedText(One("""{ "other": "x" }"""), "tlh"));
        Assert.Contains("itself", RejectedText("""{ "fallback": "en", "texts": {} }"""));
        Assert.NotNull(TextTable.Load("tlh", File("""{ "plurals": "en", "texts": { "k": { "one": "a", "other": "b" } } }""")));
        Assert.Equal("ä", TextTable.Load("de", new MemoryStream([.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(One("\"ä\""))])).Get("k"));
    }

    private static readonly TextStyle Style = new(new Typeface(new FontFamily(FontTests.Load("NotoSans-Regular.ttf")), new FontFamily(FontTests.Load("NotoSansSC-Regular.otf"))), 9);

    private static void Inside(HudRect outer, float x, float y, float width, float height) => Assert.True(
        x >= outer.X - .01f && y >= outer.Y - .01f && x + width <= outer.X + outer.Width + .01f && y + height <= outer.Y + outer.Height + .01f,
        $"{x} {y} {width} {height} leaves {outer}");

    private static void Inside(HudRect box, TextLayout text, Vector2 at)
    {
        foreach (var line in text.Lines) Inside(box, at.X + line.Left, at.Y + line.Top, line.Width, line.Height);
    }

    private static readonly string[] Lengths = ["Ja.", "Ein Zimmer mit Blick auf den Fluss, Frühstück und frischem Heu für das Pferd.",
        string.Join(" ", Enumerable.Repeat("Donaudampfschifffahrtsgesellschaftskapitän trifft Übernachtungsgast.", 40)), new string('W', 900),
        string.Concat(Enumerable.Repeat("今晚还有三间空房，早餐是热粥。", 60))];

    [Fact]
    public void LongTranslationsStayInsideTheDialogueBox()
    {
        foreach (string words in Lengths)
        {
            string json = new JsonObject { ["texts"] = new JsonObject { ["t"] = words, ["name"] = words[..Math.Min(60, words.Length)] } }.ToJsonString();
            var texts = new TextCatalog(TextTable.Load("de", File(json))).Source;
            var talk = new DialogueRunner(new());
            talk.Start(Dialogue.Load(File("""
                { "speakers": { "m": "name" }, "nodes": { "x": [{ "say": "t", "by": "m" }, { "choose": [{ "text": "t" }, { "text": "t", "if": "0", "locked": true }, { "text": "name" }] }] } }
                """)));
            talk.Advance();
            foreach (var (width, height) in new[] { (320f, 180f), (320f, 640f), (800f, 180f) })
                foreach (float size in new[] { .5f, 1, 3 })
                {
                    var view = new DialogueView(Style) { Settings = new() { Size = size } };
                    view.Layout(width, height, talk, texts);
                    Inside(new(0, 0, width, height), view.Box.X, view.Box.Y, view.Box.Width, view.Box.Height);
                    Assert.True(view.Box.Height <= height * view.MaxHeight + .01f);
                    Inside(view.Box, view.Speaker!.Value.Text, view.Speaker.Value.At);
                    Inside(view.Box, view.Line!.Value.Text, view.Line.Value.At);
                    Assert.Equal(3, view.Options.Count);
                    float bottom = view.Line.Value.At.Y + view.Line.Value.Text.Height;
                    foreach (var (row, text, at) in view.Options)
                    {
                        Inside(view.Box, row.X, row.Y, row.Width, row.Height);
                        Inside(row, text, at);
                        Assert.True(row.Y >= bottom - .01f);
                        bottom = row.Y + row.Height;
                        Assert.Equal(row, view.Options[view.OptionAt(new(row.X + row.Width / 2, row.Y + row.Height / 2))].Row);
                    }
                    Assert.Equal(-1, view.OptionAt(new(0, 0)));
                }
        }
    }

    [Fact]
    public void LongSubtitlesStayInsideTheirBoxesAndTheScreen()
    {
        foreach (string words in Lengths)
            foreach (var (width, height) in new[] { (320f, 180f), (320f, 640f), (800f, 180f) })
                foreach (float size in new[] { .5f, 1, 3 })
                {
                    var view = new SubtitleView(Style) { Settings = new() { Size = size } };
                    view.Add(words, "Marta");
                    view.Add(words);
                    var boxes = view.Layout(width, height);
                    Assert.Equal(2, boxes.Count);
                    Assert.True(boxes[0].Box.Y + boxes[0].Box.Height <= boxes[1].Box.Y);
                    foreach (var (box, text, at) in boxes)
                    {
                        Inside(new(0, 0, width, height), box.X, box.Y, box.Width, box.Height);
                        Inside(box, text, at);
                    }
                }
    }

    [Fact]
    public void PlayersSetTheSizeBackgroundAndSpeakerNames()
    {
        var view = new SubtitleView(Style);
        view.Add("Hello", "Marta");
        var normal = view.Layout(320, 180)[0];
        Assert.Equal("Marta: Hello", normal.Text.Text);
        view.Settings = new() { Size = 2, Speakers = false };
        var large = view.Layout(320, 180)[0];
        Assert.Equal(("Hello", 18f), (large.Text.Text, large.Text.Style.Size));
        view.Settings = new() { Show = false };
        Assert.Empty(view.Layout(320, 180));

        int Panels(float background)
        {
            var (hud, scene) = (new Hud(), new Scene());
            view.Settings = new() { Background = background };
            hud.Begin(16f / 9);
            view.Draw(hud);
            hud.AppendTo(scene);
            return scene.Batches.Sum(b => b.Instances.Length);
        }
        Assert.Equal(Panels(0) + 1, Panels(.5f));

        var talk = Begin();
        var box = new DialogueView(Style) { Settings = new() { Speakers = false, Size = .5f } };
        box.Layout(320, 180, talk, Texts.Source);
        Assert.Null(box.Speaker);
        Assert.Equal(4.5f, box.Line!.Value.Text.Style.Size);
        box.Settings = new();
        box.Layout(320, 180, talk, Texts.In("ru"));
        Assert.Equal(("Марта", "Добро пожаловать!"), (box.Speaker!.Value.Text.Text, box.Line.Value.Text.Text));
        // A damaged profile gives a readable size.
        Assert.Equal((3f, 1f, 1f), (new SubtitleSettings { Size = 99 }.Size, new SubtitleSettings { Size = float.NaN }.Size, new SubtitleSettings { Background = 7 }.Background));
    }

    [Fact]
    public void WordsAppearOverTimeInTheirFinalPlaces()
    {
        var talk = Begin();
        var view = new DialogueView(Style) { Settings = new() { Reveal = 30, Background = 0, Speakers = false } };
        int Glyphs(float blend = 1)
        {
            var (hud, scene) = (new Hud(), new Scene());
            hud.Begin(16f / 9);
            view.Draw(hud, talk, Texts.Source, blend);
            hud.AppendTo(scene);
            return scene.Batches.Sum(b => b.Instances.Length);
        }
        Assert.Equal(0, Glyphs());
        for (int i = 0; i < 6; i++) talk.Advance();
        Assert.Equal((3, 2), (Glyphs(), Glyphs(0)));
        for (int i = 0; i < 60; i++) talk.Advance();
        Assert.Equal("Welcome!".Length, Glyphs());
    }

    [Fact]
    public void CaptionsReadWebVttAndSubRip()
    {
        var captions = Captions.Load(File("""
            WEBVTT - radio

            NOTE 00:00.000 --> 00:09.000
            not this

            first
            00:01.500 --> 00:03.000 align:start position:10%
            <v.loud Marta &amp; Jan>radio.<i>one</i>

            01:00:02.250 --> 01:00:04.000
            two
            lines &lt;here&gt;
            """));
        Assert.Equal([new(1.5f, 3, "radio.one", "Marta & Jan"), new(3602.25f, 3604, "two\nlines <here>")], captions.All);
        Assert.Equal(3604, captions.Duration);
        Assert.Equal([new(1, 2.5f, "Hallo")], Captions.Read("1\r\n00:00:01,000 --> 00:00:02,500\r\nHallo\r\n").All);
        Assert.Contains("line 3", Assert.Throws<InvalidDataException>(() => Captions.Read("WEBVTT\n\n00:01 --> 0x:02\na")).Message);
        Assert.Contains("line 1", Assert.Throws<InvalidDataException>(() => Captions.Read("00:02.0 --> 00:01.0\na")).Message);
        Assert.Throws<InvalidDataException>(() => Captions.Read("hello"));
        Assert.Throws<ArgumentException>(() => new Captions(new Caption(1, 1, "a")));
        Assert.Throws<ArgumentException>(() => new Captions(new(1, 2, "a"), new(0, 1, "b")));
        var both = new Captions(new(0, 2, "a"), new(1, 3, "b"));
        Assert.Equal(["", "a", "a", "ab", "b", ""], new[] { -.1f, 0, .99f, 1, 2, 3 }.Select(t => string.Concat(both.At(t).Select(c => c.Text))));
    }

    [Fact]
    public void SubtitlesStayInStepWithATimelinesSoundThroughPauseSeekAndSkip()
    {
        // A recording whose samples say how far it is, so the mixed loop shows the time the ear hears.
        var clip = SoundClip.Load(AudioFileTests.Wave([.. Enumerable.Range(0, 8000).Select(i => i / 8000f)], 8000, 1, 1, 16));
        var recording = new TimelineClip<SpatialSound>(new(clip), Start: 100, Length: 60) { Offset = .25f, Speed = .5f };
        var sounds = new TimelineSounds("voice", recording);
        var words = new TimelineTrack<Captions>(new TimelineClip<Captions>(new(new(.3f, .5f, "a"), new(.5f, .7f, "b")), 100, 60) { Offset = .25f, Speed = .5f });
        var player = new TimelinePlayer();
        var view = new SubtitleView(Style);
        player.Play(new Timeline(300, []));
        int shown = 0;
        for (int i = 0; i < 400; i++)
        {
            if (i == 130) player.Paused = true;
            if (i == 140) player.Paused = false;
            if (i == 150) player.Seek(105);
            if (i == 260) player.Seek(145);
            if (i == 270) player.Skip();
            player.Advance();
            view.Clear();
            view.Add(player, words, Texts.Source);
            string text = string.Concat(view.Layout(320, 180).Select(b => b.Text.Text));
            // Where the sound is, from the timeline itself.
            float at = .25f + (player.Tick - 100) / 60f * .5f;
            bool plays = player.Playing && player.Tick is >= 100 and < 160;
            Assert.Equal(!plays ? "" : at is >= .3f and < .5f ? "a" : at is >= .5f and < .7f ? "b" : "", text);
            if (plays && !player.Paused)
            {
                var loops = new AudioLoops();
                sounds.AddTo(loops, player);
                Assert.Equal(1, loops.Count);
                Assert.Equal(at, loops[0].Sound.StartOffset, 4);
                shown++;
            }
        }
        Assert.True(shown > 60);
        Assert.False(player.Playing);
    }

    [Fact]
    public void PrepareAndTheManifestLoadAStoryAndReportMissingTranslations()
    {
        var dir = Directory.CreateTempSubdirectory("mantis-story-");
        try
        {
            string At(string path) => Path.Combine(dir.FullName, path);
            dir.CreateSubdirectory("Art");
            System.IO.File.WriteAllText(At("Game.csproj"), "<Project/>");
            System.IO.File.WriteAllText(At("Art/prepare.json"), """
                { "texts": { "ru": "ru.json", "en": "en.json" }, "dialogues": { "inn": "inn.json" }, "captions": { "radio": "radio.vtt" }, "license": "test" }
                """);
            System.IO.File.WriteAllText(At("Art/en.json"), English);
            System.IO.File.WriteAllText(At("Art/ru.json"), Russian);
            System.IO.File.WriteAllText(At("Art/inn.json"), Inn);
            System.IO.File.WriteAllText(At("Art/radio.vtt"), "WEBVTT\n\n00:01.0 --> 00:02.0\nradio.one\n");
            for (int run = 0; run < 2; run++)
            {
                using var output = new StringWriter();
                using var error = new StringWriter();
                Assert.True(Command.Execute(["prepare", "--project", dir.FullName], output, error) == 0, $"{output} {error}");
                var report = JsonNode.Parse(output.ToString())!;
                Assert.Equal(run == 1, (bool)report["cached"]!);
                Assert.Equal((1, 1, 10), ((int)report["dialogues"]!, (int)report["captions"]!, (int)report["texts"]!["texts"]!));
                Assert.Equal((0, 5), ((int)report["texts"]!["missing"]!["en"]!, (int)report["texts"]!["missing"]!["ru"]!));
                Assert.Equal("ask.leave", (string)report["texts"]!["problems"]![0]!["key"]!);
            }
            var assets = Assets.LoadDirectory(At("Assets"));
            Assert.Equal("en", assets.Texts.Source.Language);
            Assert.Equal(Innkeeper.Nodes, assets.Dialogue("inn").Nodes);
            Assert.Single(assets.Captions("radio").All);
            Assert.Equal(["texts", "texts", "dialogue", "captions"], assets.Metadata.Select(m => m.Kind));
            Assert.Equal(["Texts in 'ru': 5 missing, shown in the fallback language: ask.leave, ask.night, ask.week, inn.again, inn.bye."], TextReport.Warnings(assets));

            System.IO.File.WriteAllText(At("Art/inn.json"), Inn.Replace("\"inn.bye\"", "\"inn.gone\""));
            using var failure = new StringWriter();
            Assert.NotEqual(0, Command.Execute(["prepare", "--project", dir.FullName], new StringWriter(), failure));
            Assert.Contains("Dialogue 'inn': step 3 of 'ask' uses the text 'inn.gone'", failure.ToString());
        }
        finally { dir.Delete(recursive: true); }
    }
}
