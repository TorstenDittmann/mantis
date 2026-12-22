// Report how many ticks a web export steps, how many frames it presents and how many different poses it shows on displays
// of several refresh rates. The page's animation frames are simulated, so a software renderer can take as long as it needs.
// Usage: dotnet run tests/refresh-report.cs -- [FOLDER] [--from TICK] [--ticks N] [--rate HZ]
// FOLDER is a web export, artifacts/outpost by default. For a real display, read window.mantisFrameTrace(). See docs/frame-traces.md.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    int Option(string name, int fallback) => Array.IndexOf(args, name) is >= 0 and var i ? int.Parse(args[i + 1]) : fallback;
    int from = Option("--from", 100), ticks = Option("--ticks", 30);
    string folder = Path.GetFullPath(args.Length > 0 && !args[0].StartsWith("--") ? args[0] : Path.Combine(Repo.Root, "artifacts", "outpost"));
    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    Console.WriteLine("| Refresh | Ticks | Presented | Unique poses | Repeated | Skipped draws |");
    Console.WriteLine("| ---: | ---: | ---: | ---: | ---: | ---: |");
    foreach (int rate in Option("--rate", 0) is > 0 and var only ? [only] : new[] { 60, 120, 144 })
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 320, Height = 240 } });
        page.SetDefaultTimeout(120_000);
        var errors = Browser.Errors(page);
        // Playwright polls on animation frames unless told otherwise, and those are simulated here.
        Task Until(string condition) => page.WaitForFunctionAsync(condition, options: new() { PollingInterval = 50 });
        // One refresh after another at exact times. The next one waits until the device has finished the last draw.
        await page.AddInitScriptAsync($$"""
            window.refreshes = 0
            window.refreshLimit = Infinity
            let waiting = []
            window.requestAnimationFrame = callback => waiting.push(callback)
            window.cancelAnimationFrame = () => {}
            setInterval(() => {
                if (!waiting.length || window.mantisRenderer?.busy || refreshes >= refreshLimit) return
                const callbacks = waiting
                waiting = []
                refreshes++
                for (const callback of callbacks) callback(1000 + refreshes * 1000 / {{rate}})
            }, 0)
            """);
        await page.GotoAsync($"{site.Url}index.html?tick={from}&quality=review&trace-frames=1");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        // Compile everything first, then play whole seconds' worth of refreshes from the paused tick.
        await Until("!mantisRenderer.busy && !mantisRenderer.held && !mantisRenderer.compiling");
        async Task<JsonNode> Trace() => JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(mantisFrameTrace())"))!;
        await page.EvaluateAsync("refreshLimit = refreshes");
        var before = await Trace();
        // The first refresh after pressing Play only starts the clock.
        int count = ticks * rate / 60;
        await page.Locator("#play").ClickAsync();
        await page.EvaluateAsync($"refreshLimit = refreshes + {count + 1}");
        await Until("refreshes >= refreshLimit && !mantisRenderer.busy");
        var after = await Trace();
        int Count(params string[] path)
        {
            JsonNode a = after, b = before;
            foreach (var name in path) (a, b) = (a[name]!, b[name]!);
            return (int)a - (int)b;
        }
        int stepped = Count("ticks"), presented = Count("presented"), unique = Count("poses", "unique"), repeated = Count("poses", "repeated"), skipped = Count("skippedDraws");
        Console.WriteLine($"| {rate} Hz | {stepped} | {presented} | {unique} | {repeated} | {skipped} |");
        Check.That(Math.Abs(stepped - ticks) <= 1 && presented >= count, (rate, stepped, presented));
        // The frame drawn as Play was pressed may repeat the paused one.
        Check.That(unique >= presented - 2, (rate, unique, presented));
        Check.That(errors.Count == 0, string.Join('\n', errors));
        await page.CloseAsync();
    }
});
