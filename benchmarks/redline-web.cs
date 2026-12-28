#!/usr/bin/env dotnet
// Usage: dotnet run benchmarks/redline-web.cs -- artifacts/redline-web
// Use installed Edge, or specify a Chromium executable with CHROMIUM_PATH.
// This exercises the regular player, including shader creation, streaming and a collision.
// Counts observations of renderer progress. It cannot measure display presentation.
#:project ../tests/Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;
using Microsoft.Playwright;
using System.Text.Json;

var folder = args.Length == 1 ? args[0] : Path.Combine("artifacts", "redline-web");
if (!File.Exists(Path.Combine(folder, "index.html")))
    throw new ArgumentException("Expected a Redline web export.");
await using var site = await StaticSite.Start(Path.GetFullPath(folder));
using var pw = await Playwright.CreateAsync();
string? exe = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
await using var browser = await pw.Chromium.LaunchAsync(new()
{
    ExecutablePath = exe, Channel = exe == null ? "msedge" : null, Headless = true,
    Args = ["--enable-unsafe-webgpu", "--enable-gpu", "--disable-background-timer-throttling", "--disable-renderer-backgrounding"]
});
var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1920, Height = 1080 }, DeviceScaleFactor = 1 });
page.SetDefaultTimeout(180000);
var errors = Browser.Errors(page);
await page.GotoAsync(site.Url);
var first = await Ready();
await page.WaitForTimeoutAsync(1200);
await page.ReloadAsync();
var reload = await Ready();
await page.Keyboard.DownAsync("w");
await page.WaitForTimeoutAsync(5200);
await page.EvaluateAsync("""
    () => {
        const start = performance.now();
        let n = mantisRenderer.frames;
        window.redlineSamples = [];
        function sample() {
            if (mantisRenderer.frames !== n) {
                redlineSamples.push(performance.now() - start);
                n = mantisRenderer.frames;
            }
            window.redlineCallback = requestAnimationFrame(sample);
        }
        sample();
    }
    """);
await page.WaitForTimeoutAsync(12000);
var samples = await page.EvaluateAsync<double[]>("() => { cancelAnimationFrame(redlineCallback); return redlineSamples; }");
await page.Keyboard.UpAsync("w");
if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
if (samples.Length < 2) throw new InvalidOperationException("No driving intervals recorded.");
var gaps = samples.Zip(samples.Skip(1), (a, b) => b - a).Order().ToArray();
Console.WriteLine(JsonSerializer.Serialize(new
{
    browser = browser.Version, first, reload, observations = samples.Length,
    medianMs = gaps[gaps.Length / 2], p95Ms = gaps[(int)Math.Ceiling(.95 * gaps.Length) - 1],
    longestMs = gaps[^1], samplesMs = samples
}));

async Task<JsonElement> Ready()
{
    await page.WaitForFunctionAsync("() => document.body.dataset.ready === 'true'");
    return await page.EvaluateAsync<JsonElement>("""
        () => ({
            readyMs: performance.getEntriesByName('mantis-ready')[0].startTime,
            adapter: mantisRenderer.adapter, software: mantisRenderer.software,
            canvas: [document.querySelector('canvas').width, document.querySelector('canvas').height],
            jsHeapBytes: performance.memory?.usedJSHeapSize
        })
        """);
}
