// Walk the Wilderness' recorded route from the trailhead through forest and clearing to the ridge and back.
// Headless, check that the walk keeps to the trail and its streaming budget, and that the trailhead comes back exactly as it was
// after it had been unloaded. On the desktop, check that no tick around a loading tile changes the picture more
// than the walk does. In Chromium, check the same state and nearly the same picture as on the desktop.
// Usage: dotnet run tests/wilderness-smoke.cs [-- --headless | --out NEW_DIRECTORY]
// CI geometry (Wilderness): Load ground in view and compare the Wilderness' bookmarks on the desktop and in the browser
// CI headless (Wilderness) -- --headless: Walk the Wilderness' route to the ridge and back headless
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 20075;
// Fixed cameras in the ferns and at the clearing.
int[] shots = [2300, 4300];

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-wilderness-");
    var project = Path.Combine(Repo.Root, "samples", "Wilderness");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a != "--headless")], "tests/wilderness-smoke.cs");
    var frames = Headless(project, scratch.Path);
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed the Wilderness headless: {End} ticks out and back.");
        return;
    }

    // A tile that arrives while the camera follows through the forest.
    int load = Enumerable.Range(700, 1100).First(t => Loaded(t) > Loaded(t - 1) && Enumerable.Range(t - 60, 60).All(s => Camera(s) == "follow"));
    int Loaded(int tick) => (int)State(frames, tick)["terrain"]!["loaded"]!;
    string Camera(int tick) => (string)State(frames, tick)["camera"]!["name"]!;

    var site = Path.Combine(scratch.Path, "site");
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site, "--no-aot");
    string[] size = ["--width", $"{Width}", "--height", $"{Height}", "--quality", "review"];
    var folder = Path.Combine(scratch.Path, "load");
    // This run builds the desktop host, the others share it.
    Cli.Output(TimeSpan.FromSeconds(600), ["sequence", "--project", project, "--tick", $"{load - 4}", "--until", $"{load + 4}", "--stride", "1", .. size, "--out", folder]);
    var around = Directory.GetFiles(folder, "*.png").Order(StringComparer.Ordinal).Select(Rgb.Load).ToArray();
    var steps = around.Zip(around.Skip(1), (a, b) => a.MeanDifference(b)).ToArray();
    double typical = steps.Order().ElementAt(steps.Length / 2), largest = steps.Max();
    Console.WriteLine($"Around the tile that loads at tick {load} a tick changes the picture by {typical:0.00} of 255, and at most by {largest:0.00}");
    Check.That(steps.Length == 8 && largest < typical * 1.6, string.Join(' ', steps));

    var native = new Rgb[shots.Length];
    Parallel.For(0, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, i =>
    {
        var path = Path.Combine(scratch.Path, $"native-{i}.png");
        Cli.Output(TimeSpan.FromSeconds(300), ["capture", "--project", project, "--no-build", "--tick", $"{shots[i]}", .. size, "--out", path]);
        native[i] = Rgb.Load(path);
    });
    Save(output, "native", native);
    var web = await Browse(site, frames);
    Save(output, "browser", web);
    for (int i = 0; i < shots.Length; i++)
    {
        double mean = native[i].MeanDifference(web[i]);
        Console.WriteLine($"{Camera(shots[i])} at tick {shots[i]}: desktop and browser differ by {mean:0.00}/255 on average");
        Check.That(mean < 5, mean);
    }
    Console.WriteLine($"Passed the Wilderness headless, on the desktop and in the browser: {shots.Length} frames compared.");
});

static JsonObject State(JsonArray run, int tick) => run[tick]!["state"]!.AsObject();

