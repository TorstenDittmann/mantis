// Draw the photo scan of samples/Kopje as clusters, far away and close up, and compare it with every triangle of the scan
// and with its ordinary levels, on both backends.
// Usage: dotnet run tests/clusters-smoke.cs -- [--native | --web] [--out NEW_DIRECTORY]
// Its JPEG textures need Python 3 with Pillow.
// --measure PREPARED_ASSETS WIDTH HEIGHT prints frame times, triangles and memory for the scan "scan" of another project
// instead, which must have clusters. Without numbers it measures the boulder at 480 by 270.
// CI geometry: Compare a photo scan drawn as clusters with every triangle of it on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string[] modes = ["source", "levels", "off", "wait", "stream", "tight", "lit-source", "lit-wait", "lit-stream", "taa-source", "taa-wait"];
const int Shots = 4;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-clusters-");
    string native = Path.Combine(scratch.Path, "native"), web = Path.Combine(scratch.Path, "web");
    if (args is ["--measure", ..])
    {
        RenderProbe.Build(native, "clusters", web: false, game: true, args.Length > 1 ? Path.GetFullPath(args[1]) : Prepare(scratch.Path));
        string width = args.Length > 3 ? args[2] : "480", height = args.Length > 3 ? args[3] : "270";
        foreach (var mode in new[] { "lit-levels", "lit-stream" }) Console.Write(RenderProbe.Native(native, TimeSpan.FromMinutes(5), "measure", mode, width, height));
        return;
    }
    bool nativeOnly = args.Contains("--native"), webOnly = args.Contains("--web");
    var output = RenderProbe.OutDirectory([.. args.Where(a => a is not ("--native" or "--web"))], "clusters-smoke.cs");
    string assets = Prepare(scratch.Path);
    if (!webOnly)
    {
        RenderProbe.Build(native, "clusters", web: false, game: true, assets);
        var runs = new List<JsonNode[]>();
        foreach (var some in modes.Chunk(3))
            runs.AddRange(await Task.WhenAll(some.Select(mode => Task.Run(() => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), mode))))));
        Compare(false, native, output, modes.Zip(runs).ToDictionary(r => r.First, r => r.Second));
    }
    if (nativeOnly) return;
    RenderProbe.Build(web, "clusters", web: true, game: true, assets);
    var results = await RenderProbe.WebGpu(web, "clusters", modes.Select(mode => (mode, (object?)new { mode, shots = Shots })));
    Compare(true, web, output, modes.ToDictionary(mode => mode, mode => (JsonNode[])[.. results[mode]!.AsArray().Select(n => n!)]));
});

