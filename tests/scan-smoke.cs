// Prepare the photo scan of samples/Kopje and compare it with its own source, far away and close up, on both backends.
// Then export the sample, find its credits in the export and compare the close-up in the browser with the desktop.
// Usage: dotnet run tests/scan-smoke.cs -- [--native | --web | --export] [--out NEW_DIRECTORY]
// Its JPEG textures need Python 3 with Pillow.
// Add --measure [WIDTH HEIGHT] instead for memory, uploads, the time with standbys and frame times, or --measure-cliff for the same
// with a cliff of 1.5 million triangles. That one downloads about 80 MB from Poly Haven and checks it.
// CI geometry: Compare a photo scan in parts with its source on both backends and find its credits in an export
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Shots = 3;
string[] modes = ["source", "wait", "stream", "tight", "kept", "scene"];

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-scan-");
    if (args is ["--measure" or "--measure-cliff", ..])
    {
        string art = Path.Combine(scratch.Path, "source"), file = "namaqualand_boulder_02_2k.gltf";
        if (args[0] == "--measure") CopyFolder(Path.Combine(Repo.Root, "samples", "Kopje", "Art"), art);
        else file = await Cliff(art);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var assets = Prepare(scratch.Path, art, file, compare: false);
        Console.WriteLine($"Prepared in {timer.Elapsed.TotalSeconds:0} s.");
        string probe = Path.Combine(scratch.Path, "native");
        RenderProbe.Build(probe, "scan", web: false, game: true, assets);
        foreach (var mode in new[] { "stream", "tight" }) Console.Write(RenderProbe.Native(probe, TimeSpan.FromMinutes(4), ["measure", mode, .. args[1..]]));
        return;
    }
    bool nativeOnly = args.Contains("--native"), webOnly = args.Contains("--web"), exportOnly = args.Contains("--export");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a is not ("--native" or "--web" or "--export"))], "scan-smoke.cs");
    if (exportOnly)
    {
        await Export(scratch.Path, output);
        return;
    }
    var prepared = Prepare(scratch.Path, Path.Combine(Repo.Root, "samples", "Kopje", "Art"), "namaqualand_boulder_02_2k.gltf", compare: true);
    string native = Path.Combine(scratch.Path, "native"), web = Path.Combine(scratch.Path, "web");
    if (!webOnly)
    {
        RenderProbe.Build(native, "scan", web: false, game: true, prepared);
        var runs = new List<JsonNode[]>();
        // Each run holds several uncompressed 2K pictures, so two at a time.
        foreach (var pair in modes.Chunk(2))
            runs.AddRange(await Task.WhenAll(pair.Select(mode => Task.Run(() => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), mode))))));
        Compare(false, native, output, modes.Zip(runs).ToDictionary(r => r.First, r => r.Second));
    }
    if (nativeOnly) return;
    RenderProbe.Build(web, "scan", web: true, game: true, prepared);
    var results = await RenderProbe.WebGpu(web, "scan", modes.Select(mode => (mode, (object?)new { mode, shots = Shots })));
    Compare(true, web, output, modes.ToDictionary(mode => mode, mode => (JsonNode[])[.. results[mode]!.AsArray().Select(n => n!)]));
    if (!webOnly) await Export(scratch.Path, output);
});

