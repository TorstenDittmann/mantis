// PHYS-06. Cross the trap corridor on the CPU and again in the web export. Every tick must have the same state,
// including a checksum over the whole physics world.
// Usage: dotnet run tests/gauntlet-smoke.cs [-- --out DIR]
// CI motion (Gauntlet): Cross Gauntlet's lasers and blades and match every tick in WebAssembly
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-gauntlet-");
    var project = Path.Combine(Repo.Root, "samples", "Gauntlet");
    var trace = Path.Combine(scratch.Path, "gauntlet.json");
    var site = Path.Combine(scratch.Path, "site");
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project], timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }
    Cli("run", "--verify", "--expect-complete", "--save", trace);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    Cli("export", "web", "--out", site);

    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    // The block stands in the steady laser.
    await page.GotoAsync($"{server.Url}?tick=780&capture=1");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    var picture = await Browser.Frame(page);
    if (args is ["--out", var output]) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, "shadow.png"), picture.Png());
    var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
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
    Check.Equal(frames.Count, web.Count);
    for (int i = 0; i < web.Count; i++)
        Check.That(JsonNode.DeepEquals(web[i], frames[i]!["state"]), (i, web[i]!.ToJsonString(), frames[i]!["state"]!.ToJsonString()));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Matched all {web.Count - 1} ticks of the crossing in Chromium WebAssembly.");
});
