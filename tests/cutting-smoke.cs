// PHYS-08. Cut a pillar, a figure and a melon with one blade, cut them again, and break the stones of a wall with a ball. The web
// export must repeat every tick with the same bits. Then draw the pieces and look for the material inside.
// Usage: dotnet run tests/cutting-smoke.cs [-- --out DIR]
// CI physics: Cut and break solids in WebAssembly with the same bits and find the material inside
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-cutting-");
    var project = Path.Combine(scratch.Path, "Cutting");
    Directory.CreateDirectory(project);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyTree(Path.Combine(Repo.Root, "templates", "game", "Assets"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "cutting-fixture.cs"), Path.Combine(project, "Game.cs"));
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
    var end = frames[^1]!["state"]!["cutting"]!;
    Console.WriteLine($"CPU {end.ToJsonString()}");
    double volume = (double)frames[0]!["state"]!["cutting"]!["volume"]!;
    Check.That((int)end["cuts"]! >= 5 && (int)end["breaks"]! >= 2 && (int)end["shards"]! >= 4, end);
    Check.That((int)end["pieces"]! is > 8 and <= 60 && (bool)end["loaded"]! && Math.Abs((double)end["volume"]! / volume - 1) < .01, (end, volume));

    var site = Path.Combine(scratch.Path, "site");
    Cli("export", "web", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 640, Height = 360 } });
    page.SetDefaultTimeout(300000);
    var errors = Browser.Errors(page);
    async Task<Rgb> Draw(int tick)
    {
        await page.GotoAsync($"{server.Url}?tick={tick}&capture=1");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        return await Browser.Frame(page);
    }

    var before = await Draw(0);
    var states = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = [JSON.parse(game.Snapshot()).state]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                states.push(JSON.parse(game.Snapshot()).state)
            }
            return JSON.stringify(states)
        }
        """, frames.Count - 1))!.AsArray();
    Check.Equal(frames.Count, states.Count);
    for (int tick = 0; tick < frames.Count; tick++)
        Check.That(JsonNode.DeepEquals(states[tick], frames[tick]!["state"]), (tick, states[tick]!.ToJsonString(), frames[tick]!["state"]!.ToJsonString()));
    Console.WriteLine($"Matched all {frames.Count} ticks bit for bit in Chromium WebAssembly.");

    var after = await Draw(frames.Count - 1);
    Check.That(errors.Count == 0, string.Join('\n', errors));
    if (args is ["--out", var output])
        foreach (var (name, image) in new[] { ("before", before), ("after", after) })
            File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, name + ".png"), image.Png());
    // Only the inside of the melon is red.
    int hidden = Red(before), open = Red(after);
    Console.WriteLine($"Red pixels: {hidden} before the cuts, {open} after them.");
    Check.That(hidden == 0 && open > 150, (hidden, open));
});

static int Red(Rgb image)
{
    int count = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
            if (image.Pixel(x, y) is var (r, g, b) && r > 90 && r > 2.5 * g && r > 2.5 * b) count++;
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
