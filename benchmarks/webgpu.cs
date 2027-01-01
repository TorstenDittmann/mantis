// dotnet run -c Release benchmarks/webgpu.cs -- [--quick] [--aot] [--hardware] [--batch-first]
// Build the Release CLI first. --quick checks correctness without enough frames for timing.
#:project ../tests/Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

Check.That(args.All(a => a is "--quick" or "--aot" or "--hardware" or "--batch-first"));
bool hardware = args.Contains("--hardware");
bool quick = args.Contains("--quick"), aot = args.Contains("--aot");
int warmup = quick ? 3 : 30, frames = quick ? 5 : 120, samples = quick ? 2 : 12;
var sources = Path.Combine(Repo.Root, "benchmarks", "WebGpu");
string Script(string name) => File.ReadAllText(Path.Combine(sources, name + ".js"));
using var scratch = new RenderProbe.Scratch("mantis-webgpu-");
string Folder(string name) => Path.Combine(scratch.Path, name);
var expected = new Dictionary<string, JsonArray>();
string[] modes = ["direct", "batch"];
foreach (string mode in modes)
{
    const string key = "CustomBeforeMicrosoftCommonTargets";
    string? previous = Environment.GetEnvironmentVariable(key);
    try
    {
        if (mode == "batch") Environment.SetEnvironmentVariable(key, Path.Combine(sources, "Batch.targets"));
        foreach (var (scene, file) in new[] { ("Facets", "low-poly-game.cs"), ("Grove", "low-poly-grove.cs") })
        {
            var project = GameProject.Create(Folder($"{scene}-{mode}"));
            File.Copy(Path.Combine(Repo.Tests, file), Path.Combine(project.Folder, "Game.cs"), true);
            if (mode == "direct")
                expected[scene] = project.Json("run", "--verify", "--trace", "--expect-complete")["frames"]!.AsArray();
            var export = project.Json("export", "web", "--out", Folder($"{mode}-{scene}"), aot ? "--aot" : "--no-aot");
            Check.Equal(aot, (bool)export["aot"]!);
        }
        RenderProbe.Build(Folder(mode), "resident", web: true);
    }
    finally { Environment.SetEnvironmentVariable(key, previous); }
}

if (args.Contains("--batch-first")) Array.Reverse(modes);
var (playwright, browser) = hardware ? await Browser.LaunchWithArgs([]) : await Browser.Launch();
using var _ = playwright;
await using var __ = browser;
Console.WriteLine($"Chromium {browser.Version} {Environment.OSVersion} Release AOT={aot} 320x180 review depth=2 warmup={warmup} frames={frames}");
Console.WriteLine("Timing and allocation arrays give median, p95 and p99 per submitted frame.");

// Serve extra imports only on the private benchmark site. Both builds use the shipped page.
async Task<IPage> Open(string folder, bool batch, bool probe)
{
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 320, Height = 180 } });
    page.SetDefaultTimeout(120000);
    // The probe has timestamps of its own. Without the engine's, every frame makes the same calls.
    string module = File.ReadAllText(Path.Combine(folder, "gpu.js")) +
        "\nimports.hasFeature = name => name !== 'timestamp-query' && device.features.has(name);\n" +
        (batch ? Script("replay") : "") + (probe ? Script("probe") : "");
    await page.RouteAsync("**/gpu.js", route => route.FulfillAsync(new() { ContentType = "text/javascript", Body = module }));
    return page;
}

static bool SamePixels(Rgb a, Rgb b) => a.SameAs(b) && a.Alpha.AsSpan().SequenceEqual(b.Alpha);

