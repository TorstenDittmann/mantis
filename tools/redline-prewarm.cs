#!/usr/bin/env dotnet
// Record portable opening recipes from a fresh player. Run after export, before packaging.
// Usage: dotnet run -c Release tools/redline-prewarm.cs -- artifacts/redline-web
#:project ../tests/Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;
using Microsoft.Playwright;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

if (args.Length != 1) throw new ArgumentException("Expected an exported Redline player directory.");
var root = Path.GetFullPath(args[0]);
var index = Path.Combine(root, "index.html");
var html = File.ReadAllText(index);
var gpu = File.ReadAllText(Path.Combine(root, "gpu.js"));
if (!html.Contains("Redline Rally") || !html.Contains("</head>") || html.Contains("mantis-pipelines") ||
    !gpu.Contains("seedPipelines()")) throw new InvalidOperationException("Expected a fresh Redline player with pipeline hints.");

await using var site = await StaticSite.Start(root);
using var playwright = await Playwright.CreateAsync();
string? exe = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
await using var browser = await playwright.Chromium.LaunchAsync(new()
{
    ExecutablePath = exe, Channel = exe == null ? "msedge" : null, Headless = true,
    Args = ["--enable-gpu", "--force-high-performance-gpu"]
});
var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1920, Height = 1080 } });
page.SetDefaultTimeout(180000);
var errors = Browser.Errors(page);
// Read the private module in this clean context only. Do not copy the user's
// cache, browser identity, player state or any driver-dependent objects.
await page.RouteAsync("**/gpu.js", r => r.FulfillAsync(new()
{
    ContentType = "text/javascript",
    Body = gpu + """

        window.openingRecipes = () => {
            const shaders = new Map();
            // Give the atmosphere priority, then overlap the heaviest lighting
            // and material programs with building the starting grids. Bound
            // the queue so it doesn't starve runtime and asset downloads.
            const weight = key => {
                const shader = cache.modules.get(JSON.parse(key).fragment?.module)?.code ?? '';
                return shader.includes('fogMatrices') ? Infinity : shader.length;
            };
            const entries = [...cache.entries.keys()].map(key => ({key, size: weight(key)}))
                .sort((a, b) => b.size - a.size).slice(0, 10).map(item => item.key);
            for (const key of entries) {
                const recipe = JSON.parse(key);
                for (const h of [recipe.vertex.module, recipe.fragment?.module])
                    if (h) shaders.set(h, cache.modules.get(h).code);
            }
            return JSON.stringify({format: CACHE_FORMAT, entries, shaders: [...shaders]});
        };
        """
}));
await page.GotoAsync(site.Url);
await page.WaitForFunctionAsync("() => document.body.dataset.ready === 'true'");
if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));
var recipes = await page.EvaluateAsync<string>("() => openingRecipes()");
using var seed = JsonDocument.Parse(recipes);
int count = seed.RootElement.GetProperty("entries").GetArrayLength();
if (count == 0) throw new InvalidOperationException("No opening pipelines recorded.");
const string name = "opening.bin";
var file = Path.Combine(root, name);
using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
using (var zip = new GZipStream(output, CompressionLevel.SmallestSize))
    zip.Write(Encoding.UTF8.GetBytes(recipes));
File.WriteAllText(index, html.Replace("</head>", $"<meta name=\"mantis-pipelines\" content=\"./{name}\">\n</head>"));
Console.WriteLine(JsonSerializer.Serialize(new { recipes = count, bytes = new FileInfo(file).Length }));
