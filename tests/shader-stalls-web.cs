// CI weather: Combine separately prepared rain, lamps and glass in a web export
// dotnet run tests/shader-stalls-web.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-shader-stalls-");
    string project = Directory.CreateDirectory(Path.Combine(scratch.Path, "Shots")).FullName;
    Directory.CreateDirectory(Path.Combine(project, "Assets"));
    File.WriteAllText(Path.Combine(project, "Assets", "manifest.json"), "{}");
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    File.Copy(Path.Combine(Repo.Tests, "shader-stalls-fixture.cs"), Path.Combine(project, "Game.cs"));
    Environment.SetEnvironmentVariable("MANTIS_ROOT", Repo.Root);
    string site = Path.Combine(scratch.Path, "web");
    Cli.Output(TimeSpan.FromMinutes(10), "export", "web", "--no-aot", "--project", project, "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 360, Height = 337 } });
    var errors = Browser.Errors(page);
    page.SetDefaultTimeout(180000);
    await page.GotoAsync($"{server.Url}?tick=0&quality=standard&capture=1");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    // Capture mode skips loading. Use the export's normal loading calls before stepping the paused replay.
    await page.EvaluateAsync("""
        async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program, renderer = window.mantisRenderer
            const canvas = document.querySelector('canvas'), aspect = canvas.width / canvas.height
            while (game.PrepareLook(true, aspect) >= 0) {}
            while (game.BuildLooks() > 0) await renderer.compiled()
            window.shot = async tick => {
                if (game.Seek(tick) !== tick) throw Error('Failed to seek')
                await renderer.settle(() => { game.Draw(true, aspect, 0, 1); renderer.drawn() })
                await renderer.idle()
            }
        }
        """);
    int built = await page.EvaluateAsync<int>("mantisRenderer.pipelines().compiled");
    var shots = new List<Rgb>();
    foreach (int tick in new[] { 1, 2, 3, 4, 5 })
    {
        await page.EvaluateAsync("t => window.shot(t)", tick);
        Check.Equal(built, await page.EvaluateAsync<int>("mantisRenderer.pipelines().compiled"));
        var web = await Browser.Frame(page);
        shots.Add(web);
        string path = Path.Combine(scratch.Path, $"{tick}.png");
        Cli.Output(["capture", "--project", project, .. tick == 1 ? Array.Empty<string>() : ["--no-build"],
            "--width", $"{web.Width}", "--height", $"{web.Height}", "--tick", $"{tick}", "--quality", "standard", "--out", path]);
        double error = Rgb.Load(path).MeanDifference(web);
        Console.WriteLine($"Shot {tick}, prepared web vs direct native mean difference {error:F3}/255.");
        Check.That(error < 2, error);
    }
    Check.That(shots[0].MeanDifference(shots[3]) > 1 && shots[1].MeanDifference(shots[3]) > 1);
    Check.That(errors.Count == 0, string.Join('\n', errors));
});
