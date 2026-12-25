// LAND-05. Drive Slipface's truck across the dunes, the lake and the pass, then again in the web export. The states must match
// in WebAssembly, with the digests of every rut and of all bodies. Compare two pictures with the desktop.
// Usage: dotnet run tests/slipface-smoke.cs [-- --out DIR]
// CI motion (Slipface): Drive Slipface's truck to the camp and match every rut in WebAssembly and on the desktop
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360, Bars = 97, Step = 20;
// Up a dune, and in the snow of the pass.
int[] shots = [1700, 5000];

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-slipface-");
    var project = Path.Combine(Repo.Root, "samples", "Slipface");
    var output = RenderProbe.OutDirectory(args, "tests/slipface-smoke.cs");
    string trace = Path.Combine(scratch.Path, "slipface.json"), site = Path.Combine(scratch.Path, "site");
    Cli.Json("run", "--project", project, "--verify", "--expect-complete", "--save", trace);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    int last = frames.Count - 1;
    foreach (int shot in shots)
        Cli.Output(TimeSpan.FromSeconds(300), "capture", "--project", project, "--tick", $"{shot}", "--width", $"{Width}", "--height", $"{Height}", "--quality", "review", "--out", Desktop(shot));
    Cli.Output(TimeSpan.FromSeconds(900), "export", "web", "--project", project, "--out", site);

    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height + Bars }, DeviceScaleFactor = 1 });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await Browser.SmallFirstFrame(page);
    foreach (int shot in shots)
    {
        await page.GotoAsync($"{server.Url}?quality=review&capture=1&tick={shot}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        await page.WaitForFunctionAsync($"!window.mantisRenderer.busy && document.querySelector('canvas').height === {Height}");
        var web = await Browser.Frame(page);
        if (output != null) File.WriteAllBytes(Path.Combine(output, $"slipface-{shot}-browser.png"), web.Png());
        double mean = Rgb.Load(Desktop(shot)).MeanDifference(web);
        Console.WriteLine($"Tick {shot}: desktop and browser differ by {mean:0.00}/255 on average");
        Check.That(mean < 6, mean);
    }

    var replay = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async ([last, step]) => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = {}, times = []
            const start = performance.now()
            for (let i = 1; i <= last; i++) {
                const before = performance.now()
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                times.push(performance.now() - before)
                if (i % step === 0 || i === last) states[i] = JSON.parse(game.Snapshot()).state
            }
            const mean = times.reduce((a, b) => a + b) / last
            const slow = times.map((ms, i) => [ms, i + 1]).sort((a, b) => b[0] - a[0]).slice(0, 5).map(([ms, i]) => `${Math.round(ms)} ms at ${i}`).join(', ')
            return JSON.stringify({ states, mean, slow, late: times.filter(t => t > 16).length })
        }
        """, new[] { last, Step }))!;
    foreach (var (tick, state) in replay["states"]!.AsObject())
        Check.That(JsonNode.DeepEquals(state, frames[int.Parse(tick)]!["state"]), (tick, state!.ToJsonString(), frames[int.Parse(tick)]!["state"]!.ToJsonString()));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Matched {replay["states"]!.AsObject().Count} states of {last} ticks in Chromium WebAssembly, {(double)replay["mean"]!:f2} ms per tick, {replay["late"]} over 16 ms. The slowest: {replay["slow"]}.");

    string Desktop(int shot) => Path.Combine(output ?? scratch.Path, $"slipface-{shot}-desktop.png");
});
