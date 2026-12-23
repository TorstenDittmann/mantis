// Play the recorded visit to The Workshop: swing the lamp, move tools, open the wall, set a board back and tidy up.
// Headless, check the events, that the lamp comes to rest, that sound follows the wall and that everything returns to
// its place. On the desktop, check that light enters with the opening and leaves when the wall is closed again. In
// Chromium, replay the same ticks to the last bit and compare the picture with the desktop.
// Usage: dotnet run tests/workshop-smoke.cs [-- --headless | --out NEW_DIRECTORY]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 2870;
// Before the first blow, with four boards out, and after everything went home.
const int Closed = 110, Swung = 415, Open = 1590, Yard = 1800, Again = 2620;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-workshop-");
    var project = Path.Combine(Repo.Root, "samples", "Workshop");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--headless")], "tests/workshop-smoke.cs");
    var frames = Headless(project, Path.Combine(scratch.Path, "visit.json"));
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed The Workshop headless: {End} ticks from the closed room to the closed room.");
        return;
    }

    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    (int Tick, string? Pass)[] shots = [(Closed, null), (Swung, null), (Open, null), (Yard, null), (Closed, "indirect"), (Open, "indirect"), (Again, "indirect")];
    var native = new Rgb[shots.Length];
    void Capture(int i)
    {
        var (tick, pass) = shots[i];
        var path = Path.Combine(output ?? scratch.Path, $"desktop-{pass ?? "picture"}-{tick}.png");
        Cli.Output(TimeSpan.FromSeconds(300), ["capture", "--project", project, .. i > 0 ? ["--no-build"] : Array.Empty<string>(), .. pass != null ? ["--pass", pass] : Array.Empty<string>(),
            "--tick", $"{tick}", "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", path]);
        native[i] = Rgb.Load(path);
    }
    // The first capture builds the desktop host, the others share it.
    Capture(0);
    Parallel.For(1, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, Capture);

    // The left part shows only the room, at all three ticks.
    double before = Mean(native[4].Crop(0, 0, 300, Height)), open = Mean(native[5].Crop(0, 0, 300, Height)), after = Mean(native[6].Crop(0, 0, 300, Height));
    Console.WriteLine($"Bounced light in the room: {before:0.0} closed, {open:0.0} open, {after:0.0} closed again of 255");
    Check.That(open > 1.5 * before && open > 1.5 * after, (before, open, after));

    var web = await Browse(site, [.. shots[..4].Select(s => s.Tick)], frames);
    for (int i = 0; i < web.Length; i++)
    {
        if (output != null) File.WriteAllBytes(Path.Combine(output, $"browser-picture-{shots[i].Tick}.png"), web[i].Png());
        double mean = native[i].MeanDifference(web[i]);
        Console.WriteLine($"Tick {shots[i].Tick}: desktop and browser differ by {mean:0.00}/255 on average");
        Check.That(mean < 4, (shots[i].Tick, mean));
    }
    Console.WriteLine($"Passed The Workshop headless, on the desktop and in the browser: {web.Length} frames compared.");
});

static double Mean(Rgb image)
{
    double sum = 0;
    foreach (var value in image.Pixels) sum += value;
    return sum / image.Pixels.Length;
}