Rgb? grid = null;
foreach (var (scene, tick) in new[] { ("Facets", 30), ("Facets", 60), ("Grove", 60) })
{
    Rgb? reference = null;
    JsonNode? operations = null, commands = null;
    int? drawCount = null;
    foreach (string mode in modes)
    {
        bool batch = mode == "batch";
        var folder = Folder($"{mode}-{scene}");
        await using var site = await StaticSite.Start(folder);
        foreach (bool probe in new[] { false, true })
        {
            var page = await Open(folder, batch, probe);
            var errors = Browser.Errors(page);
            await page.GotoAsync(site.Url + $"?profile=1&capture=1&quality=review&tick={tick}");
            await page.WaitForSelectorAsync("body[data-ready], #notice.error");
            if (await page.Locator("#notice.error").CountAsync() != 0)
                throw new CheckFailed(await page.Locator("#notice").InnerTextAsync());
            if (hardware) Check.That(!await page.EvaluateAsync<bool>("mantisRenderer.software"), "Software adapter");
            var report = JsonNode.Parse(await page.EvaluateAsync<string>(Script("measure"),
                new { warmup = probe ? 3 : warmup, frames = probe ? samples : frames }))!.AsObject();
            if (probe)
            {
                Check.Equal(batch, report["calls"]!["renderBatch"] != null);
                operations ??= report["operations"];
                Check.That(JsonNode.DeepEquals(operations, report["operations"]), report["operations"]);
                Check.That(report["commands"]!.AsArray().Count > 0);
                commands ??= report["commands"]!;
                Check.That(JsonNode.DeepEquals(commands, report["commands"]), "render command order, arguments or offsets changed");
                report.Remove("commands");
                report["crossings"] = report["calls"]!.AsObject().Sum(p => (int)p.Value!);
                if (batch && tick == 30) Check.That((int)report["calls"]!["renderBatch"]! > 1);
            }
            Console.WriteLine($"{scene} {tick} {mode} {report.ToJsonString()}");
            var (snapshot, profile, shown) = await Cinematic.ReadState(page);
            Check.That(shown == tick && JsonNode.DeepEquals(snapshot, expected[scene][tick]), snapshot);
            int draws = (int)profile["drawCalls"]!;
            drawCount ??= draws;
            Check.Equal(drawCount.Value, draws);
            if (scene == "Facets")
            {
                Check.Equal(tick == 30 ? 512 : 2, draws);
                Check.Equal(7168, (int)profile["triangles"]!);
            }
            else Check.That(profile["stages"]!.AsArray().Count > 1);
            var image = await Browser.Frame(page);
            reference ??= image;
            Check.That(SamePixels(reference, image));
            if (scene == "Facets")
            {
                grid ??= image;
                Check.That(SamePixels(grid, image));
            }
            if (!probe && tick == 30)
            {
                var recovered = await Browser.FrameAfter(page, () => page.EvaluateAsync("mantisRenderer.loseDevice()"));
                Check.Equal(1, await page.EvaluateAsync<int>("mantisRenderer.restores"));
                Check.That(SamePixels(reference, Rgb.FromPng(recovered)), "device recovery");
                var restored = await Cinematic.ReadState(page);
                Check.That(JsonNode.DeepEquals(restored.Snapshot, snapshot));
                Check.Equal(draws, (int)restored.Profile["drawCalls"]!);
            }
            Check.That(errors.Count == 0, string.Join("\n", errors));
            await page.CloseAsync();
        }
    }
}

// The resident probe interleaves compute and indirect draws, replaces a page, evicts it
// and returns to the same view. Use the same fixture and driver as resident-smoke.cs.
JsonArray? original = null;
foreach (string mode in modes)
{
    var folder = Path.Combine(Folder(mode), "dist", "wwwroot");
    foreach (string name in new[] { "gpu.js", "layout.js" })
        File.Copy(Path.Combine(Repo.Root, "src", "Mantis.Gpu", "Browser", name), Path.Combine(folder, name));
    File.Copy(Path.Combine(Repo.Root, "src", "Mantis.Web", "wwwroot", "webgpu.js"), Path.Combine(folder, "webgpu.js"));
    File.Copy(Path.Combine(Repo.Tests, "resident-probe.mjs"), Path.Combine(folder, "probe.mjs"));
    File.WriteAllText(Path.Combine(folder, "index.html"), "<!doctype html><canvas></canvas>");
    await using var site = await StaticSite.Start(folder);
    var page = await Open(folder, mode == "batch", false);
    var errors = Browser.Errors(page);
    await page.GotoAsync(site.Url);
    var results = JsonNode.Parse(await page.EvaluateAsync<string>(
        "async () => JSON.stringify(await (await import('./probe.mjs')).run({ mode: 'gpu' }))"))!.AsArray();
    Check.Equal(9, results.Count);
    original ??= results;
    for (int i = 0; i < results.Count; i++)
    {
        if (i != 7) Check.That((int)results[i]!["indirectDrawCalls"]! > 0);
        foreach (string field in new[] { "png", "drawCalls", "indirectDrawCalls", "triangles" })
            Check.That(JsonNode.DeepEquals(original[i]![field], results[i]![field]), $"resident {i} {field}");
    }
    Check.That(!JsonNode.DeepEquals(results[3]!["png"], results[4]!["png"]), "page replacement");
    Check.That(JsonNode.DeepEquals(results[6]!["png"], results[8]!["png"]), "page re-entry");
    Check.That(errors.Count == 0, string.Join("\n", errors));
    await page.CloseAsync();
}
Console.WriteLine("Matched replay, commands, pixels, recovery and nine resident frames.");
