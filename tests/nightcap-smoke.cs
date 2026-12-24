// Play Nightcap in all three languages with the same presses. Its state must be the same on every tick, also when the
// player changes the language and the look of the text on the way. Find all three endings, and lay out every line and
// choice at every text size. Then seek through the recorded talk and land in the same state.
// Usage: dotnet run tests/nightcap-smoke.cs
// CI headless: Talk to an innkeeper in three languages and compare the state
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Nightcap/Game.csproj
#:property PublishAot=false
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(() =>
{
    const PlayerButtons Next = PlayerButtons.Interact, Language = PlayerButtons.Inventory, Size = PlayerButtons.Reload, Box = PlayerButtons.Vault, Names = PlayerButtons.Crouch;

    // The same presses, with and without a restless reader. A press goes on or takes a choice, sometimes another one.
    var endings = new SortedDictionary<string, int>();
    var seen = new HashSet<string>();
    for (int seed = 0; seed < 24; seed++)
    {
        var games = new[] { new ProjectGame(), new ProjectGame(), new ProjectGame() };
        foreach (var game in games) game.Reset();
        for (int press = 0; press < 2; press++) games[2].StepCommand(new(Pressed: Language));
        for (int idle = 0; idle < 2; idle++) { games[0].StepCommand(default); games[1].StepCommand(default); }
        var dice = new SeededRandom(seed);
        while (!games[0].IsComplete)
        {
            Check.That(games[0].Tick < 60 * 600, $"Talk {seed} does not end");
            var command = dice.Next(24) switch { 0 => new PlayerCommand(Pressed: Next), 1 => new(MoveY: -1), 2 => new(MoveY: 1), _ => default };
            games[0].StepCommand(command);
            var fidget = dice.Next(9) switch { 0 => Language, 1 => Size, 2 => Box, 3 => Names, _ => PlayerButtons.None };
            games[1].StepCommand(command with { Pressed = command.Pressed | fidget });
            games[2].StepCommand(command);
            string state = games[0].State.ToJsonString();
            for (int i = 1; i < 3; i++) Check.Equal(state, games[i].State.ToJsonString(), $"talk {seed}, tick {games[0].Tick}, reader {i}");
            if (games[0].State["talk"]!["line"] is { } line) seen.Add((string)line!);
        }
        string ending = (string)games[0].State["inn"]!["ending"]!;
        endings[ending] = endings.GetValueOrDefault(ending) + 1;
    }
    Check.Equal("hearth out room", string.Join(" ", endings.Keys));

    // Nothing is missing, every character has a glyph and every text fits its box on a narrow and a wide screen.
    var files = Assets.Load(typeof(ProjectGame).Assembly);
    Check.Equal(0, files.TextProblems.Count);
    var font = files.Font("body");
    var style = new TextStyle(new Typeface(new FontFamily(font)), 13) { Weight = 600 };
    int laid = 0;
    foreach (var texts in files.Texts.Tables)
    {
        foreach (string key in texts.Keys)
            foreach (var rune in texts.Get(key, ("count", 2), ("price", "3"), ("item", "x")).EnumerateRunes())
                Check.That(rune.Value == '\n' || font.HasGlyph(rune.Value), $"No glyph for {rune} in {texts.Language} {key}");
        foreach (float size in new[] { .75f, 1, 1.35f, 1.8f })
        foreach (float aspect in new[] { 4 / 3f, 16 / 9f, 21 / 9f })
        {
            var view = new DialogueView(style) { MaxWidth = .74f, Margin = 24, Settings = new() { Size = size } };
            var hud = new Hud(640, 360);
            hud.Begin(aspect);
            var talk = new DialogueRunner(new StoryState { ["coins"] = 2, ["rooms"] = 2 });
            foreach (string node in files.Dialogue("innkeeper").Nodes)
            {
                talk.Start(files.Dialogue("innkeeper"), node);
                talk.Advance();
                for (int step = 0; step < 12 && talk.Talking; step++)
                {
                    view.Layout(hud.Width, hud.Height, talk, texts);
                    var box = view.Box;
                    Check.That(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= hud.Width && box.Y + box.Height <= hud.Height, $"{texts.Language} {node} at {size} leaves the screen");
                    foreach (var (text, at) in view.Options.Select(o => (o.Text, o.At)).Append((view.Line!.Value.Text, view.Line.Value.At)))
                        Check.That(at.X >= box.X && at.Y >= box.Y && at.X + text.Width <= box.X + box.Width && at.Y + text.Height <= box.Y + box.Height,
                            $"{texts.Language} {node} at {size} leaves its box");
                    laid++;
                    if (talk.Options.Count > 0) break;
                    talk.Next();
                    talk.Advance();
                }
            }
        }
    }

    var session = new GameSession(new ProjectGame());
    session.ConfigureCheckpoints(maxCount: 0);
    var frames = new List<string> { session.Snapshot()["state"]!.ToJsonString() };
    while (session.Step()) frames.Add(session.Snapshot()["state"]!.ToJsonString());
    var seeking = new GameSession(new ProjectGame());
    while (seeking.Step()) { }
    foreach (int tick in new[] { 3300, 1500, 2450, 700, 1171, 2806, 45, 1829, 591 })
    {
        seeking.Seek(tick);
        Check.Equal(frames[tick], seeking.Snapshot()["state"]!.ToJsonString(), $"seek to {tick}");
    }
    Console.WriteLine($"Nightcap: 24 talks alike in 3 languages, {seen.Count} different lines, endings {string.Join(", ", endings.Select(e => $"{e.Key} {e.Value}"))}, {laid} layouts inside their boxes");
    return Task.CompletedTask;
});
