// WORLD-10. Play Deepglow from the lift down to the ride up, then again in the web export. The states must match in
// WebAssembly, with the digest of all bodies, after digs with the pick and four blasts. Compare a picture with the desktop.
// Usage: dotnet run tests/deepglow-smoke.cs [-- --out DIR]
// CI adventures (Deepglow): Dig, blast and climb through Deepglow and match it in WebAssembly and on the desktop
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, Shot = 3300, Step = 6;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-deepglow-");
    var project = Path.Combine(Repo.Root, "samples", "Deepglow");
    var output = RenderProbe.OutDirectory(args, "tests/deepglow-smoke.cs");
    string trace = Path.Combine(scratch.Path, "deepglow.json"), site = Path.Combine(scratch.Path, "site"), picture = Path.Combine(output ?? scratch.Path, "deepglow-desktop.png");
    Cli.Json("run", "--project", project, "--verify", "--expect-complete", "--save", trace);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    int last = frames.Count - 1;
    Cli.Output(TimeSpan.FromSeconds(300), "capture", "--project", project, "--tick", $"{Shot}", "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", picture);
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site);

    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await Browser.SmallFirstFrame(page);
    await page.GotoAsync($"{server.Url}?quality=review&capture=1&tick={Shot}");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
    var web = await Browser.Frame(page);
    if (output != null) File.WriteAllBytes(Path.Combine(output, "deepglow-browser.png"), web.Png());
    double mean = Rgb.Load(picture).MeanDifference(web);
    Console.WriteLine($"Tick {Shot}: desktop and browser differ by {mean:0.00}/255 on average");
    Check.That(mean < 6, mean);

    var replay = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async ([last, step]) => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = {}
            let loading = 0, worst = 0
            const start = performance.now()
            for (let i = 1; i <= last; i++) {
                const before = performance.now()
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                const spent = performance.now() - before
                if (i <= 600) loading += spent / 600
                worst = Math.max(worst, spent)
                if (i % step === 0 || i === last) states[i] = JSON.parse(game.Snapshot()).state
            }
            return JSON.stringify({ states, loading, worst, ms: (performance.now() - start) / last })
        }
        """, new[] { last, Step }))!;
    foreach (var (tick, state) in replay["states"]!.AsObject())
        Check.That(JsonNode.DeepEquals(state, frames[int.Parse(tick)]!["state"]), (tick, state!.ToJsonString(), frames[int.Parse(tick)]!["state"]!.ToJsonString()));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Matched {replay["states"]!.AsObject().Count} states of {last} ticks in Chromium WebAssembly, {(double)replay["ms"]!:f2} ms per tick, {(double)replay["loading"]!:f1} ms while the cave loads, {(double)replay["worst"]!:f0} ms at most.");
});