static JsonArray Headless(string project, string folder)
{
    var trace = Path.Combine(folder, "walk.json");
    var receipt = Cli.Json(["run", "--project", project, "--verify", "--expect-complete", "--save", trace]);
    Check.That((bool)receipt["verified"]! && (bool)receipt["completed"]! && (int)receipt["tick"]! == End, receipt["tick"]);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    // Without current files the browser would draw the far trees itself, for minutes.
    var baked = Cli.Json(["bake", "--check", "--project", project, "--no-build"])["impostors"]!.AsArray();
    Check.That(baked.Count == 4 && baked.All(i => (string?)i!["status"] == "current"), baked);
    // The scan stops at its work limit in a forest this large, which counts as a failure. What it does read must be sound.
    var scan = Command.Run("dotnet", [Repo.Cli, "audit", "--project", project, "--no-build", "--tick", "60"], Repo.Root, timeout: TimeSpan.FromSeconds(120));
    var audit = JsonNode.Parse(scan.Output)!["audit"]!;
    Check.That((int)audit["errors"]! == 0 && audit["issues"]!.AsArray().All(i => (string?)i!["code"] == "scanLimit"), audit["issues"]!);

    string Events(params string[] kinds) => string.Join(' ', frames.SelectMany(f => f!["events"]!.AsArray()).Where(e => kinds.Contains((string?)e!["kind"]))
        .Select(e => (string)((string?)e!["kind"] == "camera" ? e["reason"] : e["objectId"])!));
    Check.Equal("forest clearing forest ridge forest clearing forest", Events("entered"));
    Check.Equal("trailhead follow ferns follow clearing follow last-trees follow ridge follow home", Events("camera"));
    // Unloaded on the way out, back before the traveller sees it again, and nothing damaged.
    Check.Equal("trailhead cairn trailhead trailhead trail", Events("evicted", "damaged", "reached", "restored", "returned", "complete"));

    int most = 0;
    for (int tick = 1; tick <= End; tick++)
    {
        var state = State(frames, tick);
        var (traveller, camera, terrain) = (state["traveller"]!, state["camera"]!, state["terrain"]!);
        Check.That((bool)traveller["grounded"]!, $"tick {tick}: the traveller left the ground");
        Check.That(Math.Abs((double)traveller["y"]! - (double)traveller["ground"]!) < .31, $"tick {tick}: {traveller}");
        Check.That((double)camera["clear"]! > .1, $"tick {tick}: the camera is in the ground: {camera}");
        Check.That((int)terrain["loaded"]! - (int)State(frames, tick - 1)["terrain"]!["loaded"]! <= 1, $"tick {tick}: more than one tile");
        most = Math.Max(most, (int)terrain["tiles"]!);
    }
    var last = State(frames, End);
    Check.That((double)last["trail"]!["walked"]! > 800 && (double)last["trail"]!["strayed"]! < .6 && (int)last["trail"]!["bumps"]! == 0, last["trail"]);
    Check.That((int)last["terrain"]!["peak"]! == most && most <= 200 && (int)last["terrain"]!["behind"]! <= 16, last["terrain"]);
    Console.WriteLine($"{last["trail"]!["walked"]} m walked, {last["terrain"]!["loaded"]} tiles loaded and {last["terrain"]!["evicted"]} evicted on the way, at most {most} resident and {last["terrain"]!["behind"]} waiting");
    return frames;
}

async Task<Rgb[]> Browse(string folder, JsonArray frames)
{
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var images = new Rgb[shots.Length];
    // The page's bars above and below the canvas take the rest of the window.
    await Parallel.ForAsync(0, shots.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, async (i, _) =>
    {
        int tick = shots[i];
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(300000);
        var errors = Browser.Errors(page);
        await Browser.SmallFirstFrame(page);
        await page.GotoAsync($"{site.Url}?quality=review&profile=1&capture=1&tick={tick}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        var snapshot = JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                return Mantis.Web.Program.Snapshot()
            }
            """))!;
        Check.That(JsonNode.DeepEquals(snapshot, frames[tick]), $"tick {tick}: {snapshot}");
        // The page draws again once its bars have taken their part.
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        images[i] = await Browser.Frame(page);
        Check.Equal((Width, Height), (images[i].Width, images[i].Height));
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    });
    return images;
}

void Save(string? output, string renderer, Rgb[] images)
{
    if (output == null) return;
    for (int i = 0; i < shots.Length; i++) File.WriteAllBytes(Path.Combine(output, $"{shots[i]}-{renderer}.png"), images[i].Png());
}