static async Task Export(string scratch, string? output)
{
    const int Close = 480;
    string project = Path.Combine(Repo.Root, "samples", "Kopje"), site = Path.Combine(scratch, "site"), shot = Path.Combine(scratch, "close.png");
    Cli.Output(TimeSpan.FromMinutes(5), "export", "web", "--project", project, "--out", site, "--no-aot");
    var credits = File.ReadAllText(Path.Combine(site, "ASSETS.txt"));
    Check.That(credits.Contains("Namaqualand Boulder 02") && credits.Contains("Greg Zaal") && credits.Contains("CC0-1.0")
        && credits.Contains("https://polyhaven.com/a/namaqualand_boulder_02"), credits);
    Cli.Output("capture", "--project", project, "--tick", $"{Close}", "--width", "480", "--height", "270", "--out", shot);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 480, Height = 270 } });
    page.SetDefaultTimeout(180000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}?tick={Close}&capture=1&quality=review");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    var (desktop, web) = (Rgb.Load(shot), await Browser.Frame(page));
    Check.That(errors.Count == 0, string.Join("\n", errors));
    if (output != null)
    {
        File.WriteAllBytes(Path.Combine(output, "kopje-desktop.png"), desktop.Png());
        File.WriteAllBytes(Path.Combine(output, "kopje-web.png"), web.Png());
    }
    Console.WriteLine($"The exported close-up differs from the desktop by {web.MeanDifference(desktop):0.000} on average.");
    Check.That(web.MeanDifference(desktop) < 3, "the exported close-up differs from the desktop");
}

static void Compare(bool web, string folder, string? output, Dictionary<string, JsonNode[]> runs)
{
    var platform = web ? "web" : "native";
    foreach (var (mode, run) in runs)
    {
        Check.Equal(Shots, run.Length);
        foreach (var report in run)
        {
            var copy = report.DeepClone().AsObject();
            copy.Remove("png");
            Console.WriteLine($"{platform} {mode,-6} {copy.ToJsonString()}");
            Check.That((long)report["peakGpu"]! <= (long)report["budget"]!, (platform, mode, "graphics budget", copy));
            if (mode != "tight") Check.Equal(0, (int)report["missing"]!);
        }
    }
    var images = runs.ToDictionary(r => r.Key, r => (Rgb[])[.. r.Value.Select((result, i) =>
        RenderProbe.Frame(result, web, Path.Combine(folder, $"{r.Key}-{i}.png"), output, $"{platform}-{r.Key}-{i}"))]);
    for (int i = 0; i < Shots; i++)
    {
        foreach (var (mode, reference) in new[] { ("wait", "source"), ("wait", "kept"), ("tight", "wait"), ("kept", "source"), ("scene", "kept") })
        {
            var (a, b) = (images[mode][i], images[reference][i]);
            Console.WriteLine($"{platform} view {i}: {mode} and {reference} differ by {a.MeanDifference(b):0.000} on average, {a.CountPixelsDifferingBy(b, 24)} of {a.Width * a.Height} pixels by more than 24");
        }
        Check.That(images["stream"][i].SameAs(images["wait"][i]), (platform, i, "background loads end at another picture"));
        // Block compression moves colors a little, in a prepared scene as in a scan. The levels must add next to nothing.
        Check.That(images["wait"][i].MeanDifference(images["source"][i]) < 4, (platform, i, "the scan differs from its source"));
        Check.That(images["wait"][i].MeanDifference(images["kept"][i]) < .3, (platform, i, "the scan differs from the whole scene"));
        Check.That(images["scene"][i].MeanDifference(images["kept"][i]) < .1, (platform, i, "a scene with streamed textures differs"));
    }
    // Sharper pictures stay on the GPU while there is room, which moves a few pixels where the unwrap is stretched.
    var (there, back) = (images["wait"][0], images["wait"][2]);
    Console.WriteLine($"{platform}: the way back changes {there.CountPixelsDifferingBy(back, 0)} pixels by up to {there.MaxChannelDifference(back)}");
    Check.That(there.MeanDifference(back) < .01, (platform, "the way back ends at another picture"));
    // The coarse levels are enough from far away, and the close-up needs more than the tight budget holds.
    Check.That((long)runs["wait"][1]["gpu"]! > 4 * (long)runs["wait"][0]["gpu"]!, (platform, "nothing loaded for the close-up"));
    Check.That((long)runs["tight"][1]["missing"]! > 0, (platform, "the tight budget holds everything"));
    Check.That((long)runs["tight"][1]["gpu"]! > (long)runs["tight"][1]["budget"]! / 2, (platform, "the tight budget stays empty"));
}

