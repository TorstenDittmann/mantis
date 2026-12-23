// Play a year of Pahad on the CPU: the replay reaches the festival, every piece earns something, and a piece can be taken
// back with everything it changed.
// Usage: dotnet run tests/pahad-smoke.cs [-- FOLDER]
// With FOLDER, a web export of samples/Pahad, check the free pointer in a browser too: a mouse, the wheel, a finger and a pinch.
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Pahad/Game.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.TestSupport;
using MantisProject;
using Microsoft.Playwright;

return await Check.Run(async () =>
{
    var game = new ProjectGame();
    var session = new GameSession(game);
    session.ConfigureCheckpoints(maxCount: 0);
    var seen = new List<string>();
    string[] cards = [];
    int pieces = 0, marigolds = 0;
    while (session.Step())
    {
        var state = game.State;
        int now = (int)state["village"]!["pieces"]!;
        foreach (var e in game.Events) seen.Add(e.Kind);
        if (now != pieces)
        {
            Check.Equal(pieces + 1, now);
            Check.That((int)state["village"]!["marigolds"]! > marigolds, "a piece earned nothing");
            (pieces, marigolds) = (now, (int)state["village"]!["marigolds"]!);
        }
        cards = [.. state["hand"]!["cards"]!.AsArray().Select(c => (string)c!)];
        if (pieces > 0) Check.Equal(3, cards.Length);
    }
    Check.That(game.Succeeded, "the year did not end");
    foreach (string kind in new[] { "begun", "built", "flooded", "land", "gift", "settled", "feast", "lamps" }) Check.That(seen.Contains(kind), $"no {kind}");
    Check.Equal(2, seen.Count(k => k == "land"));
    Check.That((int)game.State["village"]!["finds"]! >= 8, "few finds");

    // Take a piece back: the hand, the marigolds, the people and the book return with it.
    var again = new ProjectGame();
    var other = new GameSession(again);
    other.ConfigureCheckpoints(maxCount: 0);
    JsonNode? before = null;
    while ((int)again.State["village"]!["pieces"]! < 5)
    {
        before = Kept(again);
        Check.That(other.Step(), "too few pieces");
    }
    other.StepCommand(new PlayerCommand(Pressed: PlayerButtons.Prone));
    var after = Kept(again);
    Check.That(JsonNode.DeepEquals(before, after), $"{before}\n{after}");
    Console.WriteLine($"{pieces} pieces, {marigolds} marigolds, {game.State["village"]!["finds"]} finds in {game.Tick} ticks.");
    if (args.Length > 0) await Pointer(Path.GetFullPath(args[0]));

    static JsonNode Kept(ProjectGame game)
    {
        var state = game.State;
        var village = state["village"]!;
        return new JsonObject
        {
            ["marigolds"] = (int)village["marigolds"]!, ["people"] = (int)village["people"]!, ["finds"] = (int)village["finds"]!, ["lands"] = (int)village["lands"]!,
            ["cards"] = state["hand"]!["cards"]!.DeepClone(), ["pieces"] = state["pieces"]!.DeepClone()
        };
    }
});

static async Task Pointer(string export)
{
    await using var site = await StaticSite.Start(export);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    const int wide = 480, high = 320;
    var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = wide, Height = high }, HasTouch = true });
    var page = await context.NewPageAsync();
    page.SetDefaultTimeout(120000);
    var errors = Browser.Errors(page);
    var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    await page.Clock.InstallAsync(new() { TimeDate = start });
    // Draw offscreen. Software WebGPU in headless Chromium presents a canvas slowly enough to stall input.
    await page.GotoAsync($"{site.Url}index.html?capture=1&quality=review");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    await page.Clock.PauseAtAsync(start.AddHours(1));
    await page.EvaluateAsync("""
        async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            window.snapshot = () => JSON.parse(Mantis.Web.Program.Snapshot())
        }
        """);
    async Task<JsonNode> Input()
    {
        await page.Clock.FastForwardAsync(17);
        return JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(snapshot().input)"))!;
    }
    static double Number(JsonNode input, string name) => (double?)input[name] ?? 0;
    static void At(JsonNode input, double x, double y) =>
        Check.That((bool?)input["absoluteLook"] == true && Math.Abs(Number(input, "lookX") - x) < .02 && Math.Abs(Number(input, "lookY") - y) < .02, $"{input} is not at {x}, {y}");

    if (await page.Locator("#mode").TextContentAsync() != "Live") await page.Locator("#switch").ClickAsync();
    await Input();
    var box = (await page.Locator("canvas").BoundingBoxAsync())!;
    (float X, float Y) Place(double x, double y) => ((float)(box.X + box.Width / 2 + x * box.Height / 2), (float)(box.Y + box.Height / 2 - y * box.Height / 2));
    var (px, py) = Place(.5, .25);
    await page.Mouse.MoveAsync(px, py);
    At(await Input(), .5, .25);
    await page.Mouse.DownAsync();
    var pressed = await Input();
    At(pressed, .5, .25);
    Check.That(pressed["pressed"]!.ToJsonString() == "[\"fire\"]", pressed);
    Check.That(await page.EvaluateAsync<bool>("document.pointerLockElement === null"), "the page captured the pointer");
    (px, py) = Place(-.4, -.3);
    await page.Mouse.MoveAsync(px, py);
    At(await Input(), -.4, -.3);
    await page.Mouse.UpAsync();
    await Input();
    await page.Mouse.WheelAsync(0, -120);
    Check.That(Number(await Input(), "lean") > 0, "the wheel does not come closer");
    for (int i = 0; i < 12; i++) await Input();
    Check.That(Number(await Input(), "lean") == 0, "the wheel does not stop");

    // Two fingers that move apart.
    var touch = await context.NewCDPSessionAsync(page);
    Task Fingers(string type, params (double X, double Y)[] at) => touch.SendAsync("Input.dispatchTouchEvent", new()
    {
        ["type"] = type, ["touchPoints"] = at.Select((p, i) => new Dictionary<string, object> { ["x"] = Place(p.X, p.Y).X, ["y"] = Place(p.X, p.Y).Y, ["id"] = i }).ToArray()
    });
    await Fingers("touchStart", (.2, .1));
    var finger = await Input();
    At(finger, .2, .1);
    Check.That(finger["held"]!.ToJsonString() == "[\"fire\"]", finger);
    await Fingers("touchStart", (.2, .1), (-.2, .1));
    finger = await Input();
    Check.That(finger["held"]!.ToJsonString() == "[\"aim\"]", finger);
    await Fingers("touchMove", (.4, .1), (-.4, .1));
    Check.That(Number(await Input(), "lean") > 0, "a pinch does not zoom");
    await Fingers("touchEnd");
    for (int i = 0; i < 12; i++) await Input();
    finger = await Input();
    Check.That(finger["held"] == null && finger["absoluteLook"] == null, finger);
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine("Passed the free pointer in a browser: mouse, wheel, finger and pinch.");
}
