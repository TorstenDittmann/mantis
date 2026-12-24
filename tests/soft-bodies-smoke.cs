// PHYS-09. Squeeze jelly through a gap, load it, hang it, roll it over terrain, hit it and restore it from a save. The web export must
// repeat every tick with the same bits. Then look for the drawn bodies and print the cost of a pile of them in WebAssembly.
// Usage: dotnet run tests/soft-bodies-smoke.cs [-- --out DIR]
// CI physics: Squeeze, load and drop soft bodies in WebAssembly with the same bits
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-soft-bodies-");
    var project = Path.Combine(scratch.Path, "SoftBodies");
    Directory.CreateDirectory(project);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyTree(Path.Combine(Repo.Root, "templates", "game", "Assets"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "soft-bodies-fixture.cs"), Path.Combine(project, "Game.cs"));
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project],
            environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(600));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    var recording = Path.Combine(scratch.Path, "run.json");
    var run = Cli("run", "--verify", "--expect-complete", "--save", recording);
    Check.That((bool)run["verified"]! && (bool)run["succeeded"]!, run);
    var frames = JsonNode.Parse(File.ReadAllBytes(recording))!["frames"]!.AsArray();
    var end = frames[^1]!["state"]!["soft"]!;
    Console.WriteLine($"CPU {end.ToJsonString()}");
    Check.That((bool)end["through"]! && (bool)end["restored"]!, end);
    // No body gains or loses more than 3 % of its volume, however hard it is squeezed.
    Check.That((float)end["least"]! > .97f && (float)end["most"]! < 1.03f, end);

    var site = Path.Combine(scratch.Path, "site");
    Cli("export", "web", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = args.Length > 0 ? new() { Width = 1280, Height = 720 } : new() { Width = 640, Height = 360 } });
    page.SetDefaultTimeout(300000);
    var errors = Browser.Errors(page);
    async Task<Rgb> Draw(int tick)
    {
        await page.GotoAsync($"{server.Url}?tick={tick}&capture=1");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        return await Browser.Frame(page);
    }

    var start = await Draw(0);
    var result = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = [JSON.parse(game.Snapshot()).state], pile = []
            for (let i = 1; i <= last; i++) {
                const start = performance.now()
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                const time = performance.now() - start
                states.push(JSON.parse(game.Snapshot()).state)
                if (states[i].soft.scene === 'pile') pile.push(time)
            }
            pile.sort((a, b) => a - b)
            return JSON.stringify({ states, median: pile[pile.length >> 1], worst: pile[pile.length - 1] })
        }
        """, frames.Count - 1))!;
    var states = result["states"]!.AsArray();
    Check.Equal(frames.Count, states.Count);
    for (int tick = 0; tick < frames.Count; tick++)
        Check.That(JsonNode.DeepEquals(states[tick], frames[tick]!["state"]), (tick, states[tick]!.ToJsonString(), frames[tick]!["state"]!.ToJsonString()));
    Console.WriteLine($"Matched all {frames.Count} ticks bit for bit in Chromium WebAssembly.");

    Console.WriteLine($"A tick with 24 awake jelly balls: median {(double)result["median"]!:F2} ms, slowest {(double)result["worst"]!:F2} ms in this browser.");

    var images = new List<(string Name, Rgb Image)> { ("start", start) };
    foreach (var (name, tick) in new[] { ("squeeze", 40), ("show", 160), ("end", 410), ("pile", 540) }) images.Add((name, await Draw(tick)));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    if (args is ["--out", var output])
        foreach (var (name, image) in images) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, name + ".png"), image.Png());
    // A post hides most of the red ball while it is squeezed, so ask for a small share of the picture, whatever its size.
    foreach (var (name, image) in images) Check.That(Red(image) > image.Width * image.Height / 2500, (name, Red(image)));
});

static int Red(Rgb image)
{
    int count = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
            if (image.Pixel(x, y) is var (r, g, b) && r > 90 && r > 2 * g && r > 1.5 * b) count++;
    return count;
}

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
    foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
}
