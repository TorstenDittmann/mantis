// Turn the photo scan of samples/Kopje into splats, prepare them like a game would, and compare them with the scan itself
// from four sides and close up, on the desktop and in the browser.
// Usage: dotnet run tests/splat-scan-smoke.cs -- [--out NEW_DIRECTORY]
// Needs Python 3 with numpy and Pillow.
// CI geometry: Compare splats made from a photo scan with the scan on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 480, Height = 300;
const string Scan = "namaqualand_boulder_02_2k.gltf";
double[] middle = [.1, .35, 0];
// The least signal to noise in decibels against the textured mesh.
(string Name, double[] Eye, double Error, double Least)[] views =
[
    ("front", [0, 1.2, 4.2], 0, 34), ("right", [4.2, 1, .4], 0, 34), ("back", [-.6, 1.4, -4], 0, 34), ("left", [-4, 1, -.6], 0, 34),
    ("above", [.4, 4.6, .8], 0, 34), ("close", [.9, .9, 1.7], 0, 27.5), ("far", [6, 5, 14], 1, 44)
];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "splat-scan-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-splat-scan-");
    string project = Path.Combine(scratch.Path, "game"), art = Path.Combine(project, "Art"), native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    string source = Path.Combine(Repo.Root, "samples", "Kopje", "Art");
    Directory.CreateDirectory(Path.Combine(art, "textures"));
    foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith("prepare.json", StringComparison.Ordinal)))
        File.Copy(file, Path.Combine(art, Path.GetRelativePath(source, file)));
    var (code, made, error) = Command.Run("python3", ["-I", Path.Combine(Repo.Root, "tools", "scan_to_splats.py"), Path.Combine(art, Scan), Path.Combine(art, "scan.ply"), "--spacing", "0.006"]);
    Check.That(code == 0, error);
    Console.WriteLine($"splats from the scan: {made.Trim()}");
    File.WriteAllText(Path.Combine(project, "Game.csproj"), "<Project/>");
    File.WriteAllText(Path.Combine(art, "prepare.json"), $$"""
        {
          "scenes": { "scan": "{{Scan}}" }, "splats": { "scan": { "source": "scan.ply", "degree": 0 } },
          "licenses": { "scan.ply": { "title": "Namaqualand Boulder 02", "author": "Greg Zaal and Rico Cilliers", "license": "CC0-1.0", "source": "https://polyhaven.com/a/namaqualand_boulder_02" } }
        }
        """);
    var cost = Cli.Json("prepare", "--project", project)["splats"]!["scan"]!;
    Console.WriteLine($"prepared: {cost.ToJsonString()}");
    int all = (int)cost["levels"]![0]!["splats"]!;
    string assets = Path.Combine(project, "Assets");
    double[] Request(int view, bool mesh) => [.. views[view].Eye, .. middle, (double)Width / Height, views[view].Error, mesh ? 1 : 0];

    // The two builds share their inputs only.
    await Task.WhenAll(Task.Run(() => RenderProbe.Build(native, "splat-scan", web: false, game: true, assets)), Task.Run(() => RenderProbe.Build(browser, "splat-scan", web: true, game: true, assets)));
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120), [Width.ToString(), Height.ToString(),
        .. Enumerable.Range(0, 2 * views.Length).Select(i => JsonSerializer.Serialize(Request(i / 2, i % 2 == 0)))]));
    var web = (await RenderProbe.WebGpu(browser, "splat-scan", [("views", new { width = Width, height = Height, shots = views.Select((_, i) => Request(i, false)).ToArray() })]))
        ["views"]!.AsArray();
    var failures = new List<string>();
    for (int i = 0; i < views.Length; i++)
    {
        var (name, _, _, least) = views[i];
        var mesh = RenderProbe.Frame(lines[2 * i], false, Path.Combine(native, $"{2 * i}.png"), output, $"{name}-reference");
        var desktop = RenderProbe.Frame(lines[2 * i + 1], false, Path.Combine(native, $"{2 * i + 1}.png"), output, $"{name}-desktop");
        var page = RenderProbe.Frame(web[i]!, true, "", output, $"{name}-browser");
        double noise = Noise(desktop, mesh);
        int strays = page.CountPixelsDifferingBy(desktop, 4), drawn = (int)lines[2 * i + 1]["drawn"]!;
        Console.WriteLine($"{name}: {drawn} of {all} splats, {noise:0.0} dB from the scan, {strays} pixels differ in the browser by more than 4 of 255");
        if (noise < least) failures.Add($"{name}: {noise:0.0} dB, expected {least}");
        if (strays > Width * Height / 200 || drawn != (int)web[i]!["drawn"]!) failures.Add($"{name}: the browser differs");
        if (name == "far" && drawn > all / 2) failures.Add($"{name}: {drawn} splats, expected a coarser level");
    }
    Check.That(failures.Count == 0, string.Join("\n", failures));
});

static double Noise(Rgb a, Rgb b)
{
    double sum = 0;
    for (int i = 0; i < a.Pixels.Length; i++) sum += (a.Pixels[i] - b.Pixels[i]) * (double)(a.Pixels[i] - b.Pixels[i]);
    return 10 * Math.Log10(255 * 255 / Math.Max(sum / a.Pixels.Length, 1e-9));
}
