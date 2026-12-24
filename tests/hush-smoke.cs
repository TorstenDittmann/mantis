// Play the recorded night of Hush: find three keys in a dark house while something hunts by light and sound.
// Headless, check the story, that the hunter is fooled, hit and hidden from, and the rules one by one. On the desktop,
// check that a room gets dark when a lamp goes out. In Chromium, replay the same ticks to the last bit and compare the
// picture with the desktop. Needs `forge.cs` and `mantis prepare`, see samples/Hush/README.md.
// Usage: dotnet run tests/hush-smoke.cs [-- --headless | --out NEW_DIRECTORY]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 7533;
// With the lamp of the hall and without it, in the bedroom with the hunter, and outside in the morning.
const int Lit = 418, Out = 470, Bedroom = 3000, Morning = 7320;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-hush-");
    var project = Path.Combine(Repo.Root, "samples", "Hush");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--headless")], "tests/hush-smoke.cs");
    var frames = Headless(project, Path.Combine(scratch.Path, "night.json"));
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed Hush headless: {End} ticks from the doormat into the morning.");
        return;
    }

    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    int[] shots = [Lit, Out, Bedroom, Morning];
    var native = new Rgb[shots.Length];
    void Capture(int i)
    {
        var path = Path.Combine(output ?? scratch.Path, $"desktop-{shots[i]}.png");
        Cli.Output(TimeSpan.FromSeconds(300), ["capture", "--project", project, .. i > 0 ? ["--no-build"] : Array.Empty<string>(),
            "--tick", $"{shots[i]}", "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", path]);
        native[i] = Rgb.Load(path);
    }
    // The first capture builds the desktop host. One after another, since each holds the textures of the whole house.
    for (int i = 0; i < shots.Length; i++) Capture(i);

    double lit = Mean(native[0]), dark = Mean(native[1]), morning = Mean(native[3]);
    Console.WriteLine($"Mean brightness: {lit:0.0} by the lamp, {dark:0.0} after it went out, {morning:0.0} in the morning of 255");
    Check.That(lit > 1.5 * dark && morning > 3 * dark, (lit, dark, morning));

    int[] both = [Lit, Morning];
    var web = await Browse(site, both, frames);
    for (int i = 0; i < web.Length; i++)
    {
        if (output != null) File.WriteAllBytes(Path.Combine(output, $"browser-{both[i]}.png"), web[i].Png());
        double mean = native[Array.IndexOf(shots, both[i])].MeanDifference(web[i]);
        Console.WriteLine($"Tick {both[i]}: desktop and browser differ by {mean:0.00}/255 on average");
        Check.That(mean < 6, (both[i], mean));
    }
    Console.WriteLine($"Passed Hush headless, on the desktop and in the browser: {web.Length} frames compared.");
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
    var events = frames.SelectMany(f => f!["events"]!.AsArray().Select(e => (Tick: (int)f["tick"]!, Kind: (string)e!["kind"]!, Id: (string)e["objectId"]!))).ToArray();
    int Count(string kind) => events.Count(e => e.Kind == kind);

    // Three keys, a wound, one death and the front door with its three locks.
    Check.Equal("iron key brass key silver key", string.Join(' ', frames.SelectMany(f => f!["events"]!.AsArray()).Where(e => (string)e!["kind"]! == "key").Select(e => (string)e!["reason"]!)));
    Check.Equal((1, 1, 1, 1), (Count("wound"), Count("caught"), Count("freed"), Count("complete")));
    // The player uses the house: lamps go out, vases fly, and a wardrobe hides them while it searches the room.
    Check.That(Count("snuffed") >= 3 && Count("throw") >= 1 && Count("struck") >= 2 && Count("shriek") >= 2, string.Join(' ', events.Select(e => e.Kind).Distinct()));
    var hidden = frames.Where(f => (bool)f!["state"]!["player"]!["hidden"]!).ToArray();
    Check.That(hidden.Length > 600 && hidden.Any(f => (string)f!["state"]!["hunter"]!["mood"]! == "search"), hidden.Length);
    // Nobody leaves the house before the last lock opens, and nothing falls through a floor.
    int freed = events.First(e => e.Kind == "freed").Tick;
    foreach (var frame in frames)
    {
        var at = frame!["state"]!["player"]!["at"]!;
        Check.That((double)at[1]! > -.4 && ((int)frame["tick"]! >= freed || (double)at[2]! < 7), $"the player at tick {frame["tick"]}: {at}");
    }

    var rules = Command.Run("dotnet", ["run", "-c", "Release", Path.Combine(project, "Art", "rules.cs")]);
    Console.WriteLine(rules.Output);
    Check.That(rules.Code == 0 && rules.Output.Contains("All rules hold."), rules.Error);
    return frames;
}

static async Task<Rgb[]> Browse(string folder, int[] ticks, JsonArray frames)
{
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var images = new Rgb[ticks.Length];
    for (int i = 0; i < ticks.Length; i++)
    {
        // The page's bars above and below the canvas take the rest of the window.
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(300000);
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
    }
    return images;
}
