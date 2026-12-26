// Local Windows hardware comparison. Use the scene data exported from the Mantis fixtures and npm three@0.187.0.
// dotnet run tests/low-poly-three.cs -- SCENES node_modules/three/build NEW_OUTPUT [FRAMES] [TRIALS]
// MANTIS_THREE_GPU selects the required renderer substring (default NVIDIA). MANTIS_THREE_QUICK=1 runs only 640x360.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

return await Check.Run(async () =>
{
    Check.That(args.Length is >= 3 and <= 5, "Expected SCENES THREE_BUILD NEW_OUTPUT [FRAMES] [TRIALS]");
    bool quick = Environment.GetEnvironmentVariable("MANTIS_THREE_QUICK") == "1";
    string expected = Environment.GetEnvironmentVariable("MANTIS_THREE_GPU") ?? "NVIDIA";
    int frames = args.Length >= 4 ? int.Parse(args[3]) : quick ? 3 : 180;
    int trials = args.Length >= 5 ? int.Parse(args[4]) : quick ? 1 : 3;
    const int warmup = 60;
    Check.That(frames > 0 && trials > 0 && !string.IsNullOrWhiteSpace(expected));
    string output = Path.GetFullPath(args[2]);
    Check.That(!Path.Exists(output), $"Choose a new output directory. {output} exists.");

    using var site = new RenderProbe.Scratch("mantis-low-poly-three-");
    void Copy(string directory, params string[] names)
    {
        foreach (string name in names) File.Copy(Path.Combine(directory, name), Path.Combine(site.Path, name));
    }
    Copy(Path.Combine(Repo.Tests, "LowPolyThree"), "index.html", "bench.js");
    Copy(args[0], "grid.json", "smooth.json", "faceted.json");
    Copy(args[1], "three.module.js", "three.core.js");
    await using var server = await StaticSite.Start(site.Path);
    using var playwright = await Playwright.CreateAsync();
    // Browser.Launch selects software WebGPU for CI. Here, request a hardware WebGL context and verify every result.
    await using var browser = await playwright.Chromium.LaunchAsync(new()
    {
        Channel = "msedge", Headless = true, ChromiumSandbox = true,
        IgnoreDefaultArgs = ["--enable-unsafe-swiftshader", "--disable-gpu"],
        Args = ["--enable-gpu", "--disable-software-rasterizer", "--force-high-performance-gpu", "--enable-precise-memory-info"]
    });
    var cdp = await browser.NewBrowserCDPSessionAsync();
    Directory.CreateDirectory(output);
    var results = new JsonArray();
    var gridChecks = new JsonArray();
    string? renderer = null;
    int[] widths = quick ? [640] : [640, 1280, 1920];
    foreach (int width in widths)
    {
        int height = width * 9 / 16;
        for (int trial = 1; trial <= trials; trial++)
        {
            // Reverse the order of each comparison on even trials, including the diagnostic shadow toggle.
            string[] modes = width == 1920
                ? ["individual", "grouped", "smooth", "faceted", "faceted-no-shadows"]
                : ["individual", "grouped", "smooth", "faceted"];
            if (trial % 2 == 0) Array.Reverse(modes);
            foreach (string mode in modes)
                await Measure(mode, width, height, trial);
            if (trial == 1) CompareGrid(width, height);
        }
    }
    var summary = new JsonObject
    {
        ["browser"] = $"Edge {browser.Version}", ["renderer"] = renderer, ["quick"] = quick,
        ["frames"] = frames, ["trials"] = trials, ["warmup"] = warmup, ["gridChecks"] = gridChecks, ["results"] = results
    };
    File.WriteAllText(Path.Combine(output, "summary.json"), summary.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

    async Task Measure(string mode, int width, int height, int trial)
    {
        bool grid = mode is "individual" or "grouped";
        string scene = grid ? "grid" : mode == "smooth" ? "smooth" : "faceted";
        bool shadows = !grid && mode != "faceted-no-shadows";
        string name = $"{(grid ? "Grid" : "FirHollow")}-{mode}-{width}x{height}";
        string query = $"scene={scene}&width={width}&height={height}&frames={frames}&warmup={warmup}&sync=1" +
            $"&instanced={(mode == "individual" ? 0 : 1)}&shadows={(shadows ? 1 : 0)}&shadowSize=1024";
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });
        var page = await context.NewPageAsync();
        var errors = Browser.Errors(page);
        page.SetDefaultTimeout(120000);
        // Isolate the document for finer performance.now() resolution. All imports and data are same-origin.
        await page.RouteAsync(server.Url + "index.html*", route => route.FulfillAsync(new()
        {
            Path = Path.Combine(site.Path, "index.html"),
            Headers = new Dictionary<string, string>
            {
                ["Cross-Origin-Opener-Policy"] = "same-origin",
                ["Cross-Origin-Embedder-Policy"] = "require-corp"
            }
        }));
        await page.GotoAsync(server.Url + "index.html?" + query);
        await page.WaitForFunctionAsync("() => window.result !== undefined");
        var result = JsonNode.Parse(await page.EvaluateAsync<string>("JSON.stringify(window.result)"))!.AsObject();
        Check.That(result["error"] == null, result);
        Check.That(errors.Count == 0, string.Join('\n', errors));
        string actual = (string)result["renderer"]!;
        Check.That(actual.Contains(expected, StringComparison.OrdinalIgnoreCase) &&
            !actual.Contains("SwiftShader", StringComparison.OrdinalIgnoreCase) &&
            !actual.Contains("Microsoft Basic Render", StringComparison.OrdinalIgnoreCase), $"Expected {expected}, got {actual}");
        if (renderer == null) Console.WriteLine(renderer = actual);
        Check.Equal(renderer, actual);
        Check.Equal("187", result["revision"]!.ToString());
        Check.Equal(true, (bool)result["crossOriginIsolated"]!);
        Check.Equal(1, (int)result["samples"]!);
        Check.Equal(frames, (int)result["frameMs"]!["count"]!);
        Check.Equal(shadows, (int)result["shadowDrawCalls"]! > 0);
        if (grid)
        {
            Check.Equal(mode == "individual" ? 512 : 2, (int)result["drawCalls"]!);
            Check.Equal(7168, (int)result["triangles"]!);
        }
        result["mode"] = mode;
        result["trial"] = trial;
        result["processesAfterRun"] = await ProcessMemory(cdp);
        if (trial == 1)
        {
            string uri = await page.EvaluateAsync<string>("window.png()");
            const string prefix = "data:image/png;base64,";
            Check.That(uri.StartsWith(prefix, StringComparison.Ordinal));
            var png = Convert.FromBase64String(uri[prefix.Length..]);
            var image = Rgb.FromPng(png);
            Check.Equal(width, image.Width);
            Check.Equal(height, image.Height);
            Check.That(image.HasMoreColorsThan(2), name);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), png);
        }
        File.WriteAllText(Path.Combine(output, $"{name}-{trial}.json"), result.ToJsonString());
        results.Add(result);
        double median = (double)result["frameMs"]!["median"]!, p95 = (double)result["frameMs"]!["p95"]!;
        Console.WriteLine($"{name} #{trial}  median {median:F3} ms  p95 {p95:F3} ms  GPU {result["gpuStatus"]}");
    }

    void CompareGrid(int width, int height)
    {
        var a = Rgb.Load(Path.Combine(output, $"Grid-individual-{width}x{height}.png"));
        var b = Rgb.Load(Path.Combine(output, $"Grid-grouped-{width}x{height}.png"));
        int different = a.CountPixelsDifferingBy(b, 0), peak = a.MaxChannelDifference(b);
        var comparison = new JsonObject
        {
            ["width"] = width, ["height"] = height, ["differentPixels"] = different, ["maxChannelDifference"] = peak
        };
        Console.WriteLine($"Grid {width}x{height}  {different} pixels differ, maximum channel difference {peak}");
        if (width == 640)
        {
            foreach (var (x, y) in new[] { (8, 15), (7, 20) })
            {
                var rgb = b.Pixel(x, y);
                comparison[$"grouped({x},{y})"] = new JsonArray((int)rgb.R, (int)rgb.G, (int)rgb.B);
                Console.WriteLine($"Grid ({x},{y})  {rgb}");
            }
        }
        gridChecks.Add(comparison);
    }
});

// A snapshot of this browser's processes before PNG encoding. Peaks cover each process's lifetime.
// Shared pages can be counted by several processes, so keep the working sets separate.
static async Task<JsonArray> ProcessMemory(ICDPSession cdp)
{
    var samples = new JsonArray();
    var info = await cdp.SendAsync("SystemInfo.getProcessInfo");
    if (info == null) return samples;
    foreach (var item in info.Value.GetProperty("processInfo").EnumerateArray())
    {
        string? type = item.GetProperty("type").GetString();
        if (type is not ("renderer" or "GPU" or "browser" or "gpu-process")) continue;
        try
        {
            using var process = Process.GetProcessById(item.GetProperty("id").GetInt32());
            samples.Add(new JsonObject
            {
                ["type"] = type, ["workingSetBytes"] = process.WorkingSet64, ["peakWorkingSetBytes"] = process.PeakWorkingSet64
            });
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // A renderer can exit between the browser's report and the Windows query.
        }
    }
    return samples;
}
