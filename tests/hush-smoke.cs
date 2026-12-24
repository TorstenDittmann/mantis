// Play the recorded night of Hush: a creature that crawls over walls and ceilings takes the men who break into its house.
// Headless, check the three visits, both ways of taking a man, and the rules one by one. On the desktop, check that a
// room gets dark when its candles go out. In Chromium, replay the same ticks to the last bit and compare the
// picture with the desktop. Needs `forge.cs` and `mantis prepare`, see samples/Hush/README.md.
// Usage: dotnet run tests/hush-smoke.cs [-- --headless | --out NEW_DIRECTORY | --site DIRECTORY of a web export with --aot]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, End = 11689;
// By the light of candles and after they went out, on the ceiling with a man, and the hall in the morning and before the night.
const int Lit = 7040, Out = 7085, Haul = 10700, Morning = 11182, Title = 200;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-hush-");
    var project = Path.Combine(Repo.Root, "samples", "Hush");
    var output = RenderProbe.OutDirectory([.. args.Where((a, i) => a is not ("--headless" or "--site") && (i == 0 || args[i - 1] != "--site"))], "tests/hush-smoke.cs");
    var frames = Headless(project, Path.Combine(scratch.Path, "night.json"));
    if (args.Contains("--headless"))
    {
        Console.WriteLine($"Passed Hush headless: {End} ticks from the first visit into the morning.");
        return;
    }

    // An interpreted build takes ten minutes to reach the morning, so this one is compiled. It needs the wasm-tools workload.
    var site = Path.Combine(scratch.Path, "site");
    if (Array.IndexOf(args, "--site") is >= 0 and var given) site = Path.GetFullPath(args[given + 1]);
    else Cli.Output(TimeSpan.FromSeconds(1500), "export", "web", "--project", project, "--out", site, "--aot");
    int[] shots = [Lit, Out, Haul, Morning, Title];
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

    double lit = Mean(native[0]), dark = Mean(native[1]), warmth = Warmth(native[3]), night = Warmth(native[4]);
    Console.WriteLine($"Mean brightness: {lit:0.0} by the candles, {dark:0.0} after they went out of 255. Red to blue: {night:0.00} at night, {warmth:0.00} in the morning, both in the hall");
    Check.That(lit > 1.3 * dark && warmth > 1.1 * night, (lit, dark, night, warmth));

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

static double Warmth(Rgb image)
{
    double red = 0, blue = 0;
    for (int i = 0; i < image.Pixels.Length; i += 3) { red += image.Pixels[i]; blue += image.Pixels[i + 2]; }
    return red / blue;
}

static JsonArray Headless(string project, string trace)
{
    var receipt = Cli.Json("run", "--project", project, "--verify", "--save", trace);
    Check.That((bool)receipt["verified"]! && (int)receipt["tick"]! == End, receipt);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    var events = frames.SelectMany(f => f!["events"]!.AsArray().Select(e => (Tick: (int)f["tick"]!, Kind: (string)e!["kind"]!, Id: (string)e["objectId"]!))).ToArray();
    int Count(string kind) => events.Count(e => e.Kind == kind);

    // Three visits, and nobody is lost: whoever came in was taken or ran out of the front door.
    var last = frames[^1]!["state"]!;
    int taken = (int)last["taken"]!, escaped = (int)last["escaped"]!;
    Check.That(taken >= 5 && taken + escaped >= 8 && (int)last["visit"]! == 2, last);
    Check.That(Count("complete") == 1 && Count("dawn") == 1 && Count("seize") >= taken && Count("kill") >= 5, string.Join(' ', events.Select(e => e.Kind).Distinct()));
    // It uses the house: hauls from the ceiling, pounces on the floor, hangs bodies, and puts out lamps.
    Check.That(Count("reach") >= 2 && Count("lunge") >= 2 && Count("hang") >= 1 && Count("snuffed") >= 1 && Count("voice") >= 20, string.Join(' ', events.GroupBy(e => e.Kind).Select(g => $"{g.Key}:{g.Count()}")));
    // It holds on to every side of a room, and never falls out of the house.
    var on = frames.Select(f => (string)f!["state"]!["creature"]!["on"]!).ToHashSet();
    Check.That(on.IsSupersetOf(["ceiling", "wall", "wood", "air"]), string.Join(' ', on));
    foreach (var frame in frames)
    {
        var at = frame!["state"]!["creature"]!["at"]!;
        Check.That((double)at[0]! is > -14 and < 14 && (double)at[1]! is > .1 and < 8.4 && (double)at[2]! is > -7 and < 7.6, $"the creature at tick {frame["tick"]}: {at}");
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
        page.SetDefaultTimeout(500000);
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