// A project with the scan, the same file as a scene whose textures stream or not, and the untouched source beside them.
static string Prepare(string scratch, string art, string file, bool compare)
{
    string Project(string name, JsonObject recipe)
    {
        string root = Path.Combine(scratch, name);
        CopyFolder(art, Path.Combine(root, "Art"));
        File.WriteAllText(Path.Combine(root, "Game.csproj"), "<Project/>");
        File.WriteAllText(Path.Combine(root, "Art", "prepare.json"), recipe.ToJsonString());
        var report = Cli.Json("prepare", "--project", root);
        if (report["scans"] is JsonObject scans) Console.WriteLine($"{file}: {scans["scan"]!.ToJsonString()}");
        return Path.Combine(root, "Assets");
    }
    var recipe = JsonNode.Parse($$"""
        {
          "textures": { "formats": ["bc"] },
          "scans": { "scan": { "source": "{{file}}", "collision": true } },
          "licenses": { "{{file}}": { "title": "Scan", "author": "Poly Haven", "license": "CC0-1.0", "source": "https://polyhaven.com" } }
        }
        """)!.AsObject();
    if (!compare) return Project("prepared", recipe);
    // Another file of the same scene, because one file either streams or does not.
    recipe["scenes"] = JsonNode.Parse($$"""{ "scene": { "source": "{{file}}", "stream": true }, "kept": "kept.gltf" }""");
    string both = Path.Combine(scratch, "art");
    CopyFolder(art, both);
    File.Copy(Path.Combine(both, file), Path.Combine(both, "kept.gltf"));
    art = both;
    string assets = Project("prepared", recipe), raw = Project("raw", new() { ["scenes"] = new JsonObject { ["source"] = file } });
    string packed = (string)JsonNode.Parse(File.ReadAllText(Path.Combine(raw, "manifest.json")))!["scenes"]!["source"]!;
    File.Copy(Path.Combine(raw, packed), Path.Combine(assets, "source.glb"));
    return assets;
}

static void CopyFolder(string from, string to)
{
    foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
    {
        string target = Path.Combine(to, Path.GetRelativePath(from, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
    }
}

// Coastal Cliff 04 by Rob Tuytel and Rico Cilliers, CC0, https://polyhaven.com/a/coastal_cliff_04.
static async Task<string> Cliff(string folder)
{
    const string Site = "https://dl.polyhaven.org/file/ph-assets/Models/", Name = "coastal_cliff_04";
    (string File, string Path, string Md5)[] files =
    [
        ($"{Name}_4k.gltf", $"gltf/4k/{Name}/{Name}_4k.gltf", "d19ad30e535b1a7583571e0868d31039"),
        ($"{Name}.bin", $"gltf/8k/{Name}/{Name}.bin", "77612519fa9eb44129ba40943612c3c3"),
        ($"textures/{Name}_diff_4k.jpg", $"jpg/4k/{Name}/{Name}_diff_4k.jpg", "8aedc814a985f4909aa80241de66dc21"),
        ($"textures/{Name}_nor_gl_4k.jpg", $"jpg/4k/{Name}/{Name}_nor_gl_4k.jpg", "43679d256d8d79eead7ca64af772e997"),
        ($"textures/{Name}_arm_4k.jpg", $"jpg/4k/{Name}/{Name}_arm_4k.jpg", "2a6169bb167eea300c8e2bb1771fec47")
    ];
    Directory.CreateDirectory(Path.Combine(folder, "textures"));
    using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
    client.DefaultRequestHeaders.UserAgent.ParseAdd("scan-smoke/1.0");
    foreach (var (file, path, md5) in files)
    {
        // The server publishes MD5 sums. They find a changed file, which is all this needs.
        var bytes = await client.GetByteArrayAsync(Site + path);
        Check.Equal(md5, Convert.ToHexStringLower(MD5.HashData(bytes)));
        File.WriteAllBytes(Path.Combine(folder, file), bytes);
    }
    return files[0].File;
}