static void Compare(bool web, string folder, string? output, Dictionary<string, JsonNode[]> runs)
{
    var platform = web ? "web" : "native";
    var images = new Dictionary<string, Rgb[]>();
    foreach (var (mode, run) in runs)
    {
        Check.Equal(Shots, run.Length);
        images[mode] = [.. run.Select((result, i) => RenderProbe.Frame(result, web, Path.Combine(folder, $"{mode}-{i}.png"), output, $"{platform}-{mode}-{i}"))];
        foreach (var report in run)
        {
            Console.WriteLine($"{platform} {mode,-10} {report.ToJsonString()}");
            bool clusters = mode.EndsWith("wait") || mode.EndsWith("stream") || mode == "tight";
            Check.Equal(clusters, (bool)report["active"]!);
            Check.That((long)report["used"]! <= (long)report["budget"]!, (platform, mode, "budget"));
            if (mode != "tight") Check.Equal(0, (int)report["missing"]!);
        }
    }
    for (int i = 0; i < Shots; i++)
    {
        foreach (var (mode, reference) in new[] { ("levels", "source"), ("wait", "source"), ("tight", "source"), ("lit-wait", "lit-source"), ("taa-wait", "taa-source") })
        {
            var (a, b) = (images[mode][i], images[reference][i]);
            double mean = a.MeanDifference(b);
            int cracks = Cracks(a, b);
            Console.WriteLine($"{platform} view {i}: {mode} and {reference} differ by {mean:0.000} on average, {a.CountPixelsDifferingBy(b, 24)} of {a.Width * a.Height} pixels by more than 24, {cracks} pixels show through");
            // Too little memory costs detail, never the surface itself.
            Check.Equal(0, cracks);
            // A simplified surface may lie a pixel away, which moves its texture as much.
            if (mode is "wait" or "lit-wait" or "taa-wait") Check.That(mean < 3, (platform, i, mode, "differs from every triangle"));
        }
        Check.That(images["off"][i].SameAs(images["levels"][i]), (platform, i, "a host without clusters does not draw the ordinary levels"));
        Check.That(images["stream"][i].SameAs(images["wait"][i]), (platform, i, "background loads end at another picture"));
        // A shadow shows any finer clusters that are there for the camera's sake, now or before.
        double shadows = images["lit-stream"][i].MeanDifference(images["lit-wait"][i]);
        Console.WriteLine($"{platform} view {i}: lit-stream and lit-wait differ by {shadows:0.000} on average");
        Check.That(shadows < .5, (platform, i, "background loads end at other shadows"));
        Check.That((int)runs["wait"][i]["triangles"]! < (int)runs["source"][i]["triangles"]! * .6, (platform, i, "clusters save too little"));
    }
    var (there, back) = (images["wait"][0], images["wait"][^1]);
    Console.WriteLine($"{platform}: the way back changes {there.CountPixelsDifferingBy(back, 0)} pixels by up to {there.MaxChannelDifference(back)}");
    Check.That(there.SameAs(back), (platform, "the way back ends at another picture"));
    Check.That((long)runs["wait"][2]["used"]! > 4 * (long)runs["wait"][0]["used"]!, (platform, "nothing loaded for the close-up"));
    Check.That((long)runs["tight"][2]["missing"]! > 0, (platform, "the tight budget holds everything"));
    Check.That((long)runs["tight"][2]["used"]! > (long)runs["tight"][2]["budget"]! / 2, (platform, "the tight budget stays empty"));
    Check.That((int)runs["lit-wait"][2]["shadow"]! > 0, (platform, "no clusters in the sun shadow"));
}

// Pixels that show the magenta background where the picture of every triangle has none close by.
static int Cracks(Rgb image, Rgb whole)
{
    static bool Background(Rgb of, int x, int y) => of.Pixel(x, y) is var (r, g, b) && Math.Min(r, b) - g > 60;
    int count = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
        {
            if (!Background(image, x, y)) continue;
            bool near = false;
            for (int v = Math.Max(0, y - 2); v <= Math.Min(image.Height - 1, y + 2) && !near; v++)
                for (int u = Math.Max(0, x - 2); u <= Math.Min(image.Width - 1, x + 2) && !near; u++) near = Background(whole, u, v);
            if (!near) count++;
        }
    return count;
}

static string Prepare(string scratch)
{
    const string File = "namaqualand_boulder_02_2k.gltf";
    string root = Path.Combine(scratch, "prepared"), art = Path.Combine(Repo.Root, "samples", "Kopje", "Art");
    foreach (var file in Directory.GetFiles(art, "*", SearchOption.AllDirectories))
    {
        string target = Path.Combine(root, "Art", Path.GetRelativePath(art, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        System.IO.File.Copy(file, target);
    }
    System.IO.File.WriteAllText(Path.Combine(root, "Game.csproj"), "<Project/>");
    System.IO.File.WriteAllText(Path.Combine(root, "Art", "prepare.json"), $$"""
        {
          "textures": { "formats": ["bc"] },
          "scans": { "scan": { "source": "{{File}}", "collision": true, "clusters": true } },
          "licenses": { "{{File}}": { "title": "Scan", "author": "Poly Haven", "license": "CC0-1.0", "source": "https://polyhaven.com/a/namaqualand_boulder_02" } }
        }
        """);
    Console.WriteLine(Cli.Json("prepare", "--project", root)["scans"]!["scan"]!.ToJsonString());
    return Path.Combine(root, "Assets");
}