static JsonArray Headless(string project, string trace)
{
    var receipt = Cli.Json("run", "--project", project, "--verify", "--expect-complete", "--save", trace);
    Check.That((bool)receipt["verified"]! && (int)receipt["tick"]! == End, receipt);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    JsonNode State(int tick) => frames[tick]!["state"]!;
    double Number(int tick, string thing, string field) => (double)State(tick)[thing]![field]!;
    var events = frames.SelectMany(f => f!["events"]!.AsArray().Select(e => (Tick: (int)f["tick"]!, Kind: (string)e!["kind"]!, Id: (string)e["objectId"]!))).ToArray();
    int At(string kind, string id) => events.First(e => e.Kind == kind && e.Id == id).Tick;

    Check.Equal("wound:music-box swung:lamp taken:plane put-down:plane taken:hammer loosened:board-2 fell:board-2 loosened:board-3 fell:board-3 loosened:board-4 fell:board-4 "
        + "loosened:board-5 fell:board-5 put-down:hammer taken:board-2 returned:board-2 nailed:board-2 tidied:workshop left:maker complete:workshop",
        string.Join(' ', events.Where(e => e.Kind is not ("step" or "knock" or "creak" or "music-stopped" or "home") && (e.Kind is not ("returned" or "nailed") || e.Id == "board-2")).Select(e => $"{e.Kind}:{e.Id}")));

    // A push swings the lamp by more than a hand's breadth. It loses height and width with each swing and falls asleep.
    int push = At("swung", "lamp");
    double Widest(int from, int ticks) => Enumerable.Range(from, ticks).Max(t => Number(t, "lamp", "swing"));
    var swings = Enumerable.Range(0, 6).Select(i => Widest(push + 120 * i, 120)).ToArray();
    Check.That(swings[0] > .3 && swings.Zip(swings.Skip(1)).All(p => p.Second < p.First), string.Join(' ', swings));
    Check.That((bool)State(push - 1)["lamp"]!["resting"]! && !(bool)State(push)["lamp"]!["resting"]! && (bool)State(End)["lamp"]!["resting"]!, "the lamp does not rest");
    Check.That(Number(End, "lamp", "swing") < .01, State(End)["lamp"]);

    // The echo leaves with the boards and the birds come in. Both go back exactly.
    int first = At("loosened", "board-2"), tidy = At("tidied", "workshop");
    Check.Equal(0d, Number(first - 1, "wall", "open"));
    Check.Equal(0d, Number(first - 1, "sound", "birds"));
    double closed = Number(first - 1, "sound", "wet"), open = Number(Open, "sound", "wet");
    Check.That(open < .65 * closed && Number(Open, "sound", "birds") > .5 && Number(Open, "wall", "open") > .6, State(Open)["sound"]);
    Check.Equal("outdoors", (string?)State(Yard)["sound"]!["room"]);
    for (int tick = 1; tick <= End; tick++)
        Check.That(Math.Abs(Number(tick, "sound", "wet") - Number(tick - 1, "sound", "wet")) < .03, $"the echo jumps at tick {tick}");
    foreach (var field in new[] { "wet", "size", "damping", "birds" }) Check.Equal(Number(first - 1, "sound", field), Number(End, "sound", field));

    // The board set back by hand closes a sixth of the opening, and tidying brings everything home.
    Check.Equal(.5, Number(tidy - 1, "wall", "open"));
    Check.Equal((6, 0, 0, 0), ((int)State(End)["wall"]!["nailed"]!, (int)State(End)["wall"]!["hanging"]!, (int)State(End)["wall"]!["down"]!, (int)State(End)["tools"]!["moved"]!));
    foreach (var (name, place) in State(0)["places"]!.AsObject())
        for (int i = 0; i < 3; i++) Check.Close((double)place![i]!, (double)State(End)["places"]![name]![i]!, .006, name);

    // Nothing falls through the floor or leaves the walled yard on the way.
    foreach (var frame in frames)
        foreach (var (name, place) in frame!["state"]!["places"]!.AsObject())
            Check.That((double)place![1]! > -.2 && (double)place[2]! is > -10.6 and < 2.6 && Math.Abs((double)place[0]!) < 6.6, $"{name} at tick {frame["tick"]}: {place}");
    return frames;
}

static async Task<Rgb[]> Browse(string folder, int[] ticks, JsonArray frames)
{
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var images = new Rgb[ticks.Length];
    // Two pages side by side keep the cores busy while one of them starts or replays.
    await Parallel.ForAsync(0, ticks.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, async (i, _) =>
    {
        // The page's bars above and below the canvas take the rest of the window.
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(180000);
        var errors = Browser.Errors(page);
        await Browser.SmallFirstFrame(page);
        await page.GotoAsync($"{site.Url}?quality=review&profile=1&capture=1&tick={ticks[i]}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        var snapshot = JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                return Mantis.Web.Program.Snapshot()
            }
            """))!;
        // The state carries a digest of every body, so equal states mean equal bits.
        Check.That(JsonNode.DeepEquals(snapshot, frames[ticks[i]]), $"tick {ticks[i]}: {snapshot}");
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        images[i] = await Browser.Frame(page);
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    });
    return images;
}
