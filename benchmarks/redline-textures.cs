#!/usr/bin/env dotnet
// Compare the number of textures refined at ready and through a quick start.
// Usage: dotnet run -c Release benchmarks/redline-textures.cs -- artifacts/redline-web
#:project ../tests/Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Microsoft.Playwright;
using Mantis.TestSupport;

await using var site = await StaticSite.Start(Path.GetFullPath(args.Single()));
using var pw = await Playwright.CreateAsync();
string? exe = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
await using var browser = await pw.Chromium.LaunchAsync(new()
{
    ExecutablePath = exe, Channel = exe == null ? "msedge" : null, Headless = true,
    Args = ["--enable-gpu", "--force-high-performance-gpu"]
});
var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1920, Height = 1080 } });
page.SetDefaultTimeout(180000);
var errors = Browser.Errors(page);
await page.AddInitScriptAsync("""
    const observer = new MutationObserver(() => {
        if (document.body?.dataset.ready !== 'true') return;
        observer.disconnect();
        const at = () => ({ms: Math.round(performance.now()), ...mantisAssets.textures});
        window.progressLog = [at()];
        let last = 0;
        const sample = () => {
            const current = at();
            if (current.applied !== last) {
                progressLog.push(current);
                last = current.applied;
            }
            if (current.ms-progressLog[0].ms < 10000) requestAnimationFrame(sample);
        };
        requestAnimationFrame(sample);
    });
    observer.observe(document, {attributes:true, attributeFilter:['data-ready'], subtree:true});
    """);
await page.GotoAsync(site.Url);
await page.WaitForFunctionAsync("() => window.progressLog?.length > 0");
await page.Keyboard.DownAsync("w");
await page.WaitForTimeoutAsync(3300);
await page.Keyboard.UpAsync("w");
Console.WriteLine(await page.EvaluateAsync<string>("""
    () => {
        const ready = progressLog[0];
        const at = ms => progressLog.filter(s => s.ms - ready.ms <= ms).at(-1);
        return JSON.stringify({ready, afterCountdown:at(1200), lastChange:progressLog.at(-1), now:mantisAssets.textures,
            renderer:mantisRenderer.adapter, software:mantisRenderer.software});
    }
    """));
if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
